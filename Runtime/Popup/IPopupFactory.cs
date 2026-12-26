using UnityEngine;

namespace PocketKit.Popup
{
    /// <summary>
    /// Spawns popup prefabs for <see cref="PopupSystem"/>. Swap it to spawn through a DI container
    /// (<c>PocketKit.Popup.DI</c> does this for VContainer, so popups get <c>[Inject]</c>).
    /// </summary>
    public interface IPopupFactory
    {
        GameObject Spawn(GameObject prefab, Transform parent);
    }

    /// <summary>Plain <see cref="Object.Instantiate(Object, Transform)"/>; the default.</summary>
    public sealed class InstantiatePopupFactory : IPopupFactory
    {
        public static readonly InstantiatePopupFactory Instance = new InstantiatePopupFactory();

        public GameObject Spawn(GameObject prefab, Transform parent) => Object.Instantiate(prefab, parent);
    }
}
