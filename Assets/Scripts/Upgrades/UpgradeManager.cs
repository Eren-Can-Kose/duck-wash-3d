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

        public override string Describe(UpgradeDefinition upgrade)
        {
            int level = GetLevel(upgrade), next = level + 1;
            if (upgrade == cleaningPower)
                return Change(upgrade, $"{upgrade.ValueAt(level):0.#}", $"{upgrade.ValueAt(next):0.#}");
            if (upgrade == brushRadius)
                return Change(upgrade, $"{upgrade.ValueAt(level):0.00}", $"{upgrade.ValueAt(next):0.00}");
            if (upgrade == duckValue)
                return Change(upgrade, $"{Mathf.RoundToInt(upgrade.ValueAt(level))} altın", $"{Mathf.RoundToInt(upgrade.ValueAt(next))} altın");
            return upgrade.Description;
        }

        string Change(UpgradeDefinition upgrade, string now, string next) =>
            IsMaxed(upgrade) ? $"{upgrade.Description} Şu an: {now}" : $"{upgrade.Description} {now} → {next}";

        protected override void Apply()
        {
            brush.Strength = cleaningPower.ValueAt(GetLevel(cleaningPower)) * items.StrengthMultiplier * boosts.StrengthMultiplier;
            brush.Radius = brushRadius.ValueAt(GetLevel(brushRadius)) * items.RadiusMultiplier * boosts.RadiusMultiplier;
            station.CoinsPerDuck = Mathf.RoundToInt(duckValue.ValueAt(GetLevel(duckValue)));
        }
    }
}
