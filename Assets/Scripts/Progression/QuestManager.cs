using System;
using System.Collections.Generic;
using System.Globalization;
using DuckWash.Cleaning;
using DuckWash.Economy;
using DuckWash.Gameplay;
using UnityEngine;

namespace DuckWash.Progression
{
    public enum QuestGoal { WashDucks, WashRare, BeatBoss, Perfect, UseFoam, EarnCoins }

    /// <summary>One quest: what to do, how many, and its reward in "ducks worth" of coins.</summary>
    [Serializable]
    public struct Quest
    {
        public QuestGoal Goal;
        public int Target;
        public int RewardDucks;
        public bool Weekly;

        public string Description => Goal switch
        {
            QuestGoal.WashDucks => $"{Target} ördek yıka",
            QuestGoal.WashRare => $"{Target} nadir ördek yıka",
            QuestGoal.BeatBoss => Target == 1 ? "Bir boss ördeği temizle" : $"{Target} boss ördek temizle",
            QuestGoal.Perfect => $"{Target} kusursuz yıkama yap",
            QuestGoal.UseFoam => $"{Target} kez Köpürt! kullan",
            QuestGoal.EarnCoins => $"{Target:N0} altın kazan",
            _ => "",
        };
    }

    /// <summary>
    /// 3 daily quests and 2 weekly quests. The set is picked from the date (same quests all day / all week),
    /// so only progress and claimed flags are saved. A new day or week starts fresh.
    /// </summary>
    public class QuestManager : MonoBehaviour
    {
        const string DayKey = "quest.day", WeekKey = "quest.week", StateKey = "quest.state";
        const int DailyCount = 3;

        static readonly Quest[] DailyPool =
        {
            new Quest { Goal = QuestGoal.WashDucks, Target = 20, RewardDucks = 15 },
            new Quest { Goal = QuestGoal.WashDucks, Target = 35, RewardDucks = 25 },
            new Quest { Goal = QuestGoal.WashRare, Target = 2, RewardDucks = 20 },
            new Quest { Goal = QuestGoal.BeatBoss, Target = 1, RewardDucks = 15 },
            new Quest { Goal = QuestGoal.Perfect, Target = 3, RewardDucks = 15 },
            new Quest { Goal = QuestGoal.UseFoam, Target = 2, RewardDucks = 12 },
            new Quest { Goal = QuestGoal.EarnCoins, Target = 0, RewardDucks = 15 }, // target = 40 ducks worth, set at runtime
        };

        static readonly Quest[] WeeklyQuests =
        {
            new Quest { Goal = QuestGoal.WashDucks, Target = 150, RewardDucks = 120, Weekly = true },
            new Quest { Goal = QuestGoal.BeatBoss, Target = 8, RewardDucks = 100, Weekly = true },
        };

        [SerializeField] WashStation station;
        [SerializeField] Wallet wallet;
        [SerializeField] FoamAbility foam;

        readonly List<Quest> quests = new List<Quest>();
        int[] progress;
        bool[] claimed;
        int lastCoins;
        string dayId, weekId;

        public IReadOnlyList<Quest> Quests => quests;
        public event Action Changed;

        public int Progress(int index) => progress[index];
        public bool IsClaimed(int index) => claimed[index];
        public bool IsDone(int index) => progress[index] >= quests[index].Target;
        public int Reward(int index) => Mathf.Max(1, station.RewardFor(null)) * quests[index].RewardDucks;

        public bool HasClaimable
        {
            get
            {
                for (int i = 0; i < quests.Count; i++) if (IsDone(i) && !claimed[i]) return true;
                return false;
            }
        }

