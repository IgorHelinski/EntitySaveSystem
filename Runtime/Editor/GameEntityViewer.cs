using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Zirael.SaveSystem.Editor
{
    public class GameEntityViewer: EditorWindow
    {
        const BindingFlags MemberFlags =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        class VariableRow
        {
            public string SaveName;
            public string MemberName;
            public MemberInfo Member;
            public object Target;
            public Type MemberType;
        }

        class ComponentRow
        {
            public MonoBehaviour Component;
            public List<VariableRow> Variables = new List<VariableRow>();
        }

        class EntityRow
        {
            public GameEntity Entity;
            public List<ComponentRow> Components = new List<ComponentRow>();
            public int VariableCount => Components.Sum(c => c.Variables.Count);
        }

        class SceneRow
        {
            public Scene Scene;
            public List<EntityRow> Entities = new List<EntityRow>();
        }

        readonly List<SceneRow> _scenes = new List<SceneRow>();
        readonly Dictionary<int, bool> _entityExpanded = new Dictionary<int, bool>();
        readonly Dictionary<int, bool> _sceneExpanded = new Dictionary<int, bool>();
        HashSet<string> _duplicateIds = new HashSet<string>();

        Vector2 _scroll;
        string _search = "";
        bool _autoRefreshValues = true;

        GUIStyle _valueStyle;
        GUIStyle _nameButtonStyle;

        [MenuItem("SaveSystem/Game Entity Viewer")]
        public static void Open()
        {
            var window = GetWindow<GameEntityViewer>("Game Entity Viewer");
            window.minSize = new Vector2(350, 300);
            window.Show();
        }

        void OnEnable()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            UnityEditor.SceneManagement.EditorSceneManager.sceneOpened += OnSceneChanged;
            UnityEditor.SceneManagement.EditorSceneManager.sceneClosed += OnSceneClosed;
            Rebuild();
        }

        void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            UnityEditor.SceneManagement.EditorSceneManager.sceneOpened -= OnSceneChanged;
            UnityEditor.SceneManagement.EditorSceneManager.sceneClosed -= OnSceneClosed;
        }

        void OnPlayModeChanged(PlayModeStateChange _) { Rebuild(); Repaint(); }
        void OnSceneChanged(Scene s, UnityEditor.SceneManagement.OpenSceneMode m) { Rebuild(); Repaint(); }
        void OnSceneClosed(Scene s) { Rebuild(); Repaint(); }
        void OnHierarchyChange() { Rebuild(); Repaint(); }

        void OnInspectorUpdate()
        {
            if (_autoRefreshValues && Application.isPlaying) { Repaint(); }
        }

        void Rebuild()
        {
            _scenes.Clear();

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) { continue; }

                var sceneRow = new SceneRow { Scene = scene };

                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (GameEntity entity in root.GetComponentsInChildren<GameEntity>(true))
                    {
                        sceneRow.Entities.Add(BuildEntityRow(entity));
                    }
                }

                sceneRow.Entities = sceneRow.Entities
                    .OrderBy(e => e.Entity.name, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                _scenes.Add(sceneRow);
            }

            _duplicateIds = _scenes.SelectMany(s => s.Entities)
                .Select(e => e.Entity.ID)
                .Where(id => !string.IsNullOrEmpty(id))
                .GroupBy(id => id)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToHashSet();
        }

        EntityRow BuildEntityRow(GameEntity entity)
        {
            EntityRow row = new EntityRow { Entity = entity };

            foreach (MonoBehaviour mb in GetSaveComponents(entity))
            {
                ComponentRow compRow = new ComponentRow { Component = mb };

                // same member collection rules as GameEntity.CollectAttributeVariables
                for (Type type = mb.GetType(); type != null && type != typeof(MonoBehaviour); type = type.BaseType)
                {
                    foreach (FieldInfo f in type.GetFields(MemberFlags))
                    {
                        SaveVariableAttribute attr = f.GetCustomAttribute<SaveVariableAttribute>();
                        if (attr == null || typeof(SaveVariableBase).IsAssignableFrom(f.FieldType)) { continue; }
                        compRow.Variables.Add(new VariableRow
                        {
                            SaveName = attr.Name,
                            MemberName = f.Name,
                            Member = f,
                            Target = mb,
                            MemberType = f.FieldType
                        });
                    }

                    foreach (PropertyInfo p in type.GetProperties(MemberFlags))
                    {
                        SaveVariableAttribute attr = p.GetCustomAttribute<SaveVariableAttribute>();
                        if (attr == null || !p.CanRead || p.GetIndexParameters().Length > 0) { continue; }
                        compRow.Variables.Add(new VariableRow
                        {
                            SaveName = attr.Name,
                            MemberName = p.Name,
                            Member = p,
                            Target = mb,
                            MemberType = p.PropertyType
                        });
                    }
                }

                row.Components.Add(compRow);
            }

            return row;
        }

        static IEnumerable<MonoBehaviour> GetSaveComponents(GameEntity entity)
        {
            var so = new SerializedObject(entity);
            SerializedProperty prop = so.FindProperty("saveComponents");

            if (prop != null && prop.isArray)
            {
                var list = new List<MonoBehaviour>();
                for (int i = 0; i < prop.arraySize; i++)
                {
                    if (prop.GetArrayElementAtIndex(i).objectReferenceValue is MonoBehaviour mb && mb != null)
                    {
                        list.Add(mb);
                    }
                }
                return list;
            }

            return entity.GetComponentsInChildren<MonoBehaviour>(true)
                .Where(mb => mb != null && mb is ISave && mb.GetComponentInParent<GameEntity>(true) == entity);
        }

        void InitStyles()
        {
            if (_valueStyle == null)
            {
                _valueStyle = new GUIStyle(EditorStyles.label) { wordWrap = true };
            }
            if (_nameButtonStyle == null)
            {
                _nameButtonStyle = new GUIStyle(EditorStyles.label)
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

            if (_scenes.Count == 0)
            {
                EditorGUILayout.HelpBox("No loaded scenes.", MessageType.Info);
                return;
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            string filter = _search.Trim();
            bool anyShown = false;

            foreach (SceneRow sceneRow in _scenes)
            {
                var visible = sceneRow.Entities.Where(e => MatchesFilter(e, filter)).ToList();
                if (visible.Count == 0 && !string.IsNullOrEmpty(filter)) { continue; }

                anyShown = true;
                DrawScene(sceneRow, visible);
            }

            if (!anyShown)
            {
                EditorGUILayout.LabelField("Nothing matches the search.", EditorStyles.centeredGreyMiniLabel);
            }

            EditorGUILayout.EndScrollView();
        }

        void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("Refresh", EditorStyles.toolbarButton, GUILayout.Width(60)))
                {
                    Rebuild();
                }

                if (GUILayout.Button("Expand all", EditorStyles.toolbarButton, GUILayout.Width(70))) { SetAllExpanded(true); }
                if (GUILayout.Button("Collapse all", EditorStyles.toolbarButton, GUILayout.Width(75))) { SetAllExpanded(false); }

                _autoRefreshValues = GUILayout.Toggle(_autoRefreshValues, "Live", EditorStyles.toolbarButton, GUILayout.Width(40));

                GUILayout.Space(6);
                _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField);
            }
        }

        void DrawScene(SceneRow sceneRow, List<EntityRow> entities)
        {
            int sceneKey = sceneRow.Scene.handle;
            bool open = !_sceneExpanded.TryGetValue(sceneKey, out bool v) || v; // scenes open by default

            string title = $"{sceneRow.Scene.name}  ({entities.Count})";
            open = EditorGUILayout.Foldout(open, title, true, EditorStyles.foldoutHeader);
            _sceneExpanded[sceneKey] = open;
            if (!open) { return; }

            EditorGUI.indentLevel++;
            if (entities.Count == 0)
            {
                EditorGUILayout.LabelField("No GameEntities in this scene.", EditorStyles.miniLabel);
            }
            foreach (EntityRow row in entities)
            {
                DrawEntity(row);
            }
            EditorGUI.indentLevel--;
        }

        void DrawEntity(EntityRow row)
        {
            GameEntity entity = row.Entity;
            if (entity == null) { return; }

            int key = entity.GetInstanceID();
            bool expanded = _entityExpanded.TryGetValue(key, out bool e) && e;

            string id = entity.ID;
            bool noId = string.IsNullOrEmpty(id);
            bool duplicate = !noId && _duplicateIds.Contains(id);

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    _entityExpanded[key] = EditorGUILayout.Foldout(expanded, GUIContent.none, true);

                    GUIContent label = new GUIContent(
                        entity.name + (entity.gameObject.activeInHierarchy ? "" : "  (inactive)"),
                        "Click to select in scene");

                    if (GUILayout.Button(label, _nameButtonStyle))
                    {
                        Selection.activeObject = entity.gameObject;
                        EditorGUIUtility.PingObject(entity.gameObject);
                    }

                    GUILayout.FlexibleSpace();

                    if (noId || duplicate)
                    {
                        GUIContent icon = EditorGUIUtility.IconContent("console.warnicon.sml");
                        icon.tooltip = noId ? "Entity has no ID" : "Duplicate ID";
                        GUILayout.Label(icon, GUILayout.Width(20));
                    }

                    EditorGUILayout.LabelField($"{row.VariableCount} vars", EditorStyles.miniLabel, GUILayout.Width(55));
                }

                if (!_entityExpanded[key]) { return; }

                EditorGUI.indentLevel++;

                // ID line
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(EditorGUI.indentLevel * 15);
                    EditorGUILayout.LabelField("ID", EditorStyles.miniBoldLabel, GUILayout.Width(140));
                    EditorGUILayout.SelectableLabel(noId ? "(empty)" : id, EditorStyles.miniLabel,
                        GUILayout.Height(EditorGUIUtility.singleLineHeight));
                }

                if (row.Components.Count == 0)
                {
                    EditorGUILayout.LabelField("No ISave components.", EditorStyles.miniLabel);
                }

                foreach (ComponentRow comp in row.Components)
                {
                    DrawComponent(comp);
                }

                EditorGUI.indentLevel--;
            }
        }

        void DrawComponent(ComponentRow comp)
        {
            if (comp.Component == null) { return; }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(EditorGUI.indentLevel * 15);
                GUIContent icon = EditorGUIUtility.ObjectContent(comp.Component, comp.Component.GetType());
                GUILayout.Label(icon.image, GUILayout.Width(18), GUILayout.Height(18));
                if (GUILayout.Button(comp.Component.GetType().Name, EditorStyles.linkLabel))
                {
                    EditorGUIUtility.PingObject(comp.Component);
                }
            }

            if (comp.Variables.Count == 0)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space((EditorGUI.indentLevel + 1) * 15);
                    EditorGUILayout.LabelField("No [SaveVariable] members.", EditorStyles.miniLabel);
                }
                return;
            }

            foreach (VariableRow variable in comp.Variables)
            {
                string valueText = FormatValue(ReadValue(variable));

                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space((EditorGUI.indentLevel + 1) * 15);
                    EditorGUILayout.LabelField(
                        new GUIContent(variable.SaveName,
                            $"{variable.MemberType.Name} {variable.MemberName}"),
                        EditorStyles.boldLabel, GUILayout.Width(140));
                    EditorGUILayout.SelectableLabel(valueText, _valueStyle,
                        GUILayout.Height(GetValueHeight(valueText)));
                }
            }
        }

        static object ReadValue(VariableRow v)
        {
            try
            {
                return v.Member is FieldInfo f
                    ? f.GetValue(v.Target)
                    : ((PropertyInfo)v.Member).GetValue(v.Target);
            }
            catch (Exception e)
            {
                return $"<error: {e.GetType().Name}>";
            }
        }

        static string FormatValue(object value)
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

        static float GetValueHeight(string text)
        {
            int lines = Mathf.Max(1, text.Split('\n').Length);
            return lines * EditorGUIUtility.singleLineHeight + 2;
        }

        static bool MatchesFilter(EntityRow row, string filter)
        {
            if (string.IsNullOrEmpty(filter)) { return true; }
            if (row.Entity == null) { return false; }

            if (Contains(row.Entity.name, filter) || Contains(row.Entity.ID, filter)) { return true; }

            return row.Components.Any(c =>
                c.Component != null && (Contains(c.Component.GetType().Name, filter) ||
                c.Variables.Any(v => Contains(v.SaveName, filter) || Contains(v.MemberName, filter))));
        }

        static bool Contains(string source, string filter)
            => !string.IsNullOrEmpty(source) && source.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;

        void SetAllExpanded(bool state)
        {
            foreach (SceneRow s in _scenes)
            {
                _sceneExpanded[s.Scene.handle] = state;
                foreach (EntityRow e in s.Entities)
                {
                    if (e.Entity != null) { _entityExpanded[e.Entity.GetInstanceID()] = state; }
                }
            }
        }
    }
}