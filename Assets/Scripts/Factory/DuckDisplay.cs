using System.Collections.Generic;
using DuckWash.Cleaning;
using DuckWash.Gameplay;
using UnityEngine;

namespace DuckWash.Factory
{
    /// <summary>
    /// A row of waiting ducks shown as plain meshes (no cleaning, no colliders) that glide to their slots.
    /// Slot i sits at origin + column/row offsets; only the first <see cref="maxShown"/> ducks are shown.
    /// </summary>
    [System.Serializable]
    public class DuckDisplay
    {
        /// <summary>Seconds a new duck waits, hidden, at the inlet: the time the pipe duck (PipeFlow) needs to get there.</summary>
        public const float InletDelay = 1.2f;

        /// <summary>Seconds between ducks of one batch arriving through the pipe.</summary>
        public const float InletGap = 0.25f;

        [SerializeField, Tooltip("Mesh and material are copied from the duck prefab.")] CleanableSurface duckPrefab;
        [SerializeField, Tooltip("Slot 0 (the next duck). Its forward is the row direction, its right the column direction.")] Transform origin;
        [SerializeField, Tooltip("New ducks appear here and glide in.")] Transform inlet;
        [SerializeField] int columns = 6;
        [SerializeField] int maxShown = 24;
        [SerializeField] float spacing = 0.32f;
        [SerializeField] float duckScale = 0.3f;
        [SerializeField] float glideSpeed = 6f;

        readonly List<Transform> shown = new List<Transform>();
        readonly Dictionary<Transform, float> hiddenUntil = new Dictionary<Transform, float>();
        float nextRelease;

        public void Clear()
        {
            foreach (Transform display in shown)
                if (display != null) Object.Destroy(display.gameObject);
            shown.Clear();
            hiddenUntil.Clear();
        }

        /// <summary>Makes the shown ducks match <paramref name="ducks"/> after one change at <paramref name="index"/> (added or removed).</summary>
        public void Added(IReadOnlyList<DuckType> ducks, int index)
        {
            if (index >= maxShown) return;
            bool returned = index == 0 && shown.Count > 0; // put back in front (AddFront), not a new arrival
            Transform display = Create(ducks[index], returned ? origin.position : inlet.position);
            if (!returned)
            {
                float release = Mathf.Max(Time.time + InletDelay, nextRelease);
                nextRelease = release + InletGap;
                hiddenUntil[display] = release;
                display.gameObject.SetActive(false);
            }
            shown.Insert(index, display);
            if (shown.Count > maxShown)
            {
                hiddenUntil.Remove(shown[shown.Count - 1]);
                Object.Destroy(shown[shown.Count - 1].gameObject);
                shown.RemoveAt(shown.Count - 1);
            }
        }

        public void Removed(IReadOnlyList<DuckType> ducks, int index)
        {
            if (index >= shown.Count) return;
            hiddenUntil.Remove(shown[index]);
            Object.Destroy(shown[index].gameObject);
            shown.RemoveAt(index);
            if (ducks.Count > shown.Count && shown.Count < maxShown)
                shown.Add(Create(ducks[shown.Count], inlet.position));
        }

        public void Rebuild(IReadOnlyList<DuckType> ducks)
        {
            Clear();
            for (int i = 0; i < ducks.Count && i < maxShown; i++)
            {
                Transform display = Create(ducks[i], SlotPosition(i));
                shown.Add(display);
            }
        }

        /// <summary>The shown duck at <paramref name="index"/>, e.g. to hand over to the washer drum. May be null.</summary>
        public Transform At(int index) => index < shown.Count ? shown[index] : null;

        public void Tick(float deltaTime)
        {
            if (origin == null) return;
            float t = 1f - Mathf.Exp(-glideSpeed * deltaTime);
            for (int i = 0; i < shown.Count; i++)
            {
                if (shown[i] == null) continue;
                if (hiddenUntil.TryGetValue(shown[i], out float release))
                {
                    if (Time.time < release) continue;
                    hiddenUntil.Remove(shown[i]);
                    shown[i].gameObject.SetActive(true);
                }
                shown[i].position = Vector3.Lerp(shown[i].position, SlotPosition(i), t);
                shown[i].rotation = origin.rotation;
            }
        }

        Vector3 SlotPosition(int index) =>
            origin.position + origin.right * (index % columns * spacing) + origin.forward * (index / columns * spacing);

        Transform Create(DuckType type, Vector3 position)
        {
            Transform display = CreateDuck(duckPrefab, type, origin, duckScale);
            display.position = position;
            return display;
        }

        /// <summary>A display copy of a duck of <paramref name="type"/> (its toy model, or the rubber duck): meshes, look and
        /// accessory, no behaviour or colliders.</summary>
        public static Transform CreateDuck(CleanableSurface prefab, DuckType type, Transform parent, float scale)
        {
            CleanableSurface source = type.Model != null ? type.Model : prefab;
            var go = new GameObject("Duck_" + type.Id);
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * scale * Mathf.Min(type.Scale, 1.3f);
            go.AddComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
            var meshRenderer = go.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = source.GetComponent<MeshRenderer>().sharedMaterial;
            WashStation.ApplyLook(meshRenderer, type);
            foreach (Transform detail in source.transform)
            {
                var detailFilter = detail.GetComponent<MeshFilter>();
                if (detailFilter == null) continue;
                var copy = new GameObject(detail.name);
                copy.transform.SetParent(go.transform, false);
                copy.transform.localPosition = detail.localPosition;
                copy.transform.localRotation = detail.localRotation;
                copy.transform.localScale = detail.localScale;
                copy.AddComponent<MeshFilter>().sharedMesh = detailFilter.sharedMesh;
                copy.AddComponent<MeshRenderer>().sharedMaterial = detail.GetComponent<MeshRenderer>().sharedMaterial;
            }
            if (type.Accessory != null) Object.Instantiate(type.Accessory, go.transform, false);
            return go.transform;
        }
    }
}
