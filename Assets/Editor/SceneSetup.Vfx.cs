using System.IO;
using DuckWash.Feedback;
using DuckWash.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Generates 6 crisp custom 256x256 VFX textures (zero blurry Unity Default-Particle dots) and configures
/// the layered cleaning & celebration ParticleSystems under Feedback:
/// - Foam (creamy volumetric soap suds puffs — keeps CosmeticManager color compatibility)
/// - SoapBubbles (iridescent translucent floating soap bubbles)
/// - WaterSpray (velocity-stretched glistening aqua water droplets)
/// - MudFlakes (wet mud splatter droplets flung off only while hitting actual dirt)
/// - Sparkle (razor-sharp 4-point diamond starlight gleams with HDR glow)
/// - CompleteRing (expanding luminous clean shockwave halo on duck finish & perfect wash)
/// </summary>
public static partial class SceneSetup
{
    const string VfxTexDir = "Assets/Textures/VFX/";
    const string VfxMatDir = "Assets/Materials/VFX/";
    const int VfxSize = 256;

    static void SetupVfx(CleaningFeedback feedback)
    {
        if (feedback == null) return;
        GenerateVfxTextures();

        Material foamMat = VfxMaterial("Vfx_FoamPuff", "Vfx_FoamPuff.png", false, new Color(1f, 1f, 1f, 0.94f));
        Material bubbleMat = VfxMaterial("Vfx_SoapBubble", "Vfx_SoapBubble.png", false, new Color(1f, 1f, 1f, 0.92f));
        Material dropMat = VfxMaterial("Vfx_WaterDroplet", "Vfx_WaterDroplet.png", false, new Color(0.56f, 0.88f, 1f, 0.92f));
        Material mudMat = VfxMaterial("Vfx_MudSplat", "Vfx_MudSplat.png", false, new Color(0.32f, 0.21f, 0.12f, 0.96f));
        Material starMat = VfxMaterial("Vfx_StarGleam", "Vfx_StarGleam.png", false, new Color(1f, 0.88f, 0.38f, 1f));
        Material ringMat = VfxMaterial("Vfx_ShockRing", "Vfx_ShockRing.png", false, new Color(0.36f, 0.86f, 0.96f, 0.85f));

        Transform root = feedback.transform;

        // 1. Foam — rich creamy soap suds puffs (reuses existing "Foam" so CosmeticManager reference stays intact)
        ParticleSystem foam = EnsurePs(root, "Foam");
        ConfigureFoam(foam, foamMat);

        // 2. SoapBubbles — buoyant iridescent translucent soap bubbles
        ParticleSystem bubbles = EnsurePs(root, "SoapBubbles");
        ConfigureBubbles(bubbles, bubbleMat);

        // 3. WaterSpray — glistening stretched water droplets with gravity arc
        ParticleSystem waterSpray = EnsurePs(root, "WaterSpray");
        ConfigureWaterSpray(waterSpray, dropMat);

        // 4. MudFlakes — organic wet mud droplets flung away while scrubbing dirty patches
        ParticleSystem mudFlakes = EnsurePs(root, "MudFlakes");
        ConfigureMudFlakes(mudFlakes, mudMat);

        // 5. Sparkle — sharp 4-point diamond starlight gleams (reuses existing "Sparkle" for ProgressChimes)
        ParticleSystem sparkle = EnsurePs(root, "Sparkle");
        ConfigureSparkle(sparkle, starMat);

        // 6. CompleteRing — expanding radiant clean halo on completion & perfect wash
        ParticleSystem ring = EnsurePs(root, "CompleteRing");
        ConfigureCompleteRing(ring, ringMat);

        // Polish BrushRing LineRenderer so it looks sleek and glassy instead of chunky
        var brushRing = root.Find("BrushRing")?.GetComponent<LineRenderer>();
        if (brushRing != null)
        {
            brushRing.startWidth = 0.016f;
            brushRing.endWidth = 0.016f;
            brushRing.startColor = new Color(0.76f, 0.96f, 1f, 0.72f);
            brushRing.endColor = new Color(0.76f, 0.96f, 1f, 0.72f);
            EditorUtility.SetDirty(brushRing);
        }

        // Wire all 6 ParticleSystems + FoamAbility into CleaningFeedback
        var so = new SerializedObject(feedback);
        so.FindProperty("foam").objectReferenceValue = foam;
        so.FindProperty("soapBubbles").objectReferenceValue = bubbles;
        so.FindProperty("waterSpray").objectReferenceValue = waterSpray;
        so.FindProperty("mudFlakes").objectReferenceValue = mudFlakes;
        so.FindProperty("sparkle").objectReferenceValue = sparkle;
        so.FindProperty("completeRing").objectReferenceValue = ring;
        so.FindProperty("foamAbility").objectReferenceValue = Object.FindAnyObjectByType<FoamAbility>();
        so.FindProperty("foamRate").floatValue = 68f;
        so.FindProperty("referenceStrength").floatValue = 13f;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Keep ProgressChimes wired to the upgraded Sparkle system
        var chimes = feedback.GetComponent<ProgressChimes>();
        if (chimes != null)
        {
            var cso = new SerializedObject(chimes);
            cso.FindProperty("sparkle").objectReferenceValue = sparkle;
            cso.FindProperty("puffParticles").intValue = 14;
            cso.FindProperty("completeParticles").intValue = 22;
            cso.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static ParticleSystem EnsurePs(Transform parent, string name)
    {
        Transform t = parent.Find(name);
        if (t == null)
        {
            t = new GameObject(name).transform;
            t.SetParent(parent, false);
        }
        t.localPosition = Vector3.zero;
        var ps = Ensure<ParticleSystem>(t.gameObject);
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        return ps;
    }

    static void ConfigureFoam(ParticleSystem ps, Material mat)
    {
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.42f, 0.78f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = Color.white;
        main.gravityModifier = -0.18f; // Gentle airy buoyant lift
        main.maxParticles = 400;

        var em = ps.emission;
        em.enabled = false;

        var vel = ps.limitVelocityOverLifetime;
        vel.enabled = true;
        vel.dampen = 0.22f;
        vel.limit = 1.6f;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.35f),
            new Keyframe(0.18f, 1.08f),
            new Keyframe(0.68f, 0.92f),
            new Keyframe(1f, 0f)));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.95f, 0.99f, 1f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.92f, 0.12f), new GradientAlphaKey(0.75f, 0.72f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.14f;
        noise.frequency = 1.8f;

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sharedMaterial = mat;
        r.sortingFudge = 0f;
    }

    static void ConfigureBubbles(ParticleSystem ps, Material mat)
    {
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.95f, 1.85f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.055f, 0.155f);
        main.startRotation = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.92f, 0.99f, 1f, 0.92f),
            new Color(1f, 0.94f, 0.99f, 0.92f));
        main.gravityModifier = -0.28f; // Floats gently upward like real soap bubbles!
        main.maxParticles = 240;

        var em = ps.emission;
        em.enabled = false;

        var vel = ps.limitVelocityOverLifetime;
        vel.enabled = true;
        vel.dampen = 0.18f;
        vel.limit = 1.4f;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.20f),
            new Keyframe(0.15f, 1.0f),
            new Keyframe(0.88f, 1.08f),
            new Keyframe(0.96f, 1.25f), // Subtle pop expansion right before bursting!
            new Keyframe(1f, 0f)));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.90f, 0.12f), new GradientAlphaKey(0.85f, 0.90f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.32f;
        noise.frequency = 1.4f;
        noise.scrollSpeed = 0.6f;

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sharedMaterial = mat;
        r.sortingFudge = -1f;
    }

    static void ConfigureWaterSpray(ParticleSystem ps, Material mat)
    {
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.56f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.048f, 0.092f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.62f, 0.90f, 1f, 0.92f),
            new Color(0.86f, 0.97f, 1f, 0.94f));
        main.gravityModifier = 2.0f; // Crisp realistic ballistic water drop arc!
        main.maxParticles = 320;

        var em = ps.emission;
        em.enabled = false;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.85f),
            new Keyframe(0.75f, 0.72f),
            new Keyframe(1f, 0f)));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.85f, 0.97f, 1f), 1f) },
            new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.82f, 0.65f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.lengthScale = 1.65f;
        r.velocityScale = 0.14f;
        r.sharedMaterial = mat;
        r.sortingFudge = -0.5f;
    }

    static void ConfigureMudFlakes(ParticleSystem ps, Material mat)
    {
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.26f, 0.48f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.085f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.34f, 0.22f, 0.12f, 0.95f),
            new Color(0.22f, 0.14f, 0.08f, 0.95f));
        main.gravityModifier = 2.4f; // Heavy wet mud droplets drop briskly into the bath!
        main.maxParticles = 240;

        var em = ps.emission;
        em.enabled = false;

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-5f, 5f);

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.95f),
            new Keyframe(0.75f, 0.7f),
            new Keyframe(1f, 0f)));

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sharedMaterial = mat;
    }

    static void ConfigureSparkle(ParticleSystem ps, Material mat)
    {
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.8f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.92f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.30f);
        main.startRotation = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.78f, 0.14f, 1f),
            new Color(0.28f, 0.88f, 1f, 1f));
        main.gravityModifier = -0.10f;
        main.maxParticles = 220;

        var em = ps.emission;
        em.enabled = true;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 26) });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.42f;

        var vel = ps.limitVelocityOverLifetime;
        vel.enabled = true;
        vel.dampen = 0.25f;
        vel.limit = 1.6f;

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-1.4f, 1.4f);

        // Crisp twinkle-in, hold, twinkle-out starlight envelope
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(0.16f, 1.15f),
            new Keyframe(0.45f, 0.75f),
            new Keyframe(0.68f, 1.0f),
            new Keyframe(1f, 0f)));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.90f, 0.55f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.14f), new GradientAlphaKey(0.88f, 0.65f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sharedMaterial = mat;
        r.sortingFudge = -2f;
    }

    static void ConfigureCompleteRing(ParticleSystem ps, Material mat)
    {
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.6f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.48f, 0.56f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(2.2f, 2.5f);
        main.startColor = new Color(0.88f, 0.98f, 1f, 0.92f);
        main.maxParticles = 12;

        var em = ps.emission;
        em.enabled = false;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.14f),
            new Keyframe(0.35f, 0.72f),
            new Keyframe(1f, 1.25f)));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.75f, 0.96f, 1f), 1f) },
            new[] { new GradientAlphaKey(0.92f, 0f), new GradientAlphaKey(0.55f, 0.40f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sharedMaterial = mat;
        r.sortingFudge = -1.5f;
    }

    // ───────────────────────────── Procedural 256x256 VFX Textures ─────────────────────────────

    static Material VfxMaterial(string name, string texFile, bool additive, Color tint)
    {
        if (!Directory.Exists(VfxMatDir)) Directory.CreateDirectory(VfxMatDir);
        string path = VfxMatDir + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
        }

        mat.SetFloat("_Surface", 1f); // Transparent
        mat.SetFloat("_Blend", additive ? 2f : 0f); // 2 = Additive, 0 = Alpha
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        mat.SetFloat("_ZWrite", 0f);
        mat.SetFloat("_ColorMode", 0f); // Multiply
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        if (additive) mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        else mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.renderQueue = 3050;
        mat.SetColor("_BaseColor", tint);
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(VfxTexDir + texFile));
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void GenerateVfxTextures()
    {
        if (!Directory.Exists(VfxTexDir)) Directory.CreateDirectory(VfxTexDir);
        WriteVfxTex("Vfx_SoapBubble.png", MakeSoapBubble());
        WriteVfxTex("Vfx_FoamPuff.png", MakeFoamPuff());
        WriteVfxTex("Vfx_WaterDroplet.png", MakeWaterDroplet());
        WriteVfxTex("Vfx_MudSplat.png", MakeMudSplat());
        WriteVfxTex("Vfx_StarGleam.png", MakeStarGleam());
        WriteVfxTex("Vfx_ShockRing.png", MakeShockRing());
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }

    static Color[] MakeSoapBubble()
    {
        var px = new Color[VfxSize * VfxSize];
        for (int y = 0; y < VfxSize; y++)
            for (int x = 0; x < VfxSize; x++)
            {
                float u = (x / (float)(VfxSize - 1)) * 2f - 1f;
                float v = (y / (float)(VfxSize - 1)) * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                if (r >= 0.98f) { px[y * VfxSize + x] = Color.clear; continue; }

                // Translucent glassy Fresnel rim + subtle iridescent rainbow thin-film arc
                float edgeMask = 1f - SStepVfx(0.90f, 0.98f, r);
                float rim = Mathf.Pow(Mathf.Clamp01(r / 0.92f), 3.4f);
                float angle = Mathf.Atan2(v, u);
                Color irid = new Color(
                    0.82f + 0.18f * Mathf.Sin(angle * 2f + 0.4f),
                    0.92f + 0.08f * Mathf.Sin(angle * 2f + 2.5f),
                    0.96f + 0.04f * Mathf.Sin(angle * 2f + 4.4f),
                    1f);

                // Curved crisp upper-left window highlight + tiny secondary lower-right bounce dot
                float dHi = Mathf.Sqrt((u + 0.34f) * (u + 0.34f) * 1.4f + (v - 0.36f) * (v - 0.36f) * 2.2f);
                float spec1 = Mathf.Pow(Mathf.Clamp01(1f - dHi * 3.1f), 2.4f);
                float dHi2 = Mathf.Sqrt((u - 0.38f) * (u - 0.38f) + (v + 0.36f) * (v + 0.36f));
                float spec2 = Mathf.Pow(Mathf.Clamp01(1f - dHi2 * 5.5f), 2.2f) * 0.55f;

                float alpha = Mathf.Clamp01((0.10f + rim * 0.72f + spec1 * 0.95f + spec2 * 0.6f) * edgeMask);
                Color rgb = Color.Lerp(irid, Color.white, Mathf.Clamp01(spec1 + spec2 + rim * 0.35f));
                px[y * VfxSize + x] = new Color(rgb.r, rgb.g, rgb.b, alpha);
            }
        return px;
    }

    static Color[] MakeFoamPuff()
    {
        var px = new Color[VfxSize * VfxSize];
        // Multi-lobe creamy soap-suds cluster (7 soft overlapping mini-bubbles)
        Vector3[] lobes =
        {
            new Vector3(0.00f, 0.00f, 0.56f),
            new Vector3(-0.34f, 0.18f, 0.40f),
            new Vector3(0.32f, 0.22f, 0.38f),
            new Vector3(-0.28f, -0.26f, 0.38f),
            new Vector3(0.30f, -0.22f, 0.36f),
            new Vector3(0.02f, 0.36f, 0.34f),
            new Vector3(-0.04f, -0.34f, 0.34f),
        };
        for (int y = 0; y < VfxSize; y++)
            for (int x = 0; x < VfxSize; x++)
            {
                float u = (x / (float)(VfxSize - 1)) * 2f - 1f;
                float v = (y / (float)(VfxSize - 1)) * 2f - 1f;
                float density = 0f;
                float shade = 0f;
                for (int i = 0; i < lobes.Length; i++)
                {
                    float dx = u - lobes[i].x, dy = v - lobes[i].y;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / lobes[i].z;
                    if (d < 1f)
                    {
                        float f = 1f - d * d;
                        density = Mathf.Max(density, f);
                        shade = Mathf.Max(shade, f * (0.88f + 0.14f * (dy / lobes[i].z)));
                    }
                }
                float alpha = SStepVfx(0.06f, 0.42f, density);
                float lum = Mathf.Lerp(0.89f, 1.0f, Mathf.Clamp01(shade));
                px[y * VfxSize + x] = new Color(lum, lum * 0.995f, 1f, alpha);
            }
        return px;
    }

    static Color[] MakeWaterDroplet()
    {
        var px = new Color[VfxSize * VfxSize];
        for (int y = 0; y < VfxSize; y++)
            for (int x = 0; x < VfxSize; x++)
            {
                float u = (x / (float)(VfxSize - 1)) * 2f - 1f;
                float v = (y / (float)(VfxSize - 1)) * 2f - 1f;
                // Sleek tapered water droplet silhouette (elongated along Y for Stretch billboard)
                float taper = Mathf.Lerp(0.55f, 1.0f, Mathf.Clamp01((v + 1f) * 0.55f));
                float r = Mathf.Sqrt((u / (0.62f * taper)) * (u / (0.62f * taper)) + (v / 0.90f) * (v / 0.90f));
                if (r >= 1f) { px[y * VfxSize + x] = Color.clear; continue; }

                float mask = 1f - SStepVfx(0.75f, 1.0f, r);
                float spec = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt((u + 0.14f) * (u + 0.14f) * 4f + (v - 0.18f) * (v - 0.18f) * 2.5f)), 2.2f);
                Color col = Color.Lerp(new Color(0.72f, 0.94f, 1f), Color.white, Mathf.Clamp01(spec * 0.95f + r * 0.25f));
                px[y * VfxSize + x] = new Color(col.r, col.g, col.b, mask * (0.55f + spec * 0.45f));
            }
        return px;
    }

    static Color[] MakeMudSplat()
    {
        var px = new Color[VfxSize * VfxSize];
        for (int y = 0; y < VfxSize; y++)
            for (int x = 0; x < VfxSize; x++)
            {
                float u = (x / (float)(VfxSize - 1)) * 2f - 1f;
                float v = (y / (float)(VfxSize - 1)) * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                float a = Mathf.Atan2(v, u);
                // Organic irregular wet mud splatter blob
                float edge = 0.62f + 0.16f * Mathf.Sin(a * 3f + 0.7f) + 0.11f * Mathf.Cos(a * 5f - 1.1f) + 0.06f * Mathf.Sin(a * 7f);
                float mask = 1f - SStepVfx(edge - 0.10f, edge + 0.04f, r);
                float wetHi = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt((u + 0.18f) * (u + 0.18f) + (v - 0.18f) * (v - 0.18f)) * 2.4f), 3f);
                float shade = Mathf.Lerp(0.78f, 1.18f, wetHi);
                px[y * VfxSize + x] = new Color(shade, shade * 0.96f, shade * 0.92f, mask);
            }
        return px;
    }

    static Color[] MakeStarGleam()
    {
        var px = new Color[VfxSize * VfxSize];
        for (int y = 0; y < VfxSize; y++)
            for (int x = 0; x < VfxSize; x++)
            {
                float u = (x / (float)(VfxSize - 1)) * 2f - 1f;
                float v = (y / (float)(VfxSize - 1)) * 2f - 1f;
                float au = Mathf.Abs(u), av = Mathf.Abs(v);
                float r = Mathf.Sqrt(u * u + v * v);

                // Crisp 4-point diamond gleam + delicate diagonal cross rays + radiant hot core
                float spikeH = Mathf.Exp(-av * 14f) * Mathf.Exp(-au * 2.4f);
                float spikeV = Mathf.Exp(-au * 14f) * Mathf.Exp(-av * 2.4f);
                float diagA = Mathf.Abs(u + v) * 0.7071f;
                float diagB = Mathf.Abs(u - v) * 0.7071f;
                float diagRays = (Mathf.Exp(-diagA * 22f) + Mathf.Exp(-diagB * 22f)) * Mathf.Exp(-r * 4.8f) * 0.38f;
                float core = Mathf.Exp(-r * r * 14f) * 0.95f;

                float intensity = Mathf.Clamp01((spikeH + spikeV + diagRays + core) * (1f - SStepVfx(0.86f, 0.99f, r)));
                px[y * VfxSize + x] = new Color(1f, 0.98f, 0.90f, intensity);
            }
        return px;
    }

    static Color[] MakeShockRing()
    {
        var px = new Color[VfxSize * VfxSize];
        for (int y = 0; y < VfxSize; y++)
            for (int x = 0; x < VfxSize; x++)
            {
                float u = (x / (float)(VfxSize - 1)) * 2f - 1f;
                float v = (y / (float)(VfxSize - 1)) * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                // Razor-thin crisp luminous ring (never washes out bright white porcelain)
                float outer = Mathf.Exp(-Mathf.Pow((r - 0.82f) * 26f, 2f));
                float alpha = Mathf.Clamp01(outer * (1f - SStepVfx(0.92f, 0.99f, r)));
                px[y * VfxSize + x] = new Color(1f, 0.99f, 0.96f, alpha);
            }
        return px;
    }

    static float SStepVfx(float e0, float e1, float x)
    {
        float t = Mathf.Clamp01((x - e0) / (e1 - e0));
        return t * t * (3f - 2f * t);
    }

    static void WriteVfxTex(string file, Color[] pixels)
    {
        string path = VfxTexDir + file;
        var tex = new Texture2D(VfxSize, VfxSize, TextureFormat.RGBA32, false);
        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Default;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.mipmapEnabled = true;
            imp.SaveAndReimport();
        }
    }
}
