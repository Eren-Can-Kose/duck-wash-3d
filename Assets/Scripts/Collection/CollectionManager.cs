using System;
using System.Collections.Generic;
using DuckWash.Cleaning;
using DuckWash.Economy;
using DuckWash.Gameplay;
using UnityEngine;

namespace DuckWash.Collection
{
    /// <summary>
    /// The duck collection: how many of each type were washed, mastery levels, the showcase's passive income
    /// and the conditions that bring secret ducks. Persisted by GameSave.
    /// </summary>
    public class CollectionManager : MonoBehaviour
    {
        /// <summary>Washes needed for mastery levels 1..4.</summary>
        public static readonly int[] MasteryThresholds = { 5, 15, 40, 100 };
        const int ShadowStreak = 3;
        const int NightStartHour = 0, NightEndHour = 6;

        [SerializeField] WashStation station;
        [SerializeField] Wallet wallet;
        [SerializeField, Tooltip("Arrives after washing between 00:00 and 05:59.")] DuckType nightDuck;
        [SerializeField, Tooltip("Arrives after 3 perfect washes in a row.")] DuckType shadowDuck;
        [SerializeField, Tooltip("Arrives once every non-secret type is discovered.")] DuckType rainbowDuck;
        [SerializeField, Tooltip("Showcase income is paid in chunks this often while playing.")] float payInterval = 10f;

        readonly Dictionary<DuckType, int> counts = new Dictionary<DuckType, int>();
        readonly HashSet<DuckType> queuedSecrets = new HashSet<DuckType>();
        float pendingIncome;
        float payTimer;
        bool lastWashPerfect;

        public event Action Changed;

        /// <summary>Paid showcase income, for the HUD.</summary>
        public event Action<int> IncomePaid;

        public IEnumerable<DuckType> Types => station.Types;
        public int PerfectStreak { get; private set; }

        public int Count(DuckType type) => counts.TryGetValue(type, out int count) ? count : 0;
        public bool IsDiscovered(DuckType type) => Count(type) > 0;

        public int Mastery(DuckType type)
        {
            int count = Count(type), level = 0;
            while (level < MasteryThresholds.Length && count >= MasteryThresholds[level]) level++;
            return level;
        }

        /// <summary>Washes needed for the next mastery level, or -1 at max.</summary>
        public int NextMasteryAt(DuckType type)
        {
            int level = Mastery(type);
            return level < MasteryThresholds.Length ? MasteryThresholds[level] : -1;
        }

        /// <summary>Coins per minute one discovered type adds to the showcase (scales with Duck Value).</summary>
        public float IncomeOf(DuckType type) =>
            IsDiscovered(type) ? type.IncomePerMinute * (1 + Mastery(type)) * station.CoinsPerDuck / 10f : 0f;

        public float IncomePerMinute
        {
            get
            {
                float total = 0f;
                foreach (DuckType type in station.Types) total += IncomeOf(type);
                return total;
            }
        }

        public int DiscoveredCount
        {
            get
            {
                int total = 0;
                foreach (DuckType type in station.Types) if (IsDiscovered(type)) total++;
                return total;
            }
        }

        public int TotalTypes
        {
            get
            {
                int total = 0;
                foreach (DuckType _ in station.Types) total++;
                return total;
            }
        }

        void OnEnable()
        {
            station.Washed += OnWashed;
            station.OfflineWashed += OnOfflineWashed;
            station.PerfectWash += OnPerfectWash;
        }

        void OnDisable()
        {
            station.Washed -= OnWashed;
            station.OfflineWashed -= OnOfflineWashed;
            station.PerfectWash -= OnPerfectWash;
        }

        /// <summary>Restores saved counts and the perfect streak.</summary>
        public void Load(Func<DuckType, int> count, int perfectStreak)
        {
            counts.Clear();
            foreach (DuckType type in station.Types)
            {
                int value = Mathf.Max(0, count(type));
                if (value > 0) counts[type] = value;
                if (value > 0 && type.IsSecret) station.MakeSecretRollable(type);
            }
            PerfectStreak = Mathf.Max(0, perfectStreak);
            Changed?.Invoke();
        }

        void Update()
        {
            pendingIncome += IncomePerMinute / 60f * Time.deltaTime;
            payTimer += Time.deltaTime;
            if (payTimer < payInterval) return;
            payTimer = 0f;
            int coins = Mathf.FloorToInt(pendingIncome);
            if (coins <= 0) return;
            pendingIncome -= coins;
            wallet.Add(coins);
            IncomePaid?.Invoke(coins);
        }

        void OnPerfectWash(int bonus) => lastWashPerfect = true;

        void OnOfflineWashed(int count)
        {
            foreach (DuckType classic in station.Types)
            {
                counts[classic] = Count(classic) + count;
                break;
            }
            Changed?.Invoke();
        }

        void OnWashed(DuckType type, int coins, bool byMachine)
        {
            counts[type] = Count(type) + 1;
            if (type.IsSecret)
            {
                queuedSecrets.Remove(type);
                station.MakeSecretRollable(type);
            }

            if (!byMachine)
            {
                PerfectStreak = lastWashPerfect ? PerfectStreak + 1 : 0;
                lastWashPerfect = false;
            }
            CheckSecrets();
            Changed?.Invoke();
        }

        void CheckSecrets()
        {
            int hour = DateTime.Now.Hour;
            if (hour >= NightStartHour && hour < NightEndHour) TryQueue(nightDuck);
            if (PerfectStreak >= ShadowStreak) TryQueue(shadowDuck);

            bool allFound = true;
            foreach (DuckType type in station.Types)
                if (type != rainbowDuck && !IsDiscovered(type)) allFound = false;
            if (allFound) TryQueue(rainbowDuck);
        }

        void TryQueue(DuckType secret)
        {
            if (secret == null || IsDiscovered(secret) || queuedSecrets.Contains(secret)) return;
            queuedSecrets.Add(secret);
            station.QueueNext(secret);
        }
    }
}
