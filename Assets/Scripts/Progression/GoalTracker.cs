using System;
using System.Collections.Generic;
using DuckWash.Economy;
using DuckWash.Factory;
using DuckWash.Gameplay;
using UnityEngine;

namespace DuckWash.Progression
{
    /// <summary>
    /// The 1,000,000 duck goal. Counts every washed duck (station.DucksCleaned, hand and machine), pays each milestone once
    /// (coins plus a rare toy put at the front of the glass) and raises <see cref="GoalReached"/> once at 1,000,000.
    /// Keeps the ending's stats: ducks by hand, by machine, play time and coins earned.
    /// Saved as "milestone.&lt;n&gt;", "goal_reached" and "stats.*".
    /// </summary>
    public class GoalTracker : MonoBehaviour
    {
        public const long Target = 1_000_000;
        public static readonly long[] Milestones = { 10_000, 100_000, 250_000, 500_000, 750_000 };

        public const string GoalReachedKey = "goal_reached";
        public const string MilestoneKeyPrefix = "milestone.";
        public const string HandKey = "stats.hand", MachineKey = "stats.machine", PlayTimeKey = "stats.playtime", CoinsKey = "stats.coins";

        /// <summary>Every key this tracker writes (for GameSave.DeleteSave).</summary>
        public static IEnumerable<string> Keys
        {
            get
            {
                yield return GoalReachedKey;
                yield return HandKey;
                yield return MachineKey;
                yield return PlayTimeKey;
                yield return CoinsKey;
                foreach (long milestone in Milestones) yield return MilestoneKeyPrefix + milestone;
            }
        }

        [SerializeField] WashStation station;
        [SerializeField] Wallet wallet;
        [SerializeField] GlassStorage glass;
        [SerializeField, Tooltip("Milestone coins = this × the hand reward × (milestone index + 1).")] int rewardFactor = 10;
        [SerializeField] float saveInterval = 10f;

        float saveTimer;

        public long Total => station.DucksCleaned;
        public bool Reached { get; private set; }
        public long HandWashed { get; private set; }
        public long MachineWashed { get; private set; }
        public double PlayTimeSeconds { get; private set; }
        public long CoinsEarned { get; private set; }

        /// <summary>Raised when a milestone pays: the milestone and the coins it paid.</summary>
        public event Action<long, int> MilestoneReached;

        public event Action GoalReached;

        void Awake()
        {
            Reached = PlayerPrefs.GetInt(GoalReachedKey, 0) == 1;
            HandWashed = ReadLong(HandKey);
            MachineWashed = ReadLong(MachineKey);
            CoinsEarned = ReadLong(CoinsKey);
            PlayTimeSeconds = double.TryParse(PlayerPrefs.GetString(PlayTimeKey, "0"), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out double seconds) ? Math.Max(0, seconds) : 0;
        }

        void OnEnable()
        {
            station.Washed += OnWashed;
            station.OfflineWashed += OnOfflineWashed;
            wallet.Earned += OnEarned;
        }

        void OnDisable()
        {
            station.Washed -= OnWashed;
            station.OfflineWashed -= OnOfflineWashed;
            wallet.Earned -= OnEarned;
        }

        /// <summary>The next milestone not yet paid, or the target itself.</summary>
        public long NextMilestone
        {
            get
            {
                foreach (long milestone in Milestones)
                    if (!Paid(milestone)) return milestone;
                return Target;
            }
        }

        public static bool Paid(long milestone) => PlayerPrefs.GetInt(MilestoneKeyPrefix + milestone, 0) == 1;

        void OnWashed(DuckType type, int coins, bool byMachine)
        {
            if (byMachine) MachineWashed++;
            else HandWashed++;
            Check();
        }

        void OnOfflineWashed(int count)
        {
            MachineWashed += count;
            Check();
        }

        void OnEarned(int amount) => CoinsEarned += amount;

        /// <summary>Pays every milestone the total has passed and fires the goal once.</summary>
        void Check()
        {
            for (int i = 0; i < Milestones.Length; i++)
            {
                long milestone = Milestones[i];
                if (Total < milestone || Paid(milestone)) continue;
                PlayerPrefs.SetInt(MilestoneKeyPrefix + milestone, 1);
                int coins = rewardFactor * Mathf.Max(1, station.RewardFor(null)) * (i + 1);
                wallet.Add(coins);
                DuckType toy = RandomToy();
                if (toy != null) glass.AddFront(toy);
                MilestoneReached?.Invoke(milestone, coins);
            }

            if (!Reached && Total >= Target)
            {
                Reached = true;
                PlayerPrefs.SetInt(GoalReachedKey, 1);
                SaveStats();
                GoalReached?.Invoke();
            }
        }

        DuckType RandomToy()
        {
            var toys = new List<DuckType>();
            foreach (DuckType type in station.Types)
                if (type.Model != null && !type.IsSecret && !type.IsBoss) toys.Add(type);
            return toys.Count > 0 ? toys[UnityEngine.Random.Range(0, toys.Count)] : null;
        }

        void Update()
        {
            PlayTimeSeconds += Time.unscaledDeltaTime;
            saveTimer += Time.unscaledDeltaTime;
            if (saveTimer < saveInterval) return;
            saveTimer = 0f;
            SaveStats();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) SaveStats();
        }

        void OnApplicationQuit() => SaveStats();

        void SaveStats()
        {
            PlayerPrefs.SetString(HandKey, HandWashed.ToString());
            PlayerPrefs.SetString(MachineKey, MachineWashed.ToString());
            PlayerPrefs.SetString(CoinsKey, CoinsEarned.ToString());
            PlayerPrefs.SetString(PlayTimeKey, PlayTimeSeconds.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture));
        }

        static long ReadLong(string key) => long.TryParse(PlayerPrefs.GetString(key, "0"), out long value) ? Math.Max(0, value) : 0;
    }
}
