using UnityEngine.UI;
using VContainer;

namespace PocketKit.Buttons.DI
{
    public static class ButtonContainerBuilderExtensions
    {
        /// <summary>Registers the one <see cref="ButtonFactory"/>.</summary>
        /// <param name="prefab">What buttons look like unless one asks for another. Null: a plain box.</param>
        public static void RegisterButtons(this IContainerBuilder builder, Button prefab = null)
        {
            builder.Register(_ => new ButtonFactory(prefab), Lifetime.Singleton);
        }
    }
}
