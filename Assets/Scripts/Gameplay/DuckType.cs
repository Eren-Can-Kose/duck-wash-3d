using DuckWash.Cleaning;
using UnityEngine;

namespace DuckWash.Gameplay
{
    public enum DuckRarity { Common, Rare, Epic, Legendary }

    /// <summary>
    /// One kind of duck: how its clean surface looks, what it wears, how much it pays and how often it shows up.
    /// The classic duck has no chance values; rare types are rolled with baseChance + chancePerLevel × Rare Chance level.
    /// The boss type is never rolled: it comes every 10th duck. Secret types come only after their condition is met.
    /// </summary>
    [CreateAssetMenu(menuName = "Duck Wash/Duck Type", fileName = "DuckType")]
    public class DuckType : ScriptableObject
    {
        [SerializeField, Tooltip("Stable save key. Do not change after release.")] string id = "classic";
        [SerializeField] string title = "Klasik Sarı Ördek";
        [SerializeField, Min(0f)] float rewardMultiplier = 1f;
        [SerializeField] DuckRarity rarity = DuckRarity.Common;

        [Header("Clean surface")]
        [SerializeField] Color cleanColor = Color.white;
        [SerializeField, Range(0f, 1f), Tooltip("0 = tint the texture, 1 = repaint it in cleanColor (keeps shading from the texture).")]
        float recolor;
        [SerializeField, Range(0f, 2f)] float cleanSpecular = 0.9f;
        [SerializeField, Range(4f, 256f)] float cleanGloss = 80f;

        [Header("Dirt (boss only — rare ducks keep normal dirt)")]
        [SerializeField] bool customDirt;
        [SerializeField] Color dirtColor = new Color(0.36f, 0.25f, 0.13f);
        [SerializeField] Color dirtColorDark = new Color(0.16f, 0.11f, 0.05f);
        [SerializeField, Range(0.05f, 1f), Tooltip("Brush effect multiplier: lower = takes longer to clean.")] float scrubResistance = 1f;
        [SerializeField, Min(0.1f)] float scale = 1f;

        [Header("Perfect wash")]
        [SerializeField, Min(1f), Tooltip("Cleaning within this many seconds pays the perfect bonus.")] float parTime = 10f;

        [Header("Rarity (rare types only)")]
        [SerializeField, Range(0f, 1f)] float baseChance;
        [SerializeField, Range(0f, 1f)] float chancePerLevel;

        [Header("Special")]
        [SerializeField, Tooltip("Comes every 10th duck instead of being rolled.")] bool isBoss;
        [SerializeField, Tooltip("Hidden in the collection until found; arrives when its condition is met.")] bool secret;
        [SerializeField, Tooltip("Collection hint shown while a secret duck is undiscovered.")] string hint = "";

        [Header("Collection")]
        [SerializeField, Min(0f), Tooltip("Showcase income per minute once discovered, before mastery.")] float incomePerMinute = 1f;

        [Header("Visual")]
        [SerializeField, Tooltip("Own cleanable model (a bath toy). Empty = the rubber duck.")] CleanableSurface model;
        [SerializeField, Tooltip("Spawned as a child of the duck. Must have no colliders.")] GameObject accessory;

        public string Id => id;
        public string Title => title;
        public float RewardMultiplier => rewardMultiplier;
        public DuckRarity Rarity => rarity;
        public Color CleanColor => cleanColor;
        public float Recolor => recolor;
        public float CleanSpecular => cleanSpecular;
        public float CleanGloss => cleanGloss;
        public bool CustomDirt => customDirt;
        public Color DirtColor => dirtColor;
        public Color DirtColorDark => dirtColorDark;
        public float ScrubResistance => scrubResistance;
        public float Scale => scale;
        public float ParTime => parTime;
        public bool IsBoss => isBoss;
        public bool IsSecret => secret;
        public string Hint => hint;
        public float IncomePerMinute => incomePerMinute;
        public GameObject Accessory => accessory;
        public CleanableSurface Model => model;

        /// <summary>Gets a banner and sparkle on arrival.</summary>
        public bool IsRare => baseChance > 0f || chancePerLevel > 0f || secret;

        public float ChanceAt(int rareLevel) => baseChance + chancePerLevel * rareLevel;
    }
}
