using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace PocketKit.Localization
{
    /// <summary>
    /// Holds two languages in memory: the one in use, and the source language for what is not translated yet. A missing
    /// or broken translation never stops the game: the source text is shown, and the key itself when that is missing
    /// too.
    /// </summary>
    public sealed class LocalizationService : ILocalization
    {
        private static readonly IReadOnlyDictionary<string, string> Nothing = new Dictionary<string, string>();

        private readonly ILanguageSource _source;
        private readonly string _sourceCode;
        private readonly IReadOnlyDictionary<string, string> _sourceTexts;
        private readonly LocalizedFormatter _sourceFormatter;
        private readonly HashSet<string> _warned = new HashSet<string>();

        private IReadOnlyDictionary<string, string> _texts;
        private LocalizedFormatter _formatter;

        /// <param name="wanted">The saved language or the phone's (<see cref="DeviceLanguage.Code"/>); the closest is used.</param>
        public LocalizationService(ILanguageSource source, string wanted = null)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
            _sourceCode = source.Languages.Count > 0 ? source.Languages[0].Code : string.Empty;
            _sourceTexts = _sourceCode.Length > 0 ? source.Read(_sourceCode) : Nothing;
            _sourceFormatter = new LocalizedFormatter(_sourceCode);
            Load(LanguageMatcher.Find(source.Languages, wanted));
        }

        public event Action Changed;

        public string Language { get; private set; }
        public IReadOnlyList<LanguageInfo> Languages => _source.Languages;
        public CultureInfo Culture => _formatter.Culture;

        public void SetLanguage(string code)
        {
            var language = LanguageMatcher.Find(_source.Languages, code);

            if (language == Language)
                return;

            Load(language);
            Changed?.Invoke();
        }

        public string Get(LocalizationKey key)
        {
            if (key.IsEmpty)
                return string.Empty;

            return TryFind(_texts, key, out var text) || TryFind(_sourceTexts, key, out text) ? text : Unknown(key);
        }

        public string Format(LocalizationKey key, params object[] args)
        {
            if (key.IsEmpty)
                return string.Empty;

            if (TryFind(_texts, key, out var text) && TryFill(_formatter, key.Id, text, args, out var filled))
                return filled;

            // Its own formatter: an English sentence needs the English plural.
            if (TryFind(_sourceTexts, key, out var source))
                return TryFill(_sourceFormatter, key.Id, source, args, out filled) ? filled : source;

            return Unknown(key);
        }

        public string Fill(string text, params object[] args)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            return TryFill(_formatter, text, text, args, out var filled) ? filled : text;
        }

        public string Upper(string text) => LetterCase.Upper(Language, text);

        private void Load(string code)
        {
            Language = code;
            _texts = code == _sourceCode ? _sourceTexts : _source.Read(code);
            _formatter = code == _sourceCode ? _sourceFormatter : new LocalizedFormatter(code);
        }

        private bool TryFill(LocalizedFormatter formatter, string name, string text, object[] args, out string filled)
        {
            try
            {
                filled = formatter.Fill(text, args ?? Array.Empty<object>());
                return true;
            }
            catch (FormatException exception)
            {
                Warn($"{name} cannot be filled in: \"{text}\". {exception.Message}");
                filled = null;
                return false;
            }
        }

        private string Unknown(LocalizationKey key)
        {
            Warn($"{key.Id} has no text.");
            return key.Id;
        }

        // Once each: a text may be asked for again and again.
        private void Warn(string message)
        {
            if (_warned.Add(message))
                Debug.LogWarning($"[Localization] {message}");
        }

        private static bool TryFind(IReadOnlyDictionary<string, string> texts, LocalizationKey key, out string text) =>
            texts.TryGetValue(key.Id, out text) && !string.IsNullOrEmpty(text);
    }
}
