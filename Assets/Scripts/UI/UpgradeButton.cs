using DuckWash.Economy;
using DuckWash.Upgrades;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>One shop row: shows an upgrade's icon, level, description and price; its button buys the next level.</summary>
    public class UpgradeButton : MonoBehaviour
    {
        [SerializeField] UpgradeDefinition upgrade;
        [SerializeField] UpgradeManager manager;
        [SerializeField] Wallet wallet;
        [SerializeField] DuckWash.Items.ItemManager items;
        [SerializeField] Image iconImage;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text levelText;
        [SerializeField] TMP_Text descriptionText;
        [SerializeField] TMP_Text costText;
        [SerializeField] Button buyButton;

        void OnEnable()
        {
            buyButton.onClick.AddListener(Buy);
            wallet.Changed += OnCoinsChanged;
            manager.Changed += Refresh;
            items.Changed += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            buyButton.onClick.RemoveListener(Buy);
            wallet.Changed -= OnCoinsChanged;
            manager.Changed -= Refresh;
            items.Changed -= Refresh;
        }

        void Buy() => manager.TryBuy(upgrade);

        void OnCoinsChanged(int _) => Refresh();

        void Refresh()
        {
            bool maxed = manager.IsMaxed(upgrade);
            int cost = manager.NextCost(upgrade);

            iconImage.sprite = upgrade.Icon;
            titleText.text = upgrade.Title;
            bool locked = manager.IsLocked(upgrade);
            descriptionText.text = locked ? $"Önce {upgrade.RequiredItem.Title} satın al." : upgrade.Description;
            levelText.text = maxed ? "MAKS" : $"Sv.{manager.GetLevel(upgrade) + 1}";
            costText.text = maxed ? "MAKS" : cost.ToString("N0");
            buyButton.interactable = !locked && !maxed && wallet.Coins >= cost;
        }
    }
}
