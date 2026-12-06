using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Duck Wash/Generate Line Icons: draws the UI icons as 2-unit strokes on a 24-unit grid (like a 24 px SVG with
/// stroke-width 2), rendered white on transparent at 128 px so the UI can tint them. Existing files are overwritten in
/// place, so every asset that points at an icon keeps its reference.
/// </summary>
public static class LineIconGenerator
{
    const string Dir = "Assets/UI/Icons/";
    const int Size = 128;
    const float Grid = 24f;
    const float Stroke = 2f;

    /// <summary>One icon: strokes (polylines, rings, arcs) and filled dots, in grid units with y pointing down.</summary>
    class Shape
    {
        public readonly List<Vector2[]> lines = new List<Vector2[]>();
        public readonly List<Vector4> arcs = new List<Vector4>(); // centre x, centre y, radius, start° (with end in arcEnds)
        public readonly List<float> arcEnds = new List<float>();
        public readonly List<Vector3> dots = new List<Vector3>();

        public Shape L(params float[] xy) { lines.Add(Points(xy, false)); return this; }
        public Shape P(params float[] xy) { lines.Add(Points(xy, true)); return this; }
        public Shape R(float x, float y, float w, float h) => P(x, y, x + w, y, x + w, y + h, x, y + h);
        public Shape C(float x, float y, float r) => A(x, y, r, 0f, 360f);
        /// <summary>Arc from <paramref name="a0"/> to <paramref name="a1"/> degrees (0° = right, 90° = down).</summary>
        public Shape A(float x, float y, float r, float a0, float a1) { arcs.Add(new Vector4(x, y, r, a0)); arcEnds.Add(a1); return this; }
        public Shape D(float x, float y, float r) { dots.Add(new Vector3(x, y, r)); return this; }

        static Vector2[] Points(float[] xy, bool closed)
        {
            int n = xy.Length / 2;
            var points = new Vector2[closed ? n + 1 : n];
            for (int i = 0; i < n; i++) points[i] = new Vector2(xy[2 * i], xy[2 * i + 1]);
            if (closed) points[n] = points[0];
            return points;
        }
    }

    static Shape S() => new Shape();

    static Dictionary<string, Shape> Icons()
    {
        var star = new List<float>();
        for (int i = 0; i < 10; i++)
        {
            float a = Mathf.Deg2Rad * (-90f + 36f * i), r = i % 2 == 0 ? 9.5f : 4f;
            star.Add(12f + r * Mathf.Cos(a));
            star.Add(12.5f + r * Mathf.Sin(a));
        }

        Shape speaker = S().P(3, 9, 7, 9, 12, 5, 12, 19, 7, 15, 3, 15);
        return new Dictionary<string, Shape>
        {
            ["home"] = S().L(3, 11, 12, 3, 21, 11).L(5, 9.5f, 5, 21, 19, 21, 19, 9.5f).L(10, 21, 10, 15, 14, 15, 14, 21),
            ["machine"] = S().R(4, 3, 16, 18).C(12, 13, 4.5f).L(7, 6, 10, 6).D(16.5f, 6, 1f),
            ["cart"] = S().L(2, 4, 5, 4, 7, 15, 18, 15, 20, 7, 6, 7).C(9, 19.5f, 1.5f).C(17, 19.5f, 1.5f),
            ["grid"] = S().R(4, 4, 7, 7).R(13, 4, 7, 7).R(4, 13, 7, 7).R(13, 13, 7, 7),
            ["coin"] = S().C(12, 12, 9).C(12, 12, 5),
            ["glass"] = S().R(5, 3, 14, 18).L(9, 7, 9, 13).L(5, 17, 19, 17),
            ["collector"] = S().L(12, 2, 12, 9).L(6, 13, 6, 10, 18, 10, 18, 13).L(6, 13, 9, 18).L(18, 13, 15, 18).L(4, 22, 20, 22),
            ["washer"] = S().R(4, 3, 16, 18).C(12, 13, 5).A(12, 13, 2.5f, 200f, 340f).D(7.5f, 6, 1f),
            ["spin"] = S().A(12, 12, 7.5f, -60f, 240f).L(4, 4.5f, 8.2f, 5.5f, 7, 9.8f).D(12, 12, 1.6f),
            ["back"] = S().L(15, 4, 7, 12, 15, 20),
            ["lock"] = S().R(5, 11, 14, 10).A(12, 8, 4, 180f, 360f).L(8, 8, 8, 11).L(16, 8, 16, 11).L(12, 15, 12, 17),
            ["play"] = S().P(8, 5, 19, 12, 8, 19),
            ["sound_on"] = speaker.A(12, 12, 4, -45f, 45f).A(12, 12, 7.5f, -45f, 45f),
            ["sound_off"] = S().P(3, 9, 7, 9, 12, 5, 12, 19, 7, 15, 3, 15).L(15.5f, 9, 21, 15).L(21, 9, 15.5f, 15),
            ["question"] = S().A(12, 8.5f, 4, 180f, 450f).L(12, 12.5f, 12, 15).D(12, 19, 1.3f),
            ["star"] = S().P(star.ToArray()),
            ["trophy"] = S().P(7, 4, 17, 4, 16, 11, 12, 14, 8, 11).A(7, 7.5f, 3, 90f, 270f).A(17, 7.5f, 3, -90f, 90f).L(12, 14, 12, 19).L(8, 20, 16, 20),
            ["bubbles"] = S().C(9, 14, 5).C(17, 7.5f, 3).C(18, 17, 2),
            ["clover"] = S().C(12, 7.5f, 3.5f).C(16.5f, 12, 3.5f).C(7.5f, 12, 3.5f).C(12, 16.5f, 3.5f).L(13.5f, 18.5f, 16, 22),
            ["crown"] = S().P(3, 18, 4, 7, 9, 12, 12, 5, 15, 12, 20, 7, 21, 18).L(3, 21, 21, 21),
            ["duck"] = S().C(15, 8, 4).P(19, 7.5f, 22.5f, 8.5f, 19, 9.5f).P(4, 12, 10, 14, 13, 12.5f, 20, 13, 19, 18, 14, 21, 8, 21, 4, 17).D(16, 7, 1f),
            ["fire"] = S().P(12, 2, 17, 9, 18.5f, 14, 15, 21, 9, 21, 5.5f, 14, 8, 8, 10, 12),
            ["money_bag"] = S().C(12, 15, 6.5f).L(9, 9, 10, 5, 14, 5, 15, 9).L(12, 12, 12, 18),
            ["pirate_flag"] = S().L(5, 3, 5, 22).R(5, 4, 14, 9).L(10, 6.5f, 14, 10.5f).L(14, 6.5f, 10, 10.5f),
            ["point_up"] = S().L(10, 12, 10, 3, 13, 3, 13, 11).L(13, 11, 18, 12, 17, 21, 9, 21, 6, 15, 10, 13),
            ["robot"] = S().R(5, 7, 14, 12).D(9.5f, 12, 1.4f).D(14.5f, 12, 1.4f).L(12, 3, 12, 7).D(12, 3, 1.4f).L(9, 16, 15, 16).L(3, 11, 3, 15).L(21, 11, 21, 15),
            ["shower"] = S().L(5, 22, 5, 6, 8, 3, 13, 3, 13, 7).L(9, 7, 17, 7).L(10, 11, 9, 14).L(13, 11, 13, 14).L(16, 11, 17, 14),
            ["sparkles"] = S().P(11, 3, 13, 10, 20, 12, 13, 14, 11, 21, 9, 14, 2, 12, 9, 10).L(19, 2, 19, 6).L(17, 4, 21, 4),
            ["splash"] = S().P(12, 3, 16.5f, 10, 16.5f, 14, 12, 17.5f, 7.5f, 14, 7.5f, 10).L(3, 21, 7, 18.5f).L(21, 21, 17, 18.5f),
            ["sponge"] = S().R(3, 7, 18, 11).C(8, 11, 1.3f).C(13, 14.5f, 1.3f).C(16.5f, 10.5f, 1.3f),
            ["sunglasses"] = S().L(2, 9, 22, 9).P(3, 9, 10.5f, 9, 9.5f, 15, 4, 15).P(13.5f, 9, 21, 9, 20, 15, 14.5f, 15),
            ["zap"] = S().P(13, 2, 5, 13, 11, 13, 10, 22, 19, 10, 13, 10),
        };
    }

    [MenuItem("Duck Wash/Generate Line Icons")]
    public static void Generate()
    {
        foreach (var pair in Icons()) Write(pair.Key, pair.Value);
        AssetDatabase.SaveAssets();
        Debug.Log("LineIconGenerator: icons written.");
    }

    static void Write(string name, Shape shape)
    {
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        float scale = Size / Grid, half = Stroke * 0.5f * scale;
        for (int py = 0; py < Size; py++)
            for (int px = 0; px < Size; px++)
            {
                // Texture rows go up; the grid's y goes down.
                var p = new Vector2((px + 0.5f) / scale, (Size - py - 0.5f) / scale);
                float alpha = 0f;
                float d = Distance(shape, p) * scale;
                alpha = Mathf.Max(alpha, Mathf.Clamp01(half - d + 0.5f));
                foreach (Vector3 dot in shape.dots)
                    alpha = Mathf.Max(alpha, Mathf.Clamp01((dot.z - Vector2.Distance(p, dot)) * scale + 0.5f));
                tex.SetPixel(px, py, new Color(1f, 1f, 1f, alpha));
            }
        tex.Apply();
        string path = Dir + name + ".png";
        bool existed = File.Exists(path);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        if (existed) return;
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    static float Distance(Shape shape, Vector2 p)
    {
        float best = float.MaxValue;
        foreach (Vector2[] line in shape.lines)
            for (int i = 0; i + 1 < line.Length; i++)
                best = Mathf.Min(best, SegmentDistance(p, line[i], line[i + 1]));
        for (int i = 0; i < shape.arcs.Count; i++)
        {
            Vector4 arc = shape.arcs[i];
            var centre = new Vector2(arc.x, arc.y);
            float a0 = arc.w, a1 = shape.arcEnds[i];
            Vector2 offset = p - centre;
            float angle = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;
            bool inside = a1 - a0 >= 360f;
            for (float k = -720f; !inside && k <= 720f; k += 360f)
                inside = angle + k >= a0 && angle + k <= a1;
            if (inside) best = Mathf.Min(best, Mathf.Abs(offset.magnitude - arc.z));
            else
            {
                best = Mathf.Min(best, Vector2.Distance(p, centre + arc.z * Direction(a0)));
                best = Mathf.Min(best, Vector2.Distance(p, centre + arc.z * Direction(a1)));
            }
        }
        return best;
    }

    static Vector2 Direction(float degrees) => new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));

    static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
        return Vector2.Distance(p, a + t * ab);
    }
}
