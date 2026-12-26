using System;
using PocketKit.Popup;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PocketKit.Demo
{
    /// <summary>A popup with a title, a text and one button. The button is the way out, so back and the overlay press it.</summary>
    public sealed class MessagePopup : PopupBase
    {
        // Serialized, so the references survive when the template is copied.
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _body;
        [SerializeField] private TMP_Text _buttonLabel;
        [SerializeField] private Button _button;

        private Action _pressed;

        /// <summary>Makes the inactive template that <see cref="PopupData"/> spawns, in place of a prefab.</summary>
        internal static GameObject CreateTemplate(string name, Transform parent, Color accent)
        {
            var card = DemoUi.Rect(name, parent, new Vector2(840f, 720f));
            card.gameObject.AddComponent<CanvasGroup>();

            // Its own canvas, so PopupSystem can sort it above its blocker.
            var canvas = card.gameObject.AddComponent<Canvas>();
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 |
                AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
            card.gameObject.AddComponent<GraphicRaycaster>();
            card.Box(Color.white, 56f);

            var header = DemoUi.Rect("Header", card, new Vector2(840f, 190f)).At(0.5f, 1f, 0f, 0f);
            header.Box(accent, 56f);

            var popup = card.gameObject.AddComponent<MessagePopup>();
            popup._title = DemoUi.Rect("Title", header, Vector2.zero).Fill(40f, 20f, 40f, 20f).Label(76f, DemoUi.Navy);
            popup._body = DemoUi.Rect("Body", card, new Vector2(740f, 240f)).At(0.5f, 0.5f, 0f, 10f).Label(58f, DemoUi.Navy);
            popup._button = DemoUi.Button("Button", card, new Vector2(520f, 140f), DemoUi.Green, 60f, out popup._buttonLabel);
            ((RectTransform)popup._button.transform).At(0.5f, 0f, 0f, 60f);
            return card.gameObject;
        }

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(() => _pressed?.Invoke());
        }

        public void Show(string title, string body, string button, Action pressed)
        {
            _title.text = title;
            _body.text = body;
            _buttonLabel.text = button;
            _pressed = pressed;
        }

        protected override void OnBlockerTapped() => PressIfUsable(_button);
    }
}
