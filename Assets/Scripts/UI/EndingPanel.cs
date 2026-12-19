using DuckWash.Collection;
using DuckWash.Gameplay;
using DuckWash.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>
    /// Shown once when the 1,000,000th duck is washed: play time, ducks by hand and by machine, the most washed toy
    /// and coins earned. "Devam Et" closes it and the game goes on.
    /// </summary>
    public class EndingPanel : ModalPanel
    {
        [SerializeField] GoalTracker goal;
        [SerializeField] CollectionManager collection;
        [SerializeField] TMP_Text statsText;
        [SerializeField] Button continueButton;

        protected override void Awake()
        {
            base.Awake();
            continueButton.onClick.AddListener(Close);
            goal.GoalReached += Open;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (goal != null) goal.GoalReached -= Open;
        }

        protected override void OnOpened()
        {
            long seconds = (long)goal.PlayTimeSeconds;
            string time = seconds >= 3600 ? $"{seconds / 3600} sa {seconds % 3600 / 60} dk" : $"{seconds / 60} dk";
            DuckType favourite = MostWashedToy(out int count);
            statsText.text =
                $"Oyun süresi: <b>{time}</b>\n" +
                $"Elle yıkanan: <b>{goal.HandWashed:N0}</b>\n" +
                $"Makinede yıkanan: <b>{goal.MachineWashed:N0}</b>\n" +
                (favourite != null ? $"En çok yıkanan: <b>{favourite.Title}</b> ({count:N0})\n" : "") +
                $"Kazanılan altın: <b>{goal.CoinsEarned:N0}</b>";
        }

        /// <summary>The toy (a type with its own model) washed most often; the classic duck if no toy was washed.</summary>
        DuckType MostWashedToy(out int count)
        {
            DuckType best = null, classic = null;
            count = 0;
            foreach (DuckType type in collection.Types)
            {
                if (classic == null) classic = type;
                if (type.Model == null || collection.Count(type) <= count) continue;
                best = type;
                count = collection.Count(type);
            }
            if (best != null) return best;
            count = classic != null ? collection.Count(classic) : 0;
            return classic;
        }
    }
}
