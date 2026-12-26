using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PocketKit.Demo
{
    /// <summary>Builds the demo's UI in code, so the sample needs no prefabs or art. A real game uses prefabs.</summary>
    internal static class DemoUi
    {
        public static readonly Color Navy = new Color32(0x17, 0x23, 0x3F, 0xFF);
        public static readonly Color Panel = new Color32(0x24, 0x33, 0x59, 0xFF);
        public static readonly Color Yellow = new Color32(0xFF, 0xC2, 0x4B, 0xFF);
        public static readonly Color Green = new Color32(0x4F, 0xC3, 0xA1, 0xFF);
        public static readonly Color Coral = new Color32(0xFF, 0x7A, 0x66, 0xFF);
        public static readonly Color Blue = new Color32(0x6C, 0x8C, 0xFF, 0xFF);
        public static readonly Color Soft = new Color32(0xB9, 0xC6, 0xE6, 0xFF);

        private const int Radius = 40;
        private static Sprite _rounded;

        public static RectTransform Rect(string name, Transform parent, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            return rect;
        }

        public static RectTransform Fill(this RectTransform rect, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
            return rect;
        }

        /// <summary>Anchors the rect to one point of its parent, its own pivot on the same point.</summary>
        public static RectTransform At(this RectTransform rect, float anchorX, float anchorY, float x, float y)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(anchorX, anchorY);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        /// <param name="corner">The corner radius in canvas units.</param>
        public static Image Box(this RectTransform rect, Color color, float corner = 40f)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = Rounded();
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = Radius / corner;
            image.color = color;
            return image;
        }

        public static TMP_Text Label(this RectTransform rect, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.fontSize = size;
            label.fontStyle = FontStyles.Bold;
            label.color = color;
            label.alignment = align;
            label.raycastTarget = false;
            label.enableAutoSizing = true;
            label.fontSizeMin = size * 0.5f;
            label.fontSizeMax = size;
            return label;
        }

        public static Button Button(string name, Transform parent, Vector2 size, Color color, float corner, out TMP_Text label)
        {
            var rect = Rect(name, parent, size);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.Box(color, corner);
            label = Rect("Label", rect, Vector2.zero).Fill(24f, 8f, 24f, 8f).Label(size.y * 0.42f, Navy);
            return button;
        }

        // One white rounded square, stretched by its middle for every box, button and circle.
        private static Sprite Rounded()
        {
            if (_rounded != null)
                return _rounded;

            const int size = Radius * 2 + 2;
            var pixels = new Color32[size * size];

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = Mathf.Max(Radius - x - 0.5f, x + 0.5f - (size - Radius), 0f);
                    var dy = Mathf.Max(Radius - y - 0.5f, y + 0.5f - (size - Radius), 0f);
                    var alpha = Mathf.Clamp01(Radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply();
            _rounded = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(Radius, Radius, Radius, Radius));
            return _rounded;
        }
    }
}
