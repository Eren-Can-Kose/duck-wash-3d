using DuckWash.Cleaning;
using DuckWash.Gameplay;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The bath toys that replace the rare and secret ducks' look: builds a cleanable prefab from each Blender .glb in
/// Assets/Models/Toys (the "&lt;Toy&gt;Body" node becomes one readable mesh with the dirt mask in uv2; the other nodes are
/// non-cleanable details), then gives the six types their toy, a toy title and no accessory.
/// </summary>
public static partial class SceneSetup
{
    const string ToyDir = "Assets/Models/Toys/";

    /// <summary>The toys are modelled facing +z; the rubber duck faces -z (toward the hand-wash camera).</summary>
    static readonly Quaternion ToyFacing = Quaternion.Euler(0f, 180f, 0f);

    static readonly (string toy, string typeFile, string title)[] Toys =
    {
        ("Triceratops", "1_Pirate", "Korsan Triceratops"),
        ("Octopus", "2_Neon", "Siber Neon Ahtapot"),
        ("Whale", "3_Gold", "Kral Altın Balina"),
        ("Seal", "5_Night", "Uykucu Gece Foku"),
        ("Turtle", "6_Shadow", "Gölge Kaplumbağa"),
        ("Seahorse", "7_Rainbow", "Gökkuşağı Denizatı"),
    };

    static void SetupToys()
    {
        Material dirt = ToyMaterial();
        foreach (var (toy, typeFile, title) in Toys)
        {
            CleanableSurface prefab = ToyPrefab(toy, dirt);
            var type = AssetDatabase.LoadAssetAtPath<DuckType>(DuckTypeDir + typeFile + ".asset");
            var so = new SerializedObject(type);
            so.FindProperty("model").objectReferenceValue = prefab;
            so.FindProperty("accessory").objectReferenceValue = null;
            so.FindProperty("title").stringValue = title;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        AssetDatabase.SaveAssets();
    }

    /// <summary>The duck's dirt material with a plain white clean texture: the type's clean colour is the toy's colour.</summary>
    static Material ToyMaterial()
    {
        string path = ToyDir + "ToyDirty.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/DuckDirty.mat"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_BaseMap", null);
        EditorUtility.SetDirty(material);
        return material;
    }

    static CleanableSurface ToyPrefab(string toy, Material dirt)
    {
        var source = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ToyDir + toy + ".glb"));
        try
        {
            Transform body = FindDeep(source.transform, toy + "Body");
            var root = new GameObject(toy);
            try
            {
                root.AddComponent<MeshFilter>().sharedMesh = BodyMesh(toy, body);
                root.AddComponent<MeshRenderer>().sharedMaterial = dirt;
                root.AddComponent<MeshCollider>().sharedMesh = root.GetComponent<MeshFilter>().sharedMesh;
                root.AddComponent<CleanableSurface>();
                root.AddComponent<DuckTurntable>();

                foreach (MeshRenderer detail in source.GetComponentsInChildren<MeshRenderer>())
                {
                    if (detail.transform == body) continue;
                    var copy = new GameObject(detail.name);
                    copy.transform.SetParent(root.transform, false);
                    copy.transform.SetPositionAndRotation(ToyFacing * detail.transform.position, ToyFacing * detail.transform.rotation);
                    copy.transform.localScale = detail.transform.lossyScale;
                    copy.AddComponent<MeshFilter>().sharedMesh = detail.GetComponent<MeshFilter>().sharedMesh;
                    copy.AddComponent<MeshRenderer>().sharedMaterial = detail.sharedMaterial;
                }
                return PrefabUtility.SaveAsPrefabAsset(root, ToyDir + toy + ".prefab").GetComponent<CleanableSurface>();
            }
            finally { Object.DestroyImmediate(root); }
        }
        finally { Object.DestroyImmediate(source); }
    }

    /// <summary>The body as a readable mesh asset in toy space (node transform and facing baked in), with uv copied to uv2 for the dirt mask.</summary>
    static Mesh BodyMesh(string toy, Transform body)
    {
        Mesh imported = body.GetComponent<MeshFilter>().sharedMesh;
        var mesh = Object.Instantiate(imported);
        mesh.name = toy + "_Mesh";
        Matrix4x4 toToy = Matrix4x4.Rotate(ToyFacing) * body.localToWorldMatrix;
        Vector3[] vertices = mesh.vertices, normals = mesh.normals;
        for (int i = 0; i < vertices.Length; i++)
        {
            vertices[i] = toToy.MultiplyPoint3x4(vertices[i]);
            normals[i] = toToy.MultiplyVector(normals[i]).normalized;
        }
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv2 = mesh.uv;
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();

        string path = ToyDir + toy + "_Mesh.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, existing);
        Object.DestroyImmediate(mesh);
        return existing;
    }
}
