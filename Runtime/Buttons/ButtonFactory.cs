using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketKit.Buttons
{
    /// <summary>
    /// Makes buttons in code: <c>factory.Create(parent).Text("Play").OnClick(StartGame).Build()</c>. With a prefab every
    /// button is a copy of it and keeps its design; without one it is a plain box with a text.
    /// </summary>
    public sealed class ButtonFactory
    {
        private readonly Button _prefab;

        /// <param name="prefab">What buttons look like unless one asks for another. Null: a plain box.</param>
        public ButtonFactory(Button prefab = null)
        {
            _prefab = prefab;
        }

        /// <summary>
        /// Raised for a click on any button made here, before the button's own listeners. Hook the click sound or
        /// analytics here, once.
        /// </summary>
        public event Action<PocketButton> Clicked;

        /// <summary>Starts a button. Nothing is made until <see cref="ButtonBuilder.Build"/>.</summary>
        public ButtonBuilder Create(Transform parent)
        {
            if (parent == null)
                throw new ArgumentNullException(nameof(parent));

            return new ButtonBuilder(parent, _prefab, button => Clicked?.Invoke(button));
        }
    }
}
