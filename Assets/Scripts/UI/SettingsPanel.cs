using DuckWash.Ads;
using DuckWash.Feedback;
using DuckWash.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>
    /// Store-compliant Settings modal: Audio toggle, Haptics toggle, GDPR/Privacy Preferences,
    /// Privacy Policy link, Restore Purchases, double-confirm Save Reset, and App Version footer.
    /// </summary>
    public class SettingsPanel : ModalPanel
    {
        [Header("Systems")]
        [SerializeField] ConsentService consent;
        [SerializeField] StoreService store;
        [SerializeField] GameSave save;

        [Header("Controls")]
        [SerializeField] Button languageButton;
        [SerializeField] TMP_Text languageLabel;
        [SerializeField] Button soundButton;
        [SerializeField] TMP_Text soundLabel;
        [SerializeField] Button hapticsButton;
        [SerializeField] TMP_Text hapticsLabel;
        [SerializeField] Button consentButton;
        [SerializeField] TMP_Text consentLabel;
        [SerializeField] Button privacyButton;
        [SerializeField] Button restoreButton;
        [SerializeField] Button resetButton;
        [SerializeField] TMP_Text resetLabel;
        [SerializeField] TMP_Text statusText;
        [SerializeField] TMP_Text versionText;

        bool confirmReset;

        protected override void Awake()
        {
            base.Awake();
            if (languageButton != null) languageButton.onClick.AddListener(ToggleLanguage);
            if (soundButton != null) soundButton.onClick.AddListener(ToggleSound);
            if (hapticsButton != null) hapticsButton.onClick.AddListener(ToggleHaptics);
            if (consentButton != null) consentButton.onClick.AddListener(OpenConsent);
            if (privacyButton != null) privacyButton.onClick.AddListener(OpenPrivacy);
            if (restoreButton != null) restoreButton.onClick.AddListener(RestorePurchases);
            if (resetButton != null) resetButton.onClick.AddListener(OnResetClicked);
            if (versionText != null) versionText.text = $"Duck Wash 3D · v{Application.version}";
        }

        void OnEnable()
        {
            if (store != null) store.Message += ShowStatus;
            ConsentService.DecisionMade += RefreshLabels;
            Loc.Changed += RefreshLabels;
        }

        void OnDisable()
        {
            if (store != null) store.Message -= ShowStatus;
            ConsentService.DecisionMade -= RefreshLabels;
            Loc.Changed -= RefreshLabels;
        }

        protected override void OnOpened()
        {
            confirmReset = false;
            if (statusText != null) statusText.text = "";
            RefreshLabels();
        }

        void ToggleLanguage()
        {
            Loc.Toggle();
            RefreshLabels();
        }

        void ToggleSound()
        {
            bool next = PlayerPrefs.GetInt("sound_on", 1) != 1;
            PlayerPrefs.SetInt("sound_on", next ? 1 : 0);
            PlayerPrefs.Save();
            AudioListener.volume = next ? 1f : 0f;
            var toggle = FindAnyObjectByType<SoundToggle>();
            if (toggle != null) toggle.RefreshFromPrefs();
            RefreshLabels();
        }

        void ToggleHaptics()
        {
            Haptics.Enabled = !Haptics.Enabled;
            if (Haptics.Enabled) Haptics.Light();
            RefreshLabels();
        }

        void OpenConsent()
        {
            Close();
            if (consent != null) consent.OpenPreferences();
        }

        void OpenPrivacy()
        {
            if (consent != null) consent.OpenPrivacyPolicy();
        }

        void RestorePurchases()
        {
            if (store != null) store.Restore();
        }

        void OnResetClicked()
        {
            if (!confirmReset)
            {
                confirmReset = true;
                if (resetLabel != null) resetLabel.text = "EMİN MİSİN? TEKRAR DOKUN";
                ShowStatus("Tüm oyun ilerlemen sıfırlanacak (satın alımlar korunur).");
                return;
            }
            if (save != null) save.ResetProgressKeepPurchases();
        }

        void ShowStatus(string msg)
        {
            if (statusText != null) statusText.text = msg;
        }

        void RefreshLabels()
        {
            if (languageLabel != null) languageLabel.text = "DİL: TÜRKÇE";
            bool soundOn = PlayerPrefs.GetInt("sound_on", 1) == 1;
            if (soundLabel != null) soundLabel.text = soundOn ? "SESLER: AÇIK" : "SESLER: KAPALI";
            if (hapticsLabel != null) hapticsLabel.text = Haptics.Enabled ? "TİTREŞİM: AÇIK" : "TİTREŞİM: KAPALI";
            if (consentLabel != null)
            {
                string mode = !ConsentService.HasDecision ? "BEKLİYOR"
                    : ConsentService.IsPersonalized ? "KİŞİSEL" : "TEMEL";
                consentLabel.text = $"REKLAM TERCİHİ: {mode}";
            }
            if (resetLabel != null) resetLabel.text = confirmReset ? "EMİN MİSİN? TEKRAR DOKUN" : "İLERLEMEYİ SIFIRLA";
        }
    }
}
