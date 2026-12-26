using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketKit.Herald
{
    /// <summary>
    /// The order and the rules of everything that opens by itself, in one place. The list order is the show order;
    /// drag entries to change it.
    /// </summary>
    [CreateAssetMenu(fileName = "HeraldLineup", menuName = "Herald/Lineup")]
    public sealed class HeraldLineup : ScriptableObject
    {
        [Tooltip("Acts in the order they are shown. An act whose id is missing here is shown after these, as a promo " +
                 "without limits, with a warning.")]
        [SerializeField] private List<HeraldLineupEntry> _entries = new List<HeraldLineupEntry>();

        [Tooltip("At most this many promos on one visit. Rewards do not count.")]
        [Min(0)]
        [SerializeField] private int _maxPromosPerVisit = 1;

        [Tooltip("Promos start on this visit. 2 keeps the very first launch free of them.")]
        [Min(1)]
        [SerializeField] private int _firstPromoVisit = 2;

        [Tooltip("Seconds an act may take to say whether it is ready. Past this it is skipped for the visit.")]
        [Min(0.1f)]
        [SerializeField] private float _checkTimeout = 3f;

        [Tooltip("Seconds between one act closing and the next opening.")]
        [Min(0f)]
        [SerializeField] private float _gap = 0.3f;

        public IReadOnlyList<HeraldLineupEntry> Entries => _entries;
        public int MaxPromosPerVisit => _maxPromosPerVisit;
        public int FirstPromoVisit => _firstPromoVisit;
        public float CheckTimeout => _checkTimeout;
        public float Gap => _gap;

        /// <summary>The entry's place in the list, or -1.</summary>
        public int IndexOf(string id)
        {
            for (var i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Id == id)
                    return i;
            }

            return -1;
        }

        public HeraldLineupEntry Find(string id)
        {
            var index = IndexOf(id);
            return index < 0 ? null : _entries[index];
        }

        /// <summary>Builds a lineup in code, for tests and for projects that do not want an asset.</summary>
        public static HeraldLineup Create(IEnumerable<HeraldLineupEntry> entries, int maxPromosPerVisit = 1,
            int firstPromoVisit = 2, float checkTimeout = 3f, float gap = 0.3f)
        {
            var lineup = CreateInstance<HeraldLineup>();
            lineup._entries = new List<HeraldLineupEntry>(entries);
            lineup._maxPromosPerVisit = maxPromosPerVisit;
            lineup._firstPromoVisit = firstPromoVisit;
            lineup._checkTimeout = checkTimeout;
            lineup._gap = gap;
            return lineup;
        }
    }

    [Serializable]
    public sealed class HeraldLineupEntry
    {
        [Tooltip("The act's IHeraldAct.Id.")]
        [SerializeField] private string _id;

        [SerializeField] private HeraldActKind _kind = HeraldActKind.Promo;

        [Tooltip("Off: the act never opens by itself.")]
        [SerializeField] private bool _enabled = true;

        [Tooltip("Promo only. Hours before it may show again; 0 means it may show on every visit.")]
        [Min(0f)]
        [SerializeField] private float _cooldownHours;

        [Tooltip("Promo only. Shows in total; 0 means no limit.")]
        [Min(0)]
        [SerializeField] private int _maxShows;

        public string Id => _id;
        public HeraldActKind Kind => _kind;
        public bool Enabled => _enabled;
        public float CooldownHours => _cooldownHours;
        public int MaxShows => _maxShows;

        public HeraldLineupEntry()
        {
        }

        public HeraldLineupEntry(string id, HeraldActKind kind, float cooldownHours = 0f, int maxShows = 0,
            bool enabled = true)
        {
            _id = id;
            _kind = kind;
            _cooldownHours = cooldownHours;
            _maxShows = maxShows;
            _enabled = enabled;
        }
    }
}
