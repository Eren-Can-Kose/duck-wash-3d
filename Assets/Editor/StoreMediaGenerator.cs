using System.IO;
using DuckWash.Cleaning;
using DuckWash.Gameplay;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;

/// <summary>
/// Generates Google Play & App Store marketing assets directly from the real 3D game engine:
/// - 1024x500 Google Play Feature Graphic (Marketing/FeatureGraphic_1024x500.png)
/// - Live 30 FPS 720x1280 H.264 MP4 Trailer Video with mixed BGM & SFX audio (Marketing/DuckWash3D_Trailer.mp4)
/// </summary>
public static class StoreMediaGenerator
{
    public const string MarketingDir = "Marketing";

    public static void GenerateFeatureGraphic()
    {
        const int W = 1024, H = 500;
        const int StudioLayer = 31;
        Directory.CreateDirectory(MarketingDir);

        var station = Object.FindAnyObjectByType<WashStation>();
        if (station == null) return;
        var prefab = new SerializedObject(station).FindProperty("duckPrefab").objectReferenceValue as CleanableSurface;
        if (prefab == null) return;

        Vector3 origin = new Vector3(0f, -150f, 0f);
        var stage = new GameObject("FeatureGraphicStage");
        stage.transform.position = origin;

        var camGo = new GameObject("FgCam");
        camGo.transform.SetParent(stage.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 0.55f, -3.55f);
        camGo.transform.LookAt(origin + new Vector3(0f, 0.08f, 0f));
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.92f, 0.34f, 0.56f, 1f);
        cam.fieldOfView = 28f;
        cam.cullingMask = 1 << StudioLayer;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 25f;

        var keyGo = new GameObject("Key");
        keyGo.transform.SetParent(stage.transform, false);
        keyGo.transform.rotation = Quaternion.Euler(34f, -28f, 0f);
        var key = keyGo.AddComponent<Light>();
        key.type = LightType.Directional;
        key.intensity = 1.6f;
        key.color = new Color(1f, 0.97f, 0.93f);
        key.cullingMask = 1 << StudioLayer;

        var fillGo = new GameObject("Fill");
        fillGo.transform.SetParent(stage.transform, false);
        fillGo.transform.rotation = Quaternion.Euler(15f, 145f, 0f);
        var fill = fillGo.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.85f;
        fill.color = new Color(0.88f, 0.95f, 1f);
        fill.cullingMask = 1 << StudioLayer;

        // Sparkling aqua water slab
        var waterMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        waterMat.SetColor("_BaseColor", new Color(0.38f, 0.84f, 0.94f));
        waterMat.SetFloat("_Smoothness", 0.92f);
        var water = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(water.GetComponent<Collider>());
        water.transform.SetParent(stage.transform, false);
        water.transform.localPosition = new Vector3(0f, -0.45f, 0.3f);
        water.transform.localScale = new Vector3(8f, 0.35f, 4f);
        water.GetComponent<MeshRenderer>().sharedMaterial = waterMat;
        SetLayer(water, StudioLayer);

        // Hero sparkling clean classic duck center + rare toys flanking left & right!
        DuckType[] picks = new DuckType[3];
        int idx = 0;
        foreach (DuckType t in station.Types)
        {
            if (idx < 3 && t != null) picks[idx++] = t;
        }
        Vector3[] positions = { new Vector3(0f, -0.02f, -0.25f), new Vector3(-1.35f, -0.08f, 0.18f), new Vector3(1.38f, -0.06f, 0.16f) };
        float[] yaws = { -22f, -40f, 34f };
        float[] scales = { 0.92f, 0.72f, 0.72f };

