using DuckWash.Ads;
using DuckWash.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>
    /// Side buttons: Köpürt! (fill meter, glows when ready) on the right, and the rewarded-ad boosts
    /// 2x Altın and Altın Saat on the left, which show their remaining time while active.
    /// </summary>
    public class BoostBar : MonoBehaviour
    {
        [SerializeField] FoamAbility foam;
        [SerializeField] BoostManager boosts;
        [SerializeField] AdService ads;
        [SerializeField] float boostSeconds = 180f;

        [Header("Köpürt!")]
        [SerializeField] Button foamButton;
        [SerializeField] Image foamFill;
        [SerializeField] TMP_Text foamLabel;
        [SerializeField] RectTransform foamPulse;

        [Header("Ad boosts")]
        [SerializeField] Button coinsButton;
        [SerializeField] TMP_Text coinsLabel;
        [SerializeField] Button goldenButton;
        [SerializeField] TMP_Text goldenLabel;

        void Awake()
        {
            foamButton.onClick.AddListener(() => foam.TryActivate());
            coinsButton.onClick.AddListener(() => ads.ShowRewarded("3 dakika 2x altın", ok => { if (ok) boosts.ActivateCoins(boostSeconds); }));
            goldenButton.onClick.AddListener(() => ads.ShowRewarded("3 dakika Altın Saat", ok => { if (ok) boosts.ActivateGoldenHour(boostSeconds); }));
        }

        void Update()
        {
            foamFill.fillAmount = boosts.FoamActive ? boosts.FoamRemaining / foam.Duration : foam.Meter;
            foamButton.interactable = foam.IsReady;
            foamLabel.text = boosts.FoamActive ? $"{Mathf.CeilToInt(boosts.FoamRemaining)}" : foam.IsReady ? "Köpürt!" : $"%{Mathf.FloorToInt(foam.Meter * 100f)}";
            float pulse = foam.IsReady ? 1f + Mathf.Sin(Time.time * 6f) * 0.06f : 1f;
            foamPulse.localScale = Vector3.one * pulse;

            coinsLabel.text = boosts.CoinsActive ? Clock(boosts.CoinsRemaining) : "2x Altın";
            goldenLabel.text = boosts.GoldenHourActive ? Clock(boosts.GoldenHourRemaining) : "Altın Saat";
        }

        static string Clock(float seconds)
        {
            int s = Mathf.CeilToInt(seconds);
            return $"{s / 60}:{s % 60:00}";
        }
    }
}
