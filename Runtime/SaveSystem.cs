using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Zirael.SaveSystem
{
    /// <summary>
    /// Main class for saving and loading game state
    /// </summary>
    public static class SaveSystem
    {
        /// <summary>
        /// All Entities subscribe to this event to give their save data
        /// </summary>
        public static event Func<GameEntity> OnGatherEntities;

        public static event Action OnSaveComplete;
        public static event Action OnLoadComplete;

        // Helper classes
        public static SaveSerializator Serializator;
        public static SaveFileController FileController;
        public static SaveDebug Debug;

        static SaveSystem()
        {
            Serializator = new SaveSerializator();
            FileController = new SaveFileController(Serializator);
            Debug = new SaveDebug();
        }

        public static void Save(SaveFileData saveFile)
        {
            Save(saveFile.Name);
        }

        public static void Save(string saveName)
        {
            // gather all save data from entities
            List<SaveData> allData = GatherSaveDataFromEntities();
            if(!IsDataValid(allData)) { return; }

            string fileName = FormatSaveFileName(saveName);

            // add SaveFileInfo
            SaveFileData info = new SaveFileData(saveName, DateTime.Now, fileName);
            allData.Add(new SaveData
            {
                GameEntityID = "SaveSystem",
                SaveVariables = new List<SaveVariableBase>
            {
                new SaveVariable<SaveFileData>(info, "saveinfo"),
            }});

            // write to file
            Serializator.WriteDataToFile(allData, fileName);
            OnSaveComplete?.Invoke();
        }

        public static void Load(SaveFileData saveFile)
        {
            Load(saveFile.FileName);
        }

        public static void Load(string fileName)
        {
            // read from file
            List<SaveData> allData = Serializator.ReadDataFromFile(fileName);
            if (!IsDataValid(allData)) { return; }

            // map data frame by ID
            Dictionary<string, SaveData> dataById = new Dictionary<string, SaveData>();
            foreach (SaveData entry in allData)
            {
                if (!string.IsNullOrEmpty(entry.GameEntityID))
                {
                    dataById[entry.GameEntityID] = entry;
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

            OnLoadComplete?.Invoke();
        }

        public static string CreateVariablePath(GameEntity entity, ISave saveComp, SaveVariableBase variable)
        {
            int index = entity.GetSaveables().IndexOf(saveComp);
            return $"{entity.ID}/{saveComp.GetType().Name}[{index}]/{variable.GetName()}";
        }

        static List<SaveData> GatherSaveDataFromEntities()
        {
            // no subscribers to the OnSaveGather event
            if (OnGatherEntities == null) { return null; }

            List<SaveData> allData = new List<SaveData>();

            // dodaj ramki danych z wszystkich entity
            foreach (GameEntity entity in GetGameEntities())
            {
                if (entity == null) { continue; }
                SaveData entityData = entity.SaveState();
                if (IsDataValid(entityData.SaveVariables))
                {
                    allData.Add(entityData);
                }
            }

            return allData;
        }

        static GameEntity GetGameEntityById(string entityId)
        {
            foreach (GameEntity entity in GetGameEntities())
            {
                if (entity != null && entity.ID == entityId)
                    return entity;
            }

            return null;
        }

        static IReadOnlyList<GameEntity> GetGameEntities()
        {
            if (OnGatherEntities == null) { return new List<GameEntity>(); }
            List<GameEntity> entities = new List<GameEntity>();
            Delegate[] subscribers = OnGatherEntities.GetInvocationList();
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

        static bool IsDataValid(List<SaveVariableBase> allData)
        {
            if (allData == null || allData.Count == 0) { return false; }
            return true;
        }

        static int GetEntityCount()
        {
            if (OnGatherEntities == null) { return 0; }
            return OnGatherEntities.GetInvocationList().Length;
        }

        static string FormatSaveFileName(string saveName)
        {
            return saveName.Replace(" ", "_").ToLowerInvariant();
        }
    }
}