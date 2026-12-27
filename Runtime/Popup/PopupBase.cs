using System;
using LitMotion;
using LitMotion.Extensions;
using UnityEngine;
using UnityEngine.UI;

namespace PocketKit.Popup
{
    /// <summary>
    /// Base of every popup: open and close animations and the close button. Opened and closed by <see cref="PopupSystem"/>.
    /// Animations run on unscaled time, so popups still move while the game is paused.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class PopupBase : MonoBehaviour
    {
        private const float DefaultSlideOffset = 300f;
        private const float DefaultPunchStrength = 0.2f;
        private const float DefaultPunchCloseDuration = 0.2f;
        private const int PunchFrequency = 5;
        private const float PunchDampingRatio = 0.5f;

        [SerializeField] private Button _closeButton;

        private CanvasGroup _canvasGroup;
        private RectTransform _rectTransform;
        private MotionHandle _motion;
        private Vector2 _originalPosition;

        /// <summary>The system that opened this popup. Set right after spawning, so it is null inside Awake.</summary>
        protected PopupSystem PopupSystem { get; private set; }

        protected Button CloseButton => _closeButton;

        // The player may close it only while its close button is shown and active.
        // No button, or a hidden or greyed-out one, means the popup ends on its own terms (a reward, a tutorial step).
        private bool CanClose => _closeButton != null && _closeButton.isActiveAndEnabled && _closeButton.interactable;

        protected virtual void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            _rectTransform = GetComponent<RectTransform>();
            _originalPosition = _rectTransform.anchoredPosition;

            _canvasGroup.alpha = 0f;
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;

            if (_closeButton != null)
                _closeButton.onClick.AddListener(OnCloseButtonClicked);
        }

        protected virtual void OnDestroy()
        {
            _motion.TryCancel();

            if (_closeButton != null)
                _closeButton.onClick.RemoveListener(OnCloseButtonClicked);

            if (PopupSystem != null)
                PopupSystem.Forget(this);
        }

        public virtual void OnOpened()
        {
        }

        public virtual void OnClosed()
        {
        }

        /// <summary>Override to clean up before closing; call base to actually close.</summary>
        protected virtual void OnCloseButtonClicked()
        {
            PopupSystem.Close(this);
        }

        internal void Attach(PopupSystem popupSystem) => PopupSystem = popupSystem;

        /// <summary>Called when the dark overlay is tapped (only with <see cref="PopupData.CloseOnBlockerTap"/>).</summary>
        internal void RequestClose() => OnBlockerTapped();

        /// <summary>
        /// Closes as if the close button was pressed, so per-popup cleanup still runs; ignored if it cannot close.
        /// A popup whose way out is its own button (Resume, Leave, Not now) overrides this to press that instead.
        /// </summary>
        protected virtual void OnBlockerTapped()
        {
            if (CanClose)
                OnCloseButtonClicked();
        }

        /// <summary>
        /// Called for the device's back button (<see cref="PopupSystem.HandleBack"/>). Same as an overlay tap unless
        /// overridden: the popup closes only if the player could close it anyway.
        /// </summary>
        protected virtual void OnBackPressed() => OnBlockerTapped();

        internal void RequestBack() => OnBackPressed();

        /// <summary>Presses a button for an overlay tap, only if the player could press it right now.</summary>
        protected static void PressIfUsable(Button button)
        {
            if (button != null && button.isActiveAndEnabled && button.interactable)
                button.onClick.Invoke();
        }

        /// <summary>
        /// Hides this popup while another sits on top of it. Uses the canvas group instead of deactivating,
        /// so it comes back exactly as left (scroll position, typed text) without OnDisable/OnEnable.
        /// </summary>
        internal void SetHiddenBehind(bool hidden)
        {
            if (_canvasGroup == null)
                return;

            // An open animation still running would fade it back in under the popup on top.
            if (hidden)
                _motion.TryComplete();

            _canvasGroup.alpha = hidden ? 0f : 1f;
            _canvasGroup.interactable = !hidden;
            _canvasGroup.blocksRaycasts = !hidden;
        }

