using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using System;
using System.Reflection;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace Zirael.SaveSystem
{
    [DisallowMultipleComponent]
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

        // entities that have been awakened and not yet destroyed
        static readonly HashSet<GameEntity> alive = new HashSet<GameEntity>();

        GameEntity GetEntity() => this;

        void Awake()
        {
            EnsureRuntimeID();
            alive.Add(this);

            SaveSystem.OnGatherEntities -= GetEntity;
            SaveSystem.OnGatherEntities += GetEntity;
        }

        void OnDestroy()
        {
            alive.Remove(this);
            SaveSystem.OnGatherEntities -= GetEntity;
        }

        internal SaveData SaveState()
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

        internal void LoadState(SaveData data)
        {
            RemoveDestroyed();

            // Key is the variable Path ("gameEntityID/ISaveComponent[index]/saveVariableName");
            Dictionary<string, SaveVariableBase> saved = new Dictionary<string, SaveVariableBase>();
            foreach (SaveVariableBase variable in data.SaveVariables)
            {
                if (variable == null) { continue; }
                if (string.IsNullOrEmpty(variable.GetPath())) { continue; }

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

        #region ID
        /// <summary>
        /// Gives spawned (or cloned) objects their own ID
        /// </summary>
        void EnsureRuntimeID()
        {
            string id = GetID();
            bool taken = !string.IsNullOrEmpty(id) && alive.Any(e => e != this && e.ID == id);

            if (string.IsNullOrEmpty(id))
            {
                uniqueID = Guid.NewGuid().ToString("N");
            }
            else if (taken && !(useStaticID && !string.IsNullOrWhiteSpace(staticID)))
            {
                uniqueID = Guid.NewGuid().ToString("N");
            }
            else if (taken)
            {
                Debug.LogWarning($"Duplicate static ID '{id}' on GameEntity '{name}'.", this);
            }
        }

        /// <summary>
        /// Restore a saved ID on a respawned object. Call right after Instantiate, before LoadState.
        /// </summary>
        public void SetID(string id)
        {
            useStaticID = false;
            uniqueID = id;
        }

        string GetID()
        {
            if (useStaticID && !string.IsNullOrWhiteSpace(staticID))
            {
                return staticID.Trim();
            }

            return uniqueID;
        }
        #endregion

        // component list and scene IDs are prepared in the editor and serialized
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
            _saveables = null;
            MarkDirty();
        }

        // SetDirty alone does not reliably keep changes made to prefab instances
        void MarkDirty()
        {
            EditorUtility.SetDirty(this);
            if (PrefabUtility.IsPartOfPrefabInstance(this))
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(this);
            }
        }

        void UpdateID()
        {
            if (Application.isPlaying) { return; }

            // prefab assets and Prefab Mode must not store an ID, or every instance inherits it
            if (PrefabUtility.IsPartOfPrefabAsset(this) || PrefabStageUtility.GetPrefabStage(gameObject) != null)
            {
                if (!string.IsNullOrEmpty(uniqueID)) { uniqueID = ""; MarkDirty(); }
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
                        MarkDirty();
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
                uniqueID = Guid.NewGuid().ToString("N");
                MarkDirty();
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