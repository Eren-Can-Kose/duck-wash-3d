using System.IO;
using DuckWash.Cleaning;
using DuckWash.Gameplay;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Generates store-ready visual identity assets and configures PlayerSettings:
/// - Crisp 128x128 white gear UI icon (Assets/UI/Icons/settings.png)
/// - High-resolution 1024x1024 3D studio App Icon featuring the real Rubber Duck in pastel bubbles (Assets/UI/AppIcon.png)
/// - Locks portrait orientation, sets company name, version 1.0.0, and assigns AppIcon to Default/Android/iOS.
/// </summary>
public static class AppIconGenerator
{
    const string SettingsIconPath = "Assets/UI/Icons/settings.png";
    const string AppIconPath = "Assets/UI/AppIcon.png";

    [MenuItem("Duck Wash/Generate App Icon & Store Settings")]
    public static void GenerateAll()
    {
        GenerateSettingsIcon();
        GenerateAppIcon();
        ConfigureStoreSettings();
    }

    public static void GenerateSettingsIcon()
    {
        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = (size - 1) * 0.5f;

        static float SStep(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - c) / (size * 0.5f);
                float dy = (y - c) / (size * 0.5f);
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Atan2(dy, dx);

                // 8 crisp rounded gear teeth + smooth inner ring
                float tooth = 0.5f + 0.5f * Mathf.Cos(a * 8f);
                float outerR = 0.65f + 0.21f * SStep(0.32f, 0.68f, tooth);
                float innerR = 0.31f;

                float outerEdge = 1f - SStep(outerR - 0.028f, outerR + 0.028f, r);
                float innerHole = SStep(innerR - 0.028f, innerR + 0.028f, r);
                float alpha = Mathf.Clamp01(outerEdge * innerHole);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();

        Directory.CreateDirectory(Path.GetDirectoryName(SettingsIconPath));
        File.WriteAllBytes(SettingsIconPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(SettingsIconPath, ImportAssetOptions.ForceUpdate);
        var imp = AssetImporter.GetAtPath(SettingsIconPath) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }
    }

    public static void GenerateAppIcon()
    {
        const int size = 1024;
        var station = Object.FindAnyObjectByType<WashStation>();
        if (station == null)
        {
            Debug.LogWarning("AppIconGenerator: WashStation not found in scene.");
            return;
        }
        var prefab = new SerializedObject(station).FindProperty("duckPrefab").objectReferenceValue as CleanableSurface;
        if (prefab == null)
        {
            Debug.LogWarning("AppIconGenerator: duckPrefab missing.");
            return;
        }

        // Studio stage far from active scene
        const int StudioLayer = 31;
        Vector3 origin = new Vector3(0f, -120f, 0f);
        var stage = new GameObject("AppIconStage");
        stage.transform.position = origin;

        var camGo = new GameObject("IconCam");
        camGo.transform.SetParent(stage.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 0.42f, -2.35f);
        camGo.transform.LookAt(origin + new Vector3(0f, 0.12f, 0f));
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.95f, 0.44f, 0.64f, 1f); // Lush berry-pink ceramic base
        cam.fieldOfView = 30f;
        cam.cullingMask = 1 << StudioLayer;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 20f;

        // Soft studio key + warm rim light
        var lightGo = new GameObject("KeyLight");
        lightGo.transform.SetParent(stage.transform, false);
        lightGo.transform.rotation = Quaternion.Euler(36f, -32f, 0f);
        var l = lightGo.AddComponent<Light>();
        l.type = LightType.Directional;
        l.intensity = 1.65f;
        l.color = new Color(1f, 0.97f, 0.94f);
        l.cullingMask = 1 << StudioLayer;

        // Soft fill light for bright glossy porcelain look
        var fillGo = new GameObject("FillLight");
        fillGo.transform.SetParent(stage.transform, false);
        fillGo.transform.rotation = Quaternion.Euler(18f, 140f, 0f);
        var fill = fillGo.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.85f;
        fill.color = new Color(0.95f, 0.90f, 1f);
        fill.cullingMask = 1 << StudioLayer;

        // Aqua bubble bath disc underneath the duck
        var bathDisc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(bathDisc.GetComponent<Collider>());
        bathDisc.transform.SetParent(stage.transform, false);
        bathDisc.transform.localPosition = new Vector3(0f, -0.34f, 0.1f);
        bathDisc.transform.localScale = new Vector3(2.8f, 0.08f, 2.8f);
        var aquaMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        aquaMat.SetColor("_BaseColor", new Color(0.45f, 0.85f, 0.94f));
        aquaMat.SetFloat("_Smoothness", 0.9f);
        bathDisc.GetComponent<MeshRenderer>().sharedMaterial = aquaMat;
        SetLayerRecursive(bathDisc, StudioLayer);

