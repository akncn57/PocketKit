using System.Collections.Generic;
using PocketKit.Localization;

namespace PocketKit.Demo
{
    /// <summary>The demo's texts. A real game keeps them in files: see LanguageCatalog and the Localization window.</summary>
    internal sealed class DemoTexts : ILanguageSource
    {
        public static readonly LocalizationKey Title = new LocalizationKey("list.title");
        public static readonly LocalizationKey Cells = new LocalizationKey("list.cells");
        public static readonly LocalizationKey Player = new LocalizationKey("list.player");
        public static readonly LocalizationKey Wins = new LocalizationKey("list.wins");
        public static readonly LocalizationKey Reward = new LocalizationKey("reward.title");
        public static readonly LocalizationKey RewardBody = new LocalizationKey("reward.body");
        public static readonly LocalizationKey Claim = new LocalizationKey("reward.claim");
        public static readonly LocalizationKey Claimed = new LocalizationKey("reward.claimed");
        public static readonly LocalizationKey Great = new LocalizationKey("great.title");
        public static readonly LocalizationKey GreatBody = new LocalizationKey("great.body");
        public static readonly LocalizationKey Ok = new LocalizationKey("great.ok");

        private static readonly LanguageInfo[] All =
        {
            new LanguageInfo("en", "English"),
            new LanguageInfo("tr", "Türkçe"),
            new LanguageInfo("de", "Deutsch"),
            new LanguageInfo("es", "Español"),
        };

        // One row per key, one column per language, in the order above.
        private static readonly Dictionary<string, string[]> Rows = new Dictionary<string, string[]>
        {
            [Title.Id] = new[] { "Leaderboard", "Sıralama", "Bestenliste", "Clasificación" },
            [Cells.Id] = new[] { "{0:N0} players, {1} cells", "{0:N0} oyuncu, {1} hücre", "{0:N0} Spieler, {1} Zellen", "{0:N0} jugadores, {1} celdas" },
            [Player.Id] = new[] { "Player {0}", "Oyuncu {0}", "Spieler {0}", "Jugador {0}" },
            [Wins.Id] = new[] { "{0} {0:win|wins}", "{0} galibiyet", "{0} {0:Sieg|Siege}", "{0} {0:victoria|victorias}" },
            [Reward.Id] = new[] { "Daily reward", "Günlük ödül", "Tägliche Belohnung", "Premio diario" },
            [RewardBody.Id] = new[] { "Your gift for today", "Bugünkü hediyen", "Dein Geschenk für heute", "Tu regalo de hoy" },
            [Claim.Id] = new[] { "Claim", "Al", "Abholen", "Recoger" },
            [Claimed.Id] = new[] { "See you tomorrow", "Yarın görüşürüz", "Bis morgen", "Hasta mañana" },
            [Great.Id] = new[] { "Great!", "Harika!", "Super!", "¡Genial!" },
            [GreatBody.Id] = new[] { "You now have {0:N0} coins", "Artık {0:N0} altının var", "Du hast jetzt {0:N0} Münzen", "Ahora tienes {0:N0} monedas" },
            [Ok.Id] = new[] { "OK", "Tamam", "OK", "Vale" },
        };

        public IReadOnlyList<LanguageInfo> Languages => All;

        public IReadOnlyDictionary<string, string> Read(string code)
        {
            var column = System.Array.FindIndex(All, language => language.Code == code);
            var texts = new Dictionary<string, string>();

            foreach (var row in Rows)
                texts[row.Key] = row.Value[column];

            return texts;
        }
    }
}
