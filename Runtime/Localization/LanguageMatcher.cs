using System;
using System.Collections.Generic;

namespace PocketKit.Localization
{
    public static class LanguageMatcher
    {
        /// <summary>
        /// The closest of <paramref name="languages"/>: the same code, then without its region ("de-AT" is "de"), then
        /// the same language from another region ("pt" is "pt-BR"), then the first on the list.
        /// </summary>
        public static string Find(IReadOnlyList<LanguageInfo> languages, string wanted)
        {
            if (languages == null || languages.Count == 0)
                return string.Empty;

            var code = Script((wanted ?? string.Empty).Trim().Replace('_', '-'));

            for (var part = code; part.Length > 0; part = part.Substring(0, Math.Max(0, part.LastIndexOf('-'))))
            {
                foreach (var language in languages)
                {
                    if (string.Equals(language.Code, part, StringComparison.OrdinalIgnoreCase))
                        return language.Code;
                }
            }

            var dash = code.IndexOf('-');
            var root = (dash < 0 ? code : code.Substring(0, dash)) + "-";

            foreach (var language in languages)
            {
                if (root.Length > 1 && language.Code.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                    return language.Code;
            }

            return languages[0].Code;
        }

        // Chinese is told apart by its script, but many places name only the region.
        private static string Script(string code)
        {
            switch (code.ToLowerInvariant())
            {
                case "zh-tw":
                case "zh-hk":
                case "zh-mo":
                    return "zh-Hant";
                case "zh":
                case "zh-cn":
                case "zh-sg":
                    return "zh-Hans";
                default:
                    return code;
            }
        }
    }
}
