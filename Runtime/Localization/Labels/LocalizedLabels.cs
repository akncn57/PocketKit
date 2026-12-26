using System.Collections.Generic;
using UnityEngine;

namespace PocketKit.Localization.Labels
{
    /// <summary>
    /// Every label on the screen. Static, because labels sit on prefabs and scenes that no container builds; the game
    /// says once which <see cref="ILocalization"/> they read (RegisterLocalization does it).
    /// </summary>
    public static class LocalizedLabels
    {
        private static readonly List<LocalizedLabel> Shown = new List<LocalizedLabel>();
        private static ILocalization _localization;

        /// <param name="localization">Null to let go of the last one; labels then keep the text they have.</param>
        public static void Use(ILocalization localization)
        {
            if (_localization != null)
                _localization.Changed -= WriteAll;

            _localization = localization;

            if (_localization == null)
                return;

            _localization.Changed += WriteAll;
            WriteAll();
        }

        internal static void Add(LocalizedLabel label)
        {
            Shown.Add(label);
            Write(label);
        }

        internal static void Remove(LocalizedLabel label) => Shown.Remove(label);

        internal static void Write(LocalizedLabel label)
        {
            if (_localization != null)
                label.Show(_localization);
        }

        private static void WriteAll()
        {
            for (var i = Shown.Count - 1; i >= 0; i--)
                Shown[i].Show(_localization);
        }

        // Statics outlive play mode when the editor does not reload the domain.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear()
        {
            Use(null);
            Shown.Clear();
        }
    }
}
