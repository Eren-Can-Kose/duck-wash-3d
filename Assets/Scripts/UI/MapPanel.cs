using DuckWash.Locations;
using TMPro;
using UnityEngine;

namespace DuckWash.UI
{
    /// <summary>"Harita" modal: the list of locations; travelling closes the map.</summary>
    public class MapPanel : ModalPanel
    {
        [SerializeField] LocationManager locations;
        [SerializeField] TMP_Text currentText;

        void OnEnable()
        {
            locations.Changed += OnTravelled;
        }

        void OnDisable() => locations.Changed -= OnTravelled;

        protected override void OnOpened() => Show();

        void OnTravelled()
        {
            Show();
            if (IsOpen) Close();
        }

        void Show()
        {
            if (locations.Current != null) currentText.text = $"{locations.Current.Title} • ×{locations.Current.CoinMultiplier:0.#} altın";
        }
    }
}
