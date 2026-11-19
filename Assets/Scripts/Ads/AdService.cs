using System;
using System.Collections;
using DuckWash.Cleaning;
using DuckWash.Gameplay;
using TMPro;
using UnityEngine;

namespace DuckWash.Ads
{
    /// <summary>
    /// Stand-in for a real ad SDK: shows a full-screen "test ad" for a few seconds and then reports success.
    /// Swap the body of Play for the SDK's calls once one is approved; callers do not change.
    /// Interstitials are rate-limited and skipped entirely for players who bought "Reklamsız".
    /// </summary>
    public class AdService : MonoBehaviour
    {
        [SerializeField] WashStation station;
        [SerializeField, Tooltip("Full-screen overlay; its backdrop blocks touches.")] GameObject overlay;
        [SerializeField] TMP_Text overlayText;
        [SerializeField] float fakeAdSeconds = 2.5f;
        [SerializeField, Tooltip("Minimum ducks between interstitials.")] int interstitialEveryDucks = 10;
        [SerializeField, Tooltip("Minimum seconds between interstitials.")] float interstitialCooldown = 240f;

        float lastInterstitial = -9999f;
        int ducksSinceInterstitial;

        public bool NoAds { get; set; }
        public bool IsShowing => overlay.activeSelf;

        void Awake() => overlay.SetActive(false);

        void OnEnable() => station.DuckCleaned += OnDuckCleaned;

        void OnDisable() => station.DuckCleaned -= OnDuckCleaned;

        void OnDuckCleaned(CleanableSurface duck, int coins) => OnDuckFinished();

        /// <summary>Shows a rewarded ad; <paramref name="done"/> gets true when the reward should be paid.</summary>
        public void ShowRewarded(string placement, Action<bool> done)
        {
            if (IsShowing)
            {
                done?.Invoke(false);
                return;
            }
            StartCoroutine(Play($"Ödüllü reklam (test)\n<size=70%>{placement}</size>", done));
        }

        /// <summary>After each cleaned duck: shows an interstitial only when the limits allow it.</summary>
        void OnDuckFinished()
        {
            ducksSinceInterstitial++;
            if (NoAds || IsShowing || ducksSinceInterstitial < interstitialEveryDucks) return;
            if (Time.realtimeSinceStartup - lastInterstitial < interstitialCooldown) return;
            ducksSinceInterstitial = 0;
            lastInterstitial = Time.realtimeSinceStartup;
            StartCoroutine(Play("Reklam (test)", null));
        }

        IEnumerator Play(string label, Action<bool> done)
        {
            overlay.SetActive(true);
            for (float left = fakeAdSeconds; left > 0f; left -= Time.unscaledDeltaTime)
            {
                overlayText.text = $"{label}\n\n{Mathf.CeilToInt(left)}";
                yield return null;
            }
            overlay.SetActive(false);
            done?.Invoke(true);
        }
    }
}
