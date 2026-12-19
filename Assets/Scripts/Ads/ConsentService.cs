using System;
using DuckWash.UI;
using Unity.Services.LevelPlay;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.Ads
{
    /// <summary>
    /// GDPR / CCPA / ATT privacy consent gate for LevelPlay ads.
    /// Queues cleanly on first launch before LevelPlay initializes, persists the player's choice,
    /// forwards consent flags to LevelPlay SDK, and can be re-opened anytime from SettingsPanel.
    /// </summary>
    public class ConsentService : ModalPanel
    {
        public const string ConsentSetKey = "privacy.consent_set";
        public const string PersonalizedKey = "privacy.personalized";

        [SerializeField] Button acceptButton;
        [SerializeField] Button basicAdsButton;
        [SerializeField] Button privacyLinkButton;
        [SerializeField, Tooltip("Replace with your live Privacy Policy URL before store submission.")]
        string privacyPolicyUrl = "https://jazzy-khapse-736464.netlify.app/";

        public static bool HasDecision => PlayerPrefs.GetInt(ConsentSetKey, 0) == 1;
        public static bool IsPersonalized => PlayerPrefs.GetInt(PersonalizedKey, 0) == 1;
        public string PrivacyPolicyUrl => privacyPolicyUrl;

        public static event Action DecisionMade;

        protected override void Awake()
        {
            base.Awake();
            if (acceptButton != null) acceptButton.onClick.AddListener(() => Choose(true));
            if (basicAdsButton != null) basicAdsButton.onClick.AddListener(() => Choose(false));
            if (privacyLinkButton != null) privacyLinkButton.onClick.AddListener(OpenPrivacyPolicy);
            if (HasDecision) ApplyToLevelPlay();
        }

        System.Collections.IEnumerator Start()
        {
            if (HasDecision) yield break;
            while (AnyOpen) yield return null;
            if (!HasDecision && !IsOpen) Open();
        }

        public void OpenPreferences() => Open();

        public void OpenPrivacyPolicy()
        {
            if (!string.IsNullOrEmpty(privacyPolicyUrl))
                Application.OpenURL(privacyPolicyUrl);
        }

        void Choose(bool personalized)
        {
            PlayerPrefs.SetInt(ConsentSetKey, 1);
            PlayerPrefs.SetInt(PersonalizedKey, personalized ? 1 : 0);
            PlayerPrefs.Save();
            ApplyToLevelPlay();
            Close();
            DecisionMade?.Invoke();
        }

        public static void ApplyToLevelPlay()
        {
            bool personalized = IsPersonalized;
            try
            {
                LevelPlay.SetConsent(personalized);
                LevelPlay.SetMetaData("do_not_sell", personalized ? "false" : "true");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Consent] LevelPlay consent flag skipped: {e.Message}");
            }
        }
    }
}
