using UnityEngine;

namespace DuckWash.Factory
{
    /// <summary>In the overhead view, tapping an area's hotspot collider zooms into that area. Taps during a zoom are ignored.</summary>
    public class AreaHotspots : MonoBehaviour
    {
        [SerializeField] AreaView areas;
        [SerializeField] Camera view;
        [SerializeField, Tooltip("Hotspot colliders (on the Hotspot layer), one per entry of 'targets'.")] Collider[] hotspots;
        [SerializeField] Area[] targets;
        [SerializeField] LayerMask hotspotMask;
        [SerializeField] float maxDistance = 100f;

        readonly TapTracker tap = new TapTracker();

        void Update()
        {
            if (areas.IsMoving || areas.Current != Area.Overview)
            {
                tap.Cancel();
                tap.Poll(out _);
                return;
            }
            if (!tap.Poll(out Vector2 position)) return;
            if (!Physics.Raycast(view.ScreenPointToRay(position), out RaycastHit hit, maxDistance, hotspotMask)) return;
            int index = System.Array.IndexOf(hotspots, hit.collider);
            if (index >= 0) areas.ZoomTo(targets[index]);
        }
    }
}
