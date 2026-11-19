using System;
using System.Collections;
using DuckWash.Collection;
using DuckWash.Gameplay;
using UnityEngine;

namespace DuckWash.Save
{
    /// <summary>
    /// Earnings while the app was closed: the showcase income plus what the Mini Robot would have washed,
    /// for at most 8 hours. The last-seen time is saved regularly and when the app pauses or quits.
    /// A clock set backwards simply counts as no time away.
    /// </summary>
    public class OfflineEarnings : MonoBehaviour
    {
        const string LastSeenKey = "last_seen";
        public const double MaxHours = 8;

        [SerializeField] CollectionManager collection;
        [SerializeField] MiniRobot robot;
        [SerializeField] WashStation station;
        [SerializeField, Tooltip("Away times shorter than this pay nothing.")] float minimumSeconds = 60f;
        [SerializeField] float saveInterval = 30f;

        float saveTimer;

        /// <summary>Raised once at start when there is something to collect: coins, minutes away, robot ducks.</summary>
        public event Action<int, int, int> Ready;

        IEnumerator Start()
        {
            yield return null; // upgrades (duck value, robot speed) are applied in other Starts
            string saved = PlayerPrefs.GetString(LastSeenKey, "");
            SaveNow();
            if (!long.TryParse(saved, out long ticks)) yield break;

            double seconds = (DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc)).TotalSeconds;
            seconds = Math.Max(0, Math.Min(seconds, MaxHours * 3600));
            if (seconds < minimumSeconds) yield break;

            double minutes = seconds / 60;
            int robotDucks = (int)(robot.DucksPerMinute * minutes);
            double coins = collection.IncomePerMinute * minutes + robotDucks * station.RewardFor(null);
            if (coins >= 1) Ready?.Invoke((int)coins, (int)minutes, robotDucks);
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
