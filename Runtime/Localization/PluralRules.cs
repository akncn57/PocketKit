using System;

namespace PocketKit.Localization
{
    /// <summary>
    /// Which form of a word goes with a number. The forms are written in the order of the language's own rules
    /// (Unicode CLDR): "enemy|enemies" in English, "враг|врага|врагов" in Russian.
    /// </summary>
    public static class PluralRules
    {
        /// <summary>
        /// How many forms the language needs. Writing only one is always fine: it is used for every number.
        /// </summary>
        public static int Forms(string code)
        {
            switch (Root(code))
            {
                case "ja":
                case "ko":
                case "zh":
                case "th":
                case "vi":
                case "id":
                    return 1;
                case "ru":
                case "uk":
                case "be":
                case "sr":
                case "hr":
                case "bs":
                case "pl":
                case "cs":
                case "sk":
                    return 3;
                default:
                    return 2;
            }
        }

        /// <param name="forms">How many are written; the last one stands in for those that are not.</param>
        public static int Index(string code, double number, int forms)
        {
            var index = Rule(Root(code), Math.Abs(number));
            return Math.Min(index, Math.Max(0, forms - 1));
        }

        private static int Rule(string root, double number)
        {
            var isWhole = Math.Floor(number) == number;
            var last = number % 10d;
            var lastTwo = number % 100d;

            switch (root)
            {
                case "ja":
                case "ko":
                case "zh":
                case "th":
                case "vi":
                case "id":
                    return 0;

                // 0 and 1.5 are singular too.
                case "fr":
                case "pt":
                    return number < 2d ? 0 : 1;

                // 1, 21, 31… / 2-4, 22-24… / the rest. 11-14 belong to the rest, a fraction to the middle.
                case "ru":
                case "uk":
                case "be":
                case "sr":
                case "hr":
                case "bs":
                    if (!isWhole)
                        return 1;

                    if (last == 1d && lastTwo != 11d)
                        return 0;

                    return last >= 2d && last <= 4d && (lastTwo < 12d || lastTwo > 14d) ? 1 : 2;

                case "pl":
                    if (number == 1d)
                        return 0;

                    if (!isWhole)
                        return 1;

                    return last >= 2d && last <= 4d && (lastTwo < 12d || lastTwo > 14d) ? 1 : 2;

                case "cs":
                case "sk":
                    if (number == 1d)
                        return 0;

                    return !isWhole || (number >= 2d && number <= 4d) ? 1 : 2;

                default:
                    return number == 1d ? 0 : 1;
            }
        }

        private static string Root(string code)
        {
            if (string.IsNullOrEmpty(code))
                return string.Empty;

            var dash = code.IndexOf('-');
            return (dash < 0 ? code : code.Substring(0, dash)).ToLowerInvariant();
        }
    }
}
