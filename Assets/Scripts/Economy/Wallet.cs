using System;
using UnityEngine;

namespace DuckWash.Economy
{
    /// <summary>The player's coin balance.</summary>
    public class Wallet : MonoBehaviour
    {
        public int Coins { get; private set; }

        public event Action<int> Changed;

        /// <summary>Raised with every amount added (income of any kind; not loads or spending).</summary>
        public event Action<int> Earned;

        public void Add(int amount)
        {
            if (amount <= 0) return;
            Coins += amount;
            Changed?.Invoke(Coins);
            Earned?.Invoke(amount);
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
