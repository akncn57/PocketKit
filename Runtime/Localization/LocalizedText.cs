using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace PocketKit.Localization
{
    /// <summary>
    /// The texts for code that no container builds: ScriptableObjects, small helpers, and <see cref="LocalizationKey"/>
    /// itself when it is read as a string. The game says once which <see cref="ILocalization"/> it uses
    /// (RegisterLocalization does it). Code that changes the language or listens for the change takes
    /// <see cref="ILocalization"/> instead.
    /// </summary>
    public static class LocalizedText
    {
        private static ILocalization _current;
        private static ILocalization _empty;

        /// <summary>
        /// Asked while no game runs: the editor answers with the source language, so tools and tests read real texts.
        /// </summary>
        public static Func<ILocalization> WhenUnset { get; set; }

        /// <summary>Never null: with nothing set, every key answers with its own name.</summary>
        public static ILocalization Current => _current ?? WhenUnset?.Invoke() ?? (_empty ??= new LocalizationService(new NoTexts()));

        /// <summary>How the language in use writes numbers.</summary>
        public static CultureInfo Culture => Current.Culture;

        /// <param name="localization">Null to let go of the last one.</param>
        public static void Use(ILocalization localization) => _current = localization;

        public static string Of(LocalizationKey key) => key.IsEmpty ? string.Empty : Current.Get(key);

        /// <summary>string.Format in the language in use: its separators and its plurals. Never throws.</summary>
        public static string Fill(string text, params object[] args) => Current.Fill(text, args);

        public static string Upper(string text) => Current.Upper(text);

        // Statics outlive play mode when the editor does not reload the domain.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear() => Use(null);

        private sealed class NoTexts : ILanguageSource
        {
            public IReadOnlyList<LanguageInfo> Languages => Array.Empty<LanguageInfo>();

            public IReadOnlyDictionary<string, string> Read(string code) => new Dictionary<string, string>();
        }
    }
}
