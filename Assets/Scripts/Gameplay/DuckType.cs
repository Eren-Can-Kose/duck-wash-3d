using UnityEngine;

namespace DuckWash.Gameplay
{
    /// <summary>
    /// One kind of duck: how its clean surface looks, what it wears, how much it pays and how often it shows up.
    /// The classic duck has no chance values; rare types are rolled with baseChance + chancePerLevel × Rare Chance level.
    /// </summary>
    [CreateAssetMenu(menuName = "Duck Wash/Duck Type", fileName = "DuckType")]
    public class DuckType : ScriptableObject
    {
        [SerializeField, Tooltip("Stable save key. Do not change after release.")] string id = "classic";
        [SerializeField] string title = "Klasik Sarı Ördek";
        [SerializeField, Min(0f)] float rewardMultiplier = 1f;

        [Header("Clean surface")]
        [SerializeField] Color cleanColor = Color.white;
        [SerializeField, Range(0f, 1f), Tooltip("0 = tint the texture, 1 = repaint it in cleanColor (keeps shading from the texture).")]
        float recolor;
        [SerializeField, Range(0f, 2f)] float cleanSpecular = 0.9f;
        [SerializeField, Range(4f, 256f)] float cleanGloss = 80f;

        [Header("Rarity (rare types only)")]
        [SerializeField, Range(0f, 1f)] float baseChance;
        [SerializeField, Range(0f, 1f)] float chancePerLevel;

        [Header("Visual")]
        [SerializeField, Tooltip("Spawned as a child of the duck. Must have no colliders.")] GameObject accessory;

        public string Id => id;
        public string Title => title;
        public float RewardMultiplier => rewardMultiplier;
        public Color CleanColor => cleanColor;
        public float Recolor => recolor;
        public float CleanSpecular => cleanSpecular;
        public float CleanGloss => cleanGloss;
        public GameObject Accessory => accessory;

        public bool IsRare => baseChance > 0f || chancePerLevel > 0f;

        public float ChanceAt(int rareLevel) => baseChance + chancePerLevel * rareLevel;
    }
}
