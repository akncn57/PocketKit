using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketKit.Localization
{
    /// <summary>
    /// The game's languages and their files. Made and kept by the Localization window (Window → PocketKit →
    /// Localization); the files lie next to this asset, one per language.
    /// </summary>
    [CreateAssetMenu(menuName = "Localization/Language Catalog", fileName = "LanguageCatalog")]
    public sealed class LanguageCatalog : ScriptableObject, ILanguageSource
    {
        [Tooltip("Offered in this order. The first is the source language: the others are translated from it.")]
        [SerializeField] private LanguageInfo[] _languages = Array.Empty<LanguageInfo>();

        public IReadOnlyList<LanguageInfo> Languages => _languages;

        public IReadOnlyDictionary<string, string> Read(string code)
        {
            foreach (var language in _languages)
            {
                if (language.Code == code && language.File != null)
                    return TranslationFile.Parse(language.File.text, language.File.name).ToTexts();
            }

            Debug.LogError($"[Localization] \"{code}\" has no file.", this);
            return new Dictionary<string, string>();
        }
    }
}
