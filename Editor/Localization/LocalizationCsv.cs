using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace PocketKit.Localization.Editor
{
    /// <summary>The sheet as a table for Google Sheets or Excel: key, note, max, then one column per language.</summary>
    public static class LocalizationCsv
    {
        public sealed class Result
        {
            public int Keys;
            public int Texts;

            /// <summary>Columns and keys that were left out.</summary>
            public readonly List<string> Skipped = new List<string>();
        }

        public static string Write(LocalizationSheet sheet)
        {
            var csv = new StringBuilder();
            Row(csv, new[] { "key", "note", "max" }.Concat(sheet.Languages.Select(language => language.Code)));

            foreach (var key in sheet.Keys)
            {
                var info = sheet.Info(key);
                Row(csv, new[] { key, info.Note, info.Max.ToString(CultureInfo.InvariantCulture) }
                    .Concat(sheet.Languages.Select(language => sheet.Text(language.Code, key))));
            }

            return csv.ToString();
        }

        /// <summary>
        /// Takes in what is written; an empty cell changes nothing, so a half filled table does not delete texts. New
        /// keys are added, unknown columns are left out.
        /// </summary>
        public static Result Read(LocalizationSheet sheet, string csv)
        {
            var result = new Result();
            var rows = Parse(csv);

            if (rows.Count == 0)
                return result;

            var header = rows[0].Select(cell => cell.Trim()).ToList();
            var keyColumn = header.FindIndex(cell => string.Equals(cell, "key", StringComparison.OrdinalIgnoreCase));

            if (keyColumn < 0)
            {
                result.Skipped.Add("no \"key\" column");
                return result;
            }

            var note = header.IndexOf("note");
            var max = header.IndexOf("max");
            result.Skipped.AddRange(header.Where((cell, column) =>
                column != keyColumn && column != note && column != max && cell.Length > 0 && !sheet.HasLanguage(cell)));

            foreach (var row in rows.Skip(1))
            {
                string Cell(int column) => column >= 0 && column < row.Count ? row[column] : string.Empty;

                var key = Cell(keyColumn).Trim();

                if (key.Length == 0)
                    continue;

                if (!sheet.Has(key))
                {
                    if (!sheet.AddKey(key))
                    {
                        result.Skipped.Add(key);
                        continue;
                    }

                    result.Keys++;
                }

                if (Cell(note).Length > 0)
                    sheet.Info(key).Note = Cell(note);

                if (int.TryParse(Cell(max), NumberStyles.Integer, CultureInfo.InvariantCulture, out var most) && most >= 0)
                    sheet.Info(key).Max = most;

                // The source language is the first: translations next to it are made from its new text.
                foreach (var language in sheet.Languages)
                {
                    var text = Cell(header.IndexOf(language.Code));

                    if (text.Length == 0 || text == sheet.Text(language.Code, key))
                        continue;

                    sheet.SetText(language.Code, key, text);
                    result.Texts++;
                }
            }

            return result;
        }

        private static void Row(StringBuilder csv, IEnumerable<string> cells) =>
            csv.Append(string.Join(",", cells.Select(Quote))).Append("\r\n");

        private static string Quote(string cell) => cell.IndexOfAny(new[] { ',', ';', '"', '\n', '\r', '\t' }) < 0
            ? cell
            : "\"" + cell.Replace("\"", "\"\"") + "\"";

        private static List<List<string>> Parse(string csv)
        {
            var rows = new List<List<string>>();
            var row = new List<string>();
            var cell = new StringBuilder();
            var isQuoted = false;
            csv = (csv ?? string.Empty).TrimStart('﻿').Replace("\r\n", "\n");
            var comma = Separator(csv);

            for (var i = 0; i < csv.Length; i++)
            {
                var letter = csv[i];

                if (isQuoted)
                {
                    if (letter != '"')
                        cell.Append(letter);
                    else if (i + 1 < csv.Length && csv[i + 1] == '"')
                        cell.Append(csv[++i]);
                    else
                        isQuoted = false;
                }
                else if (letter == '"')
                {
                    isQuoted = true;
                }
                else if (letter == comma || letter == '\n')
                {
                    row.Add(cell.ToString());
                    cell.Clear();

                    if (letter != '\n')
                        continue;

                    rows.Add(row);
                    row = new List<string>();
                }
                else
                {
                    cell.Append(letter);
                }
            }

            if (cell.Length > 0 || row.Count > 0)
            {
                row.Add(cell.ToString());
                rows.Add(row);
            }

            return rows;
        }

        // Excel writes ; instead of , on a computer whose language uses the comma in numbers.
        private static char Separator(string csv)
        {
            var end = csv.IndexOf('\n');
            var header = end < 0 ? csv : csv.Substring(0, end);
            return new[] { ',', ';', '\t' }.OrderByDescending(mark => header.Count(letter => letter == mark)).First();
        }
    }
}
