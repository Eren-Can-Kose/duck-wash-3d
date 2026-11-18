using DuckWash.Economy;
using DuckWash.Upgrades;
using UnityEngine;

namespace DuckWash.Save
{
    /// <summary>
    /// Persists coins and upgrade levels in PlayerPrefs. Loads on Awake, writes on every change,
    /// and flushes to disk when the app is paused or closed (mobile apps are usually killed while paused).
    /// </summary>
    public class GameSave : MonoBehaviour
    {
        const string CoinsKey = "coins";
        const string UpgradeKeyPrefix = "upgrade.";

        [SerializeField] Wallet wallet;
        [SerializeField] UpgradeManager upgrades;

        void Awake()
        {
            wallet.Load(PlayerPrefs.GetInt(CoinsKey, 0));
            foreach (UpgradeDefinition upgrade in upgrades.Definitions)
                upgrades.SetLevel(upgrade, PlayerPrefs.GetInt(UpgradeKeyPrefix + upgrade.Id, 0));

            wallet.Changed += SaveCoins;
            upgrades.Changed += SaveUpgrades;
        }

        void OnDestroy()
        {
            wallet.Changed -= SaveCoins;
            upgrades.Changed -= SaveUpgrades;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) PlayerPrefs.Save();
        }

        void OnApplicationQuit()
        {
            PlayerPrefs.Save();
        }

        void SaveCoins(int coins) => PlayerPrefs.SetInt(CoinsKey, coins);

        void SaveUpgrades()
        {
            foreach (UpgradeDefinition upgrade in upgrades.Definitions)
                PlayerPrefs.SetInt(UpgradeKeyPrefix + upgrade.Id, upgrades.GetLevel(upgrade));
        }

        [ContextMenu("Kaydı Sil (Delete Save)")]
        void DeleteSave()
        {
            PlayerPrefs.DeleteKey(CoinsKey);
            foreach (UpgradeDefinition upgrade in upgrades.Definitions)
                PlayerPrefs.DeleteKey(UpgradeKeyPrefix + upgrade.Id);
            PlayerPrefs.Save();
            Debug.Log("Duck Wash save deleted. Restart Play mode to start fresh.");
        }
    }
}
