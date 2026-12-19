using System.IO;
using DuckWash.Cleaning;
using DuckWash.Gameplay;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Duck Wash/Generate Toy Portraits: renders crisp 256×256 transparent 3D isometric studio portraits of every
/// DuckType (using its actual Blender toy mesh or rubber duck) into Assets/UI/Portraits/{id}.png so the Collection
/// panel displays real toy artwork instead of a single placeholder duck icon.
/// </summary>
public static class ToyPortraitGenerator
{
    const string PortraitDir = "Assets/UI/Portraits";
    const int Size = 256;
    const int StudioLayer = 31;
    static readonly Vector3 StudioOrigin = new Vector3(0f, -250f, 0f);
    static readonly int MaskTexId = Shader.PropertyToID("_MaskTex");

    [MenuItem("Duck Wash/Generate Toy Portraits")]
    public static void Generate()
    {
        Directory.CreateDirectory(PortraitDir);
        var station = Object.FindAnyObjectByType<WashStation>();
        if (station == null)
        {
            Debug.LogError("ToyPortraitGenerator: no WashStation in the active scene.");
            return;
        }
        var stationSo = new SerializedObject(station);
        var duckPrefab = stationSo.FindProperty("duckPrefab").objectReferenceValue as CleanableSurface;
        if (duckPrefab == null)
        {
            Debug.LogError("ToyPortraitGenerator: WashStation has no duckPrefab.");
            return;
        }

        // Clean white mask for normal/rare/secret toys; mottled muddy mask for Boss so Boss looks distinct from Classic Duck
        var bossMask = new Texture2D(16, 16, TextureFormat.R8, false, true);
        var pixels = new byte[16 * 16];
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                pixels[y * 16 + x] = (byte)(y > 10 ? 220 : ((x + y) % 3 == 0 ? 110 : 40));
        bossMask.SetPixelData(pixels, 0);
        bossMask.Apply(false);

        var studioRoot = new GameObject("__PortraitStudio");
        studioRoot.transform.position = StudioOrigin;
        var camGo = new GameObject("Cam");
        camGo.transform.SetParent(studioRoot.transform, false);
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        cam.cullingMask = 1 << StudioLayer;
        cam.fieldOfView = 30f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 50f;
        cam.allowHDR = false;
        cam.allowMSAA = true;

        var keyGo = new GameObject("KeyLight");
        keyGo.transform.SetParent(studioRoot.transform, false);
        keyGo.transform.rotation = Quaternion.Euler(35f, -35f, 0f);
        var key = keyGo.AddComponent<Light>();
        key.type = LightType.Directional;
        key.color = new Color(1f, 0.97f, 0.93f);
        key.intensity = 1.35f;
        key.cullingMask = 1 << StudioLayer;

        var fillGo = new GameObject("FillLight");
        fillGo.transform.SetParent(studioRoot.transform, false);
        fillGo.transform.rotation = Quaternion.Euler(15f, 135f, 0f);
        var fill = fillGo.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.color = new Color(0.95f, 0.85f, 1f);
        fill.intensity = 0.65f;
        fill.cullingMask = 1 << StudioLayer;

        var rt = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);

        try
        {
            foreach (DuckType type in station.Types)
            {
                if (type == null) continue;
                RenderPortrait(type, duckPrefab, studioRoot.transform, cam, rt, tex, bossMask);
            }
        }
        finally
        {
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(bossMask);
            Object.DestroyImmediate(studioRoot);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("ToyPortraitGenerator: 3D studio portraits generated.");
    }

    static void RenderPortrait(DuckType type, CleanableSurface duckPrefab, Transform root, Camera cam,
        RenderTexture rt, Texture2D tex, Texture2D bossMask)
    {
        CleanableSurface source = type.Model != null ? type.Model : duckPrefab;
        var instance = new GameObject("Subject_" + type.Id);
        instance.transform.SetParent(root, false);
        instance.transform.localPosition = Vector3.zero;
        // Flattering 3/4 view facing camera
        instance.transform.localRotation = Quaternion.Euler(0f, -28f, 0f);

        instance.AddComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
        var bodyRenderer = instance.AddComponent<MeshRenderer>();
        bodyRenderer.sharedMaterial = source.GetComponent<MeshRenderer>().sharedMaterial;

        var block = new MaterialPropertyBlock();
        bodyRenderer.GetPropertyBlock(block);
        block.SetTexture(MaskTexId, type.IsBoss ? (Texture)bossMask : Texture2D.whiteTexture);
        bodyRenderer.SetPropertyBlock(block);
        WashStation.ApplyLook(bodyRenderer, type);

        foreach (Transform detail in source.transform)
        {
            var df = detail.GetComponent<MeshFilter>();
            if (df == null || df.sharedMesh == null) continue;
            var copy = new GameObject(detail.name);
            copy.transform.SetParent(instance.transform, false);
            copy.transform.localPosition = detail.localPosition;
            copy.transform.localRotation = detail.localRotation;
            copy.transform.localScale = detail.localScale;
            copy.AddComponent<MeshFilter>().sharedMesh = df.sharedMesh;
            copy.AddComponent<MeshRenderer>().sharedMaterial = detail.GetComponent<MeshRenderer>().sharedMaterial;
        }

        SetLayerRecursive(instance, StudioLayer);

        // Compute tight bounding sphere to frame every toy uniformly
        var renderers = instance.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);

        float radius = bounds.extents.magnitude;
        float dist = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 0.92f;
        Vector3 dir = Quaternion.Euler(14f, 0f, 0f) * Vector3.back;
        cam.transform.position = bounds.center + dir * dist;
        cam.transform.LookAt(bounds.center);

        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
        tex.Apply();

        string path = $"{PortraitDir}/{type.Id}.png";
        bool existed = File.Exists(path);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(instance);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        if (!existed)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }

    static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform) SetLayerRecursive(child.gameObject, layer);
    }
}