        for (int i = 0; i < 3; i++)
        {
            DuckType dt = picks[i];
            CleanableSurface src = dt != null && dt.Model != null ? dt.Model : prefab;
            CleanableSurface inst = Object.Instantiate(src, stage.transform);
            inst.transform.localPosition = positions[i];
            inst.transform.localRotation = Quaternion.Euler(4f, yaws[i], 0f);
            inst.transform.localScale = Vector3.one * scales[i];
            var mr = inst.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                var block = new MaterialPropertyBlock();
                mr.GetPropertyBlock(block);
                block.SetTexture(Shader.PropertyToID("_MaskTex"), Texture2D.whiteTexture);
                mr.SetPropertyBlock(block);
                if (dt != null) WashStation.ApplyLook(mr, dt);
            }
            SetLayer(inst.gameObject, StudioLayer);
        }

        // Glossy floating soap bubbles
        var bubbleMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        bubbleMat.SetColor("_BaseColor", new Color(0.99f, 0.99f, 1f));
        bubbleMat.SetFloat("_Smoothness", 0.96f);
        Vector4[] bubbles =
        {
            new Vector4(-1.95f, 0.42f, -0.1f, 0.24f), new Vector4(-0.82f, 0.56f, 0.1f, 0.18f),
            new Vector4(0.84f, 0.62f, 0.0f, 0.20f), new Vector4(2.05f, 0.36f, -0.15f, 0.26f),
            new Vector4(-0.55f, -0.24f, -0.65f, 0.17f), new Vector4(0.58f, -0.25f, -0.60f, 0.19f),
            new Vector4(-1.55f, -0.26f, -0.35f, 0.16f), new Vector4(1.60f, -0.24f, -0.30f, 0.16f),
        };
        foreach (Vector4 b in bubbles)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(s.GetComponent<Collider>());
            s.transform.SetParent(stage.transform, false);
            s.transform.localPosition = new Vector3(b.x, b.y, b.z);
            s.transform.localScale = Vector3.one * b.w;
            s.GetComponent<MeshRenderer>().sharedMaterial = bubbleMat;
            SetLayer(s, StudioLayer);
        }

        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);

        // Warm pastel radial gradient glow
        Color[] px = tex.GetPixels();
        for (int y = 0; y < H; y++)
        {
            float ny = (y / (float)(H - 1)) * 2f - 1f;
            for (int x = 0; x < W; x++)
            {
                float nx = (x / (float)(W - 1)) * 2f - 1f;
                float d = Mathf.Clamp01((nx * nx * 0.4f + ny * ny * 0.6f) * 0.55f);
                int k = y * W + x;
                Color c = Color.Lerp(px[k], new Color(0.76f, 0.18f, 0.44f, 1f), d * 0.30f);
                c.a = 1f;
                px[k] = c;
            }
        }
        tex.SetPixels(px);
        tex.Apply();

        RenderTexture.active = prev;
        cam.targetTexture = null;
        rt.Release();
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(stage);
        Object.DestroyImmediate(waterMat);
        Object.DestroyImmediate(bubbleMat);

        string outPath = Path.Combine(MarketingDir, "FeatureGraphic_1024x500.png");
        File.WriteAllBytes(outPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Debug.Log("StoreMediaGenerator: Saved " + outPath);
    }

    /// <summary>
    /// Encodes a real 12-second 30 FPS 720x1280 H.264 MP4 trailer with mixed BGM + SFX audio
    /// from captured PNG frame files in <paramref name="framesDir"/>.
    /// </summary>
    public static string EncodeTrailerFromFrames(string framesDir, string outMp4Path, int width, int height, int fps)
    {
        string[] files = Directory.GetFiles(framesDir, "frame_*.png");
        System.Array.Sort(files);
        if (files.Length == 0) return "No frames found!";

        Directory.CreateDirectory(Path.GetDirectoryName(outMp4Path));
        if (File.Exists(outMp4Path)) File.Delete(outMp4Path);

        const uint sampleRate = 44100;
        const ushort channels = 1;
        float durationSec = files.Length / (float)fps;

        // Mix warm BGM loop + splash + scrub + squeak + complete chime into a crisp trailer soundtrack!
        int totalSamples = Mathf.CeilToInt(durationSec * sampleRate);
        float[] mix = new float[totalSamples];
        MixLoop(mix, "Assets/Audio/bgm_bathroom.wav", 0.52f);
        MixClipAt(mix, "Assets/Audio/splash.wav", 2.7f, 0.75f, sampleRate);
        MixClipRange(mix, "Assets/Audio/scrub_sponge.wav", 3.5f, 7.8f, 0.48f, sampleRate);
        MixClipAt(mix, "Assets/Audio/progress_chime.wav", 5.0f, 0.60f, sampleRate);
        MixClipAt(mix, "Assets/Audio/progress_chime.wav", 6.5f, 0.65f, sampleRate);
        MixClipAt(mix, "Assets/Audio/squeak.wav", 8.0f, 0.85f, sampleRate);
        MixClipAt(mix, "Assets/Audio/complete_chime.wav", 8.05f, 0.85f, sampleRate);
        MixClipAt(mix, "Assets/Audio/perfect_wash.wav", 8.25f, 0.72f, sampleRate);
        MixClipAt(mix, "Assets/Audio/splash.wav", 9.35f, 0.72f, sampleRate);

        // Smooth 0.4s fade-in and 0.6s fade-out + soft limiter
        int fadeIn = (int)(0.4f * sampleRate);
        int fadeOut = (int)(0.6f * sampleRate);
        for (int i = 0; i < totalSamples; i++)
        {
            float env = 1f;
            if (i < fadeIn) env = i / (float)fadeIn;
            else if (i > totalSamples - fadeOut) env = (totalSamples - i) / (float)fadeOut;
            mix[i] = Mathf.Clamp(mix[i] * env, -0.95f, 0.95f);
        }

        var videoAttr = new VideoTrackAttributes
        {
            frameRate = new MediaRational(fps),
            width = (uint)width,
            height = (uint)height,
            includeAlpha = false,
            bitRateMode = VideoBitrateMode.High,
        };
        var audioAttr = new AudioTrackAttributes
        {
            sampleRate = new MediaRational((int)sampleRate),
            channelCount = channels,
            language = "en",
        };

        var frameTex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        try
        {
            using (var encoder = new MediaEncoder(outMp4Path, videoAttr, audioAttr))
            {
                for (int i = 0; i < files.Length; i++)
                {
                    frameTex.LoadImage(File.ReadAllBytes(files[i]));
                    encoder.AddFrame(frameTex);
                }
                using (var audioBuf = new NativeArray<float>(mix, Allocator.Temp))
                {
                    encoder.AddSamples(0, audioBuf);
                }
            }
        }
        finally
        {
            Object.DestroyImmediate(frameTex);
        }

        long bytes = new FileInfo(outMp4Path).Length;
        return $"Encoded {outMp4Path}: {files.Length} frames ({durationSec.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}s @ {fps}fps, {width}x{height}), {bytes / 1024} KB";
    }

    static float[] ReadClip(string assetPath)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
        if (clip == null) return null;
        var data = new float[clip.samples * clip.channels];
        clip.GetData(data, 0);
        if (clip.channels == 1) return data;
        var mono = new float[clip.samples];
        for (int i = 0; i < clip.samples; i++) mono[i] = data[i * clip.channels];
        return mono;
    }

    static void MixLoop(float[] dst, string assetPath, float vol)
    {
        float[] src = ReadClip(assetPath);
        if (src == null || src.Length == 0) return;
        for (int i = 0; i < dst.Length; i++) dst[i] += src[i % src.Length] * vol;
    }

    static void MixClipAt(float[] dst, string assetPath, float startSec, float vol, uint sr)
    {
        float[] src = ReadClip(assetPath);
        if (src == null) return;
        int start = (int)(startSec * sr);
        for (int i = 0; i < src.Length && start + i < dst.Length; i++)
            dst[start + i] += src[i] * vol;
    }

    static void MixClipRange(float[] dst, string assetPath, float startSec, float endSec, float vol, uint sr)
    {
        float[] src = ReadClip(assetPath);
        if (src == null || src.Length == 0) return;
        int s = (int)(startSec * sr);
        int e = Mathf.Min(dst.Length, (int)(endSec * sr));
        for (int i = s; i < e; i++) dst[i] += src[(i - s) % src.Length] * vol;
    }

    static void SetLayer(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform c in go.transform) SetLayer(c.gameObject, layer);
    }

    // ───────────────────────────── Live Play Mode 12s Trailer Recorder ─────────────────────────────

    public static bool TrailerDone { get; private set; }
    public static string TrailerResult { get; private set; }

    public static void StartTrailerRecording()
    {
        TrailerDone = false;
        TrailerResult = "Recording...";
        var go = new GameObject("__TrailerRecorder") { hideFlags = HideFlags.DontSave };
        go.AddComponent<TrailerRecorderBehaviour>();
    }

    class TrailerRecorderBehaviour : MonoBehaviour
    {
        const int Width = 720, Height = 1280, Fps = 30, TotalFrames = 360; // 12.0s @ 30fps

        RenderTexture captureRt;
        Texture2D readTex;
        int frame;

        DuckWash.Factory.AreaView areas;
        DuckWash.Gameplay.WashStation station;
        Transform fb;
        ParticleSystem foam, bubbles, spray, mud, sparkle, ring;

        System.Collections.IEnumerator Start()
        {
            const uint sampleRate = 44100;
            const int samplesPerFrame = (int)(sampleRate / Fps); // 1470 samples/frame @ 30fps
            string outMp4 = Path.Combine(MarketingDir, "DuckWash3D_Trailer.mp4");
            Directory.CreateDirectory(MarketingDir);
            if (File.Exists(outMp4)) File.Delete(outMp4);

            // Switch to English & close any modals
            DuckWash.UI.Loc.SetLanguage("en");
            foreach (var m in Object.FindObjectsByType<DuckWash.UI.ModalPanel>()) if (m.IsOpen) m.Close();
            var market = GameObject.Find("MarketPanel");
            if (market != null) market.SetActive(false);

            areas = Object.FindAnyObjectByType<DuckWash.Factory.AreaView>();
            station = Object.FindAnyObjectByType<DuckWash.Gameplay.WashStation>();
            fb = GameObject.Find("Feedback")?.transform;
            if (fb != null)
            {
                foam = fb.Find("Foam")?.GetComponent<ParticleSystem>();
                bubbles = fb.Find("SoapBubbles")?.GetComponent<ParticleSystem>();
                spray = fb.Find("WaterSpray")?.GetComponent<ParticleSystem>();
                mud = fb.Find("MudFlakes")?.GetComponent<ParticleSystem>();
                sparkle = fb.Find("Sparkle")?.GetComponent<ParticleSystem>();
                ring = fb.Find("CompleteRing")?.GetComponent<ParticleSystem>();
            }

            if (areas != null && areas.Current != DuckWash.Factory.Area.Overview)
                areas.Back();

            // Pre-mix synchronized 12.0s soundtrack (warm marimba BGM + splash + scrub + chimes + squeak)
            int totalSamples = TotalFrames * samplesPerFrame;
            float[] mix = new float[totalSamples];
            MixLoop(mix, "Assets/Audio/bgm_bathroom.wav", 0.52f);
            MixClipAt(mix, "Assets/Audio/splash.wav", 2.7f, 0.75f, sampleRate);
            MixClipRange(mix, "Assets/Audio/scrub_sponge.wav", 3.5f, 7.8f, 0.48f, sampleRate);
            MixClipAt(mix, "Assets/Audio/progress_chime.wav", 5.0f, 0.60f, sampleRate);
            MixClipAt(mix, "Assets/Audio/progress_chime.wav", 6.5f, 0.65f, sampleRate);
            MixClipAt(mix, "Assets/Audio/squeak.wav", 8.0f, 0.85f, sampleRate);
            MixClipAt(mix, "Assets/Audio/complete_chime.wav", 8.05f, 0.85f, sampleRate);
            MixClipAt(mix, "Assets/Audio/perfect_wash.wav", 8.25f, 0.72f, sampleRate);
            MixClipAt(mix, "Assets/Audio/splash.wav", 9.35f, 0.72f, sampleRate);
            int fadeIn = (int)(0.4f * sampleRate), fadeOut = (int)(0.6f * sampleRate);
            for (int i = 0; i < totalSamples; i++)
            {
                float env = i < fadeIn ? i / (float)fadeIn : i > totalSamples - fadeOut ? (totalSamples - i) / (float)fadeOut : 1f;
                mix[i] = Mathf.Clamp(mix[i] * env, -0.95f, 0.95f);
            }

            yield return null;
            yield return null;

            captureRt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            captureRt.Create();
            readTex = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            Camera cam = Camera.main;
            Time.captureFramerate = Fps;

            var videoAttr = new VideoTrackAttributes
            {
                frameRate = new MediaRational(Fps),
                width = Width,
                height = Height,
                includeAlpha = false,
                bitRateMode = VideoBitrateMode.High,
            };
            var audioAttr = new AudioTrackAttributes
            {
                sampleRate = new MediaRational((int)sampleRate),
                channelCount = 1,
                language = "en",
            };

            var chunkArr = new float[samplesPerFrame];
            using (var encoder = new MediaEncoder(outMp4, videoAttr, audioAttr))
            {
                for (frame = 0; frame < TotalFrames; frame++)
                {
                    float sec = frame / (float)Fps;
                    RunChoreography(frame, sec);

                    yield return new WaitForEndOfFrame();

                    RenderTexture prevTarget = cam.targetTexture;
                    RenderTexture prevActive = RenderTexture.active;
                    bool prevMsaa = cam.allowMSAA;
                    cam.allowMSAA = false;
                    cam.targetTexture = captureRt;
                    cam.Render();
                    RenderTexture.active = captureRt;
                    readTex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                    readTex.Apply(false, false);
                    cam.targetTexture = prevTarget;
                    cam.allowMSAA = prevMsaa;
                    RenderTexture.active = prevActive;

                    // Stream video frame + synchronized 1/30s audio slice interleaved into Media Foundation!
                    encoder.AddFrame(readTex);
                    System.Array.Copy(mix, frame * samplesPerFrame, chunkArr, 0, samplesPerFrame);
                    using (var audioBuf = new NativeArray<float>(chunkArr, Allocator.Temp))
                        encoder.AddSamples(0, audioBuf);
                }
            }

            Time.captureFramerate = 0;
            captureRt.Release();
            Object.Destroy(captureRt);
            Object.Destroy(readTex);

            long bytes = new FileInfo(outMp4).Length;
            TrailerResult = $"Encoded {outMp4}: {TotalFrames} frames (12.0s @ {Fps}fps, {Width}x{Height}), {bytes / 1024} KB";
            TrailerDone = true;
            Debug.Log("[Trailer] " + TrailerResult);
            Destroy(gameObject);
        }

        void RunChoreography(int f, float sec)
        {
            // Keep any stray modal closed during trailer
            if (f % 15 == 0)
                foreach (var m in Object.FindObjectsByType<DuckWash.UI.ModalPanel>()) if (m.IsOpen) m.Close();

            // 1.5s: Zoom smoothly from Luxury Spa Overview into the Bathtub
            if (f == 45 && areas != null)
                areas.ZoomTo(DuckWash.Factory.Area.Hand);

            // 2.2s: Drop a fresh muddy Classic Duck into the bathwater!
            if (f == 66 && station != null && station.CurrentDuck == null)
                station.RequestDuck();

            // 3.5s .. 7.9s (frames 105..237): Live animated ASMR scrubbing strokes + layered VFX!
            if (f >= 105 && f <= 237 && station != null && station.CurrentDuck != null && !station.CurrentDuck.IsComplete)
            {
                var duck = station.CurrentDuck;
                var b = duck.GetComponent<Renderer>().bounds;
                float u = (f - 105) / 132f;

                // Smooth figure-8 brush sweeps across front, sides, head, and back while rotating the duck gently!
                duck.transform.Rotate(Vector3.up, 2.6f, Space.World);
                float sx = Mathf.Sin(u * Mathf.PI * 10f) * 0.34f;
                float sy = Mathf.Lerp(0.32f, -0.05f, u) + Mathf.Cos(u * Mathf.PI * 6f) * 0.14f;
                Vector3 hit = b.center + new Vector3(sx, sy, -0.34f);
                Vector3 prevHit = b.center + new Vector3(Mathf.Sin((u - 0.01f) * Mathf.PI * 10f) * 0.34f, sy, -0.34f);
                Vector3 normal = (hit - b.center).normalized;
                duck.Scrub(prevHit, hit, normal, 0.32f, 0.45f);
                // Also clean facing camera hemisphere so the duck reaches ~82% cleanly right before 8.0s
                duck.Scrub(hit, hit, Vector3.back, 0.28f, 0.32f);

                // Emit rich layered foam, iridescent soap bubbles, water spray & mud flakes
                var ep = new ParticleSystem.EmitParams();
                if (foam != null)
                    for (int i = 0; i < 4; i++) { ep.position = hit + Random.insideUnitSphere * 0.16f; ep.velocity = (normal + Random.insideUnitSphere * 0.6f) * 0.65f; foam.Emit(ep, 1); }
                if (bubbles != null && f % 2 == 0)
                    for (int i = 0; i < 2; i++) { ep.position = hit + Random.insideUnitSphere * 0.18f; ep.velocity = Vector3.up * 0.75f + Random.insideUnitSphere * 0.3f; bubbles.Emit(ep, 1); }
                if (spray != null)
                    for (int i = 0; i < 2; i++) { ep.position = hit + Random.insideUnitSphere * 0.12f; ep.velocity = (normal + Vector3.up * 0.5f + Random.onUnitSphere * 0.5f) * 1.4f; spray.Emit(ep, 1); }
                if (mud != null && u < 0.78f && f % 2 == 0)
                    for (int i = 0; i < 2; i++) { ep.position = hit + Random.insideUnitSphere * 0.12f; ep.velocity = (normal + Vector3.up * 0.4f + Random.onUnitSphere * 0.6f) * 1.2f; mud.Emit(ep, 1); }
            }

            // 8.0s (frame 240): Complete the wash -> fires real OnDuckCleaned + PerfectWash diamond burst + clean jump + plunge splash!
            if (f == 240 && station != null && station.CurrentDuck != null && !station.CurrentDuck.IsComplete)
            {
                var duck = station.CurrentDuck;
                var c = duck.GetComponent<Renderer>().bounds.center;
                Vector3[] dirs = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
                foreach (var d in dirs) duck.Scrub(c, c, d, 3.0f, 5.0f);
            }

            // 10.2s (frame 306): Smooth zoom back to the full Sunlit Luxury Spa Bathroom & 1M Duck Mountain finale!
            if (f == 306 && areas != null)
                areas.Back();
        }
    }
}
