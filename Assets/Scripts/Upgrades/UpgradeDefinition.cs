using DuckWash.Items;
using UnityEngine;

namespace DuckWash.Upgrades
{
    /// <summary>
    /// Tuning data for one upgrade track. Both value and cost grow geometrically per level:
    /// value(level) = baseValue * valueGrowth^level, cost(level) = baseCost * costGrowth^level.
    /// </summary>
    [CreateAssetMenu(menuName = "Duck Wash/Upgrade Definition", fileName = "Upgrade")]
    public class UpgradeDefinition : ScriptableObject
    {
        [SerializeField, Tooltip("Stable save key. Do not change after release.")] string id = "upgrade";
        [SerializeField] string title = "Upgrade";
        [SerializeField, TextArea] string description = "";
        [SerializeField] Sprite icon;
        [SerializeField, Min(0)] int maxLevel = 10;
        [SerializeField, Tooltip("Optional: the upgrade can only be bought once this market item is owned.")] ItemDefinition requiredItem;

        [Header("Effect")]
        [SerializeField] float baseValue = 1f;
        [SerializeField, Min(1f)] float valueGrowth = 1.1f;

        [Header("Cost")]
        [SerializeField, Min(1)] int baseCost = 20;
        [SerializeField, Min(1f)] float costGrowth = 1.5f;

        public string Id => id;
        public string Title => title;
        public string Description => description;
        public Sprite Icon => icon;
        public int MaxLevel => maxLevel;
        public ItemDefinition RequiredItem => requiredItem;

        public float ValueAt(int level) => baseValue * Mathf.Pow(valueGrowth, level);

        /// <summary>Price of going from <paramref name="level"/> to the next level.</summary>
        public int CostAt(int level) => Mathf.RoundToInt(baseCost * Mathf.Pow(costGrowth, level));
    }
}
