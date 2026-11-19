using System;
using System.Collections.Generic;
using DuckWash.Gameplay;
using UnityEngine;

namespace DuckWash.Locations
{
    /// <summary>
    /// Which location the player washes at: sets the station's coin multiplier and featured rare type,
    /// swaps the props around the tub and the sky colour. Locations unlock by total ducks washed.
    /// </summary>
    public class LocationManager : MonoBehaviour
    {
        const string LocationKey = "location";

        [SerializeField] WashStation station;
        [SerializeField] LocationDefinition[] locations;
        [SerializeField] Transform environmentAnchor;
        [SerializeField] Camera sceneCamera;

        GameObject environment;

        public IReadOnlyList<LocationDefinition> Locations => locations;
        public LocationDefinition Current { get; private set; }

        public event Action Changed;

        public bool IsUnlocked(LocationDefinition location) => station.DucksCleaned >= location.DucksRequired;

        void Start()
        {
            string saved = PlayerPrefs.GetString(LocationKey, "");
            LocationDefinition start = locations[0];
            foreach (LocationDefinition location in locations)
                if (location.Id == saved && IsUnlocked(location)) start = location;
            Apply(start);
        }

        public bool Travel(LocationDefinition location)
        {
            if (location == Current || !IsUnlocked(location)) return false;
            Apply(location);
            PlayerPrefs.SetString(LocationKey, location.Id);
            return true;
        }

        void Apply(LocationDefinition location)
        {
            Current = location;
            station.LocationMultiplier = location.CoinMultiplier;
            station.FeaturedType = location.FeaturedType;
            sceneCamera.backgroundColor = location.Background;
            if (environment != null) Destroy(environment);
            environment = location.Environment != null ? Instantiate(location.Environment, environmentAnchor, false) : null;
            Changed?.Invoke();
        }
    }
}
