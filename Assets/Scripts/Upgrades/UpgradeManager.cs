using System.Collections.Generic;
using DuckWash.Cleaning;
using DuckWash.Gameplay;
using DuckWash.Items;
using UnityEngine;

namespace DuckWash.Upgrades
{
    /// <summary>
    /// The hand-washing upgrades: pushes brush strength, brush radius and coins per duck into the systems they affect,
    /// combined with market item multipliers and Köpürt!.
    /// </summary>
    public class UpgradeManager : UpgradeTrack
    {
        [SerializeField] UpgradeDefinition cleaningPower;
        [SerializeField] UpgradeDefinition brushRadius;
        [SerializeField] UpgradeDefinition duckValue;

        [SerializeField] CleaningBrush brush;
        [SerializeField] WashStation station;
        [SerializeField, Tooltip("Market items multiply the upgraded brush values.")] ItemManager items;
        [SerializeField, Tooltip("Köpürt! multiplies the brush too.")] BoostManager boosts;

        public override IEnumerable<UpgradeDefinition> Definitions
        {
            get
            {
                yield return cleaningPower;
                yield return brushRadius;
                yield return duckValue;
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

        void Start() => Apply();

        public override string LockReason(UpgradeDefinition upgrade) =>
            upgrade.RequiredItem != null && !items.IsOwned(upgrade.RequiredItem) ? $"Önce {upgrade.RequiredItem.Title} satın al." : null;

        protected override void Apply()
        {
            brush.Strength = cleaningPower.ValueAt(GetLevel(cleaningPower)) * items.StrengthMultiplier * boosts.StrengthMultiplier;
            brush.Radius = brushRadius.ValueAt(GetLevel(brushRadius)) * items.RadiusMultiplier * boosts.RadiusMultiplier;
            station.CoinsPerDuck = Mathf.RoundToInt(duckValue.ValueAt(GetLevel(duckValue)));
        }
    }
}
