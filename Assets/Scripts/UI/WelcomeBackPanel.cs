using DuckWash.Ads;
using DuckWash.Economy;
using DuckWash.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>"Tekrar hoş geldin!": shows the offline earnings; Topla pays them, 2x Topla pays double after a rewarded ad.</summary>
    public class WelcomeBackPanel : ModalPanel
    {
        [SerializeField] OfflineEarnings offline;
        [SerializeField] Wallet wallet;
        [SerializeField] AdService ads;
        [SerializeField] TMP_Text bodyText;
        [SerializeField] TMP_Text amountText;
        [SerializeField] Button collectButton;
        [SerializeField] Button doubleButton;

        int pending;

        protected override void Awake()
        {
            base.Awake();
            collectButton.onClick.AddListener(() => Pay(1));
            closeButton.onClick.AddListener(() => Pay(1)); // closing with ✕ still pays the normal amount
            doubleButton.onClick.AddListener(() => ads.ShowRewarded("Çevrimdışı kazancı ikiye katla", ok => { if (ok) Pay(2); }));
            offline.Ready += Show;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (offline != null) offline.Ready -= Show;
        }

        void Show(int coins, int minutes, int machineDucks)
        {
            pending = coins;
            string time = minutes >= 60 ? $"{minutes / 60} sa {minutes % 60} dk" : $"{minutes} dk";
            bodyText.text = machineDucks > 0
                ? $"{time} boyunca makinelerin {machineDucks:N0} ördek yıkadı ve vitrinin kazandı!"
                : $"{time} boyunca fabrikan senin için çalıştı!";
            amountText.text = $"+{coins:N0}";
            Open();
        }

        void Pay(int multiplier)
        {
            if (pending <= 0) return;
            wallet.Add(pending * multiplier);
            pending = 0;
            Close();
        }
    }
}
