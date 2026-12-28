using System;
using System.Collections.Generic;
using VContainer;
using VContainer.Unity;

namespace PocketKit.Notifications.DI
{
    public static class NotificationContainerBuilderExtensions
    {
        /// <summary>
        /// Registers the one <see cref="NotificationCenter"/>. Put it in the scope that lives longest (the app scope).
        /// <see cref="INotificationMemory"/> and <see cref="INotificationClock"/> may be registered too.
        /// </summary>
        public static void RegisterNotifications(this IContainerBuilder builder, NotificationRules rules, Func<INotificationPhone> phone)
        {
            builder.Register(_ => phone(), Lifetime.Singleton).As<INotificationPhone>();
            builder.Register(resolver => new NotificationCenter(
                rules, resolver.Resolve<INotificationPhone>(), Optional<INotificationApp>(resolver) ?? UnityNotificationApp.Create(),
                Optional<INotificationMemory>(resolver), Optional<INotificationClock>(resolver)), Lifetime.Singleton);
        }

        /// <summary>
        /// Adds this scope's <see cref="INotificationSource"/>s to the center while the scope lives. Call it in every scene the
        /// player can leave the game in.
        /// </summary>
        public static void UseNotificationSources(this IContainerBuilder builder) =>
            builder.RegisterEntryPoint(resolver => new NotificationSources(
                resolver.Resolve<NotificationCenter>(), Optional<IEnumerable<INotificationSource>>(resolver)), Lifetime.Singleton);

        private static T Optional<T>(IObjectResolver resolver) where T : class =>
            resolver.TryResolve(typeof(T), out var found) ? (T)found : null;
    }

    /// <summary>The sources of one scope, on the center from the scope's start to its end.</summary>
    public sealed class NotificationSources : IInitializable, IDisposable
    {
        private readonly NotificationCenter _center;
        private readonly IEnumerable<INotificationSource> _sources;
        private readonly List<IDisposable> _handles = new List<IDisposable>();

        public NotificationSources(NotificationCenter center, IEnumerable<INotificationSource> sources)
        {
            _center = center;
            _sources = sources ?? Array.Empty<INotificationSource>();
        }

        public void Initialize()
        {
            foreach (var source in _sources)
                _handles.Add(_center.Add(source));
        }

        public void Dispose()
        {
            foreach (var handle in _handles)
                handle.Dispose();

            _handles.Clear();
        }
    }
}
