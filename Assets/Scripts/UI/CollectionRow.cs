using DuckWash.Collection;
using DuckWash.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>One duck type in the collection: tinted icon (black silhouette until found), rarity, mastery and income.</summary>
    public class CollectionRow : MonoBehaviour
    {
        static readonly string[] RarityNames = { "Yaygın", "Nadir", "Epik", "Efsanevi" };
        static readonly Color[] RarityColors =
        {
            new Color32(0x94, 0xA3, 0xB8, 255), new Color32(0x0E, 0xA5, 0xE9, 255),
            new Color32(0xA8, 0x55, 0xF7, 255), new Color32(0xF5, 0x9E, 0x0B, 255),
        };

        [SerializeField] DuckType type;
        [SerializeField] CollectionManager collection;
        [SerializeField] Image iconImage;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text descriptionText;
        [SerializeField] Image rarityPill;
        [SerializeField] TMP_Text rarityText;
        [SerializeField] TMP_Text masteryText;

        void OnEnable()
        {
            collection.Changed += Refresh;
            Refresh();
        }

        void OnDisable() => collection.Changed -= Refresh;

        void Refresh()
        {
            int rarity = (int)type.Rarity;
            rarityText.text = RarityNames[rarity];
            rarityPill.color = RarityColors[rarity];

            if (!collection.IsDiscovered(type))
            {
                iconImage.color = new Color(0.1f, 0.12f, 0.16f, 0.9f);
                titleText.text = "???";
                descriptionText.text = type.IsSecret ? $"Gizli: {type.Hint}" : "Henüz bulunmadı.";
                masteryText.text = "";
                return;
            }

            iconImage.color = type.Recolor > 0f ? type.CleanColor : Color.white;
            titleText.text = type.Title;
            int next = collection.NextMasteryAt(type);
            string progress = next > 0 ? $"{collection.Count(type)}/{next} yıkama" : $"{collection.Count(type)} yıkama (maks.)";
            descriptionText.text = $"{progress}\nVitrin: +{collection.IncomeOf(type):0.#}/dk • ×{type.RewardMultiplier:0.#} ödül";
            masteryText.text = $"Usta {collection.Mastery(type)}/{CollectionManager.MasteryThresholds.Length}";
        }
    }
}
