namespace PocketKit.Localization
{
    public static class LetterCase
    {
        // Written out: the result must not depend on what the device knows about the language.
        public static string Upper(string code, string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            var isTurkic = code != null && (code == "tr" || code == "az" || code.StartsWith("tr-") || code.StartsWith("az-"));
            return isTurkic
                ? text.Replace('i', 'İ').Replace('ı', 'I').ToUpperInvariant()
                : text.ToUpperInvariant();
        }
    }
}
