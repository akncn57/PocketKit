using System;
using System.Collections.Generic;
using System.Globalization;

namespace PocketKit.Localization
{
    /// <summary>The game's texts in the language in use.</summary>
    public interface ILocalization
    {
        /// <summary>Code of the language in use, like "tr" or "zh-Hant".</summary>
        string Language { get; }

        /// <summary>In the order they are offered; the first is the source language.</summary>
        IReadOnlyList<LanguageInfo> Languages { get; }

        /// <summary>How the language in use writes numbers.</summary>
        CultureInfo Culture { get; }

        /// <summary>The language changed: texts already on the screen have to be read again.</summary>
        event Action Changed;

        /// <summary>
        /// The text as written. Empty for an empty key; the source language's when there is no translation.
        /// </summary>
        string Get(LocalizationKey key);

        /// <summary>
        /// Fills {0}, {1}… in. {0:N0} and the like follow the language's own separators, and
        /// {0:enemy|enemies} picks the word that goes with the number.
        /// </summary>
        string Format(LocalizationKey key, params object[] args);

        /// <summary>
        /// The same for a text already read. A text that cannot be filled in comes back as it is.
        /// </summary>
        string Fill(string text, params object[] args);

        /// <summary>Capitals by the language's rules: Turkish "i" becomes "İ".</summary>
        string Upper(string text);

        /// <summary>The closest language on the list to this code; the source language when there is none.</summary>
        void SetLanguage(string code);
    }
}
