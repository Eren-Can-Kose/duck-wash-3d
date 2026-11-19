using DuckWash.Gameplay;
using DuckWash.Locations;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>One location on the map: bonus info and a Git / Buradasın / locked button.</summary>
    public class MapRow : MonoBehaviour
    {
        [SerializeField] LocationDefinition location;
        [SerializeField] LocationManager manager;
        [SerializeField] WashStation station;
        [SerializeField] Image iconImage;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text descriptionText;
        [SerializeField] Button goButton;
        [SerializeField] TMP_Text goLabel;

        void Awake() => goButton.onClick.AddListener(() => manager.Travel(location));

        void OnEnable()
        {
            manager.Changed += Refresh;
            station.DuckCleaned += OnDuck;
            Refresh();
        }

        void OnDisable()
        {
            manager.Changed -= Refresh;
            station.DuckCleaned -= OnDuck;
        }

        void OnDuck(DuckWash.Cleaning.CleanableSurface duck, int coins) => Refresh();

        void Refresh()
        {
            bool unlocked = manager.IsUnlocked(location);
            bool here = manager.Current == location;
            iconImage.sprite = location.Icon;
            iconImage.color = unlocked ? Color.white : new Color(0.1f, 0.12f, 0.16f, 0.85f);
            titleText.text = location.Title;
            string featured = location.FeaturedType != null ? $" • {location.FeaturedType.Title} ×2 şans" : "";
            descriptionText.text = unlocked
                ? $"{location.Description}\n×{location.CoinMultiplier:0.#} altın{featured}"
                : $"{station.DucksCleaned}/{location.DucksRequired} ördek yıkayınca açılır\n×{location.CoinMultiplier:0.#} altın{featured}";
            goButton.interactable = unlocked && !here;
            goLabel.text = here ? "Buradasın" : unlocked ? "Git" : "Kilitli";
        }
    }
}
