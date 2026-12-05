using System;
using System.Collections;
using DuckWash.Collection;
using DuckWash.Factory;
using DuckWash.Gameplay;
using UnityEngine;

namespace DuckWash.Save
{
    /// <summary>
    /// Earnings while the app was closed, for at most 8 hours: the showcase income plus what the collector and
    /// washer did (FactoryMath.Simulate). The glass and washer queue are topped up, machine-washed ducks are counted
    /// at once and their coins are offered by the "Sen yokken" panel. A clock set backwards counts as no time away.
    /// </summary>
    public class OfflineEarnings : MonoBehaviour
    {
        const string LastSeenKey = "last_seen";
        public const double MaxHours = 8;

        [SerializeField] CollectionManager collection;
        [SerializeField] WashStation station;
        [SerializeField] MachineUpgrades machines;
        [SerializeField] GlassStorage glass;
        [SerializeField] WasherMachine washer;
        [SerializeField] CollectorMachine collector;
        [SerializeField, Tooltip("Away times shorter than this pay nothing.")] float minimumSeconds = 60f;
        [SerializeField] float saveInterval = 30f;

        float saveTimer;

        /// <summary>Raised once at start when there is something to collect: coins, minutes away, machine-washed ducks.</summary>
        public event Action<int, int, int> Ready;

        /// <summary>Away time that counts: negative (clock moved back) gives 0, more than 8 h gives 8 h.</summary>
        public static double ClampSeconds(double seconds) => Math.Max(0, Math.Min(seconds, MaxHours * 3600));

        IEnumerator Start()
        {
            yield return null; // upgrades (duck value, machine levels) are applied in other Starts
            string saved = PlayerPrefs.GetString(LastSeenKey, "");
            SaveNow();
            if (!long.TryParse(saved, out long ticks)) yield break;

            double seconds = ClampSeconds((DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc)).TotalSeconds);
            if (seconds < minimumSeconds) yield break;

            FactoryResult result = FactoryMath.Simulate(machines.State(glass.Count, washer.QueueCount, station.RewardFor(null)), seconds);
            DuckType classic = Classic();
            for (int i = 0; i < result.glassAdded; i++) glass.TryAdd(classic);
            washer.ApplyOffline(result.queueAdded, classic);
            collector.AddOffline(result.produced, result.glassAdded);
            station.RecordOfflineWashes(result.washed);

            double minutes = seconds / 60;
            double coins = collection.IncomePerMinute * minutes + result.coins;
            if (coins >= 1) Ready?.Invoke((int)Math.Min(coins, int.MaxValue), (int)minutes, result.washed);
        }

        DuckType Classic()
        {
            foreach (DuckType type in station.Types) return type;
            return null;
        }

        void Update()
        {
            saveTimer += Time.unscaledDeltaTime;
            if (saveTimer < saveInterval) return;
            saveTimer = 0f;
            SaveNow();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) SaveNow();
        }

        void OnApplicationQuit() => SaveNow();

        void SaveNow() => PlayerPrefs.SetString(LastSeenKey, DateTime.UtcNow.Ticks.ToString());
    }
}
