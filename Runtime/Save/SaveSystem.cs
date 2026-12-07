using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Zirael.SaveSystem
{
    public static class SaveSystem
    {
        public static event Func<GameEntity> OnSaveGather;
        public static SaveSerializator Serializator;

        public static string SavePath { get; private set; }

        static SaveSystem()
        {
            Serializator = new SaveSerializator();
            SavePath = Path.Combine(Application.persistentDataPath, "SaveFiles");
            if (!Directory.Exists(SavePath))
            {
                Directory.CreateDirectory(SavePath);
            }
        }

        public static void Save(string saveName)
        {
            // gather all save data from entities
            List<SaveData> allData = GatherSaveDataFromEntities();
            if(!IsDataValid(allData)) { return; }

            // add SaveFileInfo
            SaveFileInfo info = new SaveFileInfo(saveName, DateTime.Now);
            allData.Add(new SaveData
            {
                UniqueID = "SaveSystem",
                SaveVariables = new List<SaveVariableBase>
            {
                new SaveVariable<SaveFileInfo>(info, "saveinfo"),
            }});

            // write to file
            WriteDataToFile(allData, saveName);
        }

        public static void Load(string saveName)
        {
            // read from file
            List<SaveData> allData = ReadDataFromFile(saveName);
            if (!IsDataValid(allData)) { return; }

            // map data frame by ID
            Dictionary<string, SaveData> dataById = new Dictionary<string, SaveData>();
            foreach (SaveData entry in allData)
            {
                if (!string.IsNullOrEmpty(entry.UniqueID))
                {
                    dataById[entry.UniqueID] = entry;
                }
            }

            // apply data to entities
            foreach (GameEntity entity in GetGameEntities())
            {
                if (dataById.TryGetValue(entity.ID, out SaveData entityData))
                {
                    entity.LoadState(entityData);
                }
            }
        }

        static void WriteDataToFile(List<SaveData> allData, string saveName)
        {
            string json = JsonConvert.SerializeObject(allData, Formatting.Indented, Serializator.Settings);
            string path = Path.Combine(SavePath, saveName + ".json");
            File.WriteAllText(path, json);
        }

        static List<SaveData> ReadDataFromFile(string saveName)
        {
            string path = Path.Combine(SavePath, saveName + ".json");
            if (File.Exists(path))
            {
                string json = File.ReadAllText(path);
                return JsonConvert.DeserializeObject<List<SaveData>>(json, Serializator.Settings);
            }

            return null;
        }

        static List<SaveData> GatherSaveDataFromEntities()
        {
            // no subscribers to the OnSaveGather event
            if (OnSaveGather == null) { return null; }

            List<SaveData> allData = new List<SaveData>();

            // dodaj ramki danych z wszystkich entity
            foreach (GameEntity entity in GetGameEntities())
            {
                if (entity == null) { continue; }
                allData.Add(entity.SaveState());
            }

            return allData;
        }

        static IReadOnlyList<GameEntity> GetGameEntities()
        {
            if (OnSaveGather == null) { return new List<GameEntity>(); }
            List<GameEntity> entities = new List<GameEntity>();
            Delegate[] subscribers = OnSaveGather.GetInvocationList();
            foreach (Func<GameEntity> subscriber in subscribers)
            {
                GameEntity entity = subscriber.Invoke();
                entities.Add(entity);
            }
            return entities;
        }

        static bool IsDataValid(List<SaveData> allData)
        {
            if (allData == null || allData.Count == 0) { return false; }
            return true;
        }

        static int GetEntityCount()
        {
            if (OnSaveGather == null) { return 0; }
            return OnSaveGather.GetInvocationList().Length;
        }

        static IReadOnlyList<SaveFileInfo> GetSaveFiles()
        {
            List<SaveFileInfo> saves = new List<SaveFileInfo>();
            string[] files = Directory.GetFiles(SavePath, "*.json");
            foreach (string file in files)
            {
                string fileName = Path.GetFileNameWithoutExtension(file);
                DateTime dateTime = File.GetLastWriteTime(file);
                saves.Add(new SaveFileInfo(fileName, dateTime));
            }
            return saves.OrderByDescending(s => s.DateTime).ToList();
        }
    }
}