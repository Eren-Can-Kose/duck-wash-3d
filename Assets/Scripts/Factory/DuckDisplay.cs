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

        /// <summary>Cached low-poly display meshes per source mesh so tiny waiting/pipe ducks stay well under the mobile triangle budget.</summary>
        static readonly Dictionary<Mesh, Mesh> ProxyCache = new Dictionary<Mesh, Mesh>();

        /// <summary>A display copy of a duck of <paramref name="type"/> (its toy model, or the rubber duck): decimated meshes, look and
        /// accessory, no behaviour or colliders.</summary>
        public static Transform CreateDuck(CleanableSurface prefab, DuckType type, Transform parent, float scale)
        {
            CleanableSurface source = type.Model != null ? type.Model : prefab;
            var go = new GameObject("Duck_" + type.Id);
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * scale * Mathf.Min(type.Scale, 1.3f);
            Mesh sourceMesh = source.GetComponent<MeshFilter>().sharedMesh;
            go.AddComponent<MeshFilter>().sharedMesh = GetProxyMesh(sourceMesh, 9);
            var meshRenderer = go.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = source.GetComponent<MeshRenderer>().sharedMaterial;
            WashStation.ApplyLook(meshRenderer, type);
            foreach (Transform detail in source.transform)
            {
                var detailFilter = detail.GetComponent<MeshFilter>();
                if (detailFilter == null || detailFilter.sharedMesh == null) continue;
                var copy = new GameObject(detail.name);
                copy.transform.SetParent(go.transform, false);
                copy.transform.localPosition = detail.localPosition;
                copy.transform.localRotation = detail.localRotation;
                copy.transform.localScale = detail.localScale;
                copy.AddComponent<MeshFilter>().sharedMesh = GetProxyMesh(detailFilter.sharedMesh, 5);
                copy.AddComponent<MeshRenderer>().sharedMaterial = detail.GetComponent<MeshRenderer>().sharedMaterial;
            }
            if (type.Accessory != null) Object.Instantiate(type.Accessory, go.transform, false);
            return go.transform;
        }

        /// <summary>
        /// Simplifies a high-poly readable mesh via uniform spatial vertex clustering, preserving each toy's silhouette,
        /// normals and UVs while slashing triangle count from ~15k to ~250–500 for miniature background ducks.
        /// </summary>
        static Mesh GetProxyMesh(Mesh source, int gridResolution)
        {
            if (source == null || !source.isReadable || source.triangles.Length <= 1500) return source;
            if (ProxyCache.TryGetValue(source, out Mesh cached) && cached != null) return cached;

            Vector3[] srcVerts = source.vertices;
            Vector3[] srcNormals = source.normals;
            Vector2[] srcUvs = source.uv;
            Vector2[] srcUv2 = source.uv2;
            int[] srcTris = source.triangles;

            Bounds bounds = source.bounds;
            float maxExtent = Mathf.Max(0.0001f, Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z)));
            float invCell = gridResolution / maxExtent;
            Vector3 origin = bounds.min;

            var cellToNew = new Dictionary<long, int>(srcVerts.Length / 4);
            var vertMap = new int[srcVerts.Length];
            var sumPos = new List<Vector3>();
            var sumNorm = new List<Vector3>();
            var sumUv = new List<Vector2>();
            var sumUv2 = new List<Vector2>();
            var counts = new List<int>();

            bool hasNorm = srcNormals != null && srcNormals.Length == srcVerts.Length;
            bool hasUv = srcUvs != null && srcUvs.Length == srcVerts.Length;
            bool hasUv2 = srcUv2 != null && srcUv2.Length == srcVerts.Length;

            for (int i = 0; i < srcVerts.Length; i++)
            {
                Vector3 p = srcVerts[i];
                int cx = Mathf.FloorToInt((p.x - origin.x) * invCell);
                int cy = Mathf.FloorToInt((p.y - origin.y) * invCell);
                int cz = Mathf.FloorToInt((p.z - origin.z) * invCell);
                long key = ((long)(cx + 512) << 22) | ((long)(cy + 512) << 11) | (long)(cz + 512);
                if (!cellToNew.TryGetValue(key, out int idx))
                {
                    idx = sumPos.Count;
                    cellToNew[key] = idx;
                    sumPos.Add(p);
                    sumNorm.Add(hasNorm ? srcNormals[i] : Vector3.up);
                    sumUv.Add(hasUv ? srcUvs[i] : Vector2.zero);
                    sumUv2.Add(hasUv2 ? srcUv2[i] : Vector2.zero);
                    counts.Add(1);
                }
                else
                {
                    sumPos[idx] += p;
                    if (hasNorm) sumNorm[idx] += srcNormals[i];
                    if (hasUv) sumUv[idx] += srcUvs[i];
                    if (hasUv2) sumUv2[idx] += srcUv2[i];
                    counts[idx]++;
                }
                vertMap[i] = idx;
            }

            int vertCount = sumPos.Count;
            var newVerts = new Vector3[vertCount];
            var newNorms = new Vector3[vertCount];
            var newUvs = hasUv ? new Vector2[vertCount] : null;
            var newUv2 = hasUv2 ? new Vector2[vertCount] : null;
            for (int i = 0; i < vertCount; i++)
            {
                float inv = 1f / counts[i];
                newVerts[i] = sumPos[i] * inv;
                newNorms[i] = sumNorm[i].sqrMagnitude > 1e-8f ? sumNorm[i].normalized : Vector3.up;
                if (hasUv) newUvs[i] = sumUv[i] * inv;
                if (hasUv2) newUv2[i] = sumUv2[i] * inv;
            }

            var newTris = new List<int>(srcTris.Length / 4);
            var seenTris = new HashSet<long>();
            for (int i = 0; i < srcTris.Length; i += 3)
            {
                int a = vertMap[srcTris[i]];
                int b = vertMap[srcTris[i + 1]];
                int c = vertMap[srcTris[i + 2]];
                if (a == b || b == c || c == a) continue;
                // Deduplicate identical clustered faces
                int min = Mathf.Min(a, Mathf.Min(b, c));
                int max = Mathf.Max(a, Mathf.Max(b, c));
                int mid = a + b + c - min - max;
                long triKey = ((long)min << 32) | ((long)mid << 16) | (long)max;
                if (!seenTris.Add(triKey)) continue;
                newTris.Add(a);
                newTris.Add(b);
                newTris.Add(c);
            }

            if (newTris.Count < 12) return source;

            var proxy = new Mesh { name = source.name + "_DisplayLOD" };
            proxy.vertices = newVerts;
            proxy.normals = newNorms;
            if (hasUv) proxy.uv = newUvs;
            if (hasUv2) proxy.uv2 = newUv2;
            proxy.triangles = newTris.ToArray();
            proxy.RecalculateBounds();
            ProxyCache[source] = proxy;
            return proxy;
        }
    }
}
