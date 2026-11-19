using DuckWash.Cleaning;
using DuckWash.Collection;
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
        const string DuckUnlockedKeyPrefix = "duck_unlocked."; // legacy (before wash counts)
        const string DuckCountKeyPrefix = "duck_count.";
        const string PerfectStreakKey = "secret_streak";
        const string FoamMeterKey = "foam_meter";

        [SerializeField] Wallet wallet;
        [SerializeField] UpgradeManager upgrades;
        [SerializeField] ItemManager items;
        [SerializeField] WashStation station;
        [SerializeField] CollectionManager collection;
        [SerializeField] FoamAbility foam;

        void Awake()
        {
            station.LoadDucksCleaned(PlayerPrefs.GetInt(DucksCleanedKey, 0));
            station.DuckCleaned += SaveDucksCleaned;
            wallet.Load(PlayerPrefs.GetInt(CoinsKey, 0));
            foreach (UpgradeDefinition upgrade in upgrades.Definitions)
                upgrades.SetLevel(upgrade, PlayerPrefs.GetInt(UpgradeKeyPrefix + upgrade.Id, 0));
            items.Load(item => PlayerPrefs.GetInt(ItemKeyPrefix + item.Id, 0) == 1, PlayerPrefs.GetString(EquippedToolKey, ""));
            collection.Load(type => PlayerPrefs.GetInt(DuckCountKeyPrefix + type.Id, PlayerPrefs.GetInt(DuckUnlockedKeyPrefix + type.Id, 0)),
                PlayerPrefs.GetInt(PerfectStreakKey, 0));
            foam.Load(PlayerPrefs.GetFloat(FoamMeterKey, 0f));

            wallet.Changed += SaveCoins;
            upgrades.Changed += SaveUpgrades;
            items.Changed += SaveItems;
            collection.Changed += SaveCollection;
        }

        void OnDestroy()
        {
            if (station != null) station.DuckCleaned -= SaveDucksCleaned;
            wallet.Changed -= SaveCoins;
            upgrades.Changed -= SaveUpgrades;
            items.Changed -= SaveItems;
            collection.Changed -= SaveCollection;
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            PlayerPrefs.SetFloat(FoamMeterKey, foam.Meter);
            PlayerPrefs.Save();
        }

        void OnApplicationQuit()
        {
            PlayerPrefs.SetFloat(FoamMeterKey, foam.Meter);
            PlayerPrefs.Save();
        }

        void SaveDucksCleaned(CleanableSurface duck, int coins) => PlayerPrefs.SetInt(DucksCleanedKey, station.DucksCleaned);

        void SaveCollection()
        {
            foreach (DuckType type in station.Types)
                if (collection.Count(type) > 0) PlayerPrefs.SetInt(DuckCountKeyPrefix + type.Id, collection.Count(type));
            PlayerPrefs.SetInt(PerfectStreakKey, collection.PerfectStreak);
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
            {
                PlayerPrefs.DeleteKey(DuckUnlockedKeyPrefix + type.Id);
                PlayerPrefs.DeleteKey(DuckCountKeyPrefix + type.Id);
            }
            PlayerPrefs.DeleteKey(PerfectStreakKey);
            PlayerPrefs.DeleteKey(FoamMeterKey);
            PlayerPrefs.DeleteKey("last_seen");
            PlayerPrefs.Save();
            Debug.Log("Duck Wash save deleted. Restart Play mode to start fresh.");
        }
    }
}