        /// <summary>"None" calls <paramref name="onComplete"/> at once; every other type when its motion ends.</summary>
        internal void PlayOpenAnimation(PopupAnimationData data, Action onComplete = null)
        {
            _motion.TryComplete();
            _canvasGroup.interactable = true;
            _canvasGroup.blocksRaycasts = true;

            switch (data.Type)
            {
                case PopupAnimationType.None:
                    _canvasGroup.alpha = 1f;
                    onComplete?.Invoke();
                    break;

                case PopupAnimationType.Fade:
                    _canvasGroup.alpha = 0f;
                    _motion = Unscaled(LMotion.Create(0f, 1f, data.Duration).WithEase(data.Ease), onComplete)
                        .BindToAlpha(_canvasGroup);
                    break;

                case PopupAnimationType.Scale:
                    _canvasGroup.alpha = 1f;
                    _rectTransform.localScale = Vector3.zero;
                    _motion = Unscaled(LMotion.Create(Vector3.zero, Vector3.one, data.Duration).WithEase(data.Ease), onComplete)
                        .BindToLocalScale(_rectTransform);
                    break;

                case PopupAnimationType.Punch:
                    _canvasGroup.alpha = 1f;
                    _rectTransform.localScale = Vector3.one;
                    var strength = data.Magnitude > 0f ? data.Magnitude : DefaultPunchStrength;
                    var punch = LMotion.Punch.Create(Vector3.one, Vector3.one * strength, data.Duration)
                        .WithFrequency(PunchFrequency)
                        .WithDampingRatio(PunchDampingRatio);
                    _motion = Unscaled(punch, onComplete).BindToLocalScale(_rectTransform);
                    break;

                default:
                    _canvasGroup.alpha = 1f;
                    var from = _originalPosition + SlideDirection(data.Type) * SlideOffset(data);
                    _rectTransform.anchoredPosition = from;
                    _motion = Unscaled(LMotion.Create(from, _originalPosition, data.Duration).WithEase(data.Ease), onComplete)
                        .BindToAnchoredPosition(_rectTransform);
                    break;
            }
        }

        /// <summary>Starts from wherever the open animation left off. "None" calls <paramref name="onComplete"/> at once.</summary>
        internal void PlayCloseAnimation(PopupAnimationData data, Action onComplete)
        {
            _motion.TryCancel();
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;

            switch (data.Type)
            {
                case PopupAnimationType.None:
                    _canvasGroup.alpha = 0f;
                    onComplete?.Invoke();
                    break;

                case PopupAnimationType.Fade:
                    _motion = Unscaled(LMotion.Create(_canvasGroup.alpha, 0f, data.Duration).WithEase(data.Ease), onComplete)
                        .BindToAlpha(_canvasGroup);
                    break;

                case PopupAnimationType.Scale:
                    _motion = Unscaled(LMotion.Create(_rectTransform.localScale, Vector3.zero, data.Duration).WithEase(data.Ease), onComplete)
                        .BindToLocalScale(_rectTransform);
                    break;

                case PopupAnimationType.Punch:
                    var duration = data.Duration > 0f ? data.Duration : DefaultPunchCloseDuration;
                    _motion = Unscaled(LMotion.Create(_canvasGroup.alpha, 0f, duration), onComplete)
                        .BindToAlpha(_canvasGroup);
                    break;

                default:
                    var to = _originalPosition + SlideDirection(data.Type) * SlideOffset(data);
                    _motion = Unscaled(LMotion.Create(_rectTransform.anchoredPosition, to, data.Duration).WithEase(data.Ease), onComplete)
                        .BindToAnchoredPosition(_rectTransform);
                    break;
            }
        }

        // Every motion runs on unscaled time and reports when it is done.
        private static MotionBuilder<TValue, TOptions, TAdapter> Unscaled<TValue, TOptions, TAdapter>(
            MotionBuilder<TValue, TOptions, TAdapter> builder, Action onComplete)
            where TValue : unmanaged
            where TOptions : unmanaged, IMotionOptions
            where TAdapter : unmanaged, IMotionAdapter<TValue, TOptions>
        {
            builder = builder.WithScheduler(MotionScheduler.UpdateIgnoreTimeScale);
            return onComplete == null ? builder : builder.WithOnComplete(onComplete);
        }

        private static float SlideOffset(PopupAnimationData data) => data.Magnitude > 0f ? data.Magnitude : DefaultSlideOffset;

        private static Vector2 SlideDirection(PopupAnimationType type) => type switch
        {
            PopupAnimationType.SlideFromTop => Vector2.up,
            PopupAnimationType.SlideFromLeft => Vector2.left,
            PopupAnimationType.SlideFromRight => Vector2.right,
            _ => Vector2.down,
        };
    }
}
