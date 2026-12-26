using UnityEditor;
using UnityEngine;

namespace PocketKit.Localization.Editor
{
    /// <summary>A <see cref="LocalizationKey"/> in the Inspector: the list of keys, and what the picked one says.</summary>
    [CustomPropertyDrawer(typeof(LocalizationKey))]
    internal sealed class LocalizationKeyDrawer : PropertyDrawer
    {
        private const float OpenWidth = 46f;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
            EditorGUIUtility.singleLineHeight * 2f + EditorGUIUtility.standardVerticalSpacing;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var key = property.FindPropertyRelative("_localizationKey");
            var sheet = LocalizationFiles.Shared?.Sheet;
            label = EditorGUI.BeginProperty(position, label, property);
            position.height = EditorGUIUtility.singleLineHeight;

            // Without a catalog the key can still be typed.
            if (sheet == null)
            {
                EditorGUI.DelayedTextField(position, key, label);
                EditorGUI.EndProperty();
                return;
            }

            var field = EditorGUI.PrefixLabel(position, label);
            var id = key.stringValue;
            var list = new Rect(field.x, field.y, field.width - OpenWidth - 2f, field.height);
            var name = key.hasMultipleDifferentValues ? "—" : string.IsNullOrEmpty(id) ? "(none)" : id;

            if (EditorGUI.DropdownButton(list, new GUIContent(name, id), FocusType.Keyboard))
            {
                // The list answers later, when this property object may already be gone.
                var target = property.serializedObject;
                var path = key.propertyPath;
                new LocalizationKeyPicker(sheet, picked =>
                {
                    if (target.targetObject == null)
                        return;

                    target.Update();
                    target.FindProperty(path).stringValue = picked;
                    target.ApplyModifiedProperties();
                }).Show(list);
            }

            if (GUI.Button(new Rect(list.xMax + 2f, field.y, OpenWidth, field.height), "Open", EditorStyles.miniButton))
                LocalizationWindow.Open(id);

            if (!key.hasMultipleDifferentValues && !string.IsNullOrEmpty(id))
            {
                var isKnown = sheet.Has(id);
                var line = new Rect(field.x, field.yMax + EditorGUIUtility.standardVerticalSpacing, field.width, field.height);
                var color = GUI.contentColor;
                GUI.contentColor = isKnown ? color : LocalizationStyle.Bad;
                var text = isKnown ? sheet.Text(sheet.Source, id).Replace('\n', ' ') : "There is no such key";
                GUI.Label(line, new GUIContent(text, text), EditorStyles.miniLabel);
                GUI.contentColor = color;
            }

            EditorGUI.EndProperty();
        }
    }
}
