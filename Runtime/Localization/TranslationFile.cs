using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketKit.Localization
{
    /// <summary>What a language's JSON file holds.</summary>
    [Serializable]
    public sealed class TranslationFile
    {
        public TranslationEntry[] entries = Array.Empty<TranslationEntry>();

        /// <summary>An empty or broken file has no lines; a broken one is also logged.</summary>
        public static TranslationFile Parse(string json, string name)
        {
            if (string.IsNullOrWhiteSpace(json))
                return new TranslationFile();

            try
            {
                var file = JsonUtility.FromJson<TranslationFile>(json) ?? new TranslationFile();
                file.entries ??= Array.Empty<TranslationEntry>();
                return file;
            }
            catch (ArgumentException exception)
            {
                Debug.LogError($"[Localization] {name} is not valid JSON: {exception.Message}");
                return new TranslationFile();
            }
        }

        public Dictionary<string, string> ToTexts()
        {
            var texts = new Dictionary<string, string>(entries.Length, StringComparer.Ordinal);

            foreach (var line in entries)
            {
                if (!string.IsNullOrEmpty(line.key))
                    texts[line.key] = line.text ?? string.Empty;
            }

            return texts;
        }
    }

    [Serializable]
    public sealed class TranslationEntry
    {
        public string key;
        public string text;

        /// <summary>Mark of the source text this was translated from. Only the editor reads it.</summary>
        public string from;
    }
}
