using UnityEditor;
using UnityEngine;

namespace PocketKit.Localization.Editor
{
    internal static class LocalizationStyle
    {
        public static Color Bad => EditorGUIUtility.isProSkin ? new Color(1f, 0.5f, 0.45f) : new Color(0.7f, 0.1f, 0.1f);
        public static Color Warn => EditorGUIUtility.isProSkin ? new Color(1f, 0.78f, 0.35f) : new Color(0.55f, 0.35f, 0f);
        public static Color Good => EditorGUIUtility.isProSkin ? new Color(0.5f, 0.85f, 0.5f) : new Color(0.1f, 0.45f, 0.15f);
        public static Color Dim => EditorGUIUtility.isProSkin ? new Color(1f, 1f, 1f, 0.5f) : new Color(0f, 0f, 0f, 0.55f);
        public static Color Picked => new Color(0.24f, 0.49f, 0.9f, 0.35f);

        public static Color Of(LocalizationState state)
        {
            switch (state)
            {
                case LocalizationState.Fine:
                    return Good;
                case LocalizationState.Stale:
                case LocalizationState.TooLong:
                    return Warn;
                default:
                    return Bad;
            }
        }

        public static string NameOf(LocalizationState state)
        {
            switch (state)
            {
                case LocalizationState.NoGlyph:
                    return "Not in font";
                case LocalizationState.TooLong:
                    return "Too long";
                default:
                    return state.ToString();
            }
        }
    }
}
