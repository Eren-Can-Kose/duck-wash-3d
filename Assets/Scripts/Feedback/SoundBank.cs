using DuckWash.Cleaning;
using DuckWash.Cosmetics;
using DuckWash.Economy;
using DuckWash.Factory;
using DuckWash.Gameplay;
using DuckWash.Items;
using DuckWash.Progression;
using DuckWash.Upgrades;
using UnityEngine;

namespace DuckWash.Feedback
{
    /// <summary>
    /// Central empty audio clip slots for all game events, UI, factory loops and BGM (Docs/Sesler.md).
    /// Clips are intentionally left unassigned until final audio files arrive; nothing is generated in code.
    /// </summary>
    public class SoundBank : MonoBehaviour
    {
        static SoundBank instance;

        [Header("Sources")]
        [SerializeField] AudioSource sfxSource;
        [SerializeField] AudioSource bgmSource;
        [SerializeField] AudioSource washerLoopSource;

        [Header("References")]
        [SerializeField] WashStation station;
        [SerializeField] Wallet wallet;
        [SerializeField] GlassTap glassTap;
        [SerializeField] CollectorMachine collector;
        [SerializeField] WasherMachine washer;
        [SerializeField] FoamAbility foam;
        [SerializeField] OrderManager orders;
        [SerializeField] DailyRewards daily;
        [SerializeField] QuestManager quests;
        [SerializeField] GoalTracker goal;
        [SerializeField] AreaView areas;
        [SerializeField] UpgradeManager upgrades;
        [SerializeField] ItemManager items;
        [SerializeField] MachineUpgrades machines;
        [SerializeField] CosmeticManager cosmetics;

        [Header("Temizlik & Olaylar")]
        [SerializeField] AudioClip splashClip;
        [SerializeField] AudioClip coinClip;
        [SerializeField] AudioClip rareFoundClip;
        [SerializeField] AudioClip perfectWashClip;
        [SerializeField] AudioClip foamBurstClip;
        [SerializeField] AudioClip orderCompleteClip;
        [SerializeField] AudioClip dailyRewardClip;

        [Header("Fabrika")]
        [SerializeField] AudioClip collectorKachunkClip;
        [SerializeField] AudioClip washerHumLoop;
        [SerializeField] AudioClip glassTapClip;
        [SerializeField] AudioClip boilerSteamClip;

        [Header("Arayüz & Müzik")]
        [SerializeField] AudioClip buttonPopClip;
        [SerializeField] AudioClip buyClip;
        [SerializeField] AudioClip milestoneFanfareClip;
        [SerializeField] AudioClip endingMusicClip;
        [SerializeField] AudioClip bgmClip;

        [Header("Denge")]
        [SerializeField, Range(0f, 1f)] float bgmVolume = 0.35f;
        [SerializeField, Range(0f, 1f)] float washerHumVolume = 0.25f;

        int lastCoins;

        /// <summary>Plays the subtle UI button pop when assigned.</summary>
        public static void PlayButtonPop()
        {
            if (instance != null) instance.PlayOneShot(instance.buttonPopClip, 0.7f);
        }

