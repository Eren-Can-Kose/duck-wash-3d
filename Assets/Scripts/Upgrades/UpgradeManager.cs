using System;
using System.Collections.Generic;
using DuckWash.Cleaning;
using DuckWash.Economy;
using DuckWash.Gameplay;
using DuckWash.Items;
using UnityEngine;

namespace DuckWash.Upgrades
{
    /// <summary>
    /// Owns upgrade levels, sells upgrades for coins and pushes the resulting values into the
    /// systems they affect (brush strength, brush radius, coins per duck), combined with market item multipliers.
    /// </summary>
    public class UpgradeManager : MonoBehaviour
    {
        [SerializeField] UpgradeDefinition cleaningPower;
        [SerializeField] UpgradeDefinition brushRadius;
        [SerializeField] UpgradeDefinition duckValue;
        [SerializeField, Tooltip("Level raises every rare duck type's chance (see DuckType).")] UpgradeDefinition rareChance;

        [SerializeField] Wallet wallet;
        [SerializeField] CleaningBrush brush;
        [SerializeField] WashStation station;
        [SerializeField, Tooltip("Market items multiply the upgraded brush values.")] ItemManager items;

        readonly Dictionary<UpgradeDefinition, int> levels = new Dictionary<UpgradeDefinition, int>();

        public event Action Changed;

        public IEnumerable<UpgradeDefinition> Definitions
        {
            get
            {
                yield return cleaningPower;
                yield return brushRadius;
                yield return duckValue;
                yield return rareChance;
            }
        }

        void OnEnable()
        {
            items.Changed += Apply;
        }

        void OnDisable()
        {
            items.Changed -= Apply;
        }

        void Start()
        {
            Apply();
        }

        public int GetLevel(UpgradeDefinition upgrade) => levels.TryGetValue(upgrade, out int level) ? level : 0;

        public bool IsMaxed(UpgradeDefinition upgrade) => GetLevel(upgrade) >= upgrade.MaxLevel;

        public int NextCost(UpgradeDefinition upgrade) => upgrade.CostAt(GetLevel(upgrade));

        public bool TryBuy(UpgradeDefinition upgrade)
        {
            if (IsMaxed(upgrade) || !wallet.TrySpend(NextCost(upgrade))) return false;
            SetLevel(upgrade, GetLevel(upgrade) + 1);
            return true;
        }

        /// <summary>Sets a level directly (used when loading a save).</summary>
        public void SetLevel(UpgradeDefinition upgrade, int level)
        {
            levels[upgrade] = Mathf.Clamp(level, 0, upgrade.MaxLevel);
            Apply();
            Changed?.Invoke();
        }

        void Apply()
        {
            brush.Strength = cleaningPower.ValueAt(GetLevel(cleaningPower)) * items.StrengthMultiplier;
            brush.Radius = brushRadius.ValueAt(GetLevel(brushRadius)) * items.RadiusMultiplier;
            station.CoinsPerDuck = Mathf.RoundToInt(duckValue.ValueAt(GetLevel(duckValue)));
            station.RareLevel = GetLevel(rareChance);
        }
    }
}
