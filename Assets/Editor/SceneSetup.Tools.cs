using UnityEditor;
using UnityEngine;

/// <summary>
/// Replaces blocky placeholder item prefabs with clean, rounded Nintendo-pastel 3D stylized tools
/// (Toothbrush, Sponge, PressureWasher, SonicBrush, HotWaterBoiler) — zero colliders so raycasts never block.
/// </summary>
public static partial class SceneSetup
{
    const string ItemModelDir = "Assets/Models/Items/";
    const string ItemMatDir = "Assets/Materials/Items/";

    static void SetupStylizedTools()
    {
        EnsureFolder("Assets/Materials", "Items");
        EnsureFolder("Assets/Models", "Items");

        Material pink = GlossMat("ToolPink", new Color(0.92f, 0.30f, 0.52f), 0.75f);
        Material pinkSoft = GlossMat("ToolPinkSoft", new Color(0.98f, 0.72f, 0.82f), 0.65f);
        Material aqua = GlossMat("ToolAqua", new Color(0.37f, 0.76f, 0.85f), 0.75f);
        Material cream = GlossMat("ToolCream", new Color(0.99f, 0.97f, 0.96f), 0.7f);
        Material yellow = GlossMat("ToolYellow", new Color(1f, 0.84f, 0.30f), 0.35f);
        Material gold = GlossMat("ToolGold", new Color(0.96f, 0.74f, 0.22f), 0.85f);
        Material ink = GlossMat("ToolInk", new Color(0.24f, 0.14f, 0.22f), 0.6f);

        // 1. Toothbrush: sleek pastel aqua handle + cream ergonomic grip + rounded head + soft bristles
        SaveToolPrefab("Toothbrush", root =>
        {
            Part(PrimitiveType.Capsule, root, new Vector3(0f, 0.22f, -0.02f), new Vector3(12f, 0f, 0f), new Vector3(0.05f, 0.16f, 0.035f), aqua);
            Part(PrimitiveType.Capsule, root, new Vector3(0f, 0.15f, -0.01f), new Vector3(12f, 0f, 0f), new Vector3(0.056f, 0.06f, 0.04f), pinkSoft);
            Part(PrimitiveType.Capsule, root, new Vector3(0f, 0.05f, 0.01f), new Vector3(0f, 0f, 90f), new Vector3(0.032f, 0.055f, 0.055f), aqua);
            Part(PrimitiveType.Cube, root, new Vector3(0f, 0.015f, 0.01f), Vector3.zero, new Vector3(0.085f, 0.035f, 0.048f), cream);
            Part(PrimitiveType.Cube, root, new Vector3(0f, 0.008f, 0.01f), Vector3.zero, new Vector3(0.055f, 0.032f, 0.05f), pink);
        });

        // 2. Sponge: soft plump butter-yellow bath sponge with berry-pink scrub layer & cute dimples
        SaveToolPrefab("Sponge", root =>
        {
            Part(PrimitiveType.Cube, root, new Vector3(0f, 0.045f, 0f), Vector3.zero, new Vector3(0.22f, 0.065f, 0.15f), yellow);
            Part(PrimitiveType.Capsule, root, new Vector3(-0.095f, 0.045f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.065f, 0.075f, 0.065f), yellow);
            Part(PrimitiveType.Capsule, root, new Vector3(0.095f, 0.045f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.065f, 0.075f, 0.065f), yellow);
            Part(PrimitiveType.Cube, root, new Vector3(0f, 0.085f, 0f), Vector3.zero, new Vector3(0.225f, 0.022f, 0.155f), pink);
            Part(PrimitiveType.Sphere, root, new Vector3(-0.05f, 0.05f, 0.07f), Vector3.zero, Vector3.one * 0.022f, gold);
            Part(PrimitiveType.Sphere, root, new Vector3(0.04f, 0.035f, 0.072f), Vector3.zero, Vector3.one * 0.018f, gold);
            Part(PrimitiveType.Sphere, root, new Vector3(0.01f, 0.06f, -0.07f), Vector3.zero, Vector3.one * 0.02f, gold);
        });

        // 3. PressureWasher: cute pastel pink/aqua nozzle lance with gold tip
        SaveToolPrefab("PressureWasher", root =>
        {
            Part(PrimitiveType.Capsule, root, new Vector3(0f, 0.24f, -0.04f), new Vector3(18f, 0f, 0f), new Vector3(0.075f, 0.12f, 0.075f), pink);
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.11f, 0f), Vector3.zero, new Vector3(0.032f, 0.10f, 0.032f), cream);
            Part(PrimitiveType.Sphere, root, new Vector3(0f, 0.18f, -0.02f), Vector3.zero, Vector3.one * 0.082f, aqua);
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.02f, 0f), Vector3.zero, new Vector3(0.042f, 0.025f, 0.042f), gold);
            Part(PrimitiveType.Capsule, root, new Vector3(0f, 0.26f, -0.10f), new Vector3(72f, 0f, 0f), new Vector3(0.048f, 0.075f, 0.048f), ink);
        });

        // 4. SonicBrush: premium pearl-white & berry-pink electric spin scrubber with gold ring & glowing aqua brush head
        SaveToolPrefab("SonicBrush", root =>
        {
            Part(PrimitiveType.Capsule, root, new Vector3(0f, 0.20f, 0f), Vector3.zero, new Vector3(0.068f, 0.13f, 0.068f), cream);
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.10f, 0f), Vector3.zero, new Vector3(0.074f, 0.014f, 0.074f), gold);
            Part(PrimitiveType.Sphere, root, new Vector3(0f, 0.21f, 0.035f), Vector3.zero, new Vector3(0.026f, 0.04f, 0.018f), pink);
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.055f, 0f), Vector3.zero, new Vector3(0.095f, 0.028f, 0.095f), pink);
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.02f, 0f), Vector3.zero, new Vector3(0.115f, 0.02f, 0.115f), aqua);
        });

        // 5. HotWaterBoiler: adorable chunky pastel tank with brass dial, pink cap & copper pipe
        SaveToolPrefab("HotWaterBoiler", root =>
        {
            Part(PrimitiveType.Capsule, root, new Vector3(0f, 0.55f, 0f), Vector3.zero, new Vector3(0.62f, 0.48f, 0.62f), cream);
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.85f, 0f), Vector3.zero, new Vector3(0.65f, 0.06f, 0.65f), pink);
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.22f, 0f), Vector3.zero, new Vector3(0.65f, 0.06f, 0.65f), pink);
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.56f, -0.31f), new Vector3(90f, 0f, 0f), new Vector3(0.22f, 0.03f, 0.22f), gold);
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.56f, -0.335f), new Vector3(90f, 0f, 0f), new Vector3(0.16f, 0.01f, 0.16f), cream);
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, 1.05f, 0f), Vector3.zero, new Vector3(0.12f, 0.14f, 0.12f), gold);
            Part(PrimitiveType.Sphere, root, new Vector3(0f, 1.18f, 0f), Vector3.zero, Vector3.one * 0.16f, aqua);
        });

        AssetDatabase.SaveAssets();
    }

    static Material GlossMat(string name, Color color, float smoothness)
    {
        string path = ItemMatDir + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void SaveToolPrefab(string name, System.Action<Transform> build)
    {
        string path = ItemModelDir + name + ".prefab";
        var root = new GameObject(name);
        try
        {
            build(root.transform);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }
}
