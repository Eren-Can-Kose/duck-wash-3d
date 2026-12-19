using System.Collections;
using DuckWash.Ads;
using DuckWash.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>
    /// "Görevler" modal: the 7-day calendar with Al / 2x Al (ad) on top and the daily + weekly quests below.
    /// Opens by itself once per day when the calendar can be claimed (after WelcomeBack closes if both trigger);
    /// the bottom-bar button shows a dot when anything is ready.
    /// </summary>
    public class DailyPanel : ModalPanel
    {
        [SerializeField] DailyRewards daily;
        [SerializeField] QuestManager quests;
        [SerializeField] AdService ads;
        [SerializeField] GameObject badge;
        [SerializeField] TMP_Text streakText;

        [Header("Calendar (7 tiles)")]
        [SerializeField] Image[] dayTiles;
        [SerializeField] TMP_Text[] dayRewards;
        [SerializeField] Button claimButton;
        [SerializeField] Button doubleButton;
        [SerializeField] TMP_Text claimLabel;

        [Header("Quests (one row per quest)")]
        [SerializeField] TMP_Text[] questTitles;
        [SerializeField] TMP_Text[] questProgress;
        [SerializeField] Button[] questButtons;
        [SerializeField] TMP_Text[] questLabels;

        static readonly Color PastColor = UiPalette.Tile;
        static readonly Color TodayColor = UiPalette.Pink;
        static readonly Color FutureColor = UiPalette.White;

        protected override void Awake()
        {
            base.Awake();
            claimButton.onClick.AddListener(() => daily.Claim(1));
            doubleButton.onClick.AddListener(() => ads.ShowRewarded("Günlük ödülü ikiye katla", ok => { if (ok) daily.Claim(2); }));
            for (int i = 0; i < questButtons.Length; i++)
            {
                int index = i;
                questButtons[i].onClick.AddListener(() => quests.Claim(index));
            }
        }

        void OnEnable()
        {
            daily.Changed += Refresh;
            quests.Changed += Refresh;
        }

        void OnDisable()
        {
            daily.Changed -= Refresh;
            quests.Changed -= Refresh;
        }

        IEnumerator Start()
        {
            Refresh();
            if (!daily.CanClaim) yield break;
            // Wait two frames so OfflineEarnings can open WelcomeBackPanel first; never stack on top of another modal.
            yield return null;
            yield return null;
            while (AnyOpen) yield return null;
            if (daily.CanClaim && !IsOpen) Open();
        }

        protected override void OnOpened() => Refresh();

        void Refresh()
        {
            bool canClaim = daily.CanClaim;
            int current = daily.CurrentDay;
            streakText.text = canClaim ? $"{current + 1}. gün ödülün hazır!" : "Yarın yeni ödül seni bekliyor";
            for (int i = 0; i < dayTiles.Length; i++)
            {
                bool past = i < current;
                bool today = i == current && canClaim;
                dayTiles[i].color = today ? TodayColor : past ? PastColor : FutureColor;
                Color contentColor = today ? UiPalette.White : UiPalette.Ink;
                foreach (Graphic g in dayTiles[i].GetComponentsInChildren<Graphic>(true))
                    if (g != dayTiles[i]) g.color = (!today && g.name == "Coin") ? UiPalette.Gold : contentColor;
                dayRewards[i].text = $"{daily.RewardFor(i):N0}" + (i == DailyRewards.Days - 1 ? "\n+Altın Balina" : "");
            }
            claimButton.interactable = doubleButton.interactable = canClaim;
            claimLabel.text = canClaim ? "Ödülü Al" : "Alındı";

            for (int i = 0; i < questTitles.Length && i < quests.Quests.Count; i++)
            {
                Quest quest = quests.Quests[i];
                questTitles[i].text = (quest.Weekly ? "<color=#E0457B>Haftalık:</color> " : "") + quest.Description;
                questProgress[i].text = $"{Mathf.Min(quests.Progress(i), quest.Target):N0}/{quest.Target:N0} • Ödül +{quests.Reward(i):N0}";
                bool claimed = quests.IsClaimed(i);
                questButtons[i].interactable = quests.IsDone(i) && !claimed;
                questLabels[i].text = claimed ? "Alındı" : "Al";
            }

            badge.SetActive(canClaim || quests.HasClaimable);
        }
    }
}
