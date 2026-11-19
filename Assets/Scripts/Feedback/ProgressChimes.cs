using DuckWash.Cleaning;
using DuckWash.Gameplay;
using DuckWash.UI;
using UnityEngine;

namespace DuckWash.Feedback
{
    /// <summary>
    /// Small rewards on the way to a clean duck: at 25 %, 50 % and 75 % a light tap, a sparkle puff,
    /// a pulse of the progress card and an optional chime; at 100 % an extra sparkle burst and an optional "ding".
    /// </summary>
    public class ProgressChimes : MonoBehaviour
    {
        static readonly float[] Thresholds = { 0.25f, 0.5f, 0.75f };

        [SerializeField] WashStation station;
        [SerializeField] GameHUD hud;
        [SerializeField] ParticleSystem sparkle;
        [SerializeField] AudioSource sfxSource;
        [SerializeField, Tooltip("Optional. Played at 25/50/75 %, pitch rising each step.")] AudioClip chimeClip;
        [SerializeField, Tooltip("Optional. Played when a duck is finished.")] AudioClip completeClip;
        [SerializeField] int puffParticles = 10;
        [SerializeField] int completeParticles = 50;

        CleanableSurface trackedDuck;
        int nextThreshold;

        void OnEnable() => station.DuckCleaned += OnDuckCleaned;

        void OnDisable() => station.DuckCleaned -= OnDuckCleaned;

        void Update()
        {
            CleanableSurface duck = station.CurrentDuck;
            if (duck != trackedDuck)
            {
                trackedDuck = duck;
                nextThreshold = 0;
            }
            if (duck == null || duck.IsComplete) return;

            while (nextThreshold < Thresholds.Length && duck.Progress >= Thresholds[nextThreshold])
            {
                Chime(duck, nextThreshold);
                nextThreshold++;
            }
        }

        void Chime(CleanableSurface duck, int step)
        {
            Haptics.Light();
            sparkle.transform.position = duck.transform.position;
            sparkle.Emit(puffParticles);
            hud.PulseProgress();
            if (chimeClip != null)
            {
                sfxSource.pitch = 1f + step * 0.12f;
                sfxSource.PlayOneShot(chimeClip);
            }
        }

        void OnDuckCleaned(CleanableSurface duck, int coins)
        {
            nextThreshold = Thresholds.Length;
            sparkle.Emit(completeParticles);
            if (completeClip != null)
            {
                sfxSource.pitch = 1f;
                sfxSource.PlayOneShot(completeClip);
            }
        }
    }
}
