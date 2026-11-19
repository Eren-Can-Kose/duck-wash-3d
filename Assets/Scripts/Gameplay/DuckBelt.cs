using System.Collections.Generic;
using DuckWash.Cleaning;
using UnityEngine;

namespace DuckWash.Gameplay
{
    /// <summary>
    /// The waiting line beside the tub: the next ducks (still dirty, with their accessories) sit on a belt,
    /// so players can see a rare duck or the boss coming. Display ducks are plain meshes (no cleaning, no colliders).
    /// </summary>
    public class DuckBelt : MonoBehaviour
    {
        [SerializeField] WashStation station;
        [SerializeField, Tooltip("Mesh and material are copied from the duck prefab.")] CleanableSurface duckPrefab;
        [SerializeField, Tooltip("Slot 0 is the next duck.")] Transform[] slots;
        [SerializeField] float duckScale = 0.38f;
        [SerializeField] float slideSpeed = 6f;

        readonly List<Transform> shown = new List<Transform>();

        void OnEnable()
        {
            station.QueueChanged += Rebuild;
            Rebuild();
        }

        void OnDisable() => station.QueueChanged -= Rebuild;

        void Rebuild()
        {
            // Remember where the old displays were, so the line visibly moves forward.
            var oldPositions = new List<Vector3>();
            foreach (Transform display in shown)
            {
                oldPositions.Add(display.position);
                Destroy(display.gameObject);
            }
            shown.Clear();

            IReadOnlyList<DuckType> upcoming = station.Upcoming;
            for (int i = 0; i < slots.Length && i < upcoming.Count; i++)
            {
                Transform display = CreateDisplay(upcoming[i]);
                display.position = i + 1 < oldPositions.Count ? oldPositions[i + 1] : slots[Mathf.Min(i + 1, slots.Length - 1)].position + Vector3.left * 0.4f;
                shown.Add(display);
            }
        }

        Transform CreateDisplay(DuckType type)
        {
            var go = new GameObject("BeltDuck_" + type.Id);
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * duckScale * Mathf.Min(type.Scale, 1.3f);
            go.AddComponent<MeshFilter>().sharedMesh = duckPrefab.GetComponent<MeshFilter>().sharedMesh;
            var meshRenderer = go.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = duckPrefab.GetComponent<MeshRenderer>().sharedMaterial;
            WashStation.ApplyLook(meshRenderer, type);
            if (type.Accessory != null) Instantiate(type.Accessory, go.transform, false);
            return go.transform;
        }

        void Update()
        {
            float t = 1f - Mathf.Exp(-slideSpeed * Time.deltaTime);
            for (int i = 0; i < shown.Count; i++)
            {
                Vector3 target = slots[i].position + Vector3.up * (Mathf.Abs(Mathf.Sin(Time.time * 2f + i)) * 0.03f);
                shown[i].position = Vector3.Lerp(shown[i].position, target, t);
                shown[i].rotation = slots[i].rotation;
            }
        }
    }
}
