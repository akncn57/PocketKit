using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace PocketKit.Localization.Editor
{
    /// <summary>A small window that asks for a few lines of text.</summary>
    internal sealed class LocalizationPrompt : EditorWindow
    {
        private readonly List<TextField> _fields = new List<TextField>();
        private Label _error;

        /// <param name="confirm">Returns what is wrong with the answers; null or empty closes the window.</param>
        public static void Ask(
            string title, string button, Func<string[], string> confirm, params (string Label, string Value)[] fields)
        {
            var window = CreateInstance<LocalizationPrompt>();
            window.titleContent = new GUIContent(title);
            window.minSize = window.maxSize = new Vector2(420f, 66f + fields.Length * 22f);
            window.Build(button, confirm, fields);
            window.ShowUtility();
            window._fields[0].Focus();
        }

        private void Build(string button, Func<string[], string> confirm, (string Label, string Value)[] fields)
        {
            var root = rootVisualElement;
            root.style.paddingLeft = root.style.paddingRight = root.style.paddingTop = root.style.paddingBottom = 8f;

            foreach (var (label, value) in fields)
            {
                var field = new TextField(label) { value = value };
                _fields.Add(field);
                root.Add(field);
            }

            var bar = new VisualElement { style = { flexDirection = FlexDirection.Row, marginTop = 6f } };
            _error = new Label
            {
                style = { flexGrow = 1f, flexShrink = 1f, whiteSpace = WhiteSpace.Normal, color = LocalizationStyle.Bad },
            };
            bar.Add(_error);

            void Confirm()
            {
                var answer = confirm(_fields.ConvertAll(field => field.value.Trim()).ToArray());

                if (string.IsNullOrEmpty(answer))
                    Close();
                else
                    _error.text = answer;
            }

            bar.Add(new Button(Confirm) { text = button });
            root.Add(bar);

            root.RegisterCallback<KeyDownEvent>(press =>
            {
                if (press.keyCode == KeyCode.Return || press.keyCode == KeyCode.KeypadEnter)
                    Confirm();
                else if (press.keyCode == KeyCode.Escape)
                    Close();
            }, TrickleDown.TrickleDown);
        }

        // After a script reload the window has no one to answer to.
        private void OnEnable() => EditorApplication.delayCall += () =>
        {
            if (this != null && _error == null)
                Close();
        };
    }
}
