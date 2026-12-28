using UnityEngine;
using VContainer;

namespace PocketKit.RedDots.DI
{
    public static class RedDotContainerBuilderExtensions
    {
        /// <summary>
        /// Registers the one <see cref="RedDotBoard"/>. Put it in the scope that lives longest (the app scope), so a
        /// dot keeps its reasons across scenes; child scopes resolve it from there.
        /// </summary>
        public static void RegisterRedDots(this IContainerBuilder builder)
        {
            // Built by hand: under high managed stripping a constructor that only reflection calls is removed.
            builder.Register(_ => new RedDotBoard(), Lifetime.Singleton);
        }

        /// <summary>
        /// When this scope is built, binds every <see cref="RedDot"/> in the loaded scenes (inactive ones too) that is not
        /// bound yet. Dots made later (list rows) call <see cref="RedDot.Bind(RedDotBoard)"/> themselves.
        /// </summary>
        public static void BindRedDots(this IContainerBuilder builder)
        {
            builder.RegisterBuildCallback(resolver =>
            {
                var board = resolver.Resolve<RedDotBoard>();
#if UNITY_6000_7_OR_NEWER
                var dots = Object.FindObjectsByType<RedDot>(FindObjectsInactive.Include);
#else
                var dots = Object.FindObjectsByType<RedDot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#endif

                foreach (var dot in dots)
                {
                    if (!dot.IsBound)
                        dot.Bind(board);
                }
            });
        }
    }
}
