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
                case "lt":
                case "lv":
                case "ro":
                case "he":
                    return 3;
                case "sl":
                    return 4;
                case "ar":
                    return 6;
                default:
                    return 2;
            }
        }

        /// <param name="forms">How many are written; the last one stands in for those that are not.</param>
        public static int Index(string code, double number, int forms)
        {
            var root = Root(code);
            number = Math.Abs(number);

            // Their own forms start with the one for 0; a text with only "one|many" still has to read right.
            if (forms == 2 && (root == "ar" || root == "lv"))
                return number == 1d ? 0 : 1;

            var index = Rule(root, number);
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

                // 1, 21, 31… / 2-9, 22-29… / 0, 10-20, 30… A fraction takes the middle, as in Russian.
                case "lt":
                    if (!isWhole)
                        return 1;

                    if (last == 0d || (lastTwo > 10d && lastTwo < 20d))
                        return 2;

                    return last == 1d ? 0 : 1;

                // 0, 10-20, 30… / 1, 21, 31… / the rest and fractions.
                case "lv":
                    if (!isWhole)
                        return 2;

                    if (last == 0d || (lastTwo > 10d && lastTwo < 20d))
                        return 0;

                    return last == 1d ? 1 : 2;

                // 1 / 0, 2-19, 101-119… and fractions / the rest.
                case "ro":
                    if (number == 1d)
                        return 0;

                    return !isWhole || number == 0d || (lastTwo >= 1d && lastTwo <= 19d) ? 1 : 2;

                // 1, 101… / 2, 102… / 3-4, 103-104… and fractions / the rest.
                case "sl":
                    if (!isWhole || lastTwo == 3d || lastTwo == 4d)
                        return 2;

                    return lastTwo == 1d ? 0 : lastTwo == 2d ? 1 : 3;

                // 1 and fractions below it / 2 / the rest.
                case "he":
                    if (number == 1d || (!isWhole && number < 1d))
                        return 0;

                    return number == 2d ? 1 : 2;

                // 0 / 1 / 2 / 3-10, 103-110… / 11-99, 111-199… / 100-102, 200-202… and fractions.
                case "ar":
                    if (!isWhole)
                        return 5;

                    if (number <= 2d)
                        return (int)number;

                    return lastTwo < 3d ? 5 : lastTwo <= 10d ? 3 : 4;

                // 0 and fractions below 1 are singular too.
                case "hi":
                    return number <= 1d ? 0 : 1;

                // 0.5 and 1.5 are singular too, 0 is not.
                case "da":
                    return number == 1d || (!isWhole && number < 2d) ? 0 : 1;

                // 1, 21, 31… but not 11.
                case "is":
                    return isWhole && last == 1d && lastTwo != 11d ? 0 : 1;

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
