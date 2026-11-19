using DuckWash.Cleaning;
using DuckWash.Gameplay;
using DuckWash.Items;
using UnityEngine;

namespace DuckWash.Feedback
{
    /// <summary>
    /// The "juice" of cleaning: foam and droplets under the finger, a ring showing brush size,
    /// a looping scrub sound, light haptics while scrubbing, and a sparkle burst when a duck is done.
    /// Foam density follows the brush strength, so the Cleaning Power upgrade is visible.
    /// </summary>
    public class CleaningFeedback : MonoBehaviour
    {
        [SerializeField] CleaningBrush brush;
        [SerializeField] WashStation station;

        [Header("Visuals")]
        [SerializeField] ParticleSystem foam;
        [SerializeField] ParticleSystem sparkle;
        [SerializeField] LineRenderer brushRing;
        [SerializeField, Tooltip("Foam particles per second at the starting brush strength.")] float foamRate = 70f;
        [SerializeField, Tooltip("Brush strength that produces the base foam rate.")] float referenceStrength = 8f;

        [Header("Audio")]
        [SerializeField] AudioSource scrubLoop;
        [SerializeField, Range(0f, 1f)] float scrubVolume = 0.55f;
        [SerializeField] float volumeFadeSpeed = 5f;

        [Header("Haptics")]
        [SerializeField, Tooltip("Used when no tool is held.")] float hapticInterval = 0.09f;

        [Header("Tools")]
        [SerializeField, Tooltip("The held tool picks the scrub loop and haptic rhythm.")] ItemManager items;

        float foamBudget;
        float nextHapticTime;
        AudioClip defaultLoop;

        void Awake() => defaultLoop = scrubLoop.clip;

        void OnEnable()
        {
            station.DuckCleaned += OnDuckCleaned;
            station.DuckArrived += OnDuckArrived;
            items.Changed += ApplyTool;
            ApplyTool();
        }

        void OnDisable()
        {
            station.DuckCleaned -= OnDuckCleaned;
            station.DuckArrived -= OnDuckArrived;
            items.Changed -= ApplyTool;
        }

        float HapticInterval => items.EquippedTool != null ? items.EquippedTool.HapticInterval : hapticInterval;

        /// <summary>Swaps the scrub loop for the held tool's own sound (or the default one).</summary>
        void ApplyTool()
        {
            AudioClip clip = items.EquippedTool != null && items.EquippedTool.ScrubLoop != null ? items.EquippedTool.ScrubLoop : defaultLoop;
            if (scrubLoop.clip == clip) return;
            scrubLoop.clip = clip;
            if (clip != null) scrubLoop.Play();
        }

        void OnDuckArrived(DuckType type)
        {
            if (!type.IsRare && !type.IsBoss) return;
            sparkle.transform.position = station.CurrentDuck.transform.position;
            sparkle.Play();
        }

        void LateUpdate()
        {
            bool active = brush.IsScrubbing;
            Vector3 point = brush.ScrubPoint;
            Vector3 normal = brush.ScrubNormal;

            brushRing.enabled = active;
            if (active)
            {
                brushRing.transform.SetPositionAndRotation(point + normal * 0.005f, Quaternion.LookRotation(normal));
                brushRing.transform.localScale = Vector3.one * brush.Radius;
                EmitFoam(point, normal);
            }
            else
            {
                foamBudget = 0f;
            }

            scrubLoop.volume = Mathf.MoveTowards(scrubLoop.volume, active ? scrubVolume : 0f, volumeFadeSpeed * Time.deltaTime);

            if (active && Time.unscaledTime >= nextHapticTime)
            {
                Haptics.Light();
                nextHapticTime = Time.unscaledTime + HapticInterval;
            }
        }

        void EmitFoam(Vector3 point, Vector3 normal)
        {
            foamBudget += foamRate * (brush.Strength / referenceStrength) * Time.deltaTime;
            int count = Mathf.FloorToInt(foamBudget);
            foamBudget -= count;

            var emit = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                emit.position = point + Random.insideUnitSphere * (brush.Radius * 0.6f);
                emit.velocity = (normal + Random.insideUnitSphere * 0.7f) * Random.Range(0.2f, 1.1f);
                foam.Emit(emit, 1);
            }
        }

        void OnDuckCleaned(CleanableSurface duck, int coins)
        {
            sparkle.transform.position = duck.transform.position;
            sparkle.Play();
            Haptics.Strong();
        }
    }
}
