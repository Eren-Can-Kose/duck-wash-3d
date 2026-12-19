using DuckWash.Cleaning;
using DuckWash.Collection;
using System.Collections.Generic;
using DuckWash.Economy;
using DuckWash.Factory;
using DuckWash.Gameplay;
using DuckWash.Items;
using DuckWash.Upgrades;
using UnityEngine;

namespace DuckWash.Save
{
    /// <summary>
    /// Persists coins, upgrade levels, market items and the factory (machine levels, glass, washer queue) in PlayerPrefs.
    /// Loads on Awake, writes on every change, and flushes to disk when the app is paused or closed.
    /// Old saves are migrated once: the shop's rare chance level moves to the collector,
    /// a bought Mini Robot is refunded once, and the removed robot and location keys are deleted.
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
        const string OrderKindKey = "order.kind", OrderTargetKey = "order.target", OrderProgressKey = "order.progress", OrderRewardKey = "order.reward";
        const string StarterToolId = "toothbrush", LegacyStarterToolId = "sponge";
        const string MachineKeyPrefix = "machine.";
        const string WasherUnlockedKey = "machine.washer.unlocked", CollectorUnlockedKey = "machine.collector.unlocked";
        const string GlassKey = "glass", WasherQueueKey = "washer_queue";
        const string ProducedKey = "collector.produced", GlassDeliveredKey = "collector.glass";
        const string RobotRefundedKey = "robot_refunded", RobotItemKey = "item.mini_robot";
        const string LegacyRareKey = "upgrade.rare_chance";
        public const int RobotRefund = 1500;
        const int StartingGlass = 3;

        [SerializeField] Wallet wallet;
        [SerializeField] UpgradeManager upgrades;
        [SerializeField] ItemManager items;
        [SerializeField] WashStation station;
        [SerializeField] CollectionManager collection;
        [SerializeField] FoamAbility foam;
        [SerializeField] OrderManager orders;
        [SerializeField, Tooltip("Only used by Kaydı Sil; cosmetics persist themselves.")] DuckWash.Cosmetics.CosmeticManager cosmetics;

        [Header("Factory")]
        [SerializeField] MachineUpgrades machines;
        [SerializeField] GlassStorage glass;
        [SerializeField] WasherMachine washer;
        [SerializeField] CollectorMachine collector;

        void Awake()
        {
            station.LoadDucksCleaned(PlayerPrefs.GetInt(DucksCleanedKey, 0));
            station.Washed += SaveDucksCleaned;
            station.OfflineWashed += SaveDucksCleanedOffline;
            wallet.Load(PlayerPrefs.GetInt(CoinsKey, 0));
            foreach (UpgradeDefinition upgrade in upgrades.Definitions)
                upgrades.SetLevel(upgrade, PlayerPrefs.GetInt(UpgradeKeyPrefix + upgrade.Id, 0));
            // Saves from before the toothbrush start already had the (then free) sponge: keep it theirs and in hand.
            if (PlayerPrefs.HasKey(CoinsKey) && !PlayerPrefs.HasKey(ItemKeyPrefix + StarterToolId))
            {
                PlayerPrefs.SetInt(ItemKeyPrefix + LegacyStarterToolId, 1);
                if (PlayerPrefs.GetString(EquippedToolKey, "") == "") PlayerPrefs.SetString(EquippedToolKey, LegacyStarterToolId);
            }
            items.Load(item => PlayerPrefs.GetInt(ItemKeyPrefix + item.Id, 0) == 1, PlayerPrefs.GetString(EquippedToolKey, ""));
            collection.Load(type => PlayerPrefs.GetInt(DuckCountKeyPrefix + type.Id, PlayerPrefs.GetInt(DuckUnlockedKeyPrefix + type.Id, 0)),
                PlayerPrefs.GetInt(PerfectStreakKey, 0));
            foam.Load(PlayerPrefs.GetFloat(FoamMeterKey, 0f));
            orders.Load(PlayerPrefs.GetInt(OrderKindKey, 0), PlayerPrefs.GetInt(OrderTargetKey, 0),
                PlayerPrefs.GetInt(OrderProgressKey, 0), PlayerPrefs.GetInt(OrderRewardKey, 0));
            LoadFactory();

            wallet.Changed += SaveCoins;
            upgrades.Changed += SaveUpgrades;
            items.Changed += SaveItems;
            collection.Changed += SaveCollection;
            orders.Changed += SaveOrder;
            machines.Changed += SaveMachines;
            glass.Changed += SaveGlass;
            washer.Changed += SaveWasherQueue;
            collector.Changed += SaveCollector;

            RefundRobot();
        }

