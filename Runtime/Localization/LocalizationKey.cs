using System;
using UnityEngine;

namespace PocketKit.Localization
{
    /// <summary>
    /// Names a text, like "menu.play". Put it in components and ScriptableObjects instead of the text itself; the
    /// Inspector shows a searchable list. The part before the first dot is its group.
    /// </summary>
    [Serializable]
    public struct LocalizationKey : IEquatable<LocalizationKey>
    {
        // The editor finds the assets that use a key by this name: do not rename it.
        [SerializeField] private string _localizationKey;

        public LocalizationKey(string id) => _localizationKey = id;

        public string Id => _localizationKey ?? string.Empty;
        public bool IsEmpty => string.IsNullOrEmpty(_localizationKey);

        public bool Equals(LocalizationKey other) => Id == other.Id;
        public override bool Equals(object obj) => obj is LocalizationKey other && Equals(other);
        public override int GetHashCode() => Id.GetHashCode();
        /// <summary>The text, so a key put into $"…" or string.Format reads right. Its name is <see cref="Id"/>.</summary>
        public override string ToString() => LocalizedText.Of(this);

        /// <summary>
        /// The text itself (<see cref="LocalizedText"/>), so a field can become a key while the property on it stays a
        /// string.
        /// </summary>
        public static implicit operator string(LocalizationKey key) => LocalizedText.Of(key);

        public static bool operator ==(LocalizationKey left, LocalizationKey right) => left.Equals(right);
        public static bool operator !=(LocalizationKey left, LocalizationKey right) => !left.Equals(right);
    }
}
