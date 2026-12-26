using System;
using System.Globalization;

namespace PocketKit.Localization
{
    /// <summary>
    /// <see cref="string.Format(IFormatProvider,string,object[])"/> for one language: its number separators, and
    /// {0:one|many} for the word that goes with a number.
    /// </summary>
    public sealed class LocalizedFormatter : IFormatProvider, ICustomFormatter
    {
        private readonly string _code;

        public LocalizedFormatter(string code)
        {
            _code = code;
            Culture = CultureOf(code);
        }

        public CultureInfo Culture { get; }

        /// <exception cref="FormatException">The text has a broken {…} or asks for more than was given.</exception>
        public string Fill(string text, params object[] args) => string.Format(this, text, args);

        object IFormatProvider.GetFormat(Type type) => type == typeof(ICustomFormatter) ? this : Culture.GetFormat(type);

        string ICustomFormatter.Format(string format, object arg, IFormatProvider provider)
        {
            if (format != null && format.IndexOf('|') >= 0)
            {
                var forms = format.Split('|');

                // Not a number ("1.2K"): the last form is the one for "many".
                return TryNumber(arg, out var number)
                    ? forms[PluralRules.Index(_code, number, forms.Length)]
                    : forms[forms.Length - 1];
            }

            return arg is IFormattable formattable ? formattable.ToString(format, Culture) : arg?.ToString() ?? string.Empty;
        }

        private bool TryNumber(object arg, out double number)
        {
            switch (arg)
            {
                case int whole:
                    number = whole;
                    return true;
                case long big:
                    number = big;
                    return true;
                case float real:
                    number = real;
                    return true;
                case double exact:
                    number = exact;
                    return true;
                default:
                    // A number already written in this language, like "1.234".
                    return double.TryParse(
                        Convert.ToString(arg, Culture), NumberStyles.Float | NumberStyles.AllowThousands, Culture, out number);
            }
        }

        private static CultureInfo CultureOf(string code)
        {
            try
            {
                return string.IsNullOrEmpty(code) ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(code);
            }
            catch (CultureNotFoundException)
            {
                // A phone may not know every language; its numbers are then written the plain way.
                return CultureInfo.InvariantCulture;
            }
        }
    }
}
