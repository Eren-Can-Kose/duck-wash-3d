using DuckWash.Progression;
using TMPro;
using UnityEngine;

namespace DuckWash.UI
{
    /// <summary>
    /// The always-visible goal strip: "8.214 / 1.000.000" over a thin bar. After the goal it is a plain counter.
    /// Milestone payouts show a banner.
    /// </summary>
    public class GoalBar : MonoBehaviour
    {
        [SerializeField] GoalTracker goal;
        [SerializeField] GameHUD hud;
        [SerializeField, Tooltip("Stretched horizontally from 0 to the progress.")] RectTransform fill;
        [SerializeField] TMP_Text label;

        long shown = -1;
        bool shownReached;

        void OnEnable() => goal.MilestoneReached += OnMilestone;
        void OnDisable() => goal.MilestoneReached -= OnMilestone;

        void OnMilestone(long milestone, int coins) =>
            hud.ShowBanner($"{milestone:N0} ÖRDEK!", $"+{coins:N0} altın ve camda bir oyuncak seni bekliyor");

        void Update()
        {
            long total = goal.Total;
            if (total == shown && goal.Reached == shownReached) return;
            shown = total;
            shownReached = goal.Reached;

            fill.gameObject.SetActive(!goal.Reached);
            fill.anchorMax = new Vector2(Mathf.Clamp01((float)((double)total / GoalTracker.Target)), 1f);
            label.text = goal.Reached ? $"{total:N0} ördek" : $"{total:N0} / {GoalTracker.Target:N0}";
        }
    }
}
