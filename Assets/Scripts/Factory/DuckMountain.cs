using System.Collections.Generic;
using DuckWash.Cleaning;
using DuckWash.Progression;
using UnityEngine;

namespace DuckWash.Factory
{
    /// <summary>
    /// Realistic 1,000,000 Dirty Duck Mountain rising in the sunlit outdoor courtyard behind the panoramic window.
    /// Renders 420 multi-tone muddy rubber ducks (recognizable heads, beaks & wings with per-instance yellow/mud variation)
    /// over a sculpted wet-mud terrain mound + loose spilled apron ducks, shrinking smoothly toward 0 at 1,000,000 cleaned.
    /// </summary>
    public class DuckMountain : MonoBehaviour
    {
        const int DuckInstanceCount = 580;
        const float ShrinkExponent = 0.34f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] GoalTracker goal;
        [SerializeField] CleanableSurface duckPrefab;
        [SerializeField] Material instancedMudMaterial;
        [SerializeField] Transform moundCore;
        [SerializeField] Vector3 moundExtents = new Vector3(5.2f, 4.4f, 3.0f);

        Mesh lowPolyDuck;
        Matrix4x4[] allMatrices;
        Vector4[] allColors;
        Matrix4x4[] activeBatch;
        Vector4[] activeColors;
        MaterialPropertyBlock mpb;

        float currentHeightFactor = 1f;
        float scoopPulse;
        Vector3 coreBaseScale;

        public Vector3 ScoopOrigin => transform.position + new Vector3(0f, Mathf.Max(0.4f, moundExtents.y * currentHeightFactor * 0.28f), -moundExtents.z * 0.65f);

        public void PulseScoop() => scoopPulse = 1f;

        void Awake()
        {
            if (goal == null) goal = FindAnyObjectByType<GoalTracker>();
            if (moundCore != null) coreBaseScale = moundCore.localScale;
            mpb = new MaterialPropertyBlock();
            BuildLowPolyDuckMesh();
            BuildPileLayout();
        }

        void Update()
        {
            float remaining = goal != null
                ? Mathf.Clamp01(1f - (float)((double)goal.Total / GoalTracker.Target))
                : 1f;
            float targetHeight = remaining <= 0.000001f ? 0f : Mathf.Pow(remaining, ShrinkExponent);
            currentHeightFactor = Mathf.MoveTowards(currentHeightFactor, targetHeight, Time.deltaTime * 0.35f);
            scoopPulse = Mathf.MoveTowards(scoopPulse, 0f, Time.deltaTime * 4.5f);

            if (moundCore != null)
            {
                bool showCore = currentHeightFactor > 0.02f;
                if (moundCore.gameObject.activeSelf != showCore) moundCore.gameObject.SetActive(showCore);
                if (showCore)
                {
                    float bounce = 1f + Mathf.Sin(scoopPulse * Mathf.PI) * 0.022f;
                    moundCore.localScale = new Vector3(
                        coreBaseScale.x * Mathf.Lerp(0.45f, 1f, currentHeightFactor) * bounce,
                        coreBaseScale.y * currentHeightFactor * (2f - bounce),
                        coreBaseScale.z * Mathf.Lerp(0.55f, 1f, currentHeightFactor));
                }
            }

            if (lowPolyDuck == null || instancedMudMaterial == null || allMatrices == null) return;
            int visible = Mathf.Clamp(Mathf.RoundToInt(allMatrices.Length * currentHeightFactor), 0, allMatrices.Length);
            if (visible <= 0) return;

            float pulseLift = Mathf.Sin(scoopPulse * Mathf.PI) * 0.05f;
            for (int i = 0; i < visible; i++)
            {
                Matrix4x4 m = allMatrices[i];
                if (pulseLift > 0.001f && i > visible - 28)
                    m.m13 += pulseLift;
                activeBatch[i] = m;
                activeColors[i] = allColors[i];
            }

            mpb.SetVectorArray(BaseColorId, activeColors);
            var rp = new RenderParams(instancedMudMaterial)
            {
                matProps = mpb,
                shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On,
                receiveShadows = true,
            };
            Graphics.RenderMeshInstanced(rp, lowPolyDuck, 0, activeBatch, visible);
        }

