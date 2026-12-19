using System;
using DuckWash.Gameplay;
using UnityEngine;

namespace DuckWash.Factory
{
    /// <summary>
    /// Brings dirty ducks every interval, a batch at a time: the glass first, then the washer queue.
    /// Every 10th duck put behind the glass is the boss; bosses and secrets only go behind the glass (the player washes them).
    /// When a duck fits nowhere the collector holds it and pauses ("DOLU") until space frees.
    /// Until it is bought, one duck is always waiting behind the glass for the player instead.
    /// </summary>
    public class CollectorMachine : MonoBehaviour
    {
        [SerializeField] WashStation station;
        [SerializeField] GlassStorage glass;
        [SerializeField] WasherMachine washer;
        [SerializeField] MachineUpgrades upgrades;

        float timer;
        DuckType held;

        /// <summary>Ducks brought in total (saved as collector.produced).</summary>
        public long Produced { get; private set; }

        /// <summary>Ducks put behind the glass in total; decides the boss turn (saved as collector.glass).</summary>
        public long GlassDelivered { get; private set; }

        /// <summary>True while a duck is held because the glass and the washer queue are full.</summary>
        public bool Paused => held != null;

        public float DucksPerMinute => upgrades.CollectorUnlocked ? 60f / upgrades.CollectorInterval * upgrades.CollectorBatch : 0f;

        /// <summary>0..1 towards the next delivery (for the machine animation).</summary>
        public float Progress => Mathf.Clamp01(timer / upgrades.CollectorInterval);

        public event Action Changed;

        /// <summary>Raised per delivered duck: its type and whether it went behind the glass (else to the washer).</summary>
        public event Action<DuckType, bool> Delivered;

        public void Load(long produced, long glassDelivered)
        {
            Produced = Math.Max(0, produced);
            GlassDelivered = Math.Max(0, glassDelivered);
        }

        /// <summary>True once the collector machine has been unlocked.</summary>
        public bool Unlocked => upgrades != null && upgrades.CollectorUnlocked;

        /// <summary>Counts ducks the collector brought while the game was closed.</summary>
        public void AddOffline(int produced, int toGlass)
        {
            Produced += Math.Max(0, produced);
            GlassDelivered += Math.Max(0, toGlass);
            Changed?.Invoke();
        }

        void Update()
        {
            if (held != null)
            {
                Place(held);
                return;
            }

            if (!upgrades.CollectorUnlocked)
            {
                if (glass.Count == 0) Place(null);
                timer = 0f;
                return;
            }

            timer += Time.deltaTime;
            float interval = upgrades.CollectorInterval;
            if (timer < interval) return;
            timer -= interval;
            for (int i = 0; i < upgrades.CollectorBatch && held == null; i++)
                if (!Place(null)) break;
        }

        /// <summary>Places <paramref name="duck"/> (or a newly rolled one when null). False when it is held instead.</summary>
        bool Place(DuckType duck)
        {
            bool glassFree = !glass.IsFull;
            if (duck == null)
            {
                bool bossTurn = glassFree && (GlassDelivered + 1) % WashStation.BossEvery == 0 && station.BossType != null;
                duck = bossTurn ? station.BossType : station.Roll(glassFree);
            }

            bool glassOnly = duck.IsBoss || duck.IsSecret;
            bool toGlass;
            if (glass.TryAdd(duck)) toGlass = true;
            else if (!glassOnly && washer.TryEnqueue(duck)) toGlass = false;
            else
            {
                if (held != duck)
                {
                    held = duck;
                    Changed?.Invoke();
                }
                return false;
            }

            held = null;
            Produced++;
            if (toGlass) GlassDelivered++;
            Delivered?.Invoke(duck, toGlass);
            Changed?.Invoke();
            return true;
        }
    }
}