        void OnDestroy()
        {
            if (station != null)
            {
                station.Washed -= SaveDucksCleaned;
                station.OfflineWashed -= SaveDucksCleanedOffline;
            }
            wallet.Changed -= SaveCoins;
            upgrades.Changed -= SaveUpgrades;
            items.Changed -= SaveItems;
            collection.Changed -= SaveCollection;
            orders.Changed -= SaveOrder;
            machines.Changed -= SaveMachines;
            glass.Changed -= SaveGlass;
            washer.Changed -= SaveWasherQueue;
            collector.Changed -= SaveCollector;
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            Flush();
        }

        void OnApplicationQuit() => Flush();

        void Flush()
        {
            PlayerPrefs.SetFloat(FoamMeterKey, foam.Meter);
            SaveWasherQueue();
            PlayerPrefs.Save();
        }

        void LoadFactory()
        {
            // The shop's old rare chance level becomes the collector's.
            string rareKey = MachineKeyPrefix + machines.RareChance.Id;
            if (!PlayerPrefs.HasKey(rareKey) && PlayerPrefs.HasKey(LegacyRareKey))
            {
                PlayerPrefs.SetInt(rareKey, PlayerPrefs.GetInt(LegacyRareKey, 0));
                PlayerPrefs.DeleteKey(LegacyRareKey);
            }
            foreach (UpgradeDefinition upgrade in machines.Definitions)
                machines.SetLevel(upgrade, PlayerPrefs.GetInt(MachineKeyPrefix + upgrade.Id, 0));

            // Both machines start locked, old saves included; a machine bought before stays bought.
            machines.SetUnlocked(PlayerPrefs.GetInt(CollectorUnlockedKey, 0) == 1, PlayerPrefs.GetInt(WasherUnlockedKey, 0) == 1);

            List<DuckType> glassDucks = PlayerPrefs.HasKey(GlassKey) ? ParseTypes(PlayerPrefs.GetString(GlassKey, "")) : StartingDucks();
            glass.Load(glassDucks);
            washer.Load(ParseTypes(PlayerPrefs.GetString(WasherQueueKey, "")));
            long.TryParse(PlayerPrefs.GetString(ProducedKey, "0"), out long produced);
            long.TryParse(PlayerPrefs.GetString(GlassDeliveredKey, "0"), out long delivered);
            collector.Load(produced, delivered);

            foreach (string key in new[] { "location", "upgrade.robot_speed" }) PlayerPrefs.DeleteKey(key);
        }

        /// <summary>Players who bought the removed Mini Robot get its price back, once.</summary>
        void RefundRobot()
        {
            if (PlayerPrefs.GetInt(RobotItemKey, 0) != 1 || PlayerPrefs.HasKey(RobotRefundedKey)) return;
            PlayerPrefs.SetInt(RobotRefundedKey, 1);
            PlayerPrefs.DeleteKey(RobotItemKey);
            wallet.Add(RobotRefund);
            PlayerPrefs.Save();
        }

        List<DuckType> StartingDucks()
        {
            var ducks = new List<DuckType>();
            foreach (DuckType classic in station.Types)
            {
                for (int i = 0; i < StartingGlass; i++) ducks.Add(classic);
                break;
            }
            return ducks;
        }

        List<DuckType> ParseTypes(string ids)
        {
            var types = new List<DuckType>();
            if (string.IsNullOrEmpty(ids)) return types;
            foreach (string id in ids.Split(','))
                foreach (DuckType type in station.Types)
                    if (type.Id == id)
                    {
                        types.Add(type);
                        break;
                    }
            return types;
        }

        static string JoinTypes(IEnumerable<DuckType> types)
        {
            var ids = new List<string>();
            foreach (DuckType type in types) ids.Add(type.Id);
            return string.Join(",", ids);
        }

        void SaveMachines()
        {
            foreach (UpgradeDefinition upgrade in machines.Definitions)
                PlayerPrefs.SetInt(MachineKeyPrefix + upgrade.Id, machines.GetLevel(upgrade));
            PlayerPrefs.SetInt(CollectorUnlockedKey, machines.CollectorUnlocked ? 1 : 0);
            PlayerPrefs.SetInt(WasherUnlockedKey, machines.WasherUnlocked ? 1 : 0);
        }

        void SaveGlass() => PlayerPrefs.SetString(GlassKey, JoinTypes(glass.Ducks));

        void SaveWasherQueue() => PlayerPrefs.SetString(WasherQueueKey, JoinTypes(washer.SaveList()));

        void SaveCollector()
        {
            PlayerPrefs.SetString(ProducedKey, collector.Produced.ToString());
            PlayerPrefs.SetString(GlassDeliveredKey, collector.GlassDelivered.ToString());
        }

        void SaveDucksCleaned(DuckType type, int coins, bool byMachine) => PlayerPrefs.SetInt(DucksCleanedKey, station.DucksCleaned);

        void SaveDucksCleanedOffline(int count) => PlayerPrefs.SetInt(DucksCleanedKey, station.DucksCleaned);

        void SaveCollection()
        {
            foreach (DuckType type in station.Types)
                if (collection.Count(type) > 0) PlayerPrefs.SetInt(DuckCountKeyPrefix + type.Id, collection.Count(type));
            PlayerPrefs.SetInt(PerfectStreakKey, collection.PerfectStreak);
        }

        void SaveOrder()
        {
            PlayerPrefs.SetInt(OrderKindKey, (int)orders.Kind);
            PlayerPrefs.SetInt(OrderTargetKey, orders.Target);
            PlayerPrefs.SetInt(OrderProgressKey, orders.Progress);
            PlayerPrefs.SetInt(OrderRewardKey, orders.Reward);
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

        /// <summary>Resets gameplay progress (keeping paid non-consumable IAP flags) and reloads the scene.</summary>
        public void ResetProgressKeepPurchases()
        {
            ClearGameplayKeys();
            PlayerPrefs.Save();
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        void ClearGameplayKeys()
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
            foreach (string key in new[] { OrderKindKey, OrderTargetKey, OrderProgressKey, OrderRewardKey })
                PlayerPrefs.DeleteKey(key);
            foreach (UpgradeDefinition upgrade in machines.Definitions)
                PlayerPrefs.DeleteKey(MachineKeyPrefix + upgrade.Id);
            foreach (string key in new[] { CollectorUnlockedKey, WasherUnlockedKey, GlassKey, WasherQueueKey, ProducedKey, GlassDeliveredKey, RobotRefundedKey, RobotItemKey, LegacyRareKey })
                PlayerPrefs.DeleteKey(key);
            foreach (string key in DuckWash.Progression.GoalTracker.Keys)
                PlayerPrefs.DeleteKey(key);
            foreach (string key in new[] { "last_seen", "daily.day", "daily.last", "quest.day", "quest.week", "quest.state", "location",
                         "turntable_on", "onboarding.done", "cosmetic_eq.Tub", "cosmetic_eq.Water", "cosmetic_eq.Foam", "cosmetic_eq.Tool" })
                PlayerPrefs.DeleteKey(key);
            if (cosmetics != null)
                foreach (DuckWash.Cosmetics.CosmeticDefinition cosmetic in cosmetics.Cosmetics)
                    PlayerPrefs.DeleteKey("cosmetic." + cosmetic.Id);
        }

        [ContextMenu("Kaydı Sil (Delete Save)")]
        void DeleteSave()
        {
            ClearGameplayKeys();
            foreach (string key in new[] { "sound_on", "haptics_on", "privacy.consent_set", "privacy.personalized", "iap.no_ads", "iap.starter_pack", "iap.tx" })
                PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            Debug.Log("Duck Wash save deleted. Restart Play mode to start fresh.");
        }
    }
}
