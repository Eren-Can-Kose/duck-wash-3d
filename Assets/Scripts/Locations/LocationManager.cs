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
        [SerializeField, Tooltip("Default tub and water, hidden by environments that bring their own.")] GameObject[] defaultTub;
        [SerializeField] Transform belt;
        [SerializeField] GameObject beltTrack;

        GameObject environment;
        Pose defaultCamera;
        Pose defaultBelt;

        public IReadOnlyList<LocationDefinition> Locations => locations;
        public LocationDefinition Current { get; private set; }

        public event Action Changed;

        public bool IsUnlocked(LocationDefinition location) => station.DucksCleaned >= location.DucksRequired;

        void Awake()
        {
            defaultCamera = new Pose(sceneCamera.transform.position, sceneCamera.transform.rotation);
            defaultBelt = new Pose(belt.position, belt.rotation);
        }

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
            ApplyLayout(environment != null ? environment.GetComponent<EnvironmentLayout>() : null);
            Changed?.Invoke();
        }

        void ApplyLayout(EnvironmentLayout layout)
        {
            bool showTub = layout == null || !layout.HideDefaultTub;
            foreach (GameObject part in defaultTub) part.SetActive(showTub);

            Pose cameraPose = layout != null && layout.CameraPose != null
                ? new Pose(layout.CameraPose.position, layout.CameraPose.rotation)
                : defaultCamera;
            sceneCamera.transform.SetPositionAndRotation(cameraPose.position, cameraPose.rotation);

            Pose beltPose = layout != null && layout.BeltPose != null
                ? new Pose(layout.BeltPose.position, layout.BeltPose.rotation)
                : defaultBelt;
            belt.SetPositionAndRotation(beltPose.position, beltPose.rotation);
            beltTrack.SetActive(layout == null || !layout.HideBeltTrack);
        }
    }
}
