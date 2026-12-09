using UnityEditor;
using UnityEngine;
using Zirael.SaveSystem;

[CustomPropertyDrawer(typeof(SaveVariableAttribute))]
public class SaveVariableDrawer : PropertyDrawer
{
    static readonly Color BackgroundTint = new Color(1.0f, 0.85f, 0.1f, 0.15f);
    static readonly Color BorderColor = new Color(1.0f, 0.8f, 0.0f, 0.9f);
    static readonly Color BadgeColor = new Color(1.0f, 0.8f, 0.0f, 1.0f);
    static readonly Color BadgeTextColor = new Color(0.12f, 0.12f, 0.12f, 1.0f);

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        SaveVariableAttribute saveAttr = (SaveVariableAttribute)attribute;

        Rect boxRect = new Rect(position.x - 2f, position.y + 1f, position.width + 4f, position.height - 2f);

        EditorGUI.DrawRect(boxRect, BackgroundTint);
        EditorGUI.DrawRect(new Rect(boxRect.x, boxRect.y, 3f, boxRect.height), BorderColor);

        float badgeWidth = 42f;
        float spacing = 4f;
        Rect propertyRect = new Rect(position.x + 4f, position.y + 2f, position.width - badgeWidth - spacing - 4f, position.height - 4f);
        Rect badgeRect = new Rect(position.x + position.width - badgeWidth, position.y + 3f, badgeWidth, EditorGUIUtility.singleLineHeight - 2f);

        EditorGUI.PropertyField(propertyRect, property, label, true);

        GUIStyle badgeStyle = new GUIStyle(EditorStyles.miniBoldLabel)
        {
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = BadgeTextColor }
        };

        EditorGUI.DrawRect(badgeRect, BadgeColor);
        GUIContent badgeContent = new GUIContent("SAVE", $"Save Key: {saveAttr.Name}");
        GUI.Label(badgeRect, badgeContent, badgeStyle);
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        return EditorGUI.GetPropertyHeight(property, label, true) + 4f;
    }
}