using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PocketKit.Buttons
{
    /// <summary>
    /// The choices for one button. What is not chosen stays as the prefab has it. Started by
    /// <see cref="ButtonFactory.Create"/>.
    /// </summary>
    public sealed class ButtonBuilder
    {
        // Shares of the button's height, so a small and a big button look alike.
        private const float FontShare = 0.42f;
        private const float IconShare = 0.6f;
        private const float PaddingShare = 0.2f;

        private static readonly Vector2 PlainSize = new Vector2(320f, 100f);
        private static readonly Color PlainTextColor = new Color32(0x20, 0x20, 0x20, 0xFF);

        private readonly Transform _parent;
        private readonly Action<PocketButton> _anyClicked;
        private Button _prefab;
        private string _text;
        private Color? _textColor;
        private float? _fontSize;
        private Vector2? _size;
        private Color? _color;
        private Sprite _sprite;
        private Sprite _icon;
        private ButtonAnimation? _animation;
        private float? _cooldown;
        private Action _onClick;

        internal ButtonBuilder(Transform parent, Button prefab, Action<PocketButton> anyClicked)
        {
            _parent = parent;
            _prefab = prefab;
            _anyClicked = anyClicked;
        }

        /// <summary>Copies this prefab instead of the factory's.</summary>
        public ButtonBuilder Prefab(Button prefab)
        {
            _prefab = prefab;
            return this;
        }

        public ButtonBuilder Text(string text)
        {
            _text = text;
            return this;
        }

        public ButtonBuilder TextColor(Color color)
        {
            _textColor = color;
            return this;
        }

        /// <summary>The largest size of the text; a longer text gets smaller to fit. Not set: follows the button's height.</summary>
        public ButtonBuilder FontSize(float size)
        {
            _fontSize = size;
            return this;
        }

        public ButtonBuilder Size(float width, float height)
        {
            _size = new Vector2(width, height);
            return this;
        }

        /// <summary>The color of the button itself. With a sprite, white shows the sprite as it is.</summary>
        public ButtonBuilder Color(Color color)
        {
            _color = color;
            return this;
        }

        /// <summary>The button's background. One with borders is stretched by its middle.</summary>
        public ButtonBuilder Sprite(Sprite sprite)
        {
            _sprite = sprite;
            return this;
        }

        /// <summary>A picture left of the text, or in the middle without one.</summary>
        public ButtonBuilder Icon(Sprite icon)
        {
            _icon = icon;
            return this;
        }

        public ButtonBuilder Animation(ButtonAnimation animation)
        {
            _animation = animation;
            return this;
        }

        /// <summary>Seconds after a click in which another one does not count; 0 counts them all.</summary>
        public ButtonBuilder Cooldown(float seconds)
        {
            _cooldown = seconds;
            return this;
        }

        /// <summary>What a click does. Calling it again adds to it.</summary>
        public ButtonBuilder OnClick(Action action)
        {
            _onClick += action;
            return this;
        }

        /// <summary>Makes the button. Calling it again makes another one with the same choices.</summary>
        public PocketButton Build()
        {
            var button = _prefab != null ? FromPrefab() : Plain();

            if (_text != null)
                button.SetText(_text);

            if (_icon != null)
                button.SetIcon(_icon);

            if (button.Label != null)
                StyleLabel(button.Label);

            if (_animation.HasValue)
                button.Animation = _animation.Value;

            if (_cooldown.HasValue)
                button.Cooldown = _cooldown.Value;

            if (button.Button.targetGraphic is Image image)
                StyleBox(image);

            button.Clicked += _anyClicked;

            // One by one, so a listener that throws does not stop the others.
            if (_onClick != null)
            {
                foreach (var action in _onClick.GetInvocationList())
                    button.Clicked += _ => ((Action)action)();
            }

            return button;
        }

        private PocketButton FromPrefab()
        {
            var copy = Object.Instantiate(_prefab, _parent, false);
            copy.name = _prefab.name;
            copy.gameObject.SetActive(true);

            if (_size.HasValue)
            {
                var rect = (RectTransform)copy.transform;
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, _size.Value.x);
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, _size.Value.y);
            }

            return copy.TryGetComponent<PocketButton>(out var button) ? button : copy.gameObject.AddComponent<PocketButton>();
        }

        private PocketButton Plain()
        {
            var size = _size ?? PlainSize;
            var rect = Child("Button", _parent);
            rect.sizeDelta = size;
            var box = rect.gameObject.AddComponent<Image>();
            rect.gameObject.AddComponent<Button>().targetGraphic = box;

            var padding = size.y * PaddingShare;
            var hasText = !string.IsNullOrEmpty(_text);
            var icon = _icon != null ? PlainIcon(rect, size.y * IconShare, padding, hasText) : null;

            // Always there, so SetText works later on a button that starts without one.
            var label = Child("Label", rect);
            label.anchorMin = Vector2.zero;
            label.anchorMax = Vector2.one;
            label.offsetMin = new Vector2(icon != null && hasText ? padding * 2f + size.y * IconShare : padding, 0f);
            label.offsetMax = new Vector2(-padding, 0f);

            var text = label.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = string.Empty;
            text.color = PlainTextColor;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            SetFontSize(text, size.y * FontShare);

            var button = rect.gameObject.AddComponent<PocketButton>();
            button.SetParts(text, icon);
            return button;
        }

        private static Image PlainIcon(RectTransform button, float size, float padding, bool isLeft)
        {
            var rect = Child("Icon", button);
            var side = isLeft ? 0f : 0.5f;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(side, 0.5f);
            rect.anchoredPosition = new Vector2(isLeft ? padding : 0f, 0f);
            rect.sizeDelta = new Vector2(size, size);

            var icon = rect.gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            return icon;
        }

        private void StyleLabel(TMP_Text label)
        {
            if (_textColor.HasValue)
                label.color = _textColor.Value;

            if (_fontSize.HasValue)
                SetFontSize(label, _fontSize.Value);
        }

        private void StyleBox(Image image)
        {
            if (_sprite != null)
            {
                image.sprite = _sprite;
                image.type = _sprite.border == Vector4.zero ? Image.Type.Simple : Image.Type.Sliced;
            }

            if (_color.HasValue)
                image.color = _color.Value;
        }

        private static void SetFontSize(TMP_Text label, float size)
        {
            label.fontSize = size;
            label.enableAutoSizing = true;
            label.fontSizeMin = size * 0.5f;
            label.fontSizeMax = size;
        }

        private static RectTransform Child(string name, Transform parent)
        {
            var child = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            child.transform.SetParent(parent, false);
            return (RectTransform)child.transform;
        }
    }
}
