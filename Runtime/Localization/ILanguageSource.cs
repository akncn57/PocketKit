using System.Collections.Generic;

namespace PocketKit.Localization
{
    /// <summary>Where the texts come from. <see cref="LanguageCatalog"/> reads them from files in the build.</summary>
    public interface ILanguageSource
    {
        /// <summary>The first is the source language, the one the others are translated from.</summary>
        IReadOnlyList<LanguageInfo> Languages { get; }

        /// <summary>Key to text. A key without a translation is left out or empty.</summary>
        IReadOnlyDictionary<string, string> Read(string code);
    }
}
