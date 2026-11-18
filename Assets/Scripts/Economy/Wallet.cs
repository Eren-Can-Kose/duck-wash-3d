using System;
using UnityEngine;

namespace DuckWash.Economy
{
    /// <summary>The player's coin balance.</summary>
    public class Wallet : MonoBehaviour
    {
        public int Coins { get; private set; }

        public event Action<int> Changed;

        public void Add(int amount)
        {
            if (amount <= 0) return;
            Coins += amount;
            Changed?.Invoke(Coins);
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0 || amount > Coins) return false;
            Coins -= amount;
            Changed?.Invoke(Coins);
            return true;
        }

        /// <summary>Restores a saved balance.</summary>
        public void Load(int coins)
        {
            Coins = Mathf.Max(0, coins);
            Changed?.Invoke(Coins);
        }
    }
}
