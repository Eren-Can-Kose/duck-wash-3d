using DuckWash.Cosmetics;
using DuckWash.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>Shop row for one cosmetic: colour swatch, Satın Al (price) / Kuşan / Kullanılıyor.</summary>
    public class CosmeticRow : MonoBehaviour
    {
        static readonly string[] CategoryNames = { "Küvet rengi", "Su rengi", "Köpük rengi", "Alet kaplaması" };

        [SerializeField] CosmeticDefinition cosmetic;
        [SerializeField] CosmeticManager manager;
        [SerializeField] Wallet wallet;
        [SerializeField] Image swatch;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text descriptionText;
        [SerializeField] Button actionButton;
        [SerializeField] TMP_Text actionLabel;
        [SerializeField] GameObject priceGroup;
        [SerializeField] TMP_Text costText;

        void Awake() => actionButton.onClick.AddListener(() => manager.BuyOrEquip(cosmetic));

        void OnEnable()
        {
            manager.Changed += Refresh;
            wallet.Changed += OnCoins;
            Refresh();
        }

        void OnDisable()
        {
            manager.Changed -= Refresh;
            wallet.Changed -= OnCoins;
        }

        void OnCoins(int coins) => Refresh();

        void Refresh()
        {
            bool owned = manager.IsOwned(cosmetic);
            bool worn = manager.IsEquipped(cosmetic);
            swatch.color = cosmetic.Cost == 0 ? Color.white : cosmetic.Color;
            titleText.text = cosmetic.Title;
            descriptionText.text = CategoryNames[(int)cosmetic.Category];
            actionLabel.text = worn ? "Kullanılıyor" : owned ? "Kuşan" : "Satın Al";
            priceGroup.SetActive(!owned);
            costText.text = cosmetic.Cost.ToString("N0");
            actionButton.interactable = !worn && (owned || wallet.Coins >= cosmetic.Cost);
            var pressable = actionButton.GetComponent<PressableButton>();
            if (pressable != null) pressable.SetEquippedVisual(worn);
        }
    }
}
