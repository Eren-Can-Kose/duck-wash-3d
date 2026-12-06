using System.IO;
using DuckWash.UI;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Duck Wash/Generate UI Sprites: the two sprites UI direction A needs. "Solid" is a 4 px white square for flat fills
/// and rules; "Stripe" is the pink/light-pink stripe of the goal and progress bars, tiled horizontally.
/// </summary>
public static class UiSpriteGenerator
{
    const string Dir = "Assets/UI/Sprites";

    [MenuItem("Duck Wash/Generate UI Sprites")]
    public static void Generate()
    {
        Directory.CreateDirectory(Dir);
        Save("Solid", 4, 4, (x, y) => Color.white, TextureWrapMode.Clamp);
        Save("Stripe", 40, 4, (x, y) => x < 20 ? UiPalette.Pink : UiPalette.PinkLight, TextureWrapMode.Repeat);
        AssetDatabase.SaveAssets();
    }

    static void Save(string name, int w, int h, System.Func<int, int, Color> color, TextureWrapMode wrap)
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
        importer.mipmapEnabled = false;
        importer.wrapMode = wrap;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
    }
}
