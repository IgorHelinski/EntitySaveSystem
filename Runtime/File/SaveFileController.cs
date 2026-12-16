using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Zirael.SaveSystem
{
    public class SaveFileController
    {
        const string InfoOwnerId = "SaveSystem";
        const string InfoVariableName = "saveinfo";

        readonly SaveSerializator _serializator;

        internal SaveFileController(SaveSerializator serializator)
        {
            _serializator = serializator;
        }

        public List<SaveFileData> GetSaveFiles()
        {
            List<SaveFileData> saveFiles = new List<SaveFileData>();

            foreach (string fileName in GetFiles())
            {
                try
                {
                    List<SaveData> data = _serializator.ReadDataFromFile(fileName);
                    if (data == null) continue;

                    SaveData infoFrame = data.FirstOrDefault(d => d.GameEntityID == InfoOwnerId);
                    if (infoFrame.SaveVariables == null) continue;

                    SaveVariableBase infoVar = infoFrame.SaveVariables
                        .FirstOrDefault(v => v.GetName() == InfoVariableName);

                    if (infoVar?.GetValue() is SaveFileData info)
                    {
                        saveFiles.Add(info);
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"Failed to read save '{fileName}': {e.Message}");
                }
            }

            return saveFiles.OrderByDescending(s => s.DateTime).ToList();
        }

        string[] GetFiles()
        {
            string dir = SaveSerializator.SavePath;

            if (Directory.Exists(dir))
            {
                return Directory.GetFiles(dir, "*.json")
                    .OrderByDescending(File.GetLastWriteTime)
                    .Select(Path.GetFileNameWithoutExtension)
                    .ToArray();
            }

            return Array.Empty<string>();
        }
    }
}