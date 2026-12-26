using UnityEditor;

namespace PocketKit.Localization.Editor
{
    /// <summary>Gives <see cref="LocalizedText"/> the source language while the game does not run.</summary>
    [InitializeOnLoad]
    internal static class LocalizationPreview
    {
        private static ILocalization _service;

        static LocalizationPreview()
        {
            LocalizedText.WhenUnset = ReadSource;

            // The run that ended may have been in another language.
            EditorApplication.playModeStateChanged += change =>
            {
                if (change == PlayModeStateChange.EnteredEditMode)
                    LocalizedText.Use(null);
            };
        }

        /// <summary>A file changed: read it again.</summary>
        public static void Forget() => _service = null;

        private static ILocalization ReadSource()
        {
            if (_service != null)
                return _service;

            var catalog = LocalizationFiles.FindCatalog();

            // The first language is the source.
            return _service = catalog != null && catalog.Languages.Count > 0
                ? new LocalizationService(catalog, catalog.Languages[0].Code)
                : null;
        }
    }
}
