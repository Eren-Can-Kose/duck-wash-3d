using DuckWash.Gameplay;
using DuckWash.UI;
using UnityEngine;

namespace DuckWash.Factory
{
    /// <summary>
    /// In the hand area, tapping the glass brings the next duck into the empty tub.
    /// An empty glass only shows a short "Cam boş" hint. Taps during a zoom are ignored.
    /// </summary>
    public class GlassTap : MonoBehaviour
    {
        [SerializeField] AreaView areas;
        [SerializeField] Camera view;
        [SerializeField] WashStation station;
        [SerializeField] GlassStorage glass;
        [SerializeField] CollectorMachine collector;
        [SerializeField] GameHUD hud;
        [SerializeField, Tooltip("The glass panel's collider (Glass layer).")] Collider glassCollider;
        [SerializeField] LayerMask glassMask;
        [SerializeField] float maxDistance = 50f;

        readonly TapTracker tap = new TapTracker();

        /// <summary>Raised when a tap on the glass brought a duck (for sound and feel).</summary>
        public event System.Action Tapped;

        void Awake()
        {
            if (collector == null) collector = FindAnyObjectByType<CollectorMachine>();
        }

        void Update()
        {
            if (areas.IsMoving || areas.Current != Area.Hand)
            {
                tap.Cancel();
                tap.Poll(out _);
                return;
            }
            if (!tap.Poll(out Vector2 position)) return;
            if (!Physics.Raycast(view.ScreenPointToRay(position), out RaycastHit hit, maxDistance, glassMask) || hit.collider != glassCollider) return;

            if (glass.Count == 0)
            {
                hud.ShowBanner("CAM BOŞ", "Toplayıcı yeni ördek getiriyor");
            }
            else if (station.RequestDuck()) Tapped?.Invoke();
        }
    }
}
