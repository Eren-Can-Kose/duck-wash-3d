using System;
using DuckWash.Cleaning;
using UnityEngine;

namespace DuckWash.Gameplay
{
    /// <summary>Köpürt!: a meter that fills while scrubbing; when full, one tap gives a few seconds of a huge, strong brush.</summary>
    public class FoamAbility : MonoBehaviour
    {
        [SerializeField] CleaningBrush brush;
        [SerializeField] BoostManager boosts;
        [SerializeField, Tooltip("Seconds of scrubbing to fill the meter.")] float fillSeconds = 20f;
        [SerializeField] float duration = 6f;

        public float Meter { get; private set; }
        public float Duration => duration;
        public bool IsReady => Meter >= 1f && !boosts.FoamActive;

        /// <summary>Raised when Köpürt! is used.</summary>
        public event Action Activated;

        public void Load(float meter) => Meter = Mathf.Clamp01(meter);

        void Update()
        {
            if (brush.IsScrubbing && !boosts.FoamActive) Meter = Mathf.Min(1f, Meter + Time.deltaTime / fillSeconds);
        }

        public bool TryActivate()
        {
            if (!IsReady) return false;
            Meter = 0f;
            boosts.ActivateFoam(duration);
            Activated?.Invoke();
            return true;
        }
    }
}