        // Sparkling glossy soap bubbles framing the duck
        var bubbleMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        bubbleMat.SetColor("_BaseColor", new Color(0.99f, 0.99f, 1f));
        bubbleMat.SetFloat("_Smoothness", 0.96f);
        Vector4[] bubbles =
        {
            new Vector4(-0.56f, -0.18f, -0.35f, 0.24f),
            new Vector4(-0.68f, 0.08f, -0.10f, 0.16f),
            new Vector4(0.56f, -0.16f, -0.25f, 0.22f),
            new Vector4(0.62f, 0.40f, 0.10f, 0.14f),
            new Vector4(-0.48f, 0.54f, 0.05f, 0.13f),
            new Vector4(0.32f, -0.26f, -0.42f, 0.18f),
            new Vector4(-0.24f, -0.28f, -0.45f, 0.16f),
        };
        foreach (Vector4 b in bubbles)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(s.GetComponent<Collider>());
            s.transform.SetParent(stage.transform, false);
            s.transform.localPosition = new Vector3(b.x, b.y, b.z);
            s.transform.localScale = Vector3.one * b.w;
            s.GetComponent<MeshRenderer>().sharedMaterial = bubbleMat;
            SetLayerRecursive(s, StudioLayer);
        }

        // Instantiate clean glossy classic yellow duck facing camera in flattering 3/4 pose!
        CleanableSurface duck = Object.Instantiate(prefab, stage.transform);
        duck.transform.localPosition = new Vector3(0.02f, -0.02f, 0f);
        duck.transform.localRotation = Quaternion.Euler(4f, -32f, 0f);
        duck.transform.localScale = Vector3.one * 0.94f;
        var bodyRenderer = duck.GetComponent<MeshRenderer>();
        if (bodyRenderer != null)
        {
            var block = new MaterialPropertyBlock();
            bodyRenderer.GetPropertyBlock(block);
            block.SetTexture(Shader.PropertyToID("_MaskTex"), Texture2D.whiteTexture);
            bodyRenderer.SetPropertyBlock(block);
            DuckType classic = null;
            foreach (DuckType t in station.Types) { classic = t; break; }
            if (classic != null)
                WashStation.ApplyLook(bodyRenderer, classic);
        }
        SetLayerRecursive(duck.gameObject, StudioLayer);
        Material cleanMat = null;

        var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);

        // Subtle warm pastel radial vignette so the icon pops beautifully on iOS & Android home screens
        Color[] px = tex.GetPixels();
        for (int y = 0; y < size; y++)
        {
            float ny = (y / (float)(size - 1)) * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                float d = Mathf.Clamp01((nx * nx + ny * ny) * 0.45f);
                int idx = y * size + x;
                Color col = px[idx];
                // Gentle bright top sheen + warm berry corners
                col = Color.Lerp(col, new Color(0.86f, 0.25f, 0.50f, 1f), d * 0.28f);
                col.a = 1f;
                px[idx] = col;
            }
        }
        tex.SetPixels(px);
        tex.Apply();

        RenderTexture.active = prev;
        cam.targetTexture = null;
        rt.Release();
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(stage);
        Object.DestroyImmediate(aquaMat);
        Object.DestroyImmediate(bubbleMat);
        if (cleanMat != null) Object.DestroyImmediate(cleanMat);

        Directory.CreateDirectory(Path.GetDirectoryName(AppIconPath));
        File.WriteAllBytes(AppIconPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(AppIconPath, ImportAssetOptions.ForceUpdate);
        var imp = AssetImporter.GetAtPath(AppIconPath) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Default;
            imp.maxTextureSize = 1024;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = false;
            imp.SaveAndReimport();
        }
        Debug.Log("AppIconGenerator: Rendered 1024x1024 AppIcon.png.");
    }

    public static void ConfigureStoreSettings()
    {
        PlayerSettings.companyName = "DuckWash Studio";
        PlayerSettings.productName = "Duck Wash 3D";
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.duckwashstudio.duckwash3d");
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.duckwashstudio.duckwash3d");
        PlayerSettings.Android.bundleVersionCode = 1;
        PlayerSettings.iOS.buildNumber = "1";
        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = "Keystore/DuckWashRelease.keystore";
        PlayerSettings.Android.keyaliasName = "duckwash";
        EditorUserBuildSettings.buildAppBundle = true;

        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconPath);
        if (icon != null)
        {
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            PlayerSettings.SetIcons(NamedBuildTarget.Android, new[] { icon }, IconKind.Any);
            PlayerSettings.SetIcons(NamedBuildTarget.iOS, new[] { icon }, IconKind.Any);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("AppIconGenerator: Store PlayerSettings, Bundle ID, Keystore & App Icons configured.");
    }

    static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform c in go.transform) SetLayerRecursive(c.gameObject, layer);
    }
}
