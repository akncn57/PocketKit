using System.Globalization;
using UnityEngine;

namespace PocketKit.TrustedTime.Unity
{
    public sealed class PlayerPrefsTrustedTimeMemory : ITrustedTimeMemory
    {
        public const string DefaultKey = "pocketkit.trusted-time";

        private readonly string _key;

        public PlayerPrefsTrustedTimeMemory(string key = DefaultKey)
        {
            _key = key;
        }

        public long Load() =>
            long.TryParse(PlayerPrefs.GetString(_key, string.Empty), NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
                ? seconds
                : 0L;

        // PlayerPrefs has no long.
        public void Save(long unixSeconds)
        {
            PlayerPrefs.SetString(_key, unixSeconds.ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }
    }
}
