using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates tileable procedural PBR textures (Albedo + Tangent-Space Normal Maps) for a realistic
/// modern spa bathroom and sunlit outdoor courtyard (Carrara marble, travertine, glazed subway tiles,
/// warm oak wood planks, Venetian plaster, weathered concrete paving, garden lawn, and wet mud terrain).
/// </summary>
public static class RealisticPbrGenerator
{
    public const string TexDir = "Assets/Textures/PBR/";
    public const string MatDir = "Assets/Materials/PBR/";
    const int Size = 256;

    public static void GenerateAll()
    {
        EnsureDir(TexDir);
        EnsureDir(MatDir);

        GenerateMarble("MarbleWhite", new Color(0.95f, 0.94f, 0.92f), new Color(0.76f, 0.74f, 0.71f));
        GenerateTravertine("Travertine", new Color(0.84f, 0.78f, 0.70f), new Color(0.71f, 0.64f, 0.56f));
        GenerateSubwayTile("SubwayTile", new Color(0.94f, 0.93f, 0.90f), new Color(0.74f, 0.72f, 0.69f));
        GenerateWood("WoodOak", new Color(0.60f, 0.43f, 0.28f), new Color(0.42f, 0.28f, 0.16f));
        GeneratePlaster("Plaster", new Color(0.91f, 0.89f, 0.85f), new Color(0.84f, 0.81f, 0.77f));
        GenerateConcrete("ConcreteYard", new Color(0.68f, 0.66f, 0.63f), new Color(0.52f, 0.50f, 0.47f));
        GenerateGrass("GrassLawn", new Color(0.32f, 0.48f, 0.24f), new Color(0.22f, 0.36f, 0.16f));
        GenerateMud("MudTerrain", new Color(0.30f, 0.21f, 0.13f), new Color(0.18f, 0.12f, 0.07f));
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }

