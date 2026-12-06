using System;
using System.Collections.Generic;
using UnityEngine;

namespace DuckWash.Cleaning
{
    /// <summary>
    /// Owns the dirt mask of one mesh. The mask lives in UV space (one texel per surface point),
    /// but brushing happens in object space so strokes are seamless across UV seams and
    /// independent of UV density. Progress counts only texels that map to the surface.
    /// The mask uses the mesh's second UV set (uv2), which must be a non-overlapping unwrap:
    /// texture UVs (uv) are often mirrored, e.g. both wings sharing one patch of texture.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public class CleanableSurface : MonoBehaviour
    {
        const int MaskResolution = 256;
        const float CompleteThreshold = 0.85f;
        // Texels facing away from the hit normal are skipped so thin parts are not cleaned through.
        const float MinNormalDot = 0.2f;
        // Texels of empty UV space next to islands copy their neighbour, hiding seams under bilinear filtering.
        const int PaddingTexels = 2;

        static readonly int MaskTexId = Shader.PropertyToID("_MaskTex");

        public event Action<CleanableSurface> Completed;

        public float Progress => validCount == 0 ? 0f : (float)cleanedCount / validCount;
        public bool IsComplete { get; private set; }

        /// <summary>True when the last <see cref="Scrub"/> call found dirt under the inner half of the brush
        /// (the half-cleaned rim at the brush edge does not count).</summary>
        public bool LastScrubHitDirt { get; private set; }

        /// <summary>Multiplies every scrub's amount (below 1 = harder to clean, e.g. the boss).</summary>
        public float Resistance { get; set; } = 1f;

        Texture2D maskTexture;
        byte[] maskPixels;

        // Per surface texel (parallel arrays).
        int[] texelPixel;
        Vector3[] texelPosition;
        Vector3[] texelNormal;
        float[] texelValue;
        int validCount;
        int cleanedCount;

        int[] paddingPixel;
        int[] paddingSource;

        bool maskChanged;

        void Awake()
        {
            var mesh = GetComponent<MeshFilter>().sharedMesh;
            if (mesh == null || !mesh.isReadable || mesh.uv2.Length == 0)
            {
                Debug.LogError($"{name}: CleanableSurface needs a readable mesh with a non-overlapping uv2 set (enable Read/Write and Generate Lightmap UVs).", this);
                enabled = false;
                return;
            }

            BuildTexels(mesh);

            maskPixels = new byte[MaskResolution * MaskResolution];
            maskTexture = new Texture2D(MaskResolution, MaskResolution, TextureFormat.R8, false, true)
            {
                name = name + "_CleanMask",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            UploadMask();

            var block = new MaterialPropertyBlock();
            var meshRenderer = GetComponent<MeshRenderer>();
            meshRenderer.GetPropertyBlock(block);
            block.SetTexture(MaskTexId, maskTexture);
            meshRenderer.SetPropertyBlock(block);
        }

        void OnDestroy()
        {
            if (maskTexture != null) Destroy(maskTexture);
        }

        void LateUpdate()
        {
            if (maskChanged) UploadMask();
        }

        /// <summary>
        /// Cleans along a capsule from <paramref name="worldFrom"/> to <paramref name="worldTo"/>.
        /// <paramref name="amount"/> is how much (0..1) a texel under the brush centre is cleaned.
        /// </summary>
        public void Scrub(Vector3 worldFrom, Vector3 worldTo, Vector3 worldNormal, float worldRadius, float amount)
        {
            amount *= Resistance;
            LastScrubHitDirt = false;
            if (!enabled || IsComplete || amount <= 0f) return;

            Vector3 a = transform.InverseTransformPoint(worldFrom);
            Vector3 b = transform.InverseTransformPoint(worldTo);
            Vector3 normal = transform.InverseTransformDirection(worldNormal).normalized;
            Vector3 scale = transform.lossyScale;
            float radius = worldRadius / Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z));
            float radiusSqr = radius * radius;

            Vector3 ab = b - a;
            float abLengthSqr = ab.sqrMagnitude;
            Vector3 boundsMin = Vector3.Min(a, b) - Vector3.one * radius;
            Vector3 boundsMax = Vector3.Max(a, b) + Vector3.one * radius;

            bool changed = false;
            for (int i = 0; i < validCount; i++)
            {
                float value = texelValue[i];
                if (value >= 1f) continue;

                Vector3 p = texelPosition[i];
                if (p.x < boundsMin.x || p.y < boundsMin.y || p.z < boundsMin.z ||
                    p.x > boundsMax.x || p.y > boundsMax.y || p.z > boundsMax.z) continue;

                float t = abLengthSqr > 1e-10f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / abLengthSqr) : 0f;
                float distanceSqr = (a + ab * t - p).sqrMagnitude;
                if (distanceSqr > radiusSqr) continue;
                if (Vector3.Dot(texelNormal[i], normal) < MinNormalDot) continue;

                if (distanceSqr < radiusSqr * 0.25f) LastScrubHitDirt = true;
                value += amount * (1f - distanceSqr / radiusSqr);
                if (value >= 1f)
                {
                    value = 1f;
                    cleanedCount++;
                }
                texelValue[i] = value;
                maskPixels[texelPixel[i]] = (byte)(value * 255f);
                changed = true;
            }

