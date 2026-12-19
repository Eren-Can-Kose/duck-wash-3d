using DuckWash.Cleaning;
using DuckWash.Gameplay;
using DuckWash.Items;
using UnityEngine;

namespace DuckWash.Feedback
{
    /// <summary>
    /// Layered AAA-feel cleaning juice:
    /// - Creamy soap suds (Foam), buoyant iridescent SoapBubbles, stretched glistening WaterSpray droplets,
    ///   and wet MudFlakes flung off ONLY while hitting real dirt!
    /// - Tool-specific VFX signatures (Toothbrush fine mist, Sponge lush bubbles, Pressure Washer water jet,
    ///   Sonic Brush vibrating shimmer glints).
    /// - Multi-layered clean completion celebration (expanding luminous CompleteRing halo + diamond Sparkle burst +
    ///   buoyant SoapBubbles + extra golden crown burst on Kusursuz / Perfect Wash) & dramatic water crown splash.
    /// </summary>
    public class CleaningFeedback : MonoBehaviour
    {
        [SerializeField] CleaningBrush brush;
        [SerializeField] WashStation station;
        [SerializeField] FoamAbility foamAbility;

        [Header("Layered VFX")]
        [SerializeField] ParticleSystem foam;
        [SerializeField] ParticleSystem soapBubbles;
        [SerializeField] ParticleSystem waterSpray;
        [SerializeField] ParticleSystem mudFlakes;
        [SerializeField] ParticleSystem sparkle;
        [SerializeField] ParticleSystem completeRing;
        [SerializeField] LineRenderer brushRing;
        [SerializeField, Tooltip("Foam particles per second at reference brush strength.")] float foamRate = 68f;
        [SerializeField, Tooltip("Brush strength that produces the base foam rate.")] float referenceStrength = 13f;

        [Header("Audio")]
        [SerializeField] AudioSource scrubLoop;
        [SerializeField, Range(0f, 1f)] float scrubVolume = 0.55f;
        [SerializeField] float volumeFadeSpeed = 5f;

        [Header("Haptics")]
        [SerializeField, Tooltip("Used when no tool is held.")] float hapticInterval = 0.09f;

        [Header("Tools")]
        [SerializeField, Tooltip("The held tool picks the scrub loop, haptic rhythm, and VFX signature.")] ItemManager items;

        float foamBudget;
        float bubbleBudget;
        float sprayBudget;
        float mudBudget;
        float glintBudget;
        float nextHapticTime;
        AudioClip defaultLoop;

        void Awake() => defaultLoop = scrubLoop.clip;

        void OnEnable()
        {
            station.DuckCleaned += OnDuckCleaned;
            station.PerfectWash += OnPerfectWash;
            station.DuckArrived += OnDuckArrived;
            station.DuckSplashed += OnDuckSplashed;
            items.Changed += ApplyTool;
            if (foamAbility != null) foamAbility.Activated += OnFoamAbilityActivated;
            ApplyTool();
        }

        void OnDisable()
        {
            station.DuckCleaned -= OnDuckCleaned;
            station.PerfectWash -= OnPerfectWash;
            station.DuckArrived -= OnDuckArrived;
            station.DuckSplashed -= OnDuckSplashed;
            items.Changed -= ApplyTool;
            if (foamAbility != null) foamAbility.Activated -= OnFoamAbilityActivated;
        }

        float HapticInterval => items.EquippedTool != null ? items.EquippedTool.HapticInterval : hapticInterval;

        string ToolId => items != null && items.EquippedTool != null ? items.EquippedTool.Id : "toothbrush";

        void ApplyTool()
        {
            AudioClip clip = items.EquippedTool != null && items.EquippedTool.ScrubLoop != null ? items.EquippedTool.ScrubLoop : defaultLoop;
            if (scrubLoop.clip == clip) return;
            scrubLoop.clip = clip;
            if (clip != null) scrubLoop.Play();
        }

        void OnDuckArrived(DuckType type)
        {
            if (station.CurrentDuck == null) return;
            if (!type.IsRare && !type.IsBoss) return;
            Vector3 pos = station.CurrentDuck.transform.position;
            EmitSparkleBurst(pos, type.IsBoss ? 30 : 20, type.IsBoss ? new Color(1f, 0.72f, 0.30f) : new Color(1f, 0.94f, 0.55f));
            EmitShockRing(pos, type.IsBoss ? new Color(1f, 0.65f, 0.25f, 0.9f) : new Color(1f, 0.92f, 0.55f, 0.85f), 2.4f);
        }

