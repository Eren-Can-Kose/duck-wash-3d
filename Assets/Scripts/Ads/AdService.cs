using System;
using System.Collections;
using DuckWash.Cleaning;
using DuckWash.Gameplay;
using TMPro;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace DuckWash.Ads
{
    /// <summary>
    /// Ads through Unity LevelPlay. Fill in the app key and ad unit IDs from the LevelPlay dashboard for each
    /// platform; while the current platform's app key is empty, a full-screen "test ad" plays instead so the
    /// game stays testable. Interstitials are rate-limited and skipped entirely for players who bought "Reklamsız".
    /// </summary>
    public class AdService : MonoBehaviour
    {
        [Serializable]
        public struct PlatformKeys
        {
            public string appKey;
            public string rewardedAdUnitId;
            public string interstitialAdUnitId;
        }

        [SerializeField] WashStation station;
        [SerializeField, Tooltip("Full-screen overlay; its backdrop blocks touches.")] GameObject overlay;
        [SerializeField] TMP_Text overlayText;
        [SerializeField] float fakeAdSeconds = 2.5f;
        [SerializeField, Tooltip("Minimum ducks between interstitials.")] int interstitialEveryDucks = 10;
        [SerializeField, Tooltip("Minimum seconds between interstitials.")] float interstitialCooldown = 240f;

        [Header("LevelPlay (empty app key = test ads)")]
        [SerializeField] PlatformKeys android;
        [SerializeField] PlatformKeys ios;

        const float RewardGraceSeconds = 1f;

        float lastInterstitial = -9999f;
        int ducksSinceInterstitial;
        LevelPlayRewardedAd rewarded;
        LevelPlayInterstitialAd interstitial;
        Action<bool> pendingReward;
        bool earned;
        bool realShowing;
        bool sdkInitialized;

        public bool NoAds { get; set; }
        public bool IsShowing => overlay.activeSelf || realShowing;

        /// <summary>True when the current platform has LevelPlay keys (real ads instead of the test overlay).</summary>
        public bool IsLive => !string.IsNullOrEmpty(Keys.appKey);

        PlatformKeys Keys => Application.platform == RuntimePlatform.IPhonePlayer ? ios : android;

        void Awake()
        {
            overlay.SetActive(false);
            ConsentService.DecisionMade += TryInitSdk;
            if (ConsentService.HasDecision) TryInitSdk();
        }

        void TryInitSdk()
        {
            if (sdkInitialized || !IsLive) return;
            sdkInitialized = true;
            ConsentService.ApplyToLevelPlay();
            LevelPlay.OnInitSuccess += OnInitSuccess;
            LevelPlay.OnInitFailed += error => Debug.LogWarning($"[Ads] LevelPlay init failed: {error.ErrorMessage}");
            LevelPlay.SetPauseGame(true);
            LevelPlay.Init(Keys.appKey);
        }

        void OnDestroy()
        {
            ConsentService.DecisionMade -= TryInitSdk;
            LevelPlay.OnInitSuccess -= OnInitSuccess;
            rewarded?.DestroyAd();
            interstitial?.DestroyAd();
        }

        void OnEnable() => station.Washed += OnWashed;

        void OnDisable() => station.Washed -= OnWashed;

        void OnInitSuccess(LevelPlayConfiguration config)
        {
            if (!string.IsNullOrEmpty(Keys.rewardedAdUnitId))
            {
                rewarded = new LevelPlayRewardedAd(Keys.rewardedAdUnitId);
                rewarded.OnAdRewarded += (info, reward) => earned = true;
                // LevelPlay does not guarantee whether "rewarded" or "closed" arrives first: wait briefly after closing.
                rewarded.OnAdClosed += info => StartCoroutine(EndRewardedAfterGrace());
                rewarded.OnAdDisplayFailed += (info, error) => EndRewarded(false);
                rewarded.OnAdLoadFailed += error => Debug.LogWarning($"[Ads] Rewarded load failed: {error.ErrorMessage}");
                rewarded.LoadAd();
            }
            if (!string.IsNullOrEmpty(Keys.interstitialAdUnitId))
            {
                interstitial = new LevelPlayInterstitialAd(Keys.interstitialAdUnitId);
                interstitial.OnAdClosed += info => EndInterstitial();
                interstitial.OnAdDisplayFailed += (info, error) => EndInterstitial();
                interstitial.OnAdLoadFailed += error => Debug.LogWarning($"[Ads] Interstitial load failed: {error.ErrorMessage}");
                interstitial.LoadAd();
            }
        }

        // Only hand washes count towards interstitials: the machines must never trigger an ad by themselves.
        void OnWashed(DuckType type, int coins, bool byMachine)
        {
            if (!byMachine) OnDuckFinished();
        }

        /// <summary>Shows a rewarded ad; <paramref name="done"/> gets true when the reward should be paid.</summary>
        public void ShowRewarded(string placement, Action<bool> done)
        {
            if (IsShowing)
            {
                done?.Invoke(false);
                return;
            }
            if (!IsLive)
            {
                StartCoroutine(Play($"Ödüllü reklam (test)\n<size=70%>{placement}</size>", done));
                return;
            }
            if (rewarded == null || !rewarded.IsAdReady())
            {
                rewarded?.LoadAd();
                StartCoroutine(Notice("Reklam şu an hazır değil.\nBiraz sonra tekrar dene.", done));
                return;
            }
            earned = false;
            pendingReward = done;
            realShowing = true;
            rewarded.ShowAd();
        }

        IEnumerator EndRewardedAfterGrace()
        {
            for (float t = 0f; !earned && t < RewardGraceSeconds; t += Time.unscaledDeltaTime) yield return null;
            EndRewarded(earned);
        }

        void EndRewarded(bool ok)
        {
            realShowing = false;
            Action<bool> done = pendingReward;
            pendingReward = null;
            rewarded.LoadAd();
            done?.Invoke(ok);
        }

        void EndInterstitial()
        {
            realShowing = false;
            interstitial.LoadAd();
        }

        /// <summary>After each cleaned duck: shows an interstitial only when the limits allow it.</summary>
        void OnDuckFinished()
        {
            ducksSinceInterstitial++;
            if (NoAds || IsShowing || ducksSinceInterstitial < interstitialEveryDucks) return;
            if (Time.realtimeSinceStartup - lastInterstitial < interstitialCooldown) return;
            if (IsLive)
            {
                if (interstitial == null || !interstitial.IsAdReady()) return;
                realShowing = true;
                interstitial.ShowAd();
            }
            else
            {
                StartCoroutine(Play("Reklam (test)", null));
            }
            ducksSinceInterstitial = 0;
            lastInterstitial = Time.realtimeSinceStartup;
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

        IEnumerator Notice(string text, Action<bool> done)
        {
            overlay.SetActive(true);
            overlayText.text = text;
            yield return new WaitForSecondsRealtime(1.5f);
            overlay.SetActive(false);
            done?.Invoke(false);
        }
    }
}
