using System.IO;
using UnityEditor;
using UnityEngine;

public static class UiSpriteGenerator
{
    const string Dir = "Assets/UI/Sprites";

    [MenuItem("Duck Wash/Generate UI Sprites")]
    public static void Generate()
    {
        Directory.CreateDirectory(Dir);
        Save("RoundRect", 64, 64, (x, y) => Cov(RoundRectDist(x, y, 64, 64, 24f)), new Vector4(28, 28, 28, 28));
        Save("Pill", 64, 64, (x, y) => Cov(RoundRectDist(x, y, 64, 64, 32f)), new Vector4(31, 31, 31, 31));
        Save("Circle", 64, 64, (x, y) => Cov(RoundRectDist(x, y, 64, 64, 32f)), Vector4.zero);
        Save("GradientV", 4, 64, (x, y) => (y + 0.5f) / 64f, Vector4.zero, true);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    // signed distance (px) to a rounded rect centered in w x h; negative inside
    static float RoundRectDist(int px, int py, int w, int h, float r)
    {
        float cx = px + 0.5f - w * 0.5f, cy = py + 0.5f - h * 0.5f;
        float qx = Mathf.Abs(cx) - (w * 0.5f - r), qy = Mathf.Abs(cy) - (h * 0.5f - r);
        float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
        return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
    }

    static float Cov(float d) { return Mathf.Clamp01(0.5f - d); }

    static void Save(string name, int w, int h, System.Func<int, int, float> alpha, Vector4 border, bool gradient = false)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, new Color(1, 1, 1, alpha(x, y)));
        tex.Apply();
        string path = Dir + "/" + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.isReadable = false;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.filterMode = FilterMode.Bilinear;
        imp.spriteBorder = border;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        var s = imp.GetDefaultPlatformTextureSettings();
        var ts = new TextureImporterSettings();
        imp.ReadTextureSettings(ts);
        ts.spriteMeshType = SpriteMeshType.FullRect;
        imp.SetTextureSettings(ts);
        imp.SaveAndReimport();
    }
}
