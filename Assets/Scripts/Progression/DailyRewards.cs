using System;
using System.Globalization;
using DuckWash.Economy;
using DuckWash.Gameplay;
using UnityEngine;

namespace DuckWash.Progression
{
    /// <summary>
    /// 7-day login calendar. One claim per calendar day; missing a day restarts at day 1; day 7 also sends a
    /// Kral Altın duck. A clock set backwards never allows a second claim.
    /// </summary>
    public class DailyRewards : MonoBehaviour
    {
        const string DayKey = "daily.day", LastKey = "daily.last";
        const string DateFormat = "yyyyMMdd";
        public const int Days = 7;
        static readonly int[] DuckMultipliers = { 5, 8, 12, 16, 22, 30, 45 };

        [SerializeField] WashStation station;
        [SerializeField] Wallet wallet;
        [SerializeField, Tooltip("Queued as a bonus on day 7.")] DuckType day7Duck;

        int savedDay;
        DateTime? lastClaim;

        public event Action Changed;

        /// <summary>0-based day that the next claim pays (0 after a missed day).</summary>
        public int CurrentDay
        {
            get
            {
                if (lastClaim == null) return 0;
                double gap = (Today - lastClaim.Value).TotalDays;
                return gap <= 1 ? savedDay % Days : 0;
            }
        }

        public bool CanClaim => lastClaim == null || Today > lastClaim.Value;

        public int RewardFor(int day) => Mathf.Max(1, station.RewardFor(null)) * DuckMultipliers[Mathf.Clamp(day, 0, Days - 1)];

        static DateTime Today => DateTime.Now.Date;

        void Awake()
        {
            savedDay = Mathf.Clamp(PlayerPrefs.GetInt(DayKey, 0), 0, Days - 1);
            if (DateTime.TryParseExact(PlayerPrefs.GetString(LastKey, ""), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime last))
                lastClaim = last;
        }

        /// <summary>Pays today's reward (× multiplier, e.g. 2 after an ad) and advances the streak.</summary>
        public bool Claim(int multiplier)
        {
            if (!CanClaim) return false;
            int day = CurrentDay;
            wallet.Add(RewardFor(day) * Mathf.Max(1, multiplier));
            if (day == Days - 1 && day7Duck != null) station.QueueNext(day7Duck);

            savedDay = (day + 1) % Days;
            lastClaim = Today;
            PlayerPrefs.SetInt(DayKey, savedDay);
            PlayerPrefs.SetString(LastKey, Today.ToString(DateFormat, CultureInfo.InvariantCulture));
            Changed?.Invoke();
            return true;
        }
    }
}
