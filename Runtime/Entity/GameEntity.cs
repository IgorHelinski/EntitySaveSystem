using System.Collections.Generic;
using System.Linq;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Zirael.SaveSystem
{
    [ExecuteAlways]
    public class GameEntity : MonoBehaviour
    {
        [Header("Entity Info")]
        public string Name = "New Entity";

        [Header("ID Settings")]
        [SerializeField] private bool useRandomSuffix = true;
        [SerializeField] private bool reset_ID = false;
        [SerializeField] private string uniqueID = "";

        public string ID => uniqueID;
        public SaveVariable<bool> IsActive { get; private set; } = new SaveVariable<bool>(true, "IsActive");

        [SerializeField] List<MonoBehaviour> saveComponents = new List<MonoBehaviour>();

        List<ISave> saveables;
        List<ISave> Saveables
        {
            get
            {
                if (saveables == null)
                    saveables = saveComponents.OfType<ISave>().ToList();
                return saveables;
            }
        }

        void OnEnable()
        {
            SaveSystem.OnSaveGather += GetEntity;
        }

        void OnDisable()
        {
            SaveSystem.OnSaveGather -= GetEntity;
        }

        GameEntity GetEntity()
        {
            return this;
        }

        public SaveData SaveState()
        {
            RemoveDestroyed();
            IsActive.Value = gameObject.activeSelf;

            List<SaveVariableBase> saveVariables = new List<SaveVariableBase> { IsActive };

            foreach (ISave savable in Saveables)
            {
                savable.OnSave();
                saveVariables.AddRange(savable.GetSaveVariables());
            }

            return new SaveData { UniqueID = ID, SaveVariables = saveVariables };
        }

        public void LoadState(SaveData data)
        {
            RemoveDestroyed();

            Dictionary<string, SaveVariableBase> saved = new Dictionary<string, SaveVariableBase>();
            foreach (SaveVariableBase variable in data.SaveVariables)
            {
                saved[variable.GetName()] = variable;
            }

            Apply(IsActive, saved);
            foreach (ISave save in Saveables)
            {
                foreach (SaveVariableBase variable in save.GetSaveVariables())
                {
                    Apply(variable, saved);
                }
            }

            foreach (ISave save in Saveables)
            {
                save.OnLoad();
            }

            gameObject.SetActive(IsActive.Value);
        }

        /// <summary>
        /// apply saved value to the target variable
        /// </summary>
        static void Apply(SaveVariableBase target, Dictionary<string, SaveVariableBase> saved)
        {
            if (saved.TryGetValue(target.GetName(), out SaveVariableBase source))
            {
                target.SetValue(source.GetValue());
            }
        }

        void RemoveDestroyed() => Saveables.RemoveAll(s => s is Object o && !o);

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
            string newID = uniqueID;

            if (!useRandomSuffix)
                newID = Name;
            else if (string.IsNullOrWhiteSpace(uniqueID) || reset_ID)
                newID = $"{Name}_{RandomSuffix()}";

            reset_ID = false;

            if (newID == uniqueID) return;

            uniqueID = newID;
            EditorUtility.SetDirty(this);
        }

        static string RandomSuffix()
        {
            const string chars = "abcdefghijklmnopqrstuvwxyz0123456789";
            return new string(Enumerable.Range(0, 6)
                .Select(_ => chars[Random.Range(0, chars.Length)])
                .ToArray());
        }

#endif
    }
}