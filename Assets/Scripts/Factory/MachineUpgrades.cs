using System.Collections.Generic;
using DuckWash.Gameplay;
using DuckWash.Upgrades;
using UnityEngine;

namespace DuckWash.Factory
{
    /// <summary>
    /// The collector and washer upgrades (values come from FactoryMath; the definitions give title, price and max level)
    /// and the machines' one-time unlocks: both start locked and open once enough ducks are cleaned and the price is paid.
    /// Saved by GameSave as "machine.&lt;id&gt;".
    /// </summary>
    public class MachineUpgrades : UpgradeTrack
    {
        public const int CollectorUnlockDucks = 10, CollectorUnlockCost = 150;
        public const int WasherUnlockDucks = 30, WasherUnlockCost = 500;

        /// <summary>Seconds after the tub empties until the next duck comes by itself once the collector is upgraded.</summary>
        public const float AutoDeliverDelay = 3f;

        [Header("Collector")]
        [SerializeField] UpgradeDefinition collectorSpeed;
        [SerializeField] UpgradeDefinition collectorBatch;
        [SerializeField] UpgradeDefinition glassCapacity;
        [SerializeField, Tooltip("Raises every rare toy's chance (was the shop's Nadir Ördek Şansı).")] UpgradeDefinition rareChance;

        [Header("Washer")]
        [SerializeField] UpgradeDefinition washerSpeed;
        [SerializeField] UpgradeDefinition washerSlots;
        [SerializeField] UpgradeDefinition washerValue;
        [SerializeField] UpgradeDefinition washerQueue;

        [Header("Targets")]
        [SerializeField] WashStation station;
        [SerializeField] GlassStorage glass;

        public bool CollectorUnlocked { get; private set; }
        public bool WasherUnlocked { get; private set; }

        /// <summary>True once the collector has any upgrade: it then brings the next duck into the tub by itself.</summary>
        public bool AutoDeliver =>
            CollectorUnlocked && (GetLevel(collectorSpeed) > 0 || GetLevel(collectorBatch) > 0 || GetLevel(glassCapacity) > 0 || GetLevel(rareChance) > 0);

        public UpgradeDefinition RareChance => rareChance;
        public IEnumerable<UpgradeDefinition> Collector => new[] { rareChance, glassCapacity, collectorSpeed, collectorBatch };
        public IEnumerable<UpgradeDefinition> Washer => new[] { washerQueue, washerValue, washerSpeed, washerSlots };

        public override IEnumerable<UpgradeDefinition> Definitions
        {
            get
            {
                foreach (UpgradeDefinition upgrade in Collector) yield return upgrade;
                foreach (UpgradeDefinition upgrade in Washer) yield return upgrade;
            }
        }

        public float CollectorInterval => FactoryMath.CollectorInterval(GetLevel(collectorSpeed));
        public int CollectorBatch => FactoryMath.CollectorBatch(GetLevel(collectorBatch));
        public int GlassCapacity => FactoryMath.GlassCapacity(GetLevel(glassCapacity));
        public float WasherTime => FactoryMath.WasherTime(GetLevel(washerSpeed));
        public int WasherSlots => FactoryMath.WasherSlots(GetLevel(washerSlots));
        public int WasherQueueCapacity => FactoryMath.WasherQueueCapacity(GetLevel(washerQueue));
        public float WasherValue => FactoryMath.WasherValue(GetLevel(washerValue));

        /// <summary>Machine levels and stock for FactoryMath.Simulate.</summary>
        public FactoryState State(int glassCount, int queueCount, int coinsPerDuck) => new FactoryState
        {
            collectorUnlocked = CollectorUnlocked,
            collectorSpeed = GetLevel(collectorSpeed),
            collectorBatch = GetLevel(collectorBatch),
            glassLevel = GetLevel(glassCapacity),
            washerUnlocked = WasherUnlocked,
            washerSpeed = GetLevel(washerSpeed),
            washerSlots = GetLevel(washerSlots),
            washerValue = GetLevel(washerValue),
            washerQueue = GetLevel(washerQueue),
            glassCount = glassCount,
            queueCount = queueCount,
            coinsPerDuck = coinsPerDuck,
        };

