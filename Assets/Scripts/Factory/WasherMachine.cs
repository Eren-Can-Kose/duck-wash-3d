using System;
using System.Collections.Generic;
using DuckWash.Economy;
using DuckWash.Gameplay;
using UnityEngine;

namespace DuckWash.Factory
{
    /// <summary>
    /// Washes the ducks in its queue by itself, several at a time once upgraded, and pays
    /// RewardFor(type) × the value bonus straight into the wallet. A locked washer still collects a queue.
    /// </summary>
    public class WasherMachine : MonoBehaviour
    {
        [SerializeField] WashStation station;
        [SerializeField] MachineUpgrades upgrades;
        [SerializeField] Wallet wallet;
        [SerializeField] DuckDisplay queueDisplay = new DuckDisplay();

        readonly List<DuckType> queue = new List<DuckType>();
        readonly List<DuckType> washing = new List<DuckType>();
        readonly List<float> washTimes = new List<float>();

        public bool Unlocked => upgrades.WasherUnlocked;
        public int QueueCount => queue.Count;
        public int QueueCapacity => upgrades.WasherQueueCapacity;
        public int Working => washing.Count;
        public IReadOnlyList<DuckType> Queue => queue;
        public float DucksPerMinute => Unlocked ? 60f / upgrades.WasherTime * upgrades.WasherSlots : 0f;

        public event Action Changed;

        /// <summary>Raised per washed duck with its type and the coins it paid.</summary>
        public event Action<DuckType, int> DuckWashed;

        public bool TryEnqueue(DuckType type)
        {
            if (type == null || queue.Count >= QueueCapacity) return false;
            queue.Add(type);
            queueDisplay.Added(queue, queue.Count - 1);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Restores the saved queue.</summary>
        public void Load(IEnumerable<DuckType> saved)
        {
            queue.Clear();
            foreach (DuckType type in saved)
                if (type != null) queue.Add(type);
            queueDisplay.Rebuild(queue);
            Changed?.Invoke();
        }

        /// <summary>Applies an offline result: adds classic ducks or removes washed ones from the front.</summary>
        public void ApplyOffline(int netChange, DuckType filler)
        {
            for (int i = 0; i < netChange; i++) queue.Add(filler);
            for (int i = 0; i < -netChange && queue.Count > 0; i++) queue.RemoveAt(0);
            queueDisplay.Rebuild(queue);
            Changed?.Invoke();
        }

        void Update()
        {
            queueDisplay.Tick(Time.deltaTime);
            if (!Unlocked) return;

            float washTime = upgrades.WasherTime;
            for (int i = washing.Count - 1; i >= 0; i--)
            {
                washTimes[i] += Time.deltaTime;
                if (washTimes[i] < washTime) continue;
                DuckType type = washing[i];
                washing.RemoveAt(i);
                washTimes.RemoveAt(i);
                int reward = Mathf.RoundToInt(station.RewardFor(type) * upgrades.WasherValue);
                wallet.Add(reward);
                station.RecordWash(type, reward, true);
                DuckWashed?.Invoke(type, reward);
                Changed?.Invoke();
            }

            while (washing.Count < upgrades.WasherSlots && queue.Count > 0)
            {
                washing.Add(queue[0]);
                washTimes.Add(0f);
                queue.RemoveAt(0);
                queueDisplay.Removed(queue, 0);
                Changed?.Invoke();
            }
        }

        /// <summary>Ducks in the drum go back to the front of the queue when saving, so none are lost.</summary>
        public IEnumerable<DuckType> SaveList()
        {
            foreach (DuckType type in washing) yield return type;
            foreach (DuckType type in queue) yield return type;
        }
    }
}
