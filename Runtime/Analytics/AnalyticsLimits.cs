using System;
using System.Collections.Generic;

namespace PocketKit.Analytics
{
    /// <summary>
    /// What Google Analytics takes (the free plan). It drops or cuts what is over without a word, so a game's tests
    /// should run its events through <see cref="Problem"/>.
    /// </summary>
    public static class AnalyticsLimits
    {
        public const int NameLength = 40;
        public const int ValueCount = 25;
        public const int TextLength = 100;
        public const int PropertyNameLength = 24;
        public const int PropertyValueLength = 36;

        private static readonly string[] ReservedPrefixes = { "firebase_", "google_", "ga_" };

        // The SDK sends these itself; the same name from the game is thrown away.
        private static readonly HashSet<string> ReservedNames = new HashSet<string>
        {
            "ad_activeview", "ad_click", "ad_exposure", "ad_query", "ad_reward", "adunit_exposure", "app_background",
            "app_clear_data", "app_exception", "app_remove", "app_store_refund", "app_store_subscription_cancel",
            "app_store_subscription_convert", "app_store_subscription_renew", "app_update", "app_upgrade",
            "dynamic_link_app_open", "dynamic_link_app_update", "dynamic_link_first_open", "error", "first_open",
            "first_visit", "in_app_purchase", "notification_dismiss", "notification_foreground", "notification_open",
            "notification_receive", "notification_send", "os_update", "session_start", "session_start_with_rollout",
            "user_engagement",
        };

        /// <returns>What is wrong with the event, or null.</returns>
        public static string Problem(AnalyticsEvent happened)
        {
            if (ReservedNames.Contains(happened.Name))
                return $"Event name '{happened.Name}' belongs to the SDK.";

            var problem = NameProblem("Event name", happened.Name, NameLength);

            if (problem != null)
                return problem;

            if (happened.Values.Count > ValueCount)
                return $"'{happened.Name}' carries {happened.Values.Count} values, at most {ValueCount} are kept.";

            var names = new HashSet<string>();

            foreach (var value in happened.Values)
            {
                problem = NameProblem($"'{happened.Name}' value", value.Name, NameLength);

                if (problem != null)
                    return problem;

                if (!names.Add(value.Name))
                    return $"'{happened.Name}' carries '{value.Name}' twice.";

                if (value.Kind == AnalyticsValueKind.Text && value.Text.Length > TextLength)
                    return $"'{happened.Name}' {value.Name} is {value.Text.Length} letters, at most {TextLength} are kept.";
            }

            return null;
        }

        /// <returns>What is wrong with the player property, or null.</returns>
        public static string PropertyProblem(string name, string value)
        {
            var problem = NameProblem("Property", name, PropertyNameLength);

            if (problem != null)
                return problem;

            return value != null && value.Length > PropertyValueLength
                ? $"Property {name} is {value.Length} letters, at most {PropertyValueLength} are kept."
                : null;
        }

        private static string NameProblem(string what, string name, int length)
        {
            if (string.IsNullOrEmpty(name))
                return $"{what} is empty.";

            if (name.Length > length)
                return $"{what} '{name}' is {name.Length} letters, at most {length}.";

            foreach (var prefix in ReservedPrefixes)
            {
                if (name.StartsWith(prefix, StringComparison.Ordinal))
                    return $"{what} '{name}' starts with '{prefix}', which belongs to the SDK.";
            }

            for (var i = 0; i < name.Length; i++)
            {
                var letter = name[i];
                var isLetter = letter >= 'a' && letter <= 'z' || letter >= 'A' && letter <= 'Z';

                if (!isLetter && (i == 0 || letter != '_' && (letter < '0' || letter > '9')))
                    return $"{what} '{name}' may only have letters, digits and _, and starts with a letter.";
            }

            return null;
        }
    }
}
