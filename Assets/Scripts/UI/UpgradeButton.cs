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
        [SerializeField] UpgradeTrack manager;
        [SerializeField] Wallet wallet;
        [SerializeField, Tooltip("Optional: refreshes when items change (item-locked upgrades).")] DuckWash.Items.ItemManager items;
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
            if (items != null) items.Changed += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            buyButton.onClick.RemoveListener(Buy);
            wallet.Changed -= OnCoinsChanged;
            manager.Changed -= Refresh;
            if (items != null) items.Changed -= Refresh;
        }

        void Buy() => manager.TryBuy(upgrade);

        void OnCoinsChanged(int _) => Refresh();

        void Refresh()
        {
            bool maxed = manager.IsMaxed(upgrade);
            int cost = manager.NextCost(upgrade);

            iconImage.sprite = upgrade.Icon;
            titleText.text = upgrade.Title;
            string lockReason = manager.LockReason(upgrade);
            bool locked = lockReason != null;
            descriptionText.text = locked ? lockReason : manager.Describe(upgrade);
            levelText.text = maxed ? "MAKS" : $"Sv.{manager.GetLevel(upgrade) + 1}";
            costText.text = maxed ? "MAKS" : cost.ToString("N0");
            buyButton.interactable = !locked && !maxed && wallet.Coins >= cost;
        }
    }
}
