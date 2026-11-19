using DuckWash.Economy;
using DuckWash.Items;
using DuckWash.Upgrades;
using UnityEngine;

namespace DuckWash.UI
{
    /// <summary>Shows a pulsing dot on the shop button while something in the shop is affordable.</summary>
    public class ShopBadge : MonoBehaviour
    {
        [SerializeField] UpgradeManager upgrades;
        [SerializeField] ItemManager items;
        [SerializeField] Wallet wallet;
        [SerializeField] GameObject dot;
        [SerializeField] float pulseScale = 0.18f;
        [SerializeField] float pulsePeriod = 0.9f;

        void OnEnable()
        {
            wallet.Changed += OnCoinsChanged;
            upgrades.Changed += Refresh;
            items.Changed += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            wallet.Changed -= OnCoinsChanged;
            upgrades.Changed -= Refresh;
            items.Changed -= Refresh;
        }

        void Update()
        {
            if (!dot.activeSelf) return;
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * 2f * Mathf.PI / pulsePeriod);
            dot.transform.localScale = Vector3.one * (1f + wave * pulseScale);
        }

        void OnCoinsChanged(int coins) => Refresh();

        void Refresh()
        {
            dot.SetActive(AnythingAffordable());
        }

        bool AnythingAffordable()
        {
            int coins = wallet.Coins;
            foreach (UpgradeDefinition upgrade in upgrades.Definitions)
                if (!upgrades.IsLocked(upgrade) && !upgrades.IsMaxed(upgrade) && upgrades.NextCost(upgrade) <= coins) return true;
            foreach (ItemDefinition item in items.Items)
                if (!items.IsOwned(item) && item.Cost <= coins) return true;
            return false;
        }
    }
}
