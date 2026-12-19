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
            UiPalette.InkSoft, UiPalette.Aqua, UiPalette.PinkLight, UiPalette.Pink,
        };

        [SerializeField] DuckType type;
        [SerializeField] CollectionManager collection;
        [SerializeField] Image iconImage;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text descriptionText;
        [SerializeField] Image rarityPill;
        [SerializeField] TMP_Text rarityText;
        [SerializeField] TMP_Text masteryText;
        [SerializeField] Image[] masteryPips;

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
                iconImage.color = new Color(UiPalette.Ink.r, UiPalette.Ink.g, UiPalette.Ink.b, 0.78f);
                titleText.text = "???";
                descriptionText.text = type.IsSecret ? $"Gizli: {type.Hint}" : "Henüz bulunmadı.";
                masteryText.text = "";
                SetPips(0, false);
                return;
            }

            // Full-colour 3D studio portraits render cleanly at pure white tint.
            iconImage.color = Color.white;
            titleText.text = type.Title;
            int next = collection.NextMasteryAt(type);
            int level = collection.Mastery(type);
            string progress = next > 0 ? $"{collection.Count(type)}/{next} yıkama" : $"{collection.Count(type)} yıkama (maks.)";
            descriptionText.text = $"{progress}\nVitrin: +{collection.IncomeOf(type):0.#}/dk • ×{type.RewardMultiplier:0.#} ödül";
            masteryText.text = $"Usta {level}/{CollectionManager.MasteryThresholds.Length}";
            SetPips(level, true);
        }

        void SetPips(int level, bool visible)
        {
            if (masteryPips == null) return;
            for (int i = 0; i < masteryPips.Length; i++)
            {
                if (masteryPips[i] == null) continue;
                masteryPips[i].transform.parent.gameObject.SetActive(visible);
                masteryPips[i].color = i < level ? UiPalette.Pink : UiPalette.Tile;
            }
        }
    }
}
