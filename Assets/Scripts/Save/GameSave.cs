using DuckWash.Cleaning;
using DuckWash.Economy;
using DuckWash.Gameplay;
using DuckWash.Items;
using DuckWash.Upgrades;
using UnityEngine;

namespace DuckWash.Save
{
    /// <summary>
    /// Persists coins, upgrade levels and market items in PlayerPrefs. Loads on Awake, writes on every change,
    /// and flushes to disk when the app is paused or closed (mobile apps are usually killed while paused).
    /// </summary>
    public class GameSave : MonoBehaviour
    {
        const string CoinsKey = "coins";
        const string UpgradeKeyPrefix = "upgrade.";
        const string ItemKeyPrefix = "item.";
        const string EquippedToolKey = "equipped_tool";
        const string DucksCleanedKey = "ducks_cleaned";
        const string DuckUnlockedKeyPrefix = "duck_unlocked.";

        [SerializeField] Wallet wallet;
        [SerializeField] UpgradeManager upgrades;
        [SerializeField] ItemManager items;
        [SerializeField] WashStation station;

        void Awake()
        {
            station.LoadDucksCleaned(PlayerPrefs.GetInt(DucksCleanedKey, 0));
            station.DuckCleaned += SaveDucksCleaned;
            wallet.Load(PlayerPrefs.GetInt(CoinsKey, 0));
            foreach (UpgradeDefinition upgrade in upgrades.Definitions)
                upgrades.SetLevel(upgrade, PlayerPrefs.GetInt(UpgradeKeyPrefix + upgrade.Id, 0));
            items.Load(item => PlayerPrefs.GetInt(ItemKeyPrefix + item.Id, 0) == 1, PlayerPrefs.GetString(EquippedToolKey, ""));

            wallet.Changed += SaveCoins;
            upgrades.Changed += SaveUpgrades;
            items.Changed += SaveItems;
        }

        void OnDestroy()
        {
            if (station != null) station.DuckCleaned -= SaveDucksCleaned;
            wallet.Changed -= SaveCoins;
            upgrades.Changed -= SaveUpgrades;
            items.Changed -= SaveItems;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) PlayerPrefs.Save();
        }

        void OnApplicationQuit()
        {
            PlayerPrefs.Save();
        }

        /// <summary>Saves the cleaned-duck count and marks the cleaned duck's type as unlocked (for the collection).</summary>
        void SaveDucksCleaned(CleanableSurface duck, int coins)
        {
            PlayerPrefs.SetInt(DucksCleanedKey, station.DucksCleaned);
            if (station.CurrentType != null) PlayerPrefs.SetInt(DuckUnlockedKeyPrefix + station.CurrentType.Id, 1);
        }

        void SaveCoins(int coins) => PlayerPrefs.SetInt(CoinsKey, coins);

        void SaveUpgrades()
        {
            foreach (UpgradeDefinition upgrade in upgrades.Definitions)
                PlayerPrefs.SetInt(UpgradeKeyPrefix + upgrade.Id, upgrades.GetLevel(upgrade));
        }

        void SaveItems()
        {
            foreach (ItemDefinition item in items.Items)
                PlayerPrefs.SetInt(ItemKeyPrefix + item.Id, items.IsOwned(item) ? 1 : 0);
            PlayerPrefs.SetString(EquippedToolKey, items.EquippedTool != null ? items.EquippedTool.Id : "");
        }

        [ContextMenu("Kaydı Sil (Delete Save)")]
        void DeleteSave()
        {
            PlayerPrefs.DeleteKey(CoinsKey);
            foreach (UpgradeDefinition upgrade in upgrades.Definitions)
                PlayerPrefs.DeleteKey(UpgradeKeyPrefix + upgrade.Id);
            foreach (ItemDefinition item in items.Items)
                PlayerPrefs.DeleteKey(ItemKeyPrefix + item.Id);
            PlayerPrefs.DeleteKey(EquippedToolKey);
            PlayerPrefs.DeleteKey(DucksCleanedKey);
            foreach (DuckType type in station.Types)
                PlayerPrefs.DeleteKey(DuckUnlockedKeyPrefix + type.Id);
            PlayerPrefs.Save();
            Debug.Log("Duck Wash save deleted. Restart Play mode to start fresh.");
        }
    }
}
