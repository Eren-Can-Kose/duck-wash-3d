using DuckWash.Economy;
using DuckWash.Upgrades;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>One shop card: shows an upgrade's level and price, and buys it when tapped and affordable.</summary>
    [RequireComponent(typeof(Button))]
    public class UpgradeButton : MonoBehaviour
    {
        [SerializeField] UpgradeDefinition upgrade;
        [SerializeField] UpgradeManager manager;
        [SerializeField] Wallet wallet;
        [SerializeField] Text titleText;
        [SerializeField] Text levelText;
        [SerializeField] Text costText;

        Button button;

        void Awake()
        {
            button = GetComponent<Button>();
        }

        void OnEnable()
        {
            button.onClick.AddListener(Buy);
            wallet.Changed += OnCoinsChanged;
            manager.Changed += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            button.onClick.RemoveListener(Buy);
            wallet.Changed -= OnCoinsChanged;
            manager.Changed -= Refresh;
        }

        void Buy() => manager.TryBuy(upgrade);

        void OnCoinsChanged(int _) => Refresh();

        void Refresh()
        {
            bool maxed = manager.IsMaxed(upgrade);
            int cost = manager.NextCost(upgrade);

            titleText.text = upgrade.Title;
            levelText.text = maxed ? "MAKS" : $"Sv. {manager.GetLevel(upgrade) + 1}";
            costText.text = maxed ? "-" : cost.ToString("N0");
            button.interactable = !maxed && wallet.Coins >= cost;
        }
    }
}
