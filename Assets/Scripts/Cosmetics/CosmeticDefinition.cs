using UnityEngine;

namespace DuckWash.Cosmetics
{
    public enum CosmeticCategory { Tub, Water, Foam, Tool }

    /// <summary>A purely visual colour option bought with coins; one is worn per category. Cost 0 = the default look.</summary>
    [CreateAssetMenu(menuName = "Duck Wash/Cosmetic", fileName = "Cosmetic")]
    public class CosmeticDefinition : ScriptableObject
    {
        [SerializeField, Tooltip("Stable save key. Do not change after release.")] string id = "cosmetic";
        [SerializeField] string title = "Kozmetik";
        [SerializeField] CosmeticCategory category;
        [SerializeField, Min(0)] int cost = 100;
        [SerializeField] Color color = Color.white;
        [SerializeField, Tooltip("Water only: the deep colour.")] Color secondColor = Color.white;

        public string Id => id;
        public string Title => title;
        public CosmeticCategory Category => category;
        public int Cost => cost;
        public Color Color => color;
        public Color SecondColor => secondColor;
    }
}
