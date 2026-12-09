using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Zirael.SaveSystem.Editor
{
    public class SaveDataViewer : EditorWindow
    {
        const string SaveInfoId = "SaveSystem";

        string[] _saveFiles = new string[0];
        int _selectedFile;
        List<SaveData> _data;
        string _loadedFileName;

        readonly Dictionary<string, bool> _expanded = new Dictionary<string, bool>();
        readonly Dictionary<string, GameEntity> _sceneEntities = new Dictionary<string, GameEntity>();

        Vector2 _scroll;
        string _search = "";

        GUIStyle _valueStyle;
        GUIStyle _headerButtonStyle;

        [MenuItem("SaveSystem/Save Data Viewer")]
        public static void Open()
        {
            SaveDataViewer window = GetWindow<SaveDataViewer>("Save Data Viewer");
            window.minSize = new Vector2(350, 300);
            window.Show();
        }

        void OnEnable()
        {
            RefreshFiles();
            RefreshSceneEntities();
        }

        void OnHierarchyChange()
        {
            RefreshSceneEntities();
            Repaint();
        }

        void RefreshFiles()
        {
            string dir = Path.Combine(Application.persistentDataPath, "SaveFiles");
            if (Directory.Exists(dir))
            {
                _saveFiles = Directory.GetFiles(dir, "*.json")
                    .OrderByDescending(File.GetLastWriteTime)
                    .Select(Path.GetFileNameWithoutExtension)
                    .ToArray();
            }
            else
            {
                _saveFiles = new string[0];
            }

            // keep the same file selected if it still exists
            int idx = Array.IndexOf(_saveFiles, _loadedFileName);
            _selectedFile = idx >= 0 ? idx : 0;
        }

        void LoadSelectedFile()
        {
            _data = null;
            _loadedFileName = null;
            if (_saveFiles.Length == 0) { return; }

            string name = _saveFiles[Mathf.Clamp(_selectedFile, 0, _saveFiles.Length - 1)];
            try
            {
                var list = SaveSystem.Serializator.ReadDataFromFile(name);
                _data = list?.OrderBy(d => d.GameEntityID == SaveInfoId ? 1 : 0) // save info last
                             .ThenBy(d => d.GameEntityID, StringComparer.OrdinalIgnoreCase)
                             .ToList();
                _loadedFileName = name;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveDataViewer] Failed to read '{name}': {e.Message}");
            }
        }

        void RefreshSceneEntities()
        {
            _sceneEntities.Clear();

            var entities = FindObjectsByType<GameEntity>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (var e in entities)
            {
                if (e == null || string.IsNullOrEmpty(e.ID)) { continue; }
                _sceneEntities[e.ID] = e;
            }
        }

        void InitStyles()
        {
            if (_valueStyle == null)
            {
                _valueStyle = new GUIStyle(EditorStyles.label) { wordWrap = true, richText = false };
            }
            if (_headerButtonStyle == null)
            {
                _headerButtonStyle = new GUIStyle(EditorStyles.label)
                {
                    alignment = TextAnchor.MiddleLeft,
                    fontStyle = FontStyle.Bold,
                    padding = new RectOffset(2, 2, 2, 2)
                };
            }
        }

        void OnGUI()
        {
            InitStyles();
            DrawToolbar();

            if (_saveFiles.Length == 0)
            {
                EditorGUILayout.HelpBox("No save files found in:\n" +
                    Path.Combine(Application.persistentDataPath, "SaveFiles"), MessageType.Info);
                return;
            }

            if (_data == null)
            {
                EditorGUILayout.HelpBox("Could not read the selected save file.", MessageType.Warning);
                return;
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            string filter = _search.Trim();
            int shown = 0;
            foreach (var entry in _data)
            {
                if (!MatchesFilter(entry, filter)) { continue; }
                DrawEntity(entry);
                shown++;
            }

            if (shown == 0)
            {
                EditorGUILayout.LabelField("Nothing matches the search.", EditorStyles.centeredGreyMiniLabel);
            }

            EditorGUILayout.EndScrollView();
        }

        void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                EditorGUI.BeginChangeCheck();
                _selectedFile = EditorGUILayout.Popup(_selectedFile, _saveFiles, EditorStyles.toolbarPopup,
                    GUILayout.MinWidth(120), GUILayout.MaxWidth(220));
                if (EditorGUI.EndChangeCheck()) { LoadSelectedFile(); }

                if (GUILayout.Button("Refresh", EditorStyles.toolbarButton, GUILayout.Width(60)))
                {
                    RefreshFiles();
                    RefreshSceneEntities();
                    LoadSelectedFile();
                }

                if (GUILayout.Button("Expand all", EditorStyles.toolbarButton, GUILayout.Width(70))) { SetAllExpanded(true); }
                if (GUILayout.Button("Collapse all", EditorStyles.toolbarButton, GUILayout.Width(75))) { SetAllExpanded(false); }

                GUILayout.Space(6);
                _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField);
            }
        }

        void DrawEntity(SaveData entry)
        {
            string id = entry.GameEntityID ?? "(no ID)";
            int varCount = entry.SaveVariables?.Count ?? 0;
            bool isExpanded = _expanded.TryGetValue(id, out bool e) && e;
            bool inScene = _sceneEntities.TryGetValue(id, out GameEntity entity) && entity != null;
            bool isMeta = id == SaveInfoId;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    _expanded[id] = EditorGUILayout.Foldout(isExpanded, GUIContent.none, true);

                    // clickable ID -> selects the entity in the scene
                    GUIContent content = new GUIContent(id, inScene ? "Click to select in scene"
                        : isMeta ? "Save file metadata" : "Entity not found in the open scene");

                    using (new EditorGUI.DisabledScope(!inScene))
                    {
                        if (GUILayout.Button(content, _headerButtonStyle))
                        {
                            Selection.activeObject = entity.gameObject;
                            EditorGUIUtility.PingObject(entity.gameObject);
                            SceneView.lastActiveSceneView?.FrameSelected();
                        }
                    }

                    GUILayout.FlexibleSpace();
                    EditorGUILayout.LabelField(
                        inScene ? $"{varCount} vars" : $"{varCount} vars  (not in scene)",
                        EditorStyles.miniLabel, GUILayout.Width(inScene ? 55 : 120));
                }

                if (_expanded[id])
                {
                    DrawVariables(entry.SaveVariables);
                }
            }
        }

        void DrawVariables(List<SaveVariableBase> vars)
        {
            if (vars == null) { return; }

            EditorGUI.indentLevel++;
            foreach (var v in vars)
            {
                if (v == null) { continue; }

                string name = v.GetName();
                if (string.IsNullOrEmpty(name)) { name = "(unnamed)"; }

                object value = v.GetValue();
                string typeName = value?.GetType().Name ?? "null";

                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(EditorGUI.indentLevel * 15);
                    EditorGUILayout.LabelField(new GUIContent(name, typeName), EditorStyles.boldLabel, GUILayout.Width(140));
                    EditorGUILayout.SelectableLabel(FormatValue(value), _valueStyle,
                        GUILayout.Height(GetValueHeight(FormatValue(value))));
                }
            }
            EditorGUI.indentLevel--;
        }

        float GetValueHeight(string text)
        {
            int lines = Mathf.Max(1, text.Split('\n').Length);
            return lines * EditorGUIUtility.singleLineHeight + 2;
        }

        string FormatValue(object value)
        {
            if (value == null) { return "null"; }

            Type t = value.GetType();
            if (t.IsPrimitive || value is string || value is decimal || t.IsEnum)
            {
                return value.ToString();
            }

            try
            {
                return JsonConvert.SerializeObject(value, Formatting.Indented, SaveSystem.Serializator.Settings);
            }
            catch
            {
                return value.ToString();
            }
        }

        bool MatchesFilter(SaveData entry, string filter)
        {
            if (string.IsNullOrEmpty(filter)) { return true; }
            if (entry.GameEntityID != null && entry.GameEntityID.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0) { return true; }

            return entry.SaveVariables != null && entry.SaveVariables.Any(v =>
                v != null && (v.GetName() ?? "").IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        void SetAllExpanded(bool state)
        {
            if (_data == null) { return; }
            foreach (var d in _data)
            {
                if (d.GameEntityID != null) { _expanded[d.GameEntityID] = state; }
            }
        }
    }
}