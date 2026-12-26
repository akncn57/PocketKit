using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketKit.Localization.Editor
{
    /// <summary>
    /// Writes the files with one text a line, in the order of the keys: a change of one text is one line in git.
    /// Reading is left to Unity's own JSON.
    /// </summary>
    public static class LocalizationJson
    {
        [Serializable]
        private sealed class KeysFile
        {
            public string font = string.Empty;
            public KeyLine[] keys = Array.Empty<KeyLine>();
        }

        [Serializable]
        private sealed class KeyLine
        {
            public string key;
            public string note;
            public int max;
        }

        public static string WriteLanguage(LocalizationSheet sheet, string code) =>
            "{\n  \"entries\": [" + Rows(sheet.Lines(code).Select(line =>
                $"{{ \"key\": {Quote(line.key)}, \"text\": {Quote(line.text)}" +
                (string.IsNullOrEmpty(line.from) ? " }" : $", \"from\": {Quote(line.from)} }}"))) + "]\n}\n";

        public static string WriteKeys(LocalizationSheet sheet) =>
            "{\n  \"font\": " + Quote(sheet.Font) + ",\n  \"keys\": [" + Rows(sheet.Keys.Select(key =>
            {
                var info = sheet.Info(key);
                return $"{{ \"key\": {Quote(key)}, \"note\": {Quote(info.Note)}, \"max\": " +
                       info.Max.ToString(CultureInfo.InvariantCulture) + " }";
            })) + "]\n}\n";

        /// <param name="read">The text of a language's file, by code; null when there is none.</param>
        public static LocalizationSheet Read(IEnumerable<LanguageInfo> languages, string keys, Func<string, string> read)
        {
            var sheet = new LocalizationSheet(languages);
            var file = string.IsNullOrWhiteSpace(keys) ? new KeysFile() : JsonUtility.FromJson<KeysFile>(keys);
            sheet.Font = file.font ?? string.Empty;

            foreach (var line in file.keys ?? Array.Empty<KeyLine>())
                sheet.AddKey(line.key, line.note, line.max);

            // The source language is the first, as Take wants it.
            foreach (var language in sheet.Languages)
            {
                var json = read(language.Code);

                // Strict here: saving over a file that could not be read would lose its texts.
                if (!string.IsNullOrWhiteSpace(json))
                    sheet.Take(language.Code, JsonUtility.FromJson<TranslationFile>(json)?.entries ?? Array.Empty<TranslationEntry>());
            }

            return sheet;
        }

        private static string Rows(IEnumerable<string> rows)
        {
            var text = string.Join(",\n    ", rows);
            return text.Length == 0 ? string.Empty : "\n    " + text + "\n  ";
        }

        private static string Quote(string text)
        {
            var quoted = new StringBuilder("\"");

            foreach (var letter in text ?? string.Empty)
            {
                switch (letter)
                {
                    case '"':
                        quoted.Append("\\\"");
                        break;
                    case '\\':
                        quoted.Append("\\\\");
                        break;
                    case '\n':
                        quoted.Append("\\n");
                        break;
                    case '\r':
                        quoted.Append("\\r");
                        break;
                    case '\t':
                        quoted.Append("\\t");
                        break;
                    default:
                        // Control letters, and the ones nobody could see in the file.
                        if (letter < ' ' || (letter >= '​' && letter <= '‏') || letter == ' ' || letter == ' ')
                            quoted.Append("\\u").Append(((int)letter).ToString("x4"));
                        else
                            quoted.Append(letter);
                        break;
                }
            }

            return quoted.Append('"').ToString();
        }
    }
}
