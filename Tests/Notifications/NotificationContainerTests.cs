using System;
using System.Collections.Generic;
using NUnit.Framework;
using PocketKit.Notifications;
using PocketKit.Notifications.DI;
using UnityEngine;
using VContainer;
using Object = UnityEngine.Object;

namespace PocketKit.Tests
{
    public sealed class NotificationContainerTests
    {
        private NotificationRules _rules;

        [SetUp]
        public void SetUp() => _rules = ScriptableObject.CreateInstance<NotificationRules>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_rules);

        [Test]
        public void TheScopesSourcesReachTheCenter()
        {
            using var container = Build(builder => builder.RegisterInstance<INotificationSource>(new Tomorrow()));

            Assert.That(container.Resolve<NotificationCenter>().Plan().Count, Is.EqualTo(1));
            Assert.That(container.Resolve<NotificationCenter>(), Is.SameAs(container.Resolve<NotificationCenter>()));
        }

        [Test]
        public void AScopeWithoutSourcesIsFine()
        {
            using var container = Build(_ => { });

            Assert.That(container.Resolve<NotificationCenter>().Plan(), Is.Empty);
        }

        private IObjectResolver Build(Action<IContainerBuilder> more)
        {
            var builder = new ContainerBuilder();
            builder.RegisterInstance<INotificationApp>(new StillApp());
            builder.RegisterInstance<INotificationMemory>(new InMemoryNotificationMemory());
            builder.RegisterNotifications(_rules, () => new EditorNotificationPhone());
            builder.UseNotificationSources();
            more(builder);
            return builder.Build();
        }

        private sealed class Tomorrow : INotificationSource
        {
            public void Collect(NotificationTimes times, List<NotificationNote> notes) =>
                notes.Add(new NotificationNote("tomorrow", times.OnDay(1), "", ""));
        }

        private sealed class StillApp : INotificationApp
        {
            public event Action Left { add { } remove { } }
            public event Action Returned { add { } remove { } }
        }
    }
}
