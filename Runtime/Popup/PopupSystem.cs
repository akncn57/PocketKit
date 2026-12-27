using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketKit.Popup
{
    /// <summary>
    /// Opens and closes popups as a stack: the newest is on top, the one under it hides until it closes.
    /// Modal popups get their own dark blocker. Popups are spawned through an <see cref="IPopupFactory"/>
    /// (plain Instantiate unless one is set; <c>PocketKit.Popup.DI</c> sets a VContainer one).
    /// Every blocker and every popup with its own canvas gets an explicit sorting order (blocker N, popup N + 1),
    /// so the popup is always drawn and tapped in front of its blocker.
    /// </summary>
    public sealed class PopupSystem : MonoBehaviour
    {
        [Tooltip("Where popups are spawned, inside the canvas. Empty: this object.")]
        [SerializeField] private Transform _popupContainer;

        [Tooltip("Sorting order of the first popup's blocker. The popup above it gets +1, the next stacked popup +2 and +3.")]
        [SerializeField] private int _baseSortingOrder = 100;

        [Tooltip("Color of the full-screen blocker behind modal popups.")]
        [SerializeField] private Color _blockerColor = new Color(0f, 0f, 0f, 0.4f);

        private readonly Dictionary<PopupBase, PopupData> _openPopups = new Dictionary<PopupBase, PopupData>();

        // One blocker per modal popup, so stacked modals each clean up their own.
        private readonly Dictionary<PopupBase, GameObject> _blockers = new Dictionary<PopupBase, GameObject>();

        // Opening order; the last one is what the player is looking at.
        private readonly List<PopupBase> _stack = new List<PopupBase>();

        private readonly Vector3[] _corners = new Vector3[4];

        private IPopupFactory _factory = InstantiatePopupFactory.Instance;

        /// <summary>Raised after a popup is spawned. Hook sounds or analytics here, so popups stay unaware of them.</summary>
        public event Action<PopupBase> Opened;

        /// <summary>Raised when a popup starts closing.</summary>
        public event Action<PopupBase> Closed;

        /// <summary>True while a modal popup is open. Use it to block non-UI input.</summary>
        public bool HasModalOpen => _blockers.Count > 0;

        /// <summary>Open popups, stacked ones included.</summary>
        public int OpenCount => _openPopups.Count;

        /// <summary>How popups are spawned from now on. Null goes back to plain Instantiate.</summary>
        public void SetFactory(IPopupFactory factory)
        {
            _factory = factory ?? InstantiatePopupFactory.Instance;
        }

        public PopupBase Open(PopupData data) => Open<PopupBase>(data);

        /// <exception cref="InvalidOperationException">The prefab has no <typeparamref name="T"/> on its root.</exception>
        public T Open<T>(PopupData data) where T : PopupBase
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            if (data.Prefab == null)
                throw new ArgumentException($"PopupData '{data.name}' has no prefab.", nameof(data));

            var instance = _factory.Spawn(data.Prefab, Container);

            if (!instance.TryGetComponent<T>(out var popup))
            {
                Destroy(instance);
                throw new InvalidOperationException($"Popup prefab '{data.Prefab.name}' has no {typeof(T).Name} on its root.");
            }

            popup.Attach(this);
            Cover(Top(), true);

            var sortingOrder = _baseSortingOrder + _stack.Count * 2;
            SetSortingOrder(popup.gameObject, sortingOrder + 1);
            _openPopups[popup] = data;
            _stack.Add(popup);

            if (data.IsModal)
            {
                var blocker = CreateBlocker(sortingOrder);

                // Right before the popup in sibling order too, so it sits behind it even without canvases.
                blocker.transform.SetSiblingIndex(popup.transform.GetSiblingIndex());
                _blockers[popup] = blocker;

                if (data.CloseOnBlockerTap)
                    CloseOnTap(blocker, popup);
            }

            popup.PlayOpenAnimation(data.OpenAnimation);
            popup.OnOpened();
            Raise(Opened, popup);
            return popup;
        }

        public void Close(PopupBase popup)
        {
            if (popup == null || !_openPopups.TryGetValue(popup, out var data))
                return;

            TakeOffStack(popup);
            Raise(Closed, popup);

            // Removed right away, so the background is usable while the close animation plays.
            RemoveBlocker(popup);

            popup.PlayCloseAnimation(data.CloseAnimation, () =>
            {
                if (popup == null)
                    return;

                popup.OnClosed();
                Destroy(popup.gameObject);
            });
        }

        /// <summary>
        /// Gives the device's back button to the popup on top. Call it from your input code (Android's back button is the
        /// Escape key in Unity).
        /// </summary>
        /// <returns>
        /// True while any popup is open, even one that refuses to close, so the game does not also act on the press
        /// behind it.
        /// </returns>
        public bool HandleBack()
        {
            var top = Top();

            if (top == null)
                return false;

            top.RequestBack();
            return true;
        }

        /// <summary>
        /// The game destroyed an open popup itself instead of closing it: its blocker goes too and the popup under it
        /// comes back. <see cref="Closed"/> is not raised, since this also happens when the scene unloads.
        /// </summary>
        internal void Forget(PopupBase popup)
        {
            // A popup that was closed is off the stack already.
            if (!_openPopups.ContainsKey(popup))
                return;

            TakeOffStack(popup);
            RemoveBlocker(popup);
        }

        private Transform Container => _popupContainer != null ? _popupContainer : transform;

        private PopupBase Top() => _stack.Count == 0 ? null : _stack[_stack.Count - 1];

        private void TakeOffStack(PopupBase popup)
        {
            _openPopups.Remove(popup);
            var wasOnTop = Top() == popup;
            _stack.Remove(popup);

            // Only the visible popup uncovers the one beneath it.
            if (wasOnTop)
                Cover(Top(), false);
        }

        private void RemoveBlocker(PopupBase popup)
        {
            if (!_blockers.TryGetValue(popup, out var blocker))
                return;

            _blockers.Remove(popup);

            if (blocker != null)
                Destroy(blocker);
        }

        // One broken listener (e.g. analytics) must not leave a popup half open or its blocker on the screen.
        private static void Raise(Action<PopupBase> handlers, PopupBase popup)
        {
            if (handlers == null)
                return;

            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<PopupBase>)handler)(popup);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }

        // Hides or shows a popup together with its blocker, so only one dark layer is ever on screen.
        private void Cover(PopupBase popup, bool covered)
        {
            if (popup == null)
                return;

            popup.SetHiddenBehind(covered);

            if (_blockers.TryGetValue(popup, out var blocker) && blocker != null)
                blocker.SetActive(!covered);
        }

        // A popup without its own canvas is left alone and draws in hierarchy order inside the container's canvas.
        // With one, it must sort explicitly: graphics on different canvases cannot be ordered by hierarchy, and taps
        // would go to whichever happens to rank higher (the blocker ate taps on all but the last card).
        private static void SetSortingOrder(GameObject target, int sortingOrder)
        {
            var canvas = target.GetComponent<Canvas>();

            if (canvas == null)
                return;

            canvas.overrideSorting = true;
            canvas.sortingOrder = sortingOrder;
        }

        private static void CloseOnTap(GameObject blocker, PopupBase popup)
        {
            var button = blocker.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() =>
            {
                if (popup != null)
                    popup.RequestClose();
            });
        }

        // Full-screen image that blocks taps behind it. Sized to the whole screen, not the safe area the container
        // may sit in, so the notch and home-indicator strips get dark too.
        private GameObject CreateBlocker(int sortingOrder)
        {
            var blocker = new GameObject("ModalBlocker", typeof(RectTransform), typeof(Image));
            blocker.layer = Container.gameObject.layer;
            blocker.transform.SetParent(Container, false);

            // Own canvas and raycaster, so it sorts against popups by order instead of by depth.
            blocker.AddComponent<Canvas>();
            blocker.AddComponent<GraphicRaycaster>();
            SetSortingOrder(blocker, sortingOrder);

            var rect = blocker.GetComponent<RectTransform>();
            var parent = Container as RectTransform;
            var screen = ScreenRectIn(parent);

            if (screen.HasValue)
            {
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = screen.Value.size;
                rect.anchoredPosition = screen.Value.center - parent.rect.center;
            }
            else
            {
                // No canvas above: fill the parent instead.
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.sizeDelta = Vector2.zero;
                rect.anchoredPosition = Vector2.zero;
            }

            var image = blocker.GetComponent<Image>();
            image.color = _blockerColor;
            image.raycastTarget = true;
            return blocker;
        }

        // The whole screen in the given transform's own space, measured from the root canvas so it fits any notch.
        private Rect? ScreenRectIn(RectTransform space)
        {
            if (space == null)
                return null;

            var canvas = space.GetComponentInParent<Canvas>();
            var root = canvas == null ? null : canvas.rootCanvas.transform as RectTransform;

            if (root == null)
                return null;

            root.GetWorldCorners(_corners);
            var min = space.InverseTransformPoint(_corners[0]);
            var max = space.InverseTransformPoint(_corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