        void Awake()
        {
            instance = this;
            if (bgmSource != null && bgmClip != null)
            {
                bgmSource.clip = bgmClip;
                bgmSource.loop = true;
                bgmSource.volume = bgmVolume;
                bgmSource.Play();
            }
            if (washerLoopSource != null && washerHumLoop != null)
            {
                washerLoopSource.clip = washerHumLoop;
                washerLoopSource.loop = true;
                washerLoopSource.volume = 0f;
                washerLoopSource.Play();
            }
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        void OnEnable()
        {
            if (wallet != null)
            {
                lastCoins = wallet.Coins;
                wallet.Changed += OnCoinsChanged;
            }
            if (station != null)
            {
                station.DuckArrived += OnDuckArrived;
                station.DuckCleaned += OnDuckCleaned;
                station.PerfectWash += OnPerfectWash;
            }
            if (glassTap != null) glassTap.Tapped += OnGlassTapped;
            if (collector != null) collector.Delivered += OnCollectorDelivered;
            if (foam != null) foam.Activated += OnFoamActivated;
            if (orders != null) orders.Completed += OnOrderCompleted;
            if (daily != null) daily.Changed += OnDailyChanged;
            if (goal != null)
            {
                goal.MilestoneReached += OnMilestoneReached;
                goal.GoalReached += OnGoalReached;
            }
            if (items != null) items.Changed += OnItemsChanged;
        }

        void OnDisable()
        {
            if (wallet != null) wallet.Changed -= OnCoinsChanged;
            if (station != null)
            {
                station.DuckArrived -= OnDuckArrived;
                station.DuckCleaned -= OnDuckCleaned;
                station.PerfectWash -= OnPerfectWash;
            }
            if (glassTap != null) glassTap.Tapped -= OnGlassTapped;
            if (collector != null) collector.Delivered -= OnCollectorDelivered;
            if (foam != null) foam.Activated -= OnFoamActivated;
            if (orders != null) orders.Completed -= OnOrderCompleted;
            if (daily != null) daily.Changed -= OnDailyChanged;
            if (goal != null)
            {
                goal.MilestoneReached -= OnMilestoneReached;
                goal.GoalReached -= OnGoalReached;
            }
            if (items != null) items.Changed -= OnItemsChanged;
        }

        void Update()
        {
            if (washerLoopSource == null || washerHumLoop == null || washer == null) return;
            bool audible = washer.Unlocked && washer.Working > 0 && (areas == null || areas.Current == Area.Washer || areas.Current == Area.Overview);
            float target = audible ? (areas != null && areas.Current == Area.Washer ? washerHumVolume : washerHumVolume * 0.4f) : 0f;
            washerLoopSource.volume = Mathf.MoveTowards(washerLoopSource.volume, target, Time.deltaTime * 2f);
        }

        void OnCoinsChanged(int coins)
        {
            if (coins < lastCoins) PlayOneShot(buyClip);
            lastCoins = coins;
        }

        void OnDuckArrived(DuckType type)
        {
            PlayOneShot(splashClip);
            if (type != null && (type.IsRare || type.IsSecret)) PlayOneShot(rareFoundClip);
        }

        void OnDuckCleaned(CleanableSurface duck, int coins) => PlayOneShot(coinClip);
        void OnPerfectWash(int bonus) => PlayOneShot(perfectWashClip);
        void OnGlassTapped() => PlayOneShot(glassTapClip);
        void OnFoamActivated() => PlayOneShot(foamBurstClip);
        void OnOrderCompleted(int reward) => PlayOneShot(orderCompleteClip);
        void OnDailyChanged() => PlayOneShot(dailyRewardClip);
        void OnMilestoneReached(long milestone, int coins) => PlayOneShot(milestoneFanfareClip);

        void OnGoalReached()
        {
            if (endingMusicClip != null) PlayOneShot(endingMusicClip);
        }

        void OnCollectorDelivered(DuckType type, bool toGlass)
        {
            if (areas != null && (areas.Current == Area.Collector || areas.Current == Area.Overview))
                PlayOneShot(collectorKachunkClip, areas.Current == Area.Collector ? 0.8f : 0.35f);
        }

        void OnItemsChanged()
        {
            if (boilerSteamClip == null || items == null) return;
            foreach (ItemDefinition item in items.Items)
            {
                if (item.Id == "hot_water_boiler" && items.IsOwned(item))
                {
                    PlayOneShot(boilerSteamClip, 0.7f);
                    break;
                }
            }
        }

        void PlayOneShot(AudioClip clip, float volume = 1f)
        {
            if (clip != null && sfxSource != null) sfxSource.PlayOneShot(clip, volume);
        }
    }
}
