using System;
using VContainer;

namespace PocketKit.RemoteConfig.DI
{
    public static class RemoteConfigContainerBuilderExtensions
    {
        /// <summary>
        /// Registers the one <see cref="RemoteConfigService"/>, also as <see cref="IRemoteConfig"/>. Put it in the
        /// scope that lives longest (the app scope). Someone has to call <see cref="RemoteConfigService.Open"/> early
        /// and <see cref="RemoteConfigService.Freeze"/> before the first value is read.
        /// </summary>
        public static void RegisterRemoteConfig(
            this IContainerBuilder builder, Func<IObjectResolver, IRemoteConfigSource> source, TimeSpan minAge) =>
            builder.Register(resolver => new RemoteConfigService(source(resolver), minAge), Lifetime.Singleton).As<IRemoteConfig>().AsSelf();
    }
}