    public static Material LitPbr(string name, string texBase, Color tint, float smoothness, float metallic, Vector2 tiling, float bumpScale = 0.8f)
    {
        EnsureDir(MatDir);
        string path = MatDir + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", tint);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", metallic);
        if (!string.IsNullOrEmpty(texBase))
        {
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + texBase + "_Albedo.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + texBase + "_Normal.png");
            mat.SetTexture("_BaseMap", albedo);
            mat.SetTextureScale("_BaseMap", tiling);
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetTextureScale("_BumpMap", tiling);
                mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    public static Material LitSolid(string name, Color color, float smoothness, float metallic = 0f)
    {
        EnsureDir(MatDir);
        string path = MatDir + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", metallic);
        mat.SetTexture("_BaseMap", null);
        mat.SetTexture("_BumpMap", null);
        mat.DisableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void GenerateMarble(string name, Color baseCol, Color veinCol)
    {
        var col = new Color[Size * Size];
        var h = new float[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float u = x / (float)Size, v = y / (float)Size;
                float n = TileFbm(u * 4f, v * 4f, 4, 11);
                float vein = Mathf.Pow(1f - Mathf.Abs(Mathf.Sin((u * 2f + v * 1.5f + n * 1.4f) * Mathf.PI)), 7f);
                float fine = TileFbm(u * 12f, v * 12f, 3, 29) * 0.08f;
                float mix = Mathf.Clamp01(vein * 0.55f + fine);
                col[y * Size + x] = Color.Lerp(baseCol, veinCol, mix);
                h[y * Size + x] = 0.5f - vein * 0.12f + fine * 0.15f;
            }
        SavePair(name, col, h, 1.0f);
    }

    static void GenerateTravertine(string name, Color baseCol, Color grainCol)
    {
        var col = new Color[Size * Size];
        var h = new float[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float u = x / (float)Size, v = y / (float)Size;
                float strata = TileFbm(u * 3f, v * 14f, 4, 41);
                float pits = Mathf.Max(0f, TileFbm(u * 16f, v * 20f, 3, 53) - 0.66f) * 2.5f;
                col[y * Size + x] = Color.Lerp(baseCol, grainCol, Mathf.Clamp01(strata * 0.65f + pits * 0.45f));
                h[y * Size + x] = 0.55f + strata * 0.18f - pits * 0.35f;
            }
        SavePair(name, col, h, 1.8f);
    }

    static void GenerateSubwayTile(string name, Color tileCol, Color groutCol)
    {
        var col = new Color[Size * Size];
        var h = new float[Size * Size];
        const int cols = 2, rows = 4;
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float u = x / (float)Size, v = y / (float)Size;
                int row = Mathf.FloorToInt(v * rows);
                float su = (u * cols + (row % 2 == 1 ? 0.5f : 0f)) % 1f;
                float sv = (v * rows) % 1f;
                float edgeX = Mathf.Min(su, 1f - su);
                float edgeY = Mathf.Min(sv, 1f - sv);
                float groutX = Mathf.Clamp01((edgeX - 0.022f) / 0.022f);
                float groutY = Mathf.Clamp01((edgeY - 0.044f) / 0.044f);
                float tileMask = groutX * groutY;
                float toneVar = ((Mathf.FloorToInt(u * cols + (row % 2 == 1 ? 0.5f : 0f)) * 17 + row * 31) % 7) * 0.008f;
                float subtle = TileFbm(u * 8f, v * 8f, 2, 71) * 0.025f;
                Color c = tileCol * (1f - toneVar + subtle);
                col[y * Size + x] = Color.Lerp(groutCol, c, tileMask);
                h[y * Size + x] = tileMask * 0.85f + subtle;
            }
        SavePair(name, col, h, 2.4f);
    }

    static void GenerateWood(string name, Color lightCol, Color darkCol)
    {
        var col = new Color[Size * Size];
        var h = new float[Size * Size];
        const int planks = 4;
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float u = x / (float)Size, v = y / (float)Size;
                int p = Mathf.FloorToInt(v * planks);
                float pv = (v * planks) % 1f;
                float seam = Mathf.Clamp01((Mathf.Min(pv, 1f - pv) - 0.025f) / 0.035f);
                float grain = Mathf.Sin((v * 42f + TileFbm(u * 3f, v * 12f, 3, 83 + p * 7) * 4.5f) * Mathf.PI) * 0.5f + 0.5f;
                float tintVar = ((p * 23) % 5) * 0.045f;
                Color c = Color.Lerp(darkCol, lightCol, grain * 0.72f + 0.14f) * (1f - tintVar);
                col[y * Size + x] = Color.Lerp(darkCol * 0.45f, c, seam);
                h[y * Size + x] = seam * (0.65f + grain * 0.25f);
            }
        SavePair(name, col, h, 2.2f);
    }

    static void GeneratePlaster(string name, Color a, Color b)
    {
        var col = new Color[Size * Size];
        var h = new float[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float u = x / (float)Size, v = y / (float)Size;
                float n = TileFbm(u * 6f, v * 6f, 4, 97);
                float fine = TileFbm(u * 22f, v * 22f, 2, 103);
                col[y * Size + x] = Color.Lerp(a, b, n * 0.75f + fine * 0.25f);
                h[y * Size + x] = n * 0.4f + fine * 0.35f;
            }
        SavePair(name, col, h, 1.4f);
    }

    static void GenerateConcrete(string name, Color a, Color b)
    {
        var col = new Color[Size * Size];
        var h = new float[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float u = x / (float)Size, v = y / (float)Size;
                float sx = (u * 2f) % 1f, sy = (v * 2f) % 1f;
                float seam = Mathf.Clamp01((Mathf.Min(sx, 1f - sx) - 0.015f) / 0.02f)
                           * Mathf.Clamp01((Mathf.Min(sy, 1f - sy) - 0.015f) / 0.02f);
                float n = TileFbm(u * 8f, v * 8f, 4, 127);
                float grit = TileFbm(u * 26f, v * 26f, 2, 139);
                Color c = Color.Lerp(b, a, n * 0.7f + grit * 0.3f);
                col[y * Size + x] = Color.Lerp(b * 0.65f, c, seam);
                h[y * Size + x] = seam * (0.5f + n * 0.3f + grit * 0.2f);
            }
        SavePair(name, col, h, 2.0f);
    }

