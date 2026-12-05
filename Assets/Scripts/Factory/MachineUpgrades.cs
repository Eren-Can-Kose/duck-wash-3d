using System.Collections.Generic;
using DuckWash.Gameplay;
using DuckWash.Upgrades;
using UnityEngine;

namespace DuckWash.Factory
{
    /// <summary>
    /// The collector and washer upgrades (values come from FactoryMath; the definitions give title, price and max level)
    /// and the washer's one-time unlock. Saved by GameSave as "machine.&lt;id&gt;".
    /// </summary>
    public class MachineUpgrades : UpgradeTrack
    {
        public const int WasherUnlockCost = 500;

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

        public bool WasherUnlocked { get; private set; }

        public UpgradeDefinition RareChance => rareChance;
        public IEnumerable<UpgradeDefinition> Collector => new[] { collectorSpeed, collectorBatch, glassCapacity, rareChance };
        public IEnumerable<UpgradeDefinition> Washer => new[] { washerSpeed, washerSlots, washerValue, washerQueue };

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

        public bool TryUnlockWasher()
        {
            if (WasherUnlocked || !wallet.TrySpend(WasherUnlockCost)) return false;
            SetWasherUnlocked(true);
            return true;
        }

        /// <summary>Restores the saved unlock (existing saves get the washer for free).</summary>
        public void SetWasherUnlocked(bool unlocked)
        {
            WasherUnlocked = unlocked;
            RaiseChanged();
        }

        public override string LockReason(UpgradeDefinition upgrade) =>
            !WasherUnlocked && System.Array.IndexOf(new[] { washerSpeed, washerSlots, washerValue, washerQueue }, upgrade) >= 0
                ? "Önce yıkayıcıyı aç." : null;

        public override string Describe(UpgradeDefinition upgrade)
        {
            int level = GetLevel(upgrade), next = level + 1;
            if (upgrade == collectorSpeed) return Change($"{FactoryMath.CollectorInterval(level):0.0} sn", $"{FactoryMath.CollectorInterval(next):0.0} sn", upgrade);
            if (upgrade == collectorBatch)
            {
                int step = next;
                while (step < upgrade.MaxLevel && FactoryMath.CollectorBatch(step) == FactoryMath.CollectorBatch(level)) step++;
                return Change($"{FactoryMath.CollectorBatch(level)} ördek", $"{FactoryMath.CollectorBatch(step)} ördek (Sv.{step + 1})", upgrade);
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
