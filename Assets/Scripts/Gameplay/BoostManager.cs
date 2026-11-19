using System;
using UnityEngine;

namespace DuckWash.Gameplay
{
    /// <summary>
    /// Temporary multipliers: Köpürt! (bigger, stronger brush), 2x Altın (double coins) and Altın Saat (extra rare levels).
    /// UpgradeManager multiplies the brush by Strength/RadiusMultiplier; coin and rare boosts are pushed into the station.
    /// </summary>
    public class BoostManager : MonoBehaviour
    {
        [SerializeField] WashStation station;
        [SerializeField] float foamStrength = 2.5f;
        [SerializeField] float foamRadius = 2f;
        [SerializeField] int goldenHourLevels = 5;

        float foamEnd = -1f, coinsEnd = -1f, goldenEnd = -1f;
        bool foamWas, coinsWas, goldenWas;

        public event Action Changed;

        public bool FoamActive => Time.time < foamEnd;
        public bool CoinsActive => Time.time < coinsEnd;
        public bool GoldenHourActive => Time.time < goldenEnd;
        public float FoamRemaining => Mathf.Max(0f, foamEnd - Time.time);
        public float CoinsRemaining => Mathf.Max(0f, coinsEnd - Time.time);
        public float GoldenHourRemaining => Mathf.Max(0f, goldenEnd - Time.time);

        public float StrengthMultiplier => FoamActive ? foamStrength : 1f;
        public float RadiusMultiplier => FoamActive ? foamRadius : 1f;

        public void ActivateFoam(float seconds) => foamEnd = Time.time + seconds;

        /// <summary>Starts or extends the 2x coin boost.</summary>
        public void ActivateCoins(float seconds) => coinsEnd = Mathf.Max(coinsEnd, Time.time) + seconds;

        /// <summary>Starts or extends Altın Saat.</summary>
        public void ActivateGoldenHour(float seconds) => goldenEnd = Mathf.Max(goldenEnd, Time.time) + seconds;

        void Update()
        {
            if (FoamActive == foamWas && CoinsActive == coinsWas && GoldenHourActive == goldenWas) return;
            foamWas = FoamActive;
            coinsWas = CoinsActive;
            goldenWas = GoldenHourActive;
            station.BoostMultiplier = CoinsActive ? 2f : 1f;
            station.BonusRareLevels = GoldenHourActive ? goldenHourLevels : 0;
            Changed?.Invoke();
        }
    }
}