        void Start() => Apply();

        /// <summary>Ducks still to clean before the machine can be bought (0 = only the price is missing).</summary>
        public int DucksMissing(bool washerMachine) =>
            Mathf.Max(0, (washerMachine ? WasherUnlockDucks : CollectorUnlockDucks) - station.DucksCleaned);

        public bool TryUnlockCollector()
        {
            if (CollectorUnlocked || DucksMissing(false) > 0 || !wallet.TrySpend(CollectorUnlockCost)) return false;
            SetUnlocked(true, WasherUnlocked);
            return true;
        }

        public bool TryUnlockWasher()
        {
            if (WasherUnlocked || DucksMissing(true) > 0 || !wallet.TrySpend(WasherUnlockCost)) return false;
            SetUnlocked(CollectorUnlocked, true);
            return true;
        }

        /// <summary>Restores the saved unlocks.</summary>
        public void SetUnlocked(bool collectorUnlocked, bool washerUnlocked)
        {
            CollectorUnlocked = collectorUnlocked;
            WasherUnlocked = washerUnlocked;
            RaiseChanged();
        }

        public override string LockReason(UpgradeDefinition upgrade)
        {
            if (!CollectorUnlocked && (upgrade == collectorSpeed || upgrade == collectorBatch || upgrade == glassCapacity || upgrade == rareChance))
                return "Önce toplayıcıyı aç.";
            if (!WasherUnlocked && System.Array.IndexOf(new[] { washerSpeed, washerSlots, washerValue, washerQueue }, upgrade) >= 0)
                return "Önce yıkayıcıyı aç.";
            return null;
        }

        public override string Describe(UpgradeDefinition upgrade)
        {
            int level = GetLevel(upgrade), next = level + 1;
            if (upgrade == rareChance) return Change($"+%{level * 2} nadir", $"+%{next * 2} nadir", upgrade);
            if (upgrade == collectorSpeed) return Change($"{FactoryMath.CollectorInterval(level):0.0} sn", $"{FactoryMath.CollectorInterval(next):0.0} sn", upgrade);
            if (upgrade == collectorBatch)
            {
                int step = next;
                while (step < upgrade.MaxLevel && FactoryMath.CollectorBatch(step) == FactoryMath.CollectorBatch(level)) step++;
                string suffix = step == next ? "" : $" (Sv.{step + 1})";
                return Change($"{FactoryMath.CollectorBatch(level)} ördek", $"{FactoryMath.CollectorBatch(step)} ördek{suffix}", upgrade);
            }
            if (upgrade == glassCapacity) return Change($"{FactoryMath.GlassCapacity(level)}", $"{FactoryMath.GlassCapacity(next)}", upgrade);
            if (upgrade == washerSpeed) return Change($"{FactoryMath.WasherTime(level):0.0} sn", $"{FactoryMath.WasherTime(next):0.0} sn", upgrade);
            if (upgrade == washerSlots) return Change($"{FactoryMath.WasherSlots(level)}", $"{FactoryMath.WasherSlots(next)}", upgrade);
            if (upgrade == washerValue) return Change($"×{FactoryMath.WasherValue(level):0.00}", $"×{FactoryMath.WasherValue(next):0.00}", upgrade);
            if (upgrade == washerQueue) return Change($"{FactoryMath.WasherQueueCapacity(level)}", $"{FactoryMath.WasherQueueCapacity(next)}", upgrade);
            return upgrade.Description;
        }

        string Change(string now, string next, UpgradeDefinition upgrade) =>
            IsMaxed(upgrade) ? $"{upgrade.Description} Şu an: {now}" : $"{upgrade.Description} {now} → {next}";

        protected override void Apply()
        {
            station.RareLevel = GetLevel(rareChance);
            glass.SetCapacity(GlassCapacity);
        }
    }
}
