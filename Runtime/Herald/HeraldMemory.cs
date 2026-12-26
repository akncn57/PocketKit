using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketKit.Herald
{
    /// <summary>What Herald remembers between launches: how many visits there were and when each promo was shown.</summary>
    [Serializable]
    public sealed class HeraldState
    {
        public int Visits;
        public List<HeraldActRecord> Acts = new List<HeraldActRecord>();

        public HeraldActRecord Find(string id)
        {
            foreach (var record in Acts)
            {
                if (record.Id == id)
                    return record;
            }

            return null;
        }

        public HeraldActRecord FindOrAdd(string id)
        {
            var record = Find(id);

            if (record == null)
            {
                record = new HeraldActRecord { Id = id };
                Acts.Add(record);
            }

            return record;
        }
    }

    [Serializable]
    public sealed class HeraldActRecord
    {
        public string Id;
        public int Shows;

        // DateTime does not serialize with JsonUtility, so the last show is kept as UTC ticks; 0 means never.
        public long LastShownTicks;
    }

    /// <summary>Where <see cref="HeraldState"/> is saved. The game may write its own to use its save system.</summary>
    public interface IHeraldMemory
    {
        HeraldState Load();
        void Save(HeraldState state);
    }

    /// <summary>Keeps the state only while the app runs. For tests and for games that do not want it saved.</summary>
    public sealed class InMemoryHeraldMemory : IHeraldMemory
    {
        private string _json;

        public HeraldState Load() => string.IsNullOrEmpty(_json) ? new HeraldState() : JsonUtility.FromJson<HeraldState>(_json);

        public void Save(HeraldState state) => _json = JsonUtility.ToJson(state);
    }

    /// <summary>Saves the state as JSON in PlayerPrefs. Works in any project without more setup.</summary>
    public sealed class PlayerPrefsHeraldMemory : IHeraldMemory
    {
        public const string DefaultKey = "herald";

        private readonly string _key;

        public PlayerPrefsHeraldMemory(string key = DefaultKey)
        {
            _key = key;
        }

        public HeraldState Load()
        {
            var json = PlayerPrefs.GetString(_key, string.Empty);

            if (string.IsNullOrEmpty(json))
                return new HeraldState();

            // A broken save only loses the promo history, never the game.
            try
            {
                return JsonUtility.FromJson<HeraldState>(json) ?? new HeraldState();
            }
            catch (ArgumentException)
            {
                return new HeraldState();
            }
        }

        public void Save(HeraldState state)
        {
            PlayerPrefs.SetString(_key, JsonUtility.ToJson(state));
            PlayerPrefs.Save();
        }
    }
}
