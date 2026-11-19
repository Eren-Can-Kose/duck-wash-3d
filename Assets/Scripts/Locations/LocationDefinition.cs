using DuckWash.Gameplay;
using UnityEngine;

namespace DuckWash.Locations
{
    /// <summary>A washing location on the map: unlocked by total ducks washed, pays more and favours one rare type.</summary>
    [CreateAssetMenu(menuName = "Duck Wash/Location", fileName = "Location")]
    public class LocationDefinition : ScriptableObject
    {
        [SerializeField, Tooltip("Stable save key. Do not change after release.")] string id = "bathtub";
        [SerializeField] string title = "Küvet";
        [SerializeField, TextArea] string description = "";
        [SerializeField] Sprite icon;
        [SerializeField, Min(0)] int ducksRequired;
        [SerializeField, Min(1f)] float coinMultiplier = 1f;
        [SerializeField, Tooltip("This rare type's chance is doubled here (optional).")] DuckType featuredType;

        [Header("Look")]
        [SerializeField] Color background = new Color(0.55f, 0.8f, 0.95f);
        [SerializeField, Tooltip("Props placed around the tub (no colliders). Empty = plain bathroom.")] GameObject environment;

        public string Id => id;
        public string Title => title;
        public string Description => description;
        public Sprite Icon => icon;
        public int DucksRequired => ducksRequired;
        public float CoinMultiplier => coinMultiplier;
        public DuckType FeaturedType => featuredType;
        public Color Background => background;
        public GameObject Environment => environment;
    }
}
