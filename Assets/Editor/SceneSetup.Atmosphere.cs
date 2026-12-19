using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Realistic sunlit architectural spa atmosphere: natural warm afternoon sunlight, cool sky bounce ambient,
/// ACES filmic tonemapping, subtle highlights bloom, warm interior architectural sconces, live reflection probe,
/// and gentle floating bath bubbles.
/// </summary>
public static partial class SceneSetup
{
    const string VolumeProfilePath = "Assets/Settings/DuckWashVolumeProfile.asset";

    static void SetupAtmosphere()
    {
        SetupLighting();
        SetupPostProcessing();
        SetupAmbientBubbles();
    }

    static void SetupLighting()
    {
        // Natural afternoon directional sunlight casting realistic soft architectural shadows
        Light sun = null;
        foreach (Light light in Object.FindObjectsByType<Light>())
            if (light.type == LightType.Directional) { sun = light; break; }
        if (sun != null)
        {
            sun.transform.rotation = Quaternion.Euler(48f, -36f, 0f);
            sun.color = new Color(1f, 0.96f, 0.90f); // Warm 5400K daylight
            sun.intensity = 1.42f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.50f;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.28f;
            EditorUtility.SetDirty(sun);
        }

        // Physical sky-to-stone Trilight ambient (cool sky fill, warm sandstone bounce)
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.82f, 0.90f, 0.98f);
        RenderSettings.ambientEquatorColor = new Color(0.86f, 0.84f, 0.80f);
        RenderSettings.ambientGroundColor = new Color(0.62f, 0.58f, 0.52f);
        RenderSettings.fog = false;

        GameObject factory = GameObject.Find("Factory");
        if (factory != null)
        {
            Transform lights = FreshChild(factory.transform, "WarmLights");
            AddWarmLight(lights, "SconceLeft", new Vector3(-4.1f, 1.35f, 3.2f), new Color(1f, 0.88f, 0.72f), 1.15f, 9f);
            AddWarmLight(lights, "SconceRight", new Vector3(4.1f, 1.35f, 3.2f), new Color(1f, 0.88f, 0.72f), 1.15f, 9f);
            AddWarmLight(lights, "TubKeyFill", new Vector3(0f, 2.3f, -1.4f), new Color(1f, 0.98f, 0.95f), 0.75f, 7.5f);

            // Real-time OnAwake Reflection Probe inside the bathroom so glazed marble, chrome faucet,
            // stainless machines, and realistic bathwater reflect the true architectural room & daylight!
            Transform probeT = FreshChild(factory.transform, "BathroomReflectionProbe");
            probeT.position = new Vector3(0f, 1.25f, 2.2f);
            var probe = probeT.gameObject.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.resolution = 256;
            probe.size = new Vector3(16f, 10f, 18f);
            probe.boxProjection = true;
            probe.intensity = 1.15f;
            probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = new Color(0.80f, 0.89f, 0.96f);
            probe.cullingMask = ~(1 << LayerMask.NameToLayer("UI"));

            Transform room = factory.transform.Find("Room");
            if (room != null)
            {
                Material lampGlow = MakeMat("Assets/Materials/WallLampGlow.mat", new Color(1f, 0.94f, 0.82f), 1.65f);
                foreach (MeshRenderer mr in room.GetComponentsInChildren<MeshRenderer>(true))
                {
                    string n = mr.name.ToLowerInvariant();
                    if (n.Contains("globe") || n.Contains("bulb"))
                        mr.sharedMaterial = lampGlow;
                }
            }
        }
    }

    static void AddWarmLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
    }

    static void SetupPostProcessing()
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.76f, 0.86f, 0.94f); // Natural daylight sky tone
            var camData = cam.GetComponent<UniversalAdditionalCameraData>();
            if (camData != null)
            {
                camData.renderPostProcessing = true;
                camData.volumeLayerMask = ~0;
                camData.antialiasing = AntialiasingMode.None; // 4x MSAA on URP asset handles AA cleanly
                EditorUtility.SetDirty(camData);
            }
            EditorUtility.SetDirty(cam);
        }

        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);
        }

        if (!profile.TryGet(out Tonemapping tone)) tone = profile.Add<Tonemapping>(true);
        tone.active = true;
        tone.mode.overrideState = true;
        tone.mode.value = TonemappingMode.ACES;

        if (!profile.TryGet(out Bloom bloom)) bloom = profile.Add<Bloom>(true);
        bloom.active = true;
        bloom.threshold.overrideState = true;
        bloom.threshold.value = 1.05f;
        bloom.intensity.overrideState = true;
        bloom.intensity.value = 0.16f;
        bloom.scatter.overrideState = true;
        bloom.scatter.value = 0.58f;

        if (!profile.TryGet(out ColorAdjustments color)) color = profile.Add<ColorAdjustments>(true);
        color.active = true;
        color.postExposure.overrideState = true;
        color.postExposure.value = 0.14f;
        color.contrast.overrideState = true;
        color.contrast.value = 8f;
        color.saturation.overrideState = true;
        color.saturation.value = 6f;

        if (!profile.TryGet(out WhiteBalance wb)) wb = profile.Add<WhiteBalance>(true);
        wb.active = true;
        wb.temperature.overrideState = true;
        wb.temperature.value = 3f;
        wb.tint.overrideState = true;
        wb.tint.value = 0f;

        if (!profile.TryGet(out Vignette vig)) vig = profile.Add<Vignette>(true);
        vig.active = true;
        vig.color.overrideState = true;
        vig.color.value = new Color(0.14f, 0.15f, 0.17f);
        vig.intensity.overrideState = true;
        vig.intensity.value = 0.14f;
        vig.smoothness.overrideState = true;
        vig.smoothness.value = 0.55f;

        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();

        Volume vol = Object.FindAnyObjectByType<Volume>();
        if (vol == null)
        {
            var go = new GameObject("Global Volume");
            vol = go.AddComponent<Volume>();
        }
        vol.isGlobal = true;
        vol.priority = 1f;
        vol.weight = 1f;
        vol.sharedProfile = profile;
        vol.gameObject.layer = 0;
        EditorUtility.SetDirty(vol);
    }

    static void SetupAmbientBubbles()
    {
        GameObject factory = GameObject.Find("Factory");
        if (factory == null) return;

        // Remove old flat pink surround if present (replaced by OutdoorWorld architecture)
        Transform oldSurround = factory.transform.Find("BackdropSurround");
        if (oldSurround != null) Object.DestroyImmediate(oldSurround.gameObject);

        // Gentle floating ambient soap bubbles drifting upward around the tub
        Transform bubblesT = FreshChild(factory.transform, "AmbientBubbles");
        bubblesT.position = new Vector3(0f, -0.4f, 1.5f);
        var ps = bubblesT.gameObject.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.20f, 0.42f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
        main.maxParticles = 14;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.84f, 0.96f, 1f, 0.42f),
            new Color(1f, 0.99f, 0.97f, 0.42f));

        var emission = ps.emission;
        emission.rateOverTime = 2.0f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(3.6f, 0.4f, 5.2f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.16f;
        noise.frequency = 0.4f;

        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(0.15f, 1f),
            new Keyframe(0.85f, 1f),
            new Keyframe(1f, 0f)));

        var psr = bubblesT.GetComponent<ParticleSystemRenderer>();
        var soapBubbles = GameObject.Find("Feedback")?.transform.Find("SoapBubbles")?.GetComponent<ParticleSystemRenderer>();
        if (soapBubbles != null && soapBubbles.sharedMaterial != null)
            psr.sharedMaterial = soapBubbles.sharedMaterial;
    }
}