        void Awake()
        {
            DateTime today = DateTime.Now.Date;
            dayId = today.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            weekId = $"{today.Year}-{CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(today, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday)}";

            var random = new System.Random(today.Year * 1000 + today.DayOfYear);
            var pool = new List<Quest>(DailyPool);
            for (int i = 0; i < DailyCount && pool.Count > 0; i++)
            {
                int pick = random.Next(pool.Count);
                Quest chosen = pool[pick];
                quests.Add(chosen);
                // Avoid rolling two quests of the same goal type (e.g. 20 & 35 ducks) on the same day.
                pool.RemoveAll(q => q.Goal == chosen.Goal);
            }
            quests.AddRange(WeeklyQuests);
            progress = new int[quests.Count];
            claimed = new bool[quests.Count];

            LoadState();
        }

        void Start()
        {
            // Earn-coins targets follow the current duck value, fixed once per day.
            for (int i = 0; i < quests.Count; i++)
                if (quests[i].Goal == QuestGoal.EarnCoins && quests[i].Target == 0)
                    quests[i] = new Quest { Goal = QuestGoal.EarnCoins, Target = Mathf.Max(1, station.RewardFor(null)) * 40, RewardDucks = quests[i].RewardDucks };
            lastCoins = wallet.Coins;
            Changed?.Invoke();
        }

        void OnEnable()
        {
            station.Washed += OnWashed;
            station.PerfectWash += OnPerfect;
            foam.Activated += OnFoam;
            wallet.Changed += OnCoins;
        }

        void OnDisable()
        {
            station.Washed -= OnWashed;
            station.PerfectWash -= OnPerfect;
            foam.Activated -= OnFoam;
            wallet.Changed -= OnCoins;
        }

        public bool Claim(int index)
        {
            if (!IsDone(index) || claimed[index]) return false;
            claimed[index] = true;
            wallet.Add(Reward(index));
            SaveState();
            Changed?.Invoke();
            return true;
        }

        void Advance(QuestGoal goal, int amount)
        {
            bool changed = false;
            for (int i = 0; i < quests.Count; i++)
            {
                if (quests[i].Goal != goal || claimed[i] || IsDone(i)) continue;
                progress[i] = Mathf.Min(quests[i].Target, progress[i] + amount);
                changed = true;
            }
            if (!changed) return;
            SaveState();
            Changed?.Invoke();
        }

        void OnWashed(DuckType type, int coins, bool byMachine)
        {
            Advance(QuestGoal.WashDucks, 1);
            if (type.IsRare) Advance(QuestGoal.WashRare, 1);
            if (type.IsBoss) Advance(QuestGoal.BeatBoss, 1);
        }

        void OnPerfect(int bonus) => Advance(QuestGoal.Perfect, 1);

        void OnFoam() => Advance(QuestGoal.UseFoam, 1);

        void OnCoins(int coins)
        {
            int gained = coins - lastCoins;
            lastCoins = coins;
            if (gained > 0) Advance(QuestGoal.EarnCoins, gained);
        }

        // State: "p0,p1,...|c0,c1,..." — daily entries reset on a new day, weekly entries on a new week.
        void LoadState()
        {
            bool sameDay = PlayerPrefs.GetString(DayKey, "") == dayId;
            bool sameWeek = PlayerPrefs.GetString(WeekKey, "") == weekId;
            string[] parts = PlayerPrefs.GetString(StateKey, "").Split('|');
            if (parts.Length != 2) return;
            string[] p = parts[0].Split(','), c = parts[1].Split(',');
            for (int i = 0; i < quests.Count && i < p.Length && i < c.Length; i++)
            {
                if (quests[i].Weekly ? !sameWeek : !sameDay) continue;
                int.TryParse(p[i], out progress[i]);
                claimed[i] = c[i] == "1";
            }
        }

        void SaveState()
        {
            var p = new string[quests.Count];
            var c = new string[quests.Count];
            for (int i = 0; i < quests.Count; i++)
            {
                p[i] = progress[i].ToString(CultureInfo.InvariantCulture);
                c[i] = claimed[i] ? "1" : "0";
            }
            PlayerPrefs.SetString(DayKey, dayId);
            PlayerPrefs.SetString(WeekKey, weekId);
            PlayerPrefs.SetString(StateKey, string.Join(",", p) + "|" + string.Join(",", c));
        }
    }
}
