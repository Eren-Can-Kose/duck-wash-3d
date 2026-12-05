using System;
using System.Collections.Generic;
using DuckWash.Gameplay;
using UnityEngine;

namespace DuckWash.Factory
{
    /// <summary>
    /// Dirty ducks waiting behind the glass of the hand-washing tub, next first. The collector fills it up to
    /// <see cref="Capacity"/>; queued specials (secrets, gifts) may push it past capacity at the front.
    /// </summary>
    public class GlassStorage : MonoBehaviour
    {
        [SerializeField] DuckDisplay display = new DuckDisplay();

        readonly List<DuckType> ducks = new List<DuckType>();
        int capacity = 6;

        public int Count => ducks.Count;
        public int Capacity => capacity;
        public bool IsFull => ducks.Count >= capacity;
        public IReadOnlyList<DuckType> Ducks => ducks;

        public event Action Changed;

        /// <summary>Set by MachineUpgrades (glass capacity upgrade).</summary>
        public void SetCapacity(int value)
        {
            if (value == capacity) return;
            capacity = Mathf.Max(1, value);
            Changed?.Invoke();
        }

        public bool TryAdd(DuckType type)
        {
            if (type == null || IsFull) return false;
            ducks.Add(type);
            display.Added(ducks, ducks.Count - 1);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Puts a duck first in line, even past capacity. A duck already first is not added twice.</summary>
        public void AddFront(DuckType type)
        {
            if (type == null || (ducks.Count > 0 && ducks[0] == type)) return;
            ducks.Insert(0, type);
            display.Added(ducks, 0);
            Changed?.Invoke();
        }

        public bool TryTake(out DuckType type)
        {
            type = null;
            if (ducks.Count == 0) return false;
            type = ducks[0];
            ducks.RemoveAt(0);
            display.Removed(ducks, 0);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Restores saved ducks (unknown ids are dropped by the caller).</summary>
        public void Load(IEnumerable<DuckType> saved)
        {
            ducks.Clear();
            foreach (DuckType type in saved)
                if (type != null) ducks.Add(type);
            display.Rebuild(ducks);
            Changed?.Invoke();
        }

        void Update() => display.Tick(Time.deltaTime);
    }
}
