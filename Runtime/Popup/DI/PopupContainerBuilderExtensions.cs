using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace PocketKit.Popup.DI
{
    public static class PopupContainerBuilderExtensions
    {
        /// <summary>
        /// Registers the scene's <see cref="PopupSystem"/> and makes it spawn popups through this scope,
        /// so popups (and their children) get <c>[Inject]</c>.
        /// </summary>
        /// <param name="popupSystem">The instance to use; null finds it in the scope's hierarchy.</param>
        public static void RegisterPopupSystem(this IContainerBuilder builder, PopupSystem popupSystem = null)
        {
            if (popupSystem == null)
                builder.RegisterComponentInHierarchy<PopupSystem>();
            else
                builder.RegisterComponent(popupSystem);

            builder.RegisterBuildCallback(resolver =>
                resolver.Resolve<PopupSystem>().SetFactory(new ResolverPopupFactory(resolver)));
        }
    }

    /// <summary>Spawns popups with <see cref="IObjectResolver"/>, so they get injected.</summary>
    public sealed class ResolverPopupFactory : IPopupFactory
    {
        private readonly IObjectResolver _resolver;

        public ResolverPopupFactory(IObjectResolver resolver)
        {
            _resolver = resolver;
        }

        public GameObject Spawn(GameObject prefab, Transform parent) => _resolver.Instantiate(prefab, parent);
    }
}
