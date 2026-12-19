using System.IO;
using DuckWash.UI;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Duck Wash/Generate UI Sprites: crisp 9-sliced Soft Ceramic sprites (Card, Pill, Sheet), flat Solid,
/// and a candy-diagonal ceramic Stripe for progress bars.
/// </summary>
public static class UiSpriteGenerator
{
    const string Dir = "Assets/UI/Sprites";

    [MenuItem("Duck Wash/Generate UI Sprites")]
    public static void Generate()
    {
        Directory.CreateDirectory(Dir);
        Save("Solid", 4, 4, (x, y) => Color.white, TextureWrapMode.Clamp, Vector4.zero, FilterMode.Point);
        // Diagonal candy-pink ceramic stripe (seamless 48x48 tile)
        Save("Stripe", 48, 48, (x, y) => ((x + y) % 48) < 24 ? UiPalette.Pink : UiPalette.PinkLight,
            TextureWrapMode.Repeat, Vector4.zero, FilterMode.Bilinear);
        // Soft ceramic rounded card (64x64, radius 16px, 9-slice border 20px)
        Save("Card", 64, 64, (x, y) => RoundedBox(x, y, 64, 64, 16f, true),
            TextureWrapMode.Clamp, new Vector4(20, 20, 20, 20), FilterMode.Bilinear);
        // Capsule pill (64x64, radius 30px, 9-slice border 30px)
        Save("Pill", 64, 64, (x, y) => RoundedBox(x, y, 64, 64, 30f, true),
            TextureWrapMode.Clamp, new Vector4(30, 30, 30, 30), FilterMode.Bilinear);
        // Top-rounded bottom sheet (64x64, top radius 24px, flat bottom, 9-slice border L=26 B=4 R=26 T=26)
        Save("Sheet", 64, 64, (x, y) => RoundedBox(x, y, 64, 64, 24f, false),
            TextureWrapMode.Clamp, new Vector4(26, 4, 26, 26), FilterMode.Bilinear);
        AssetDatabase.SaveAssets();
        Debug.Log("UiSpriteGenerator: Soft Ceramic sprites generated.");
    }

    static Color RoundedBox(int px, int py, int w, int h, float r, bool roundBottom)
    {
        float x = px + 0.5f;
        float y = py + 0.5f;
        float hw = w * 0.5f;
        float hh = h * 0.5f;
        float dx = Mathf.Abs(x - hw) - (hw - r);
        float dy = roundBottom
            ? Mathf.Abs(y - hh) - (hh - r)
            : (y > hh ? (y - hh) - (hh - r) : -r); // flat bottom when !roundBottom
        float dist = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
            + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
        float alpha = Mathf.Clamp01(0.5f - dist);
        return new Color(1f, 1f, 1f, alpha);
    }

    static void Save(string name, int w, int h, System.Func<int, int, Color> color, TextureWrapMode wrap, Vector4 border, FilterMode filter)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, color(x, y));
        tex.Apply();
        string path = Dir + "/" + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spriteBorder = border;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.wrapMode = wrap;
        importer.filterMode = filter;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
    }
}
