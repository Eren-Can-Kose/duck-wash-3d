using System;
using System.Collections.Generic;
using DuckWash.Economy;
using UnityEngine;

namespace DuckWash.Upgrades
{
    /// <summary>
    /// A set of upgrades bought with coins: levels, prices and buying. Subclasses list their definitions,
    /// push the levels into the systems they drive (<see cref="Apply"/>) and may lock or describe upgrades.
    /// </summary>
    public abstract class UpgradeTrack : MonoBehaviour
    {
        [SerializeField] protected Wallet wallet;

        readonly Dictionary<UpgradeDefinition, int> levels = new Dictionary<UpgradeDefinition, int>();

        public event Action Changed;

        public abstract IEnumerable<UpgradeDefinition> Definitions { get; }

        public int GetLevel(UpgradeDefinition upgrade) => upgrade != null && levels.TryGetValue(upgrade, out int level) ? level : 0;

        /// <summary>Why the upgrade cannot be bought yet, or null when it can.</summary>
        public virtual string LockReason(UpgradeDefinition upgrade) => null;

        public bool IsLocked(UpgradeDefinition upgrade) => LockReason(upgrade) != null;

        /// <summary>Row text under the title.</summary>
        public virtual string Describe(UpgradeDefinition upgrade) => upgrade.Description;

        public bool IsMaxed(UpgradeDefinition upgrade) => GetLevel(upgrade) >= upgrade.MaxLevel;

        public int NextCost(UpgradeDefinition upgrade) => upgrade.CostAt(GetLevel(upgrade));

        public bool TryBuy(UpgradeDefinition upgrade)
        {
            if (IsLocked(upgrade) || IsMaxed(upgrade) || !wallet.TrySpend(NextCost(upgrade))) return false;
            SetLevel(upgrade, GetLevel(upgrade) + 1);
            return true;
        }

        /// <summary>Sets a level directly (used when loading a save).</summary>
        public void SetLevel(UpgradeDefinition upgrade, int level)
        {
            levels[upgrade] = Mathf.Clamp(level, 0, upgrade.MaxLevel);
            Apply();
            RaiseChanged();
        }

        protected void RaiseChanged() => Changed?.Invoke();

        protected abstract void Apply();
    }
}
