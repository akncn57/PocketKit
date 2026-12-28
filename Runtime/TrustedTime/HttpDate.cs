using System;
using System.Globalization;

namespace PocketKit.TrustedTime
{
    /// <summary>Reads the Date header every HTTP answer carries: "Sun, 06 Nov 1994 08:49:37 GMT".</summary>
    public static class HttpDate
    {
        public static bool TryParse(string header, out long unixSeconds)
        {
            // The header is always English, whatever the phone's language is.
            var isDate = DateTimeOffset.TryParseExact(header, "r", CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out var date);

            unixSeconds = isDate ? date.ToUnixTimeSeconds() : 0L;
            return isDate;
        }
    }
}
