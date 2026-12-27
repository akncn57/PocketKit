using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace PocketKit.Localization.Editor
{
    /// <summary>What is wrong with a text. Only the worst is shown, in this order.</summary>
    public enum LocalizationState
    {
        Missing,
        Broken,
        NoGlyph,
        Stale,
        TooLong,
        Fine,
    }

    /// <summary>Finds what is wrong with one text of a <see cref="LocalizationSheet"/>.</summary>
    public sealed class LocalizationCheck
    {
        private static readonly Regex Slot = new Regex(@"\{(\d+)(?:,[^{}:]*)?(?::([^{}]*))?\}");
        private static readonly Regex Tag = new Regex(@"</?[a-zA-Z][^<>]*>");

        private readonly LocalizationSheet _sheet;
        private readonly Func<char, bool> _hasGlyph;

        /// <param name="hasGlyph">Whether the game's font can draw the letter; null checks nothing.</param>
        public LocalizationCheck(LocalizationSheet sheet, Func<char, bool> hasGlyph = null)
        {
            _sheet = sheet;
            _hasGlyph = hasGlyph;
        }

        /// <param name="reason">A sentence for the tooltip; empty when the text is fine.</param>
        public LocalizationState State(string code, string key, out string reason)
        {
            var text = _sheet.Text(code, key);
            reason = string.Empty;

            if (string.IsNullOrEmpty(text))
            {
                reason = "No text yet.";
                return LocalizationState.Missing;
            }

            reason = Fault(code, text, _sheet.Text(_sheet.Source, key));

            if (reason.Length > 0)
                return LocalizationState.Broken;

            var missing = MissingGlyphs(text);

            if (missing.Length > 0)
            {
                reason = "The font has no " + string.Join(" ", missing.ToCharArray());
                return LocalizationState.NoGlyph;
            }

            if (_sheet.IsStale(code, key))
            {
                reason = "The source text changed after this was translated.";
                return LocalizationState.Stale;
            }

            var max = _sheet.Info(key).Max;
            var length = Length(text);

            if (max > 0 && length > max)
            {
                reason = $"{length} letters, at most {max} fit.";
                return LocalizationState.TooLong;
            }

            return LocalizationState.Fine;
        }

        /// <summary>
        /// Letters the player sees: without tags, a {0} as one, and the longest of a word's plural forms.
        /// </summary>
        public static int Length(string text) => Slot.Replace(Tag.Replace(text ?? string.Empty, string.Empty), match =>
        {
            var format = match.Groups[2].Value;
            return format.Contains('|') ? format.Split('|').OrderByDescending(form => form.Length).First() : "0";
        }).Length;

        public static bool HasSlots(string text) => Slot.IsMatch(text ?? string.Empty);

        /// <summary>The text with the same number in every place; null when it cannot be filled in.</summary>
        public static string Preview(string code, string text, int number)
        {
            try
            {
                return new LocalizedFormatter(code).Fill(text, Enumerable.Repeat((object)number, 10).ToArray());
            }
            catch (FormatException)
            {
                return null;
            }
        }

        /// <summary>Numbers that show every plural form of the language: 1, 2 and 5, and more where those miss one.</summary>
        public static IReadOnlyList<int> Examples(string code)
        {
            var numbers = new SortedSet<int> { 1, 2, 5 };
            var forms = PluralRules.Forms(code);
            var seen = new HashSet<int>(numbers.Select(number => PluralRules.Index(code, number, forms)));

            for (var number = 0; seen.Count < forms && number <= 100; number++)
            {
                if (seen.Add(PluralRules.Index(code, number, forms)))
                    numbers.Add(number);
            }

            return numbers.ToList();
        }

        private static string Fault(string code, string text, string source)
        {
            // A text without places is shown as it is, so a lone brace in it does no harm.
            if (!HasSlots(text) && !HasSlots(source))
                return string.Empty;

            if (Preview(code, text, 1) == null)
                return "A { } is not closed or not written right.";

            var own = Slots(text);
            var wanted = Slots(source);

            if (!own.SetEquals(wanted) && source.Length > 0)
                return $"Has {Names(own)}, the source text has {Names(wanted)}.";

            foreach (Match match in Slot.Matches(text))
            {
                var forms = match.Groups[2].Value.Split('|').Length;
                var needed = PluralRules.Forms(code);

                // One form is for every number; Split gives 1 when there is no plural at all.
                if (forms > 1 && forms != needed)
                    return $"{match.Value} has {forms} forms, this language needs {needed}.";
            }

            return string.Empty;
        }

        private string MissingGlyphs(string text)
        {
            if (_hasGlyph == null)
                return string.Empty;

            var missing = new StringBuilder();

            foreach (var letter in Tag.Replace(text, string.Empty))
            {
                if (!char.IsControl(letter) && !_hasGlyph(letter) && missing.ToString().IndexOf(letter) < 0)
                    missing.Append(letter);
            }

            return missing.ToString();
        }

        private static HashSet<string> Slots(string text) =>
            new HashSet<string>(Slot.Matches(text).Cast<Match>().Select(match => match.Groups[1].Value));

        private static string Names(HashSet<string> slots) =>
            slots.Count == 0 ? "no { }" : string.Join(", ", slots.OrderBy(slot => slot).Select(slot => "{" + slot + "}"));
    }
}
