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

        [Header("References")]
        [SerializeField] CleanableSurface duckPrefab;
        [SerializeField] Transform restPoint;
        [SerializeField] CleaningBrush brush;
        [SerializeField] Wallet wallet;
        [SerializeField] AudioSource sfxSource;
        [SerializeField] AudioClip squeakClip;

        [Header("Economy")]
        [SerializeField] int coinsPerDuck = 10;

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

        public CleanableSurface CurrentDuck { get; private set; }
        public int DucksCleaned { get; private set; }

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
            CurrentDuck = duck;
            Transform duckTransform = duck.transform;
            Vector3 baseScale = duckTransform.localScale;

            yield return Animate(dropDuration, t =>
                duckTransform.position = Vector3.LerpUnclamped(rest + Vector3.up * dropHeight, rest, EaseOutBounce(t)));

            brush.Turntable = duck.GetComponent<DuckTurntable>();
            yield return new WaitUntil(() => duck.IsComplete);
            brush.Turntable = null;

            if (squeakClip != null) sfxSource.PlayOneShot(squeakClip);
            wallet.Add(coinsPerDuck);
            DucksCleaned++;
            DuckCleaned?.Invoke(duck, coinsPerDuck);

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
