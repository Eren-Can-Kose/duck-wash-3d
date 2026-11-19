using System;
using DuckWash.Cleaning;
using DuckWash.Economy;
using UnityEngine;
using Random = UnityEngine.Random;

namespace DuckWash.Gameplay
{
    public enum OrderKind { WashAny, WashRare, BeatBoss, Perfect, UseFoam }

    /// <summary>
    /// One active order at a time ("12 ördek yıka", "2 nadir ördek yıka", "Boss'u yen", ...). Finishing it pays
    /// a bonus worth several ducks and a new order is drawn. Persisted by GameSave.
    /// </summary>
    public class OrderManager : MonoBehaviour
    {
        [SerializeField] WashStation station;
        [SerializeField] Wallet wallet;
        [SerializeField] FoamAbility foam;

        public OrderKind Kind { get; private set; }
        public int Target { get; private set; }
        public int Progress { get; private set; }
        public int Reward { get; private set; }

        public event Action Changed;

        /// <summary>Raised when an order is finished, with its reward.</summary>
        public event Action<int> Completed;

        public string Description => Kind switch
        {
            OrderKind.WashAny => $"{Target} ördek yıka",
            OrderKind.WashRare => $"{Target} nadir ördek yıka",
            OrderKind.BeatBoss => "Boss ördeği temizle",
            OrderKind.Perfect => $"{Target} kusursuz yıkama yap",
            OrderKind.UseFoam => $"{Target} kez Köpürt! kullan",
            _ => "",
        };

        void OnEnable()
        {
            station.DuckCleaned += OnDuckCleaned;
            station.PerfectWash += OnPerfect;
            foam.Activated += OnFoam;
        }

        void OnDisable()
        {
            station.DuckCleaned -= OnDuckCleaned;
            station.PerfectWash -= OnPerfect;
            foam.Activated -= OnFoam;
        }

        void Start()
        {
            if (Target <= 0) NewOrder();
        }

        /// <summary>Restores a saved order; a missing or broken one is replaced by a new one in Start.</summary>
        public void Load(int kind, int target, int progress, int reward)
        {
            if (target <= 0 || reward <= 0 || !Enum.IsDefined(typeof(OrderKind), kind)) return;
            Kind = (OrderKind)kind;
            Target = target;
            Progress = Mathf.Clamp(progress, 0, target);
            Reward = reward;
            Changed?.Invoke();
        }

        void NewOrder()
        {
            Kind = (OrderKind)Random.Range(0, 5);
            int perDuck = Mathf.Max(1, station.RewardFor(null));
            switch (Kind)
            {
                case OrderKind.WashAny: Target = Random.Range(8, 21); Reward = perDuck * Target * 3 / 2; break;
                case OrderKind.WashRare: Target = Random.Range(1, 4); Reward = perDuck * Target * 10; break;
                case OrderKind.BeatBoss: Target = 1; Reward = perDuck * 15; break;
                case OrderKind.Perfect: Target = Random.Range(2, 5); Reward = perDuck * Target * 5; break;
                default: Target = Random.Range(1, 3); Reward = perDuck * Target * 8; break;
            }
            Progress = 0;
            Changed?.Invoke();
        }

        void Advance(OrderKind kind)
        {
            if (kind != Kind || Target <= 0) return;
            Progress++;
            if (Progress >= Target)
            {
                wallet.Add(Reward);
                Completed?.Invoke(Reward);
                NewOrder();
                return;
            }
            Changed?.Invoke();
        }

        void OnDuckCleaned(CleanableSurface duck, int coins)
        {
            DuckType type = station.CurrentType;
            Advance(OrderKind.WashAny);
            if (type.IsRare) Advance(OrderKind.WashRare);
            if (type.IsBoss) Advance(OrderKind.BeatBoss);
        }

        void OnPerfect(int bonus) => Advance(OrderKind.Perfect);

        void OnFoam() => Advance(OrderKind.UseFoam);
    }
}