        void BuildLowPolyDuckMesh()
        {
            if (duckPrefab == null) return;
            Mesh source = duckPrefab.GetComponent<MeshFilter>()?.sharedMesh;
            if (source == null || !source.isReadable) { lowPolyDuck = source; return; }

            // Finer 10-cell clustering keeps unmistakable rubber-duck head, beak, wing & tail silhouette!
            Vector3[] srcVerts = source.vertices;
            Vector3[] srcNorms = source.normals;
            int[] srcTris = source.triangles;
            Bounds bounds = source.bounds;
            float maxExtent = Mathf.Max(0.001f, Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z)));
            float invCell = 10f / maxExtent;
            Vector3 origin = bounds.min;

            var cellToNew = new Dictionary<long, int>(srcVerts.Length / 4);
            var vertMap = new int[srcVerts.Length];
            var sumPos = new List<Vector3>();
            var sumNorm = new List<Vector3>();
            var counts = new List<int>();
            bool hasNorm = srcNorms != null && srcNorms.Length == srcVerts.Length;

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
                    sumNorm.Add(hasNorm ? srcNorms[i] : Vector3.up);
                    counts.Add(1);
                }
                else
                {
                    sumPos[idx] += p;
                    if (hasNorm) sumNorm[idx] += srcNorms[i];
                    counts[idx]++;
                }
                vertMap[i] = idx;
            }

            var verts = new Vector3[sumPos.Count];
            var norms = new Vector3[sumPos.Count];
            for (int i = 0; i < verts.Length; i++)
            {
                verts[i] = sumPos[i] / counts[i];
                norms[i] = sumNorm[i].sqrMagnitude > 1e-6f ? sumNorm[i].normalized : Vector3.up;
            }

            var tris = new List<int>(srcTris.Length / 4);
            var seen = new HashSet<long>();
            for (int i = 0; i < srcTris.Length; i += 3)
            {
                int a = vertMap[srcTris[i]], b = vertMap[srcTris[i + 1]], c = vertMap[srcTris[i + 2]];
                if (a == b || b == c || c == a) continue;
                int min = Mathf.Min(a, Mathf.Min(b, c));
                int max = Mathf.Max(a, Mathf.Max(b, c));
                int mid = a + b + c - min - max;
                if (!seen.Add(((long)min << 32) | ((long)mid << 16) | (long)max)) continue;
                tris.Add(a); tris.Add(b); tris.Add(c);
            }

            lowPolyDuck = new Mesh { name = "MountainDuck_LOD" };
            lowPolyDuck.vertices = verts;
            lowPolyDuck.normals = norms;
            lowPolyDuck.triangles = tris.ToArray();
            lowPolyDuck.RecalculateBounds();
        }

        void BuildPileLayout()
        {
            var entries = new List<(float height, Matrix4x4 matrix, Vector4 color)>(DuckInstanceCount);
            var rng = new System.Random(20261218);
            Vector3 center = transform.position;

            // Natural realistic duck palette peeking through wet mud (alpha encodes per-duck mud bias)
            Color[] duckPalette =
            {
                new Color(0.98f, 0.80f, 0.14f, 0.45f), // Classic bright yellow rubber duck
                new Color(0.94f, 0.72f, 0.12f, 0.65f), // Warm golden rubber duck
                new Color(0.96f, 0.84f, 0.28f, 0.30f), // Cleaner yellow duck peeking out!
                new Color(0.88f, 0.56f, 0.14f, 0.72f), // Amber-orange duck
                new Color(0.78f, 0.64f, 0.22f, 0.85f), // Heavily mud-caked duck
                new Color(0.32f, 0.76f, 0.82f, 0.55f), // Rare aqua bath duck peeking out
                new Color(0.94f, 0.45f, 0.52f, 0.55f), // Rare coral-pink bath duck peeking out
            };

            for (int i = 0; i < DuckInstanceCount; i++)
            {
                bool looseApron = i < 42; // 42 scattered dirty ducks tumbled around the yard base
                float u, r, h, x, y, z;

                if (looseApron)
                {
                    float ang = (float)(rng.NextDouble() * Mathf.PI * 1.15 - Mathf.PI * 0.075);
                    float dist = 0.78f + (float)rng.NextDouble() * 0.44f;
                    x = Mathf.Cos(ang) * moundExtents.x * dist;
                    z = -Mathf.Abs(Mathf.Sin(ang)) * moundExtents.z * dist * 0.88f - 0.15f;
                    y = 0.14f + (float)rng.NextDouble() * 0.22f;
                    h = y / moundExtents.y;
                }
                else
                {
                    u = (float)rng.NextDouble();
                    h = Mathf.Pow(u, 0.72f);
                    // Multi-lobed organic spilled heap (subtle secondary shoulder on left & right)
                    float baseR = Mathf.Sqrt(Mathf.Max(0.01f, 1f - h * 0.86f));
                    float angle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                    float lobe = 1f + 0.14f * Mathf.Cos(angle * 2f + 0.5f) + 0.08f * Mathf.Sin(angle * 3f);
                    float shell = 0.86f + (float)rng.NextDouble() * 0.22f;
                    r = baseR * lobe * shell;

                    x = Mathf.Cos(angle) * moundExtents.x * r;
                    z = Mathf.Sin(angle) * moundExtents.z * r;
                    // Keep the front face tightly packed over the inner mound core so zero bald mud pokes through!
                    if (z < 0f) z *= 0.92f;
                    y = h * moundExtents.y + (float)(rng.NextDouble() - 0.5) * 0.24f;
                }

                float scale = (0.50f + (float)rng.NextDouble() * 0.26f) * (looseApron ? 0.90f : 1f);
                Quaternion rot = Quaternion.Euler(
                    (float)(rng.NextDouble() * 56.0 - 28.0),
                    (float)(rng.NextDouble() * 360.0),
                    (float)(rng.NextDouble() * 56.0 - 28.0));

                // 85% classic yellow/amber ducks, 15% rare colorful toys peeking through the mud!
                int pick = rng.NextDouble() < 0.85 ? rng.Next(0, 5) : rng.Next(5, duckPalette.Length);
                Color c = duckPalette[pick];
                // Subtle natural brightness variation per duck
                float jitter = 0.90f + (float)rng.NextDouble() * 0.20f;
                Vector4 colVec = new Vector4(c.r * jitter, c.g * jitter, c.b * jitter, c.a);

                entries.Add((y, Matrix4x4.TRS(center + new Vector3(x, Mathf.Max(0.12f, y), z), rot, Vector3.one * scale), colVec));
            }

            // Sort bottom-to-top so shrinking peels off upper layers naturally!
            entries.Sort((a, b) => a.height.CompareTo(b.height));
            allMatrices = new Matrix4x4[entries.Count];
            allColors = new Vector4[entries.Count];
            activeBatch = new Matrix4x4[entries.Count];
            activeColors = new Vector4[entries.Count];
            for (int i = 0; i < entries.Count; i++)
            {
                allMatrices[i] = entries[i].matrix;
                allColors[i] = entries[i].color;
            }
        }
    }
}
