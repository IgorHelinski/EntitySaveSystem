using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using System;
using System.Reflection;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Zirael.SaveSystem
{
    [ExecuteAlways]
    public class GameEntity : MonoBehaviour
    {
        [Header("ID Settings")]
        [SerializeField] private bool useStaticID = false;
        [SerializeField] private string staticID = "";

        [SerializeField] private bool reset_ID = false;
        [SerializeField] private bool lock_ID = false;
        [SerializeField] private string uniqueID = "";

        public string ID => GetID();

        /// <summary>
        /// cache MonoBehaviours with ISave interface 
        /// </summary>
        [SerializeField] List<MonoBehaviour> saveComponents = new List<MonoBehaviour>();
        List<ISave> _saveables;
        List<ISave> Saveables => _saveables ??= saveComponents.OfType<ISave>().ToList();
        public List<ISave> GetSaveables() => Saveables;

        // cached reflection handles for [SaveVariable] members, per ISave component
        readonly Dictionary<ISave, List<MemberAccessor>> accessors = new Dictionary<ISave, List<MemberAccessor>>();
        const BindingFlags MemberFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        // Register for GatherEntities event when saving/loading data
        GameEntity GetEntity() => this;
        void OnEnable() => SaveSystem.OnGatherEntities += GetEntity;
        void OnDisable() => SaveSystem.OnGatherEntities -= GetEntity;

        public SaveData SaveState()
        {
            RemoveDestroyed();

            List<SaveVariableBase> saveVariables = new List<SaveVariableBase>();
            foreach (ISave savable in Saveables)
            {
                if (savable == null) continue;

                savable.OnSave();

                foreach (SaveVariableBase variable in GetVariables(savable))
                {
                    variable.SetDirty(false);
                    variable.SetPath(CreateVariablePath(savable, variable));
                    saveVariables.Add(variable);

                    SaveSystem.Debug.PrintLog($"<<color=lightBlue>[SAVE]</color>{variable.GetPath()} value: {variable.GetValue() ?? "null"}");
                }
            }

            return new SaveData { GameEntityID = ID, SaveVariables = saveVariables };
        }

        public void LoadState(SaveData data)
        {
            RemoveDestroyed();

            // Key is the variable Path ("gameEntityID/ISaveComponent[index]/saveVariableName");
            Dictionary<string, SaveVariableBase> saved = new Dictionary<string, SaveVariableBase>();
            foreach (SaveVariableBase variable in data.SaveVariables)
            {
                if (variable == null) { continue; }
                if(string.IsNullOrEmpty(variable.GetPath())) { continue; }

                saved[variable.GetPath()] = variable;
            }

            foreach (ISave save in Saveables)
            {
                if (save == null) { continue; }

                int index = Saveables.IndexOf(save);
                foreach (MemberAccessor accessor in GetAllAccessors(save))
                {
                    string path = $"{GetID()}/{save.GetType().Name}[{index}]/{accessor.Name}";
                    if (saved.TryGetValue(path, out SaveVariableBase source))
                    {
                        accessor.Set(source.GetValue());

                        SaveSystem.Debug.PrintLog($"<<color=darkBlue>[LOAD]</color>{path} value: {source.GetValue() ?? "null"}");
                    }
                }

                save.OnLoad();
            }
        }

        #region SaveVariableBase<T> gather
        public List<SaveVariableBase> GetAllVariables()
        {
            List<SaveVariableBase> variables = new List<SaveVariableBase>();
            foreach (ISave save in Saveables)
            {
                if (save != null)
                {
                    variables.AddRange(GetVariables(save));
                }
            }

            return variables;
        }

        public List<SaveVariableBase> GetVariables(ISave save)
        {
            List<SaveVariableBase> variables = new List<SaveVariableBase>();
            if (save == null) return variables;

            List<MemberAccessor> list = GetAllAccessors(save);
            foreach (MemberAccessor member in list)
            {
                variables.Add(member.ToSaveVariable());
            }

            return variables;
        }
        #endregion

        #region Get [SaveVariable("id")] attribute to MemberAccessor
        /// <summary>
        /// Get (and cache) the accessors for all [SaveVariable] members of an ISave class
        /// </summary>
        List<MemberAccessor> GetAllAccessors(ISave save)
        {
            if (!accessors.TryGetValue(save, out List<MemberAccessor> list))
            {
                list = CollectAccessors(save);
                accessors[save] = list;
            }

            return list;
        }

        /// <summary>
        /// Collects members marked with [SaveVariable("id")] inside the ISave class (and its base classes)
        /// </summary>
        static List<MemberAccessor> CollectAccessors(ISave save)
        {
            List<MemberAccessor> list = new List<MemberAccessor>();

            for (Type type = save.GetType(); type != null && type != typeof(MonoBehaviour); type = type.BaseType)
            {
                foreach (FieldInfo f in type.GetFields(MemberFlags))
                {
                    SaveVariableAttribute attr = f.GetCustomAttribute<SaveVariableAttribute>();
                    if (attr == null) continue;
                    list.Add(new MemberAccessor(save, f, attr.Name));
                }

                foreach (PropertyInfo p in type.GetProperties(MemberFlags))
                {
                    SaveVariableAttribute attr = p.GetCustomAttribute<SaveVariableAttribute>();
                    if (attr == null || !p.CanRead || p.GetIndexParameters().Length > 0) continue;
                    list.Add(new MemberAccessor(save, p, attr.Name));
                }
            }

            return list;
        }
        #endregion

        void RemoveDestroyed()
        {
            Saveables.RemoveAll(s => s is UnityEngine.Object o && !o);

            foreach (ISave key in accessors.Keys.ToList())
            {
                if (key is UnityEngine.Object o && !o)
                {
                    accessors.Remove(key);
                }
            }
        }

        string CreateVariablePath(ISave saveComp, SaveVariableBase variable)
        {
            int index = Saveables.IndexOf(saveComp);
            return $"{GetID()}/{saveComp.GetType().Name}[{index}]/{variable.GetName()}";
        }

        string GetID()
        {
            if (useStaticID && !string.IsNullOrWhiteSpace(staticID))
            {
                return staticID.Trim();
            }

            return uniqueID;
        }

        // GetComponents/FindObjectsByType are not running in builds, used for caching
        #region EDITOR_ONLY 
#if UNITY_EDITOR
        void Reset() => FindSaveComponents();

        void OnValidate()
        {
            FindSaveComponents();
            UpdateID();
        }

        [ContextMenu("Refresh Save Components")]
        void FindSaveComponents()
        {
            List<MonoBehaviour> found = GetComponentsInChildren<MonoBehaviour>(true)
                .Where(mb => mb != null && mb is ISave)
                .Where(mb => mb.GetComponentInParent<GameEntity>(true) == this)
                .ToList();

            if (found.SequenceEqual(saveComponents)) return;

            saveComponents = found;
            EditorUtility.SetDirty(this);
        }

        void UpdateID()
        {
            if (PrefabUtility.IsPartOfPrefabAsset(this))
            {
                if (!string.IsNullOrEmpty(uniqueID)) { uniqueID = ""; EditorUtility.SetDirty(this); }
                return;
            }

            if (useStaticID)
            {
                if (!string.IsNullOrWhiteSpace(staticID))
                {
                    string trimmed = staticID.Trim();
                    if (staticID != trimmed)
                    {
                        staticID = trimmed;
                        EditorUtility.SetDirty(this);
                    }

                    if (HasDuplicate(trimmed))
                    {
                        Debug.LogWarning($"Duplicate static ID '{trimmed}' on GameEntity '{name}'.", this);
                    }
                }

                reset_ID = false;
                return;
            }

            if (lock_ID) { return; }
            if (string.IsNullOrEmpty(uniqueID) || reset_ID || HasDuplicate(uniqueID))
            {
                uniqueID = System.Guid.NewGuid().ToString("N");
                EditorUtility.SetDirty(this);
            }
            reset_ID = false;
        }

        bool HasDuplicate(string candidateID)
        {
            if (string.IsNullOrEmpty(candidateID)) return false;

            foreach (var e in FindObjectsByType<GameEntity>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (e != this && e.ID == candidateID) return true;
            return false;
        }
#endif
        #endregion
    }
}