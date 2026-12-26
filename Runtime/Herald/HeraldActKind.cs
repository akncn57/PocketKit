namespace PocketKit.Herald
{
    public enum HeraldActKind
    {
        /// <summary>Something earned: shown on every visit until the act says it is done, no limits.</summary>
        Reward,

        /// <summary>An offer, a reminder or news: limited by the lineup's cooldown, show count and per visit cap.</summary>
        Promo
    }
}
