using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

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

        //public static void ParseVariablePath(string variablePath, out GameEntity entity, out ISave saveComp, out SaveVariableBase variable)
        //{
        //    entity = null;
        //    saveComp = null;
        //    variable = null;

        //    if (string.IsNullOrEmpty(variablePath))
        //        return;

        //    // Format: "{entity.ID}/{TypeName}[{index}]/{variableName}"
        //    string[] parts = variablePath.Split(new[] { '/' }, 3);
        //    if (parts.Length != 3)
        //        return;

        //    string entityId = parts[0];
        //    string compPart = parts[1];
        //    string variableName = parts[2];

        //    // Parse "TypeName[index]"
        //    int open = compPart.IndexOf('[');
        //    int close = compPart.LastIndexOf(']');
        //    if (open <= 0 || close != compPart.Length - 1 || close <= open + 1)
        //        return;

        //    string typeName = compPart.Substring(0, open);
        //    if (!int.TryParse(compPart.Substring(open + 1, close - open - 1), out int index))
        //        return;

        //    GameEntity foundEntity = GetGameEntityById(entityId);
        //    if (foundEntity == null)
        //        return;

        //    List<ISave> saveables = foundEntity.GetSaveables();
        //    if (index < 0 || index >= saveables.Count)
        //        return;

        //    ISave foundComp = saveables[index];

        //    if (foundComp.GetType().Name != typeName)
        //        return;

        //    // ASSUMPTION: the component exposes its variables (adjust to your API)
        //    SaveVariableBase foundVariable = null;
        //    foreach (var v in foundComp.GetVariables())
        //    {
        //        if (v.GetName() == variableName)
        //        {
        //            foundVariable = v;
        //            break;
        //        }
        //    }

        //    if (foundVariable == null)
        //        return;

        //    entity = foundEntity;
        //    saveComp = foundComp;
        //    variable = foundVariable;
        //}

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