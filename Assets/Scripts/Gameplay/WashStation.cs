using System;
using System.Collections;
using System.Collections.Generic;
using DuckWash.Cleaning;
using DuckWash.Economy;
using DuckWash.Factory;
using UnityEngine;
using Random = UnityEngine.Random;

namespace DuckWash.Gameplay
{
    /// <summary>
    /// The hand-washing loop: the tub waits until a duck is taken from the glass (a tap or auto-feed calls
    /// <see cref="RequestDuck"/>), the player cleans it, it squeaks, pays out and leaves. Every wash, by hand or by
    /// the washer machine, goes through <see cref="RecordWash"/>, which counts it and raises <see cref="Washed"/>.
    /// </summary>
    public class WashStation : MonoBehaviour
    {
        public const int BossEvery = 10;
        const float SecretChance = 0.005f;
        const float PerfectBonus = 0.5f;

        static readonly int GlowId = Shader.PropertyToID("_Glow");
        static readonly int CleanColorId = Shader.PropertyToID("_CleanColor");
        static readonly int RecolorId = Shader.PropertyToID("_Recolor");
        static readonly int CleanSpecularId = Shader.PropertyToID("_CleanSpecular");
        static readonly int CleanGlossId = Shader.PropertyToID("_CleanGloss");
        static readonly int DirtColorId = Shader.PropertyToID("_DirtColor");
        static readonly int DirtColorDarkId = Shader.PropertyToID("_DirtColorDark");

        [Header("References")]
        [SerializeField] CleanableSurface duckPrefab;
        [SerializeField] Transform restPoint;
        [SerializeField] CleaningBrush brush;
        [SerializeField] Wallet wallet;
        [SerializeField] AudioSource sfxSource;
        [SerializeField] AudioClip squeakClip;
        [SerializeField, Tooltip("Ducks waiting behind the glass; the tub takes them from here.")] GlassStorage glass;
        [SerializeField, Tooltip("Optional. Played when the boss lands.")] AudioClip bossClip;

        [Header("Economy")]
        [SerializeField] int coinsPerDuck = 10;

        [Header("Duck types")]
        [SerializeField, Tooltip("Used whenever no rare type is rolled.")] DuckType classicType;
        [SerializeField, Tooltip("Rolled rarest first, each with its own chance.")] DuckType[] rareTypes;
        [SerializeField, Tooltip("Every 10th duck.")] DuckType bossType;
        [SerializeField, Tooltip("Arrive only when queued (their condition met); afterwards roll rarely.")] DuckType[] secretTypes;

        [Header("Motion")]
        [SerializeField] float dropHeight = 3f;
        [SerializeField] float dropDuration = 0.6f;
        [SerializeField] float celebrateDuration = 0.6f;
        [SerializeField] float exitDuration = 0.45f;
        [SerializeField] Vector3 exitOffset = new Vector3(2.5f, -0.4f, 0f);

        readonly HashSet<DuckType> rollableSecrets = new HashSet<DuckType>();
        float arrivalTime;
        DuckType requested;

        /// <summary>Coins paid per cleaned duck. Driven by the Duck Value upgrade.</summary>
        public int CoinsPerDuck
        {
            get => coinsPerDuck;
            set => coinsPerDuck = Mathf.Max(0, value);
        }

        /// <summary>Level of the collector's rare chance upgrade; raises every rare type's chance.</summary>
        public int RareLevel { get; set; }

        /// <summary>Extra rare levels from temporary boosts (Altın Saat).</summary>
        public int BonusRareLevels { get; set; }

        /// <summary>Temporary coin multiplier (2x Altın boost). Owned by BoostManager.</summary>
        public float BoostMultiplier { get; set; } = 1f;

        public CleanableSurface CurrentDuck { get; private set; }
        public DuckType CurrentType { get; private set; }

        /// <summary>Coins the current duck pays (before the perfect bonus).</summary>
        public int CurrentReward => RewardFor(CurrentType);

        /// <summary>Every duck washed, by hand and by machine (the goal counter).</summary>
        public int DucksCleaned { get; private set; }

        /// <summary>True while the tub is empty and ready for the next duck from the glass.</summary>
        public bool WaitingForDuck { get; private set; }

        /// <summary>Every duck type, classic first.</summary>
        public IEnumerable<DuckType> Types
        {
            get
            {
                yield return classicType;
                foreach (DuckType rare in rareTypes) yield return rare;
                if (bossType != null) yield return bossType;
                foreach (DuckType secret in secretTypes) yield return secret;
            }
        }

        /// <summary>Raised when a new duck has landed in the tub, with its type.</summary>
        public event Action<DuckType> DuckArrived;

        /// <summary>Raised the moment a hand-washed duck is finished, with the coins it paid (bonus included). Hand feedback only.</summary>
        public event Action<CleanableSurface, int> DuckCleaned;

        /// <summary>Raised for every washed duck, by hand or machine: type, coins paid, washed by a machine.</summary>
        public event Action<DuckType, int, bool> Washed;

        /// <summary>Raised when ducks washed offline are counted at start (classic ducks).</summary>
        public event Action<int> OfflineWashed;

        /// <summary>Raised just before DuckCleaned when the duck was cleaned within its par time, with the bonus coins.</summary>
        public event Action<int> PerfectWash;

        public int RewardFor(DuckType type) =>
            Mathf.RoundToInt(coinsPerDuck * (type != null ? type.RewardMultiplier : 1f) * BoostMultiplier);

        /// <summary>Counts one washed duck and raises <see cref="Washed"/>. Coins are paid by the caller.</summary>
        public void RecordWash(DuckType type, int reward, bool byMachine)
        {
            DucksCleaned++;
            Washed?.Invoke(type, reward, byMachine);
        }

        /// <summary>Counts ducks the machines washed while the game was closed.</summary>
        public void RecordOfflineWashes(int count)
        {
            if (count <= 0) return;
            DucksCleaned += count;
            OfflineWashed?.Invoke(count);
        }

        /// <summary>Brings the next duck from the glass into the empty tub. False when the tub is busy or the glass empty.</summary>
        public bool RequestDuck()
        {
            if (!WaitingForDuck || requested != null || !glass.TryTake(out DuckType type)) return false;
            requested = type;
            return true;
        }

        /// <summary>Restores the persisted count (negatives clamp to 0).</summary>
        public void LoadDucksCleaned(int count)
        {
            DucksCleaned = Mathf.Max(0, count);
        }

        /// <summary>Puts <paramref name="type"/> first behind the glass (secrets, gifts).</summary>
        public void QueueNext(DuckType type) => glass.AddFront(type);

        /// <summary>A discovered secret type may now also be rolled (rarely).</summary>
        public void MakeSecretRollable(DuckType type) => rollableSecrets.Add(type);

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
            WaitingForDuck = true;
            yield return new WaitUntil(() => requested != null);
            DuckType type = requested;
            requested = null;
            WaitingForDuck = false;

            Vector3 rest = restPoint.position;
            CleanableSurface duck = Instantiate(type.Model != null ? type.Model : duckPrefab, rest + Vector3.up * dropHeight, restPoint.rotation);
            Transform duckTransform = duck.transform;
            duckTransform.localScale *= type.Scale;
            Vector3 baseScale = duckTransform.localScale;
            ApplyType(duck, type);
            CurrentDuck = duck;
            CurrentType = type;

            yield return Animate(dropDuration, t =>
                duckTransform.position = Vector3.LerpUnclamped(rest + Vector3.up * dropHeight, rest, EaseOutBounce(t)));
            if (type.IsBoss && bossClip != null) sfxSource.PlayOneShot(bossClip);
            arrivalTime = Time.time;
            DuckArrived?.Invoke(type);

            brush.Turntable = duck.GetComponent<DuckTurntable>();
            yield return new WaitUntil(() => duck.IsComplete);
            brush.Turntable = null;

            if (squeakClip != null) sfxSource.PlayOneShot(squeakClip);
            int reward = CurrentReward;
            if (Time.time - arrivalTime <= type.ParTime)
            {
                int bonus = Mathf.Max(1, Mathf.RoundToInt(reward * PerfectBonus));
                reward += bonus;
                PerfectWash?.Invoke(bonus);
            }
            wallet.Add(reward);
            RecordWash(type, reward, false);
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

        /// <summary>The boss type (every 10th duck put behind the glass).</summary>
        public DuckType BossType => bossType;

        /// <summary>Picks a type for a normal duck: each rare type gets its own slice of [0,1), the rest is classic.</summary>
        public DuckType Roll(bool allowSecrets = true)
        {
            float roll = Random.value;
            int level = RareLevel + BonusRareLevels;
            foreach (DuckType secret in secretTypes)
            {
                if (!allowSecrets || !rollableSecrets.Contains(secret)) continue;
                if (roll < SecretChance) return secret;
                roll -= SecretChance;
            }
            foreach (DuckType rare in rareTypes)
            {
                float chance = rare.ChanceAt(level);
                if (roll < chance) return rare;
                roll -= chance;
            }
            return classicType;
        }

        /// <summary>Gives one duck instance its type's look, toughness and accessory (the shared material is untouched).</summary>
        public static void ApplyType(CleanableSurface duck, DuckType type)
        {
            ApplyLook(duck.GetComponent<MeshRenderer>(), type);
            duck.Resistance = type.ScrubResistance;
            if (type.Accessory != null) Instantiate(type.Accessory, duck.transform, false);
        }

        /// <summary>Sets a renderer's clean look and dirt colours for a type (used for waiting ducks and the showcase too).</summary>
        public static void ApplyLook(Renderer duckRenderer, DuckType type)
        {
            var block = new MaterialPropertyBlock();
            duckRenderer.GetPropertyBlock(block); // keep the dirt mask CleanableSurface already set
            block.SetColor(CleanColorId, type.CleanColor);
            block.SetFloat(RecolorId, type.Recolor);
            block.SetFloat(CleanSpecularId, type.CleanSpecular);
            block.SetFloat(CleanGlossId, type.CleanGloss);
            if (type.CustomDirt)
            {
                block.SetColor(DirtColorId, type.DirtColor);
                block.SetColor(DirtColorDarkId, type.DirtColorDark);
            }
            duckRenderer.SetPropertyBlock(block);
        }

        static IEnumerator Animate(float duration, Action<float> step)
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