            if (!changed) return;
            maskChanged = true;
            if (Progress >= CompleteThreshold) Complete();
        }

        /// <summary>
        /// The dirty point that is cheapest to bring under the brush at <paramref name="worldPoint"/>: near it and facing
        /// the same way as <paramref name="worldNormal"/> (so dirt behind a thin part is not chosen over dirt beside it).
        /// Dirt closer than <paramref name="worldMinDistance"/> is skipped: the brush is already on it.
        /// False when no dirt is left.
        /// </summary>
        public bool TryFindDirt(Vector3 worldPoint, Vector3 worldNormal, float worldMinDistance, out Vector3 worldDirt)
        {
            worldDirt = worldPoint;
            if (!enabled || IsComplete) return false;

            Vector3 point = transform.InverseTransformPoint(worldPoint);
            Vector3 normal = transform.InverseTransformDirection(worldNormal).normalized;
            float facingWeight = GetComponent<MeshFilter>().sharedMesh.bounds.size.magnitude;
            Vector3 scale = transform.lossyScale;
            float minDistance = worldMinDistance / Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z));
            float minDistanceSqr = minDistance * minDistance;
            float best = float.MaxValue;
            int bestIndex = -1;
            for (int i = 0; i < validCount; i++)
            {
                if (texelValue[i] >= 1f) continue;
                float distanceSqr = (texelPosition[i] - point).sqrMagnitude;
                if (distanceSqr < minDistanceSqr) continue;
                float score = distanceSqr + facingWeight * facingWeight * (1f - Vector3.Dot(texelNormal[i], normal)) * 0.25f;
                if (score < best)
                {
                    best = score;
                    bestIndex = i;
                }
            }
            if (bestIndex < 0) return false;
            worldDirt = transform.TransformPoint(texelPosition[bestIndex]);
            return true;
        }

        /// <summary>Covers the whole surface in dirt again.</summary>
        public void ResetDirt()
        {
            Array.Clear(texelValue, 0, validCount);
            Array.Clear(maskPixels, 0, maskPixels.Length);
            cleanedCount = 0;
            IsComplete = false;
            maskChanged = true;
        }

        void Complete()
        {
            // The last stubborn spots are cleaned for free so the finished object looks spotless.
            for (int i = 0; i < validCount; i++)
            {
                texelValue[i] = 1f;
                maskPixels[texelPixel[i]] = 255;
            }
            cleanedCount = validCount;
            IsComplete = true;
            maskChanged = true;
            Completed?.Invoke(this);
        }

        void UploadMask()
        {
            for (int i = 0; i < paddingPixel.Length; i++)
                maskPixels[paddingPixel[i]] = maskPixels[texelPixel[paddingSource[i]]];

            maskTexture.SetPixelData(maskPixels, 0);
            maskTexture.Apply(false);
            maskChanged = false;
        }

        /// <summary>Rasterizes every triangle into UV space, storing the object-space point behind each texel.</summary>
        void BuildTexels(Mesh mesh)
        {
            const int n = MaskResolution;
            const float edgeEpsilon = -1e-4f;

            Vector3[] vertices = mesh.vertices;
            Vector3[] normals = mesh.normals;
            Vector2[] uvs = mesh.uv2;
            int[] triangles = mesh.triangles;

            var owner = new int[n * n];
            Array.Fill(owner, -1);
            var pixels = new List<int>();
            var positions = new List<Vector3>();
            var texNormals = new List<Vector3>();

            for (int t = 0; t < triangles.Length; t += 3)
            {
                int ia = triangles[t], ib = triangles[t + 1], ic = triangles[t + 2];
                Vector2 ua = uvs[ia] * n, ub = uvs[ib] * n, uc = uvs[ic] * n;

                float area = Edge(ua, ub, uc);
                if (Mathf.Abs(area) < 1e-8f) continue;

                int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ua.x, Mathf.Min(ub.x, uc.x))));
                int maxX = Mathf.Min(n - 1, Mathf.CeilToInt(Mathf.Max(ua.x, Mathf.Max(ub.x, uc.x))));
                int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ua.y, Mathf.Min(ub.y, uc.y))));
                int maxY = Mathf.Min(n - 1, Mathf.CeilToInt(Mathf.Max(ua.y, Mathf.Max(ub.y, uc.y))));

                for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float w0 = Edge(ub, uc, p) / area;
                    float w1 = Edge(uc, ua, p) / area;
                    float w2 = 1f - w0 - w1;
                    if (w0 < edgeEpsilon || w1 < edgeEpsilon || w2 < edgeEpsilon) continue;

                    int pixel = y * n + x;
                    if (owner[pixel] >= 0) continue; // overlapping UVs: first triangle wins

                    owner[pixel] = pixels.Count;
                    pixels.Add(pixel);
                    positions.Add(vertices[ia] * w0 + vertices[ib] * w1 + vertices[ic] * w2);
                    texNormals.Add((normals[ia] * w0 + normals[ib] * w1 + normals[ic] * w2).normalized);
                }
            }

            texelPixel = pixels.ToArray();
            texelPosition = positions.ToArray();
            texelNormal = texNormals.ToArray();
            validCount = texelPixel.Length;
            texelValue = new float[validCount];

            BuildPadding(owner, n);
        }

        void BuildPadding(int[] owner, int n)
        {
            var padPixels = new List<int>();
            var padSources = new List<int>();
            int[] source = owner;

            for (int ring = 0; ring < PaddingTexels; ring++)
            {
                var next = (int[])source.Clone();
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int pixel = y * n + x;
                    if (source[pixel] >= 0) continue;

                    for (int dy = -1; dy <= 1 && next[pixel] < 0; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= n || ny >= n) continue;
                        int neighbour = source[ny * n + nx];
                        if (neighbour < 0) continue;
                        next[pixel] = neighbour;
                        padPixels.Add(pixel);
                        padSources.Add(neighbour);
                        break;
                    }
                }
                source = next;
            }

            paddingPixel = padPixels.ToArray();
            paddingSource = padSources.ToArray();
        }

        static float Edge(Vector2 a, Vector2 b, Vector2 p) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
    }
}
