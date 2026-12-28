using System;
using PocketKit.TrustedTime.Unity;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace PocketKit.TrustedTime.DI
{
    public static class TrustedTimeContainerBuilderExtensions
    {
        /// <summary>
        /// Registers the one <see cref="ITrustedClock"/>, asks for the time when the scope starts and again on each return to
        /// the game. Put it in the scope that lives longest (the app scope).
        /// Optional, registered next to it: an <see cref="ITrustedTimeMemory"/> (otherwise PlayerPrefs) and an
        /// <see cref="IServerTime"/> (otherwise the Date header of <paramref name="url"/>).
        /// </summary>
        /// <param name="url">An https address; only its headers are read.</param>
        public static void RegisterTrustedTime(this IContainerBuilder builder, string url, int timeoutSeconds = 5)
        {
            var web = new WebServerTime(url, timeoutSeconds);
            builder.Register(resolver => Create(resolver, web), Lifetime.Singleton).As<ITrustedClock>().AsSelf();
            builder.RegisterEntryPoint(resolver => new TrustedTimeStarter(resolver.Resolve<TrustedClock>(), web), Lifetime.Singleton);
        }

        private static TrustedClock Create(IObjectResolver resolver, WebServerTime web)
        {
            var server = resolver.TryResolve<IServerTime>(out var ownServer) ? ownServer : web;

            var memory = resolver.TryResolve<ITrustedTimeMemory>(out var ownMemory)
                ? ownMemory
                : new PlayerPrefsTrustedTimeMemory();

            return new TrustedClock(server, new SystemDeviceTime(), new UnityElapsedCounter(), memory, Debug.LogException);
        }
    }

    /// <summary>Starts the clock with the scope and ends its question and its hidden object with it.</summary>
    public sealed class TrustedTimeStarter : IInitializable, IDisposable
    {
        private readonly TrustedClock _clock;
        private readonly WebServerTime _web;
        private TrustedTimeApp _app;

        public TrustedTimeStarter(TrustedClock clock, WebServerTime web)
        {
            _clock = clock;
            _web = web;
        }

        public void Initialize()
        {
            _app = TrustedTimeApp.Create(_clock);
            _clock.Verify();
        }

        public void Dispose()
        {
            _web.Dispose();

            if (_app == null)
                return;

            if (Application.isPlaying)
                UnityEngine.Object.Destroy(_app.gameObject);
            else
                UnityEngine.Object.DestroyImmediate(_app.gameObject);
        }
    }
}
