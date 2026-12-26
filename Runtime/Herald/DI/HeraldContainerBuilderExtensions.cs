using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using VContainer;
using VContainer.Unity;

namespace PocketKit.Herald.DI
{
    public static class HeraldContainerBuilderExtensions
    {
        /// <summary>
        /// Registers a <see cref="HeraldQueue"/> for this scope and begins a visit when the scope starts. The scope
        /// disposes the queue when it goes.
        /// The scope also registers its <see cref="IHeraldStage"/> and its acts (<c>.As&lt;IHeraldAct&gt;()</c>), in any
        /// order. Optional: an <see cref="IHeraldMemory"/> (otherwise PlayerPrefs) and an <see cref="IHeraldClock"/>.
        /// </summary>
        /// <param name="beginOnStart">False to call <see cref="HeraldQueue.BeginVisit"/> yourself.</param>
        public static void RegisterHerald(this IContainerBuilder builder, HeraldLineup lineup, bool beginOnStart = true)
        {
            if (lineup == null)
                throw new ArgumentNullException(nameof(lineup));

            builder.Register(resolver => Create(resolver, lineup), Lifetime.Singleton);

            if (beginOnStart)
                builder.RegisterEntryPoint<HeraldEntryPoint>();
        }

        private static HeraldQueue Create(IObjectResolver resolver, HeraldLineup lineup)
        {
            // VContainer has no empty collection: with no act registered the list is simply empty.
            var acts = resolver.TryResolve<IEnumerable<IHeraldAct>>(out var registered)
                ? registered
                : Array.Empty<IHeraldAct>();

            var memory = resolver.TryResolve<IHeraldMemory>(out var savedMemory)
                ? savedMemory
                : new PlayerPrefsHeraldMemory();

            resolver.TryResolve<IHeraldClock>(out var clock);
            return new HeraldQueue(lineup, acts, resolver.Resolve<IHeraldStage>(), memory, clock);
        }
    }

    /// <summary>Begins the visit when the scope starts.</summary>
    public sealed class HeraldEntryPoint : IStartable
    {
        private readonly HeraldQueue _queue;

        // VContainer calls it through reflection only; without this, high managed stripping removes it.
        [Preserve]
        public HeraldEntryPoint(HeraldQueue queue)
        {
            _queue = queue;
        }

        public void Start() => _queue.BeginVisit();
    }
}
