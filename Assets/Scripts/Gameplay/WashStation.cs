using System.Collections;
using DuckWash.Cleaning;
using DuckWash.Economy;
using UnityEngine;

namespace DuckWash.Gameplay
{
    /// <summary>
    /// The core loop: a dirty duck drops into the tub, the player cleans it, it squeaks, pays out
    /// and leaves, then the next one arrives.
    /// </summary>
    public class WashStation : MonoBehaviour
    {
        static readonly int GlowId = Shader.PropertyToID("_Glow");
        static readonly int CleanColorId = Shader.PropertyToID("_CleanColor");
        static readonly int RecolorId = Shader.PropertyToID("_Recolor");
        static readonly int CleanSpecularId = Shader.PropertyToID("_CleanSpecular");
        static readonly int CleanGlossId = Shader.PropertyToID("_CleanGloss");

        [Header("References")]
        [SerializeField] CleanableSurface duckPrefab;
        [SerializeField] Transform restPoint;
        [SerializeField] CleaningBrush brush;
        [SerializeField] Wallet wallet;
        [SerializeField] AudioSource sfxSource;
        [SerializeField] AudioClip squeakClip;

        [Header("Economy")]
        [SerializeField] int coinsPerDuck = 10;

        [Header("Duck types")]
        [SerializeField, Tooltip("Used whenever no rare type is rolled.")] DuckType classicType;
        [SerializeField, Tooltip("Rolled rarest first, each with its own chance.")] DuckType[] rareTypes;

        [Header("Motion")]
        [SerializeField] float dropHeight = 3f;
        [SerializeField] float dropDuration = 0.6f;
        [SerializeField] float celebrateDuration = 0.6f;
        [SerializeField] float exitDuration = 0.45f;
        [SerializeField] Vector3 exitOffset = new Vector3(2.5f, -0.4f, 0f);

        /// <summary>Coins paid per cleaned duck. Driven by the Duck Value upgrade.</summary>
        public int CoinsPerDuck
        {
            get => coinsPerDuck;
            set => coinsPerDuck = Mathf.Max(0, value);
        }

        /// <summary>Level of the Rare Duck Chance upgrade; raises every rare type's chance.</summary>
        public int RareLevel { get; set; }

        public CleanableSurface CurrentDuck { get; private set; }
        public DuckType CurrentType { get; private set; }

        /// <summary>Coins the current duck pays: Duck Value coins × its type's multiplier.</summary>
        public int CurrentReward => Mathf.RoundToInt(coinsPerDuck * (CurrentType != null ? CurrentType.RewardMultiplier : 1f));

        public int DucksCleaned { get; private set; }

        /// <summary>Every duck type, classic first.</summary>
        public System.Collections.Generic.IEnumerable<DuckType> Types
        {
            get
            {
                yield return classicType;
                foreach (DuckType rare in rareTypes) yield return rare;
            }
        }

        /// <summary>Raised when a new duck has landed in the tub, with its type.</summary>
        public event System.Action<DuckType> DuckArrived;

        /// <summary>Restores the persisted count (negatives clamp to 0).</summary>
        public void LoadDucksCleaned(int count)
        {
            DucksCleaned = Mathf.Max(0, count);
        }

        /// <summary>Raised the moment a duck is finished, with the coins it paid.</summary>
        public event System.Action<CleanableSurface, int> DuckCleaned;

        void Start()
        {
            StartCoroutine(RunLoop());
        }

        IEnumerator RunLoop()
        {
            while (true)
                yield return RunDuck();
        }

        IEnumerator RunDuck()
        {
            Vector3 rest = restPoint.position;
            CleanableSurface duck = Instantiate(duckPrefab, rest + Vector3.up * dropHeight, restPoint.rotation);
            DuckType type = Roll();
            ApplyType(duck, type);
            CurrentDuck = duck;
            CurrentType = type;
            Transform duckTransform = duck.transform;
            Vector3 baseScale = duckTransform.localScale;

            yield return Animate(dropDuration, t =>
                duckTransform.position = Vector3.LerpUnclamped(rest + Vector3.up * dropHeight, rest, EaseOutBounce(t)));
            DuckArrived?.Invoke(type);

            brush.Turntable = duck.GetComponent<DuckTurntable>();
            yield return new WaitUntil(() => duck.IsComplete);
            brush.Turntable = null;

            if (squeakClip != null) sfxSource.PlayOneShot(squeakClip);
            int reward = CurrentReward;
            wallet.Add(reward);
            DucksCleaned++;
            DuckCleaned?.Invoke(duck, reward);

            var duckRenderer = duck.GetComponent<MeshRenderer>();
            var block = new MaterialPropertyBlock();
            yield return Animate(celebrateDuration, t =>
            {
                float pulse = Mathf.Sin(t * Mathf.PI);
                duckTransform.position = rest + Vector3.up * (pulse * 0.35f);
                duckTransform.localScale = baseScale * (1f + pulse * 0.2f);
                duckRenderer.GetPropertyBlock(block);
                block.SetFloat(GlowId, pulse);
                duckRenderer.SetPropertyBlock(block);
            });

            yield return Animate(exitDuration, t =>
            {
                float eased = t * t;
                duckTransform.position = Vector3.Lerp(rest, rest + exitOffset, eased);
                duckTransform.localScale = baseScale * Mathf.Lerp(1f, 0.6f, eased);
            });

            CurrentDuck = null;
            Destroy(duck.gameObject);
        }

        /// <summary>Picks the next duck's type: each rare type gets its own slice of [0,1), the rest is classic.</summary>
        public DuckType Roll()
        {
            float roll = Random.value;
            foreach (DuckType rare in rareTypes)
            {
                float chance = rare.ChanceAt(RareLevel);
                if (roll < chance) return rare;
                roll -= chance;
            }
            return classicType;
        }

        /// <summary>Gives one duck instance its type's clean look and accessory (the shared material is untouched).</summary>
        static void ApplyType(CleanableSurface duck, DuckType type)
        {
            var duckRenderer = duck.GetComponent<MeshRenderer>();
            var block = new MaterialPropertyBlock();
            duckRenderer.GetPropertyBlock(block); // keep the dirt mask CleanableSurface already set
            block.SetColor(CleanColorId, type.CleanColor);
            block.SetFloat(RecolorId, type.Recolor);
            block.SetFloat(CleanSpecularId, type.CleanSpecular);
            block.SetFloat(CleanGlossId, type.CleanGloss);
            duckRenderer.SetPropertyBlock(block);

            if (type.Accessory != null) Instantiate(type.Accessory, duck.transform, false);
        }

        static IEnumerator Animate(float duration, System.Action<float> step)
        {
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                step(time / duration);
                yield return null;
            }
            step(1f);
        }

        static float EaseOutBounce(float t)
        {
            const float n = 7.5625f, d = 2.75f;
            if (t < 1f / d) return n * t * t;
            if (t < 2f / d) return n * (t -= 1.5f / d) * t + 0.75f;
            if (t < 2.5f / d) return n * (t -= 2.25f / d) * t + 0.9375f;
            return n * (t -= 2.625f / d) * t + 0.984375f;
        }
    }
}
