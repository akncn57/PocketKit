using System;
using LitMotion;
using LitMotion.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketKit.Buttons
{
    /// <summary>
    /// A <see cref="UnityEngine.UI.Button"/> with a press animation and protection against double taps. Made by
    /// <see cref="ButtonFactory"/>, or put on a button of your own. The animation runs on unscaled time, so it also works
    /// while the game is paused. No frame updates.
    /// </summary>
    [RequireComponent(typeof(Button))]
    [DisallowMultipleComponent]
    public sealed class PocketButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private const float PressedScale = 0.92f;
        private const float PressTime = 0.08f;
        private const float ReleaseTime = 0.12f;
        private const float BounceTime = 0.35f;
        private const float PunchTime = 0.3f;
        private const float PunchStrength = 0.12f;
        private const int PunchFrequency = 5;
        private const float PunchDampingRatio = 0.5f;

        [Tooltip("Empty: the first text inside the button.")]
        [SerializeField] private TMP_Text _label;

        [Tooltip("The picture SetIcon changes. Optional.")]
        [SerializeField] private Image _icon;

        [SerializeField] private ButtonAnimation _animation = ButtonAnimation.Scale;

        [Tooltip("Seconds after a click in which another one does not count.")]
        [SerializeField, Min(0f)] private float _cooldown = 0.2f;

        private Button _button;
        private MotionHandle _motion;
        private Vector3 _restScale;
        private bool _isPressed;
        private float _nextClickTime = float.NegativeInfinity;

        /// <summary>
        /// Raised for every click that counts. Use this and not the onClick of <see cref="Button"/>, which also hears
        /// double taps.
        /// </summary>
        public event Action<PocketButton> Clicked;

        public Button Button => Ready();

        /// <summary>The text on the button, or null when it has none.</summary>
        public TMP_Text Label
        {
            get
            {
                Ready();
                return _label;
            }
        }

        /// <summary>The picture on the button, or null when it has none.</summary>
        public Image Icon => _icon;

        public ButtonAnimation Animation { get => _animation; set => _animation = value; }

        /// <summary>Seconds after a click in which another one does not count.</summary>
        public float Cooldown { get => _cooldown; set => _cooldown = Mathf.Max(0f, value); }

        /// <summary>False greys the button out and stops its clicks.</summary>
        public bool Interactable { get => Ready().interactable; set => Ready().interactable = value; }

        public void SetText(string text)
        {
            if (Label != null)
                _label.text = text;
            else
                Debug.LogWarning($"Button '{name}' has no text to change.", this);
        }

        public void SetIcon(Sprite icon)
        {
            if (_icon != null)
                _icon.sprite = icon;
            else
                Debug.LogWarning($"Button '{name}' has no icon to change.", this);
        }

        void IPointerDownHandler.OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !Ready().IsInteractable())
                return;

            ReadRestScale();
            _isPressed = true;

            if (_animation == ButtonAnimation.Scale || _animation == ButtonAnimation.Bounce)
                MoveTo(_restScale * PressedScale, PressTime, Ease.OutQuad);
        }

        void IPointerUpHandler.OnPointerUp(PointerEventData eventData) => Release();

        // Unity does not click when the finger is lifted elsewhere, so the button lets go as soon as it leaves.
        void IPointerExitHandler.OnPointerExit(PointerEventData eventData) => Release();

        internal void SetParts(TMP_Text label, Image icon)
        {
            _label = label;
            _icon = icon;
        }

        private void Awake() => Ready();

        // Turned off halfway (a closing menu): it must not come back small.
        private void OnDisable()
        {
            if (!_isPressed && !_motion.IsActive())
                return;

            _isPressed = false;
            _motion.TryCancel();
            transform.localScale = _restScale;
        }

        private void OnDestroy()
        {
            if (_button != null)
                _button.onClick.RemoveListener(OnClick);
        }

        private Button Ready()
        {
            if (_button != null)
                return _button;

            _button = GetComponent<Button>();
            _button.onClick.AddListener(OnClick);

            if (_label == null)
                _label = GetComponentInChildren<TMP_Text>(true);

            return _button;
        }

        private void OnClick()
        {
            // Real time: a paused game and a slow frame count too.
            var now = Time.realtimeSinceStartup;

            if (now < _nextClickTime)
                return;

            _nextClickTime = now + _cooldown;

            if (_animation == ButtonAnimation.Punch)
                Punch();

            RaiseClicked();
        }

        // One broken listener (e.g. a sound) must not stop the others.
        private void RaiseClicked()
        {
            var handlers = Clicked;

            if (handlers == null)
                return;

            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<PocketButton>)handler)(this);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }

        private void Release()
        {
            if (!_isPressed)
                return;

            _isPressed = false;

            if (_animation == ButtonAnimation.Bounce)
                MoveTo(_restScale, BounceTime, Ease.OutBack);
            else if (transform.localScale != _restScale)
                MoveTo(_restScale, ReleaseTime, Ease.OutQuad);
        }

        private void MoveTo(Vector3 scale, float time, Ease ease)
        {
            _motion.TryCancel();
            _motion = LMotion.Create(transform.localScale, scale, time)
                .WithEase(ease)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(transform);
        }

        private void Punch()
        {
            ReadRestScale();
            _motion.TryCancel();
            _motion = LMotion.Punch.Create(_restScale, _restScale * PunchStrength, PunchTime)
                .WithFrequency(PunchFrequency)
                .WithDampingRatio(PunchDampingRatio)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(transform);
        }

        // The game may have changed the size since the last time, so it is read again, but only while nothing here moves it.
        private void ReadRestScale()
        {
            if (!_isPressed && !_motion.IsActive())
                _restScale = transform.localScale;
        }
    }
}
