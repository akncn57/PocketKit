using UnityEngine;

namespace PocketKit.SafeArea
{
    /// <summary>
    /// Fits a canvas to the device's safe area. Put it on the root canvas and give it the rectangles to fit, for example
    /// one in the static and one in the dynamic canvas. It fits when enabled and when the root canvas changes size
    /// (the screen did); nothing runs per frame and nothing is allocated.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        [Tooltip("Stretched to the device safe area. Their parents must cover the whole screen.")]
        [SerializeField] private RectTransform[] _areas = new RectTransform[0];

        private Rect _fittedArea;
        private int _fittedWidth;
        private int _fittedHeight;

        private void OnEnable() => Refit();

        /// <summary>
        /// Fits again, whatever was fitted before. Needed only when the safe area moves and the screen keeps its size: a
        /// phone turned from one landscape side to the other.
        /// </summary>
        public void Refit()
        {
            _fittedWidth = 0;
            Fit();
        }

        // The root canvas is resized by Unity when the screen is.
        private void OnRectTransformDimensionsChange() => Fit();

        private void Fit()
        {
            var safeArea = Screen.safeArea;
            var width = Screen.width;
            var height = Screen.height;
            if (safeArea == _fittedArea && width == _fittedWidth && height == _fittedHeight)
                return;

            _fittedArea = safeArea;
            _fittedWidth = width;
            _fittedHeight = height;
            foreach (var area in _areas)
                Fit(area, safeArea, width, height);
        }

        /// <summary>Stretches <paramref name="rect"/> over <paramref name="safeArea"/>, given in screen pixels.</summary>
        public static void Fit(RectTransform rect, Rect safeArea, int screenWidth, int screenHeight)
        {
            if (rect == null || screenWidth <= 0 || screenHeight <= 0)
                return;

            rect.anchorMin = new Vector2(safeArea.xMin / screenWidth, safeArea.yMin / screenHeight);
            rect.anchorMax = new Vector2(safeArea.xMax / screenWidth, safeArea.yMax / screenHeight);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
