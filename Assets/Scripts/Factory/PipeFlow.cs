using System.Collections.Generic;
using DuckWash.Cleaning;
using DuckWash.Gameplay;
using UnityEngine;

namespace DuckWash.Factory
{
    /// <summary>
    /// Sends a small duck through the glass pipe for every collector delivery: to the glass inlet or to the washer queue inlet.
    /// The travel time matches <see cref="DuckDisplay"/>'s inlet delay, so the waiting duck appears as the pipe duck arrives.
    /// Ducks of one batch leave <see cref="DuckDisplay.InletGap"/> seconds apart.
    /// </summary>
    public class PipeFlow : MonoBehaviour
    {
        [SerializeField] CollectorMachine collector;
        [SerializeField] CleanableSurface duckPrefab;
        [SerializeField, Tooltip("Pipe points from the collector to the glass inlet.")] Transform[] glassPath;
        [SerializeField, Tooltip("Pipe points from the collector to the washer queue inlet.")] Transform[] washerPath;
        [SerializeField] float duckScale = 0.24f;

        class Traveller
        {
            public Transform duck;
            public Transform[] path;
            public float start;
        }

        readonly List<Traveller> travellers = new List<Traveller>();
        float nextGlass, nextWasher;

        void OnEnable() => collector.Delivered += OnDelivered;
        void OnDisable() => collector.Delivered -= OnDelivered;

        void OnDelivered(DuckType type, bool toGlass)
        {
            Transform[] path = toGlass ? glassPath : washerPath;
            if (path == null || path.Length < 2) return;
            ref float next = ref toGlass ? ref nextGlass : ref nextWasher;
            float start = Mathf.Max(Time.time, next);
            next = start + DuckDisplay.InletGap;

            Transform duck = DuckDisplay.CreateDuck(duckPrefab, type, transform, duckScale);
            duck.position = path[0].position;
            duck.gameObject.SetActive(false);
            travellers.Add(new Traveller { duck = duck, path = path, start = start });
        }

        void Update()
        {
            for (int i = travellers.Count - 1; i >= 0; i--)
            {
                Traveller t = travellers[i];
                float k = (Time.time - t.start) / DuckDisplay.InletDelay;
                if (k < 0f) continue;
                if (k >= 1f || t.duck == null)
                {
                    if (t.duck != null) Destroy(t.duck.gameObject);
                    travellers.RemoveAt(i);
                    continue;
                }
                t.duck.gameObject.SetActive(true);
                Vector3 position = PointOn(t.path, k, out Vector3 direction);
                t.duck.position = position;
                if (direction.sqrMagnitude > 1e-6f) t.duck.rotation = Quaternion.LookRotation(direction);
            }
        }

        /// <summary>The point at fraction <paramref name="k"/> of the polyline's length, and its direction there.</summary>
        static Vector3 PointOn(Transform[] path, float k, out Vector3 direction)
        {
            float total = 0f;
            for (int i = 1; i < path.Length; i++) total += Vector3.Distance(path[i - 1].position, path[i].position);
            float left = k * total;
            for (int i = 1; i < path.Length; i++)
            {
                Vector3 a = path[i - 1].position, b = path[i].position;
                float length = Vector3.Distance(a, b);
                if (left <= length || i == path.Length - 1)
                {
                    direction = b - a;
                    return Vector3.Lerp(a, b, length > 0f ? Mathf.Clamp01(left / length) : 1f);
                }
                left -= length;
            }
            direction = Vector3.forward;
            return path[path.Length - 1].position;
        }
    }
}
