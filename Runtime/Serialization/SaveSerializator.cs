using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Zirael.SaveSystem
{
    public class SaveSerializator
    {
        public static string SavePath { get; private set; }

        const string TempExt = ".tmp";
        const string BackupExt = ".bak";

        public JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            TypeNameHandling = TypeNameHandling.Auto,
            Converters = new List<JsonConverter>
            {
                new Vector3Converter(),
                new Vector2Converter(),
                new Vector4Converter()
            }
        };

        public SaveSerializator()
        {
            SavePath = Path.Combine(Application.persistentDataPath, "SaveFiles");
            if (!Directory.Exists(SavePath))
            {
                Directory.CreateDirectory(SavePath);
            }
        }

        /// <summary>
        /// serialize 
        /// validate in memory 
        /// write to .tmp
        /// swap with the real file, 
        /// keep the previous version as .bak.
        /// </summary>
        internal bool WriteDataToFile(List<SaveData> allData, string fileName)
        {
            string path = GetPath(fileName);
            string tmp = path + TempExt;
            string bak = path + BackupExt;

            try
            {
                string json = JsonConvert.SerializeObject(allData, Formatting.Indented, Settings);

                // make sure what we are about to write can actually be read back
                if (JsonConvert.DeserializeObject<List<SaveData>>(json, Settings) == null)
                {
                    throw new InvalidDataException("Serialized save could not be read back.");
                }

                using (FileStream fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                using (StreamWriter writer = new StreamWriter(fs, new UTF8Encoding(false)))
                {
                    writer.Write(json);
                    writer.Flush();
                    fs.Flush(true); // force OS to push the data to disk
                }

                SwapIntoPlace(tmp, path, bak);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to write save '{fileName}': {e}");
                TryDelete(tmp);
                return false;
            }
        }

        internal List<SaveData> ReadDataFromFile(string fileName)
        {
            string path = GetPath(fileName);

            List<SaveData> data = TryRead(path);
            if (data != null) return data;

            // main file missing or corrupt -> try the backup from the previous save
            data = TryRead(path + BackupExt);
            if (data != null)
            {
                Debug.LogWarning($"Save '{fileName}' was missing or corrupt, loaded backup instead.");
            }

            return data;
        }

        List<SaveData> TryRead(string path)
        {
            if (!File.Exists(path)) return null;

            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                return JsonConvert.DeserializeObject<List<SaveData>>(json, Settings);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Failed to read '{path}': {e.Message}");
                return null;
            }
        }

        static void SwapIntoPlace(string tmp, string path, string bak)
        {
            if (!File.Exists(path))
            {
                File.Move(tmp, path);
                return;
            }

            try
            {
                File.Replace(tmp, path, bak);
            }
            catch (Exception e) when (e is PlatformNotSupportedException || e is IOException || e is UnauthorizedAccessException)
            {
                File.Copy(path, bak, true);
                File.Copy(tmp, path, true);
                File.Delete(tmp);
            }
        }

        static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { /* ignore */ }
        }

        static string GetPath(string fileName) => Path.Combine(SavePath, fileName + ".json");
    }
}