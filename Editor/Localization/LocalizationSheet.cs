using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace PocketKit.Localization.Editor
{
    public sealed class LocalizationKeyInfo
    {
        /// <summary>Where the text is shown, for whoever translates it.</summary>
        public string Note = string.Empty;

        /// <summary>The longest that fits; 0 is no limit.</summary>
        public int Max;
    }

    /// <summary>
    /// All keys and their texts while they are edited. Knows nothing about files (<see cref="LocalizationFiles"/>) or
    /// the window. Each translation remembers which source text it was made from, so a later change of that text marks
    /// it as stale.
    /// </summary>
    public sealed class LocalizationSheet
    {
        private static readonly Regex KeyShape = new Regex(@"^[a-z][a-z0-9_]*(\.[a-z0-9_]+)+$");

        private readonly List<LanguageInfo> _languages = new List<LanguageInfo>();
        private readonly SortedDictionary<string, LocalizationKeyInfo> _keys =
            new SortedDictionary<string, LocalizationKeyInfo>(StringComparer.Ordinal);
        private readonly Dictionary<string, Dictionary<string, TranslationEntry>> _texts =
            new Dictionary<string, Dictionary<string, TranslationEntry>>();

        public LocalizationSheet(IEnumerable<LanguageInfo> languages)
        {
            // A language without a code, or listed twice, is left out.
            foreach (var language in languages)
                AddLanguage(language);
        }

        public IReadOnlyList<LanguageInfo> Languages => _languages;
        public IReadOnlyCollection<string> Keys => _keys.Keys;

        /// <summary>The language the others are translated from.</summary>
        public string Source => _languages.Count > 0 ? _languages[0].Code : string.Empty;

        /// <summary>GUID of the TMP font the texts are checked against; empty checks nothing.</summary>
        public string Font { get; set; } = string.Empty;

        public static bool IsKey(string key) => key != null && KeyShape.IsMatch(key);

        public static string GroupOf(string key)
        {
            var dot = key.IndexOf('.');
            return dot < 0 ? key : key.Substring(0, dot);
        }

        /// <summary>The same on every machine, unlike <see cref="string.GetHashCode()"/> (FNV-1a).</summary>
        public static string MarkOf(string text)
        {
            var hash = 2166136261u;

            foreach (var letter in text ?? string.Empty)
                hash = unchecked((hash ^ letter) * 16777619u);

            return hash.ToString("x8");
        }

        public bool Has(string key) => key != null && _keys.ContainsKey(key);

        public bool HasLanguage(string code) => code != null && _texts.ContainsKey(code);

        public LocalizationKeyInfo Info(string key) => _keys[key];

        /// <summary>False when the key exists or is not written like "menu.play".</summary>
        public bool AddKey(string key, string note = "", int max = 0)
        {
            if (!IsKey(key) || Has(key))
                return false;

            _keys[key] = new LocalizationKeyInfo { Note = note ?? string.Empty, Max = Math.Max(0, max) };
            return true;
        }

        public void RemoveKey(string key)
        {
            _keys.Remove(key);

            foreach (var texts in _texts.Values)
                texts.Remove(key);
        }

        public bool RenameKey(string key, string name)
        {
            if (!Has(key) || !IsKey(name) || Has(name))
                return false;

            _keys[name] = _keys[key];
            _keys.Remove(key);

            foreach (var texts in _texts.Values)
            {
                if (!texts.TryGetValue(key, out var line))
                    continue;

                line.key = name;
                texts[name] = line;
                texts.Remove(key);
            }

            return true;
        }

        public bool AddLanguage(LanguageInfo language)
        {
            if (string.IsNullOrWhiteSpace(language.Code) || HasLanguage(language.Code))
                return false;

            _languages.Add(language);
            _texts[language.Code] = new Dictionary<string, TranslationEntry>(StringComparer.Ordinal);
            return true;
        }

        /// <summary>The source language stays: every translation hangs on it.</summary>
        public bool RemoveLanguage(string code)
        {
            if (code == Source || !HasLanguage(code))
                return false;

            _languages.RemoveAll(language => language.Code == code);
            _texts.Remove(code);
            return true;
        }

        public string Text(string code, string key) =>
            _texts.TryGetValue(code, out var texts) && texts.TryGetValue(key, out var line) ? line.text : string.Empty;

        /// <summary>A translation written now is made from the source text of now.</summary>
        public void SetText(string code, string key, string text)
        {
            if (!Has(key) || !HasLanguage(code))
                return;

            if (string.IsNullOrEmpty(text))
            {
                _texts[code].Remove(key);
                return;
            }

            _texts[code][key] = new TranslationEntry { key = key, text = text };
            MarkCurrent(code, key);
        }

        /// <summary>The source text changed but this translation is still right.</summary>
        public void MarkCurrent(string code, string key)
        {
            if (_texts[code].TryGetValue(key, out var line))
                line.from = code == Source ? null : MarkOf(Text(Source, key));
        }

        public bool IsStale(string code, string key) =>
            code != Source && _texts[code].TryGetValue(key, out var line) && line.from != MarkOf(Text(Source, key));

        /// <summary>The language's lines by key, as they are saved.</summary>
        public IEnumerable<TranslationEntry> Lines(string code) =>
            _texts[code].Values.OrderBy(line => line.key, StringComparer.Ordinal);

        /// <summary>
        /// Puts a file's lines in. The source language has to come first. A key nobody described yet is added, and a
        /// line without a mark (written by hand) counts as made from the source text of now.
        /// </summary>
        public void Take(string code, IEnumerable<TranslationEntry> lines)
        {
            foreach (var line in lines)
            {
                if (string.IsNullOrEmpty(line.key) || string.IsNullOrEmpty(line.text))
                    continue;

                if (!Has(line.key) && !AddKey(line.key))
                    continue;

                _texts[code][line.key] = new TranslationEntry { key = line.key, text = line.text, from = line.from };

                if (string.IsNullOrEmpty(line.from))
                    MarkCurrent(code, line.key);
            }
        }
    }
}