    static void GenerateGrass(string name, Color bright, Color deep)
    {
        var col = new Color[Size * Size];
        var h = new float[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float u = x / (float)Size, v = y / (float)Size;
                float patch = TileFbm(u * 5f, v * 5f, 3, 151);
                float blade = TileFbm(u * 28f, v * 28f, 3, 163);
                col[y * Size + x] = Color.Lerp(deep, bright, Mathf.Clamp01(patch * 0.55f + blade * 0.55f));
                h[y * Size + x] = blade * 0.75f + patch * 0.25f;
            }
        SavePair(name, col, h, 2.2f);
    }

    static void GenerateMud(string name, Color lightMud, Color darkMud)
    {
        var col = new Color[Size * Size];
        var h = new float[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float u = x / (float)Size, v = y / (float)Size;
                float lump = TileFbm(u * 6f, v * 6f, 4, 179);
                float grit = TileFbm(u * 20f, v * 20f, 3, 193);
                // Occasional subtle yellow-ochre rubber duck fleck buried in the mud core
                float fleck = Mathf.Clamp01((TileFbm(u * 14f, v * 14f, 2, 211) - 0.74f) * 5f);
                Color mud = Color.Lerp(darkMud, lightMud, lump * 0.65f + grit * 0.35f);
                col[y * Size + x] = Color.Lerp(mud, new Color(0.68f, 0.52f, 0.16f), fleck * 0.45f);
                h[y * Size + x] = lump * 0.65f + grit * 0.35f;
            }
        SavePair(name, col, h, 3.0f);
    }

    static float TileFbm(float x, float y, int octaves, int seed)
    {
        float sum = 0f, amp = 0.5f, norm = 0f;
        for (int o = 0; o < octaves; o++)
        {
            float freq = 1 << o;
            sum += TileValueNoise(x * freq, y * freq, Mathf.RoundToInt(freq * 16), seed + o * 31) * amp;
            norm += amp;
            amp *= 0.5f;
        }
        return sum / Mathf.Max(0.001f, norm);
    }

    static float TileValueNoise(float x, float y, int period, int seed)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        int ix0 = Mod(x0, period), ix1 = Mod(x0 + 1, period);
        int iy0 = Mod(y0, period), iy1 = Mod(y0 + 1, period);
        float a = Hash(ix0, iy0, seed), b = Hash(ix1, iy0, seed);
        float c = Hash(ix0, iy1, seed), d = Hash(ix1, iy1, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    static int Mod(int v, int m) => ((v % m) + m) % m;

    static float Hash(int x, int y, int s)
    {
        uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041);
        h = (h ^ (h >> 13)) * 1274126177u;
        return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
    }

    static void SavePair(string name, Color[] albedo, float[] height, float strength)
    {
        WriteTex(TexDir + name + "_Albedo.png", albedo, false);
        var normals = new Color[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float hL = height[y * Size + ((x - 1 + Size) % Size)];
                float hR = height[y * Size + ((x + 1) % Size)];
                float hD = height[((y - 1 + Size) % Size) * Size + x];
                float hU = height[((y + 1) % Size) * Size + x];
                Vector3 n = new Vector3((hL - hR) * strength, (hD - hU) * strength, 1f).normalized;
                normals[y * Size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
        WriteTex(TexDir + name + "_Normal.png", normals, true);
    }

    static void WriteTex(string path, Color[] pixels, bool isNormal)
    {
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.filterMode = FilterMode.Bilinear;
            imp.anisoLevel = 4;
            imp.mipmapEnabled = true;
            imp.SaveAndReimport();
        }
    }

    static void EnsureDir(string dir)
    {
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
    }
}
