using System;
using VContainer;

namespace PocketKit.Analytics.DI
{
    public static class AnalyticsContainerBuilderExtensions
    {
        /// <summary>
        /// Registers the one <see cref="AnalyticsService"/> as <see cref="IAnalytics"/>. Put it in the scope that lives
        /// longest (the app scope). The sender starts as the service is first asked for, so ask for it early.
        /// </summary>
        public static void RegisterAnalytics(this IContainerBuilder builder, Func<IObjectResolver, IAnalyticsSender> sender) =>
            builder.Register(resolver => new AnalyticsService(sender(resolver)), Lifetime.Singleton).As<IAnalytics>();
    }
}
