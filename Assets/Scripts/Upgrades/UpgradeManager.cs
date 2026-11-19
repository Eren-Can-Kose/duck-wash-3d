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
        [SerializeField, Tooltip("Mini Robot scrub strength; listed once the robot is bought.")] UpgradeDefinition robotSpeed;

        [SerializeField] Wallet wallet;
        [SerializeField] CleaningBrush brush;
        [SerializeField] WashStation station;
        [SerializeField, Tooltip("Market items multiply the upgraded brush values.")] ItemManager items;
        [SerializeField, Tooltip("Köpürt! multiplies the brush too.")] BoostManager boosts;
        [SerializeField] MiniRobot robot;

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
                if (robotSpeed != null) yield return robotSpeed;
            }
        }

        void OnEnable()
        {
            items.Changed += Apply;
            boosts.Changed += Apply;
        }

        void OnDisable()
        {
            items.Changed -= Apply;
            boosts.Changed -= Apply;
        }

        void Start()
        {
            Apply();
        }

        public int GetLevel(UpgradeDefinition upgrade) => levels.TryGetValue(upgrade, out int level) ? level : 0;

        /// <summary>True while the upgrade's required market item is not owned yet.</summary>
        public bool IsLocked(UpgradeDefinition upgrade) => upgrade.RequiredItem != null && !items.IsOwned(upgrade.RequiredItem);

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
            Changed?.Invoke();
        }

        void Apply()
        {
            brush.Strength = cleaningPower.ValueAt(GetLevel(cleaningPower)) * items.StrengthMultiplier * boosts.StrengthMultiplier;
            brush.Radius = brushRadius.ValueAt(GetLevel(brushRadius)) * items.RadiusMultiplier * boosts.RadiusMultiplier;
            station.CoinsPerDuck = Mathf.RoundToInt(duckValue.ValueAt(GetLevel(duckValue)));
            station.RareLevel = GetLevel(rareChance);
            if (robotSpeed != null) robot.Strength = robotSpeed.ValueAt(GetLevel(robotSpeed));
        }
    }
}