        void LateUpdate()
        {
            bool active = brush.IsScrubbing;
            Vector3 point = brush.ScrubPoint;
            Vector3 normal = brush.ScrubNormal;

            brushRing.enabled = active;
            if (active)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 16f) * 0.04f;
                brushRing.transform.SetPositionAndRotation(point + normal * 0.008f, Quaternion.LookRotation(normal));
                brushRing.transform.localScale = Vector3.one * (brush.Radius * pulse);
                EmitScrubVfx(point, normal);
            }
            else
            {
                foamBudget = bubbleBudget = sprayBudget = mudBudget = glintBudget = 0f;
            }

            scrubLoop.volume = Mathf.MoveTowards(scrubLoop.volume, active ? scrubVolume : 0f, volumeFadeSpeed * Time.deltaTime);

            if (active && Time.unscaledTime >= nextHapticTime)
            {
                Haptics.Light();
                nextHapticTime = Time.unscaledTime + HapticInterval;
            }
        }

        void EmitScrubVfx(Vector3 point, Vector3 normal)
        {
            float dt = Time.deltaTime;
            float powerScale = Mathf.Clamp(brush.Strength / Mathf.Max(1f, referenceStrength), 0.7f, 2.6f);
            bool hitDirt = brush.ScrubSurface != null && brush.ScrubSurface.LastScrubHitDirt;
            string tool = ToolId;

            // Tool-specific multi-layer rates
            float foamMult = tool == "sponge" ? 1.45f : tool == "pressure_washer" ? 0.85f : 1.0f;
            float bubbleMult = tool == "sponge" ? 1.55f : tool == "sonic_brush" ? 1.40f : 1.0f;
            float sprayMult = tool == "pressure_washer" ? 2.40f : tool == "sonic_brush" ? 1.35f : 1.0f;
            float glintMult = tool == "sonic_brush" ? 2.1f : 1.0f;

            // 1. Creamy Soap Suds (Foam)
            foamBudget += foamRate * powerScale * foamMult * dt;
            int foamCount = Mathf.FloorToInt(foamBudget);
            foamBudget -= foamCount;
            if (foam != null && foamCount > 0)
            {
                var emit = new ParticleSystem.EmitParams();
                for (int i = 0; i < foamCount; i++)
                {
                    emit.position = point + Random.insideUnitSphere * (brush.Radius * 0.62f);
                    emit.velocity = (normal * 0.75f + Random.insideUnitSphere * 0.65f) * Random.Range(0.22f, 0.95f);
                    foam.Emit(emit, 1);
                }
            }

            // 2. Buoyant Iridescent Soap Bubbles
            bubbleBudget += 16f * powerScale * bubbleMult * dt;
            int bubbleCount = Mathf.FloorToInt(bubbleBudget);
            bubbleBudget -= bubbleCount;
            if (soapBubbles != null && bubbleCount > 0)
            {
                var emit = new ParticleSystem.EmitParams();
                for (int i = 0; i < bubbleCount; i++)
                {
                    emit.position = point + normal * 0.04f + Random.insideUnitSphere * (brush.Radius * 0.55f);
                    emit.velocity = normal * Random.Range(0.25f, 0.75f) + Vector3.up * Random.Range(0.25f, 0.65f) + Random.insideUnitSphere * 0.28f;
                    soapBubbles.Emit(emit, 1);
                }
            }

            // 3. Glistening Stretched Water Spray Droplets
            sprayBudget += 28f * powerScale * sprayMult * dt;
            int sprayCount = Mathf.FloorToInt(sprayBudget);
            sprayBudget -= sprayCount;
            if (waterSpray != null && sprayCount > 0)
            {
                float speedMin = tool == "pressure_washer" ? 1.35f : 0.65f;
                float speedMax = tool == "pressure_washer" ? 2.65f : 1.45f;
                var emit = new ParticleSystem.EmitParams();
                for (int i = 0; i < sprayCount; i++)
                {
                    Vector3 tangent = Vector3.Cross(normal, Random.onUnitSphere).normalized;
                    emit.position = point + Random.insideUnitSphere * (brush.Radius * 0.45f);
                    emit.velocity = (normal * 0.85f + tangent * Random.Range(0.35f, 0.85f) + Vector3.up * 0.35f).normalized * Random.Range(speedMin, speedMax);
                    waterSpray.Emit(emit, 1);
                }
            }

            // 4. Wet Mud Flakes — ONLY flung off when actually stripping dirt off the duck!
            if (hitDirt && mudFlakes != null)
            {
                mudBudget += 32f * powerScale * dt;
                int mudCount = Mathf.FloorToInt(mudBudget);
                mudBudget -= mudCount;
                if (mudCount > 0)
                {
                    var emit = new ParticleSystem.EmitParams();
                    for (int i = 0; i < mudCount; i++)
                    {
                        emit.position = point + Random.insideUnitSphere * (brush.Radius * 0.38f);
                        emit.velocity = (normal * 0.75f + Random.insideUnitSphere * 0.75f + Vector3.up * 0.35f) * Random.Range(0.65f, 1.55f);
                        mudFlakes.Emit(emit, 1);
                    }
                }
            }
            else
            {
                // Clean surface reward: delicate diamond micro-glints twinkle off freshly polished rubber!
                glintBudget += 8f * glintMult * dt;
                int glints = Mathf.FloorToInt(glintBudget);
                glintBudget -= glints;
                if (sparkle != null && glints > 0)
                {
                    var emit = new ParticleSystem.EmitParams();
                    for (int i = 0; i < glints; i++)
                    {
                        emit.position = point + normal * 0.06f + Random.insideUnitSphere * (brush.Radius * 0.5f);
                        emit.velocity = normal * Random.Range(0.15f, 0.45f) + Vector3.up * 0.25f;
                        emit.startSize = Random.Range(0.08f, 0.16f);
                        emit.startLifetime = Random.Range(0.28f, 0.48f);
                        emit.startColor = new Color(0.92f, 0.99f, 1f, 1f);
                        sparkle.Emit(emit, 1);
                    }
                }
            }
        }

        void OnFoamAbilityActivated()
        {
            if (station == null || station.CurrentDuck == null) return;
            Vector3 center = station.CurrentDuck.transform.position;
            if (foam != null)
            {
                var emit = new ParticleSystem.EmitParams();
                for (int i = 0; i < 48; i++)
                {
                    Vector3 dir = Random.onUnitSphere;
                    dir.y = Mathf.Abs(dir.y) * 0.75f + 0.15f;
                    emit.position = center + dir * Random.Range(0.15f, 0.45f);
                    emit.velocity = dir * Random.Range(0.6f, 1.5f);
                    foam.Emit(emit, 1);
                }
            }
            if (soapBubbles != null)
            {
                var emit = new ParticleSystem.EmitParams();
                for (int i = 0; i < 24; i++)
                {
                    Vector3 dir = Random.onUnitSphere;
                    dir.y = Mathf.Abs(dir.y) * 0.85f + 0.25f;
                    emit.position = center + dir * Random.Range(0.18f, 0.50f);
                    emit.velocity = dir * Random.Range(0.45f, 1.25f);
                    soapBubbles.Emit(emit, 1);
                }
            }
            EmitShockRing(center, new Color(0.75f, 0.96f, 1f, 0.9f), 2.1f);
        }

        void OnDuckSplashed(Vector3 worldPos)
        {
            Vector3 waterLine = new Vector3(worldPos.x, -0.34f, worldPos.z);

            // Realistic radial water-crown droplet splash
            if (waterSpray != null)
            {
                var emit = new ParticleSystem.EmitParams();
                for (int i = 0; i < 28; i++)
                {
                    float angle = i / 28f * Mathf.PI * 2f + Random.Range(-0.14f, 0.14f);
                    Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    emit.position = waterLine + radial * Random.Range(0.20f, 0.42f);
                    emit.velocity = radial * Random.Range(0.55f, 1.35f) + Vector3.up * Random.Range(1.1f, 2.2f);
                    waterSpray.Emit(emit, 1);
                }
            }

            // Soft foam collar puff on splash impact
            if (foam != null)
            {
                var emit = new ParticleSystem.EmitParams();
                for (int i = 0; i < 16; i++)
                {
                    float angle = i / 16f * Mathf.PI * 2f + Random.Range(-0.18f, 0.18f);
                    Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    emit.position = waterLine + radial * Random.Range(0.22f, 0.44f);
                    emit.velocity = radial * Random.Range(0.35f, 0.85f) + Vector3.up * Random.Range(0.35f, 0.85f);
                    foam.Emit(emit, 1);
                }
            }

            // Rising bubbles popped free by the plunge
            if (soapBubbles != null)
            {
                var emit = new ParticleSystem.EmitParams();
                for (int i = 0; i < 10; i++)
                {
                    emit.position = waterLine + new Vector3(Random.Range(-0.4f, 0.4f), 0.04f, Random.Range(-0.4f, 0.4f));
                    emit.velocity = Vector3.up * Random.Range(0.45f, 1.05f) + Random.insideUnitSphere * 0.25f;
                    soapBubbles.Emit(emit, 1);
                }
            }
        }

        void OnDuckCleaned(CleanableSurface duck, int coins)
        {
            Vector3 center = duck.transform.position + Vector3.up * 0.12f;

            // 1. Crisp expanding clean aqua shockwave ring
            EmitShockRing(center, new Color(0.26f, 0.84f, 0.96f, 0.90f), 2.15f);

            // 2. Crisp 4-point golden-aqua diamond starlight burst (vivid even over bright white porcelain!)
            EmitSparkleBurst(center, 34, new Color(1f, 0.78f, 0.12f, 1f));

            // 3. Buoyant celebratory soap bubbles lifting around the sparkling duck
            if (soapBubbles != null)
            {
                var emit = new ParticleSystem.EmitParams();
                for (int i = 0; i < 22; i++)
                {
                    Vector3 dir = Random.onUnitSphere;
                    dir.y = Mathf.Abs(dir.y) * 0.9f + 0.35f;
                    emit.position = center + dir * Random.Range(0.15f, 0.48f);
                    emit.velocity = dir * Random.Range(0.55f, 1.45f);
                    soapBubbles.Emit(emit, 1);
                }
            }

            // 4. Shimmering radial mist droplets
            if (waterSpray != null)
            {
                var emit = new ParticleSystem.EmitParams();
                for (int i = 0; i < 20; i++)
                {
                    Vector3 dir = Random.onUnitSphere;
                    dir.y = Mathf.Abs(dir.y) * 0.7f + 0.3f;
                    emit.position = center + dir * 0.22f;
                    emit.velocity = dir * Random.Range(1.0f, 2.0f);
                    waterSpray.Emit(emit, 1);
                }
            }

            Haptics.Strong();
        }

        void OnPerfectWash(int bonusCoins)
        {
            if (station == null || station.CurrentDuck == null) return;
            Vector3 center = station.CurrentDuck.transform.position + Vector3.up * 0.22f;
            // Extra warm golden crown ring + golden starlight gleams for Kusursuz bonus!
            EmitShockRing(center, new Color(1f, 0.86f, 0.32f, 0.98f), 2.85f);
            EmitSparkleBurst(center, 24, new Color(1f, 0.84f, 0.26f, 1f));
        }

        void EmitSparkleBurst(Vector3 center, int count, Color tint)
        {
            if (sparkle == null) return;
            var emit = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                dir.y = dir.y * 0.7f + 0.35f;
                emit.position = center + dir * Random.Range(0.10f, 0.46f);
                emit.velocity = dir * Random.Range(0.75f, 2.15f);
                emit.startSize = Random.Range(0.12f, 0.28f);
                emit.startLifetime = Random.Range(0.45f, 0.90f);
                emit.startColor = Color.Lerp(tint, Color.white, Random.Range(0f, 0.45f));
                sparkle.Emit(emit, 1);
            }
        }

        void EmitShockRing(Vector3 center, Color tint, float size)
        {
            if (completeRing == null) return;
            var emit = new ParticleSystem.EmitParams
            {
                position = center,
                velocity = Vector3.zero,
                startSize = size,
                startColor = tint,
                startLifetime = 0.52f,
            };
            completeRing.Emit(emit, 1);
        }
    }
}
