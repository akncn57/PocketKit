using System;
using LitMotion;
using UnityEngine;

namespace PocketKit.Popup
{
    public enum PopupAnimationType
    {
        None,
        Fade,
        Scale,
        Punch,
        SlideFromBottom,
        SlideFromTop,
        SlideFromLeft,
        SlideFromRight,
    }

    [Serializable]
    public struct PopupAnimationData
    {
        public PopupAnimationType Type;

        [Min(0f)] public float Duration;

        [Tooltip("Ignored by Punch, which eases by itself.")]
        public Ease Ease;

        [Tooltip("Slide: offset in pixels (default 300). Punch: strength (default 0.2).")]
        [Min(0f)] public float Magnitude;
    }

    /// <summary>How one popup opens and closes. <see cref="PopupSystem"/> spawns its prefab.</summary>
    [CreateAssetMenu(fileName = "PopupData", menuName = "Popup/Popup Data")]
    public sealed class PopupData : ScriptableObject
    {
        [Tooltip("Must carry a PopupBase subclass on its root.")]
        [SerializeField] private GameObject _prefab;

        [SerializeField] private PopupAnimationData _openAnimation;

        [SerializeField] private PopupAnimationData _closeAnimation;

        [Tooltip("Puts a dark overlay behind the popup that blocks everything beneath it.")]
        [SerializeField] private bool _isModal;

        [Tooltip("Tapping the overlay closes the popup like its close button. Turn off where a stray tap would lose something.")]
        [SerializeField] private bool _closeOnBlockerTap = true;

        /// <summary>Builds one in code, for tests and prototypes; a game usually has an asset per popup.</summary>
        public static PopupData Create(GameObject prefab, PopupAnimationData open = default, PopupAnimationData close = default,
            bool isModal = true, bool closeOnBlockerTap = true)
        {
            var data = CreateInstance<PopupData>();
            data._prefab = prefab;
            data._openAnimation = open;
            data._closeAnimation = close;
            data._isModal = isModal;
            data._closeOnBlockerTap = closeOnBlockerTap;
            return data;
        }

        public GameObject Prefab => _prefab;

        public PopupAnimationData OpenAnimation => _openAnimation;

        public PopupAnimationData CloseAnimation => _closeAnimation;

        public bool IsModal => _isModal;

        public bool CloseOnBlockerTap => _closeOnBlockerTap;
    }
}
