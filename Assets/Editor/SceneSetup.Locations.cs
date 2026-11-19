using DuckWash.Gameplay;
using DuckWash.Locations;
using UnityEditor;
using UnityEngine;

public static partial class SceneSetup
{
    const string LocationDir = "Assets/Data/Locations/";
    const string EnvironmentDir = "Assets/Models/Environments/";

    static void SetupLocations(WashStation station)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Data/Locations")) AssetDatabase.CreateFolder("Assets/Data", "Locations");
        if (!AssetDatabase.IsValidFolder("Assets/Models/Environments")) AssetDatabase.CreateFolder("Assets/Models", "Environments");

        DuckType pirate = AssetDatabase.LoadAssetAtPath<DuckType>(DuckTypeDir + "1_Pirate.asset");
        DuckType neon = AssetDatabase.LoadAssetAtPath<DuckType>(DuckTypeDir + "2_Neon.asset");
        DuckType gold = AssetDatabase.LoadAssetAtPath<DuckType>(DuckTypeDir + "3_Gold.asset");

        var locations = new[]
        {
            Location("0_Bathtub", "bathtub", "Küvet", "Her şeyin başladığı yer.", "shower", 0, 1f, null, new Color(0.55f, 0.8f, 0.95f), BuildBathDay()),
            Location("1_KiddiePool", "kiddie_pool", "Çocuk Havuzu", "Güneş, şişme simitler ve plaj topları.", "splash", 50, 1.5f, null, new Color(0.62f, 0.88f, 0.98f), BuildPool()),
            Location("2_HotSpring", "hot_spring", "Kaplıca", "Buharlı taşlar arasında rahatlatıcı bir yıkama.", "fire", 150, 2.5f, gold, new Color(0.78f, 0.84f, 0.8f), BuildSpring()),
            Location("3_PirateShip", "pirate_ship", "Korsan Gemisi", "Güvertede ördek yıkamak korsan işidir.", "pirate_flag", 400, 4f, pirate, new Color(0.45f, 0.62f, 0.8f), BuildShip()),
            Location("4_SpaceStation", "space_station", "Uzay İstasyonu", "Yerçekimsiz köpük, neon ışıklar.", "zap", 1000, 7f, neon, new Color(0.06f, 0.07f, 0.16f), BuildSpace()),
        };
        AssetDatabase.SaveAssets();

        GameObject go = Child("Locations");
        var manager = Ensure<LocationManager>(go);
        Transform anchor = go.transform.Find("EnvironmentAnchor");
        if (anchor == null)
        {
            anchor = new GameObject("EnvironmentAnchor").transform;
            anchor.SetParent(go.transform, false);
        }
        var so = new SerializedObject(manager);
        so.FindProperty("station").objectReferenceValue = station;
        so.FindProperty("environmentAnchor").objectReferenceValue = anchor;
        so.FindProperty("sceneCamera").objectReferenceValue = Camera.main;
        SerializedProperty tub = so.FindProperty("defaultTub");
        tub.arraySize = 2;
        tub.GetArrayElementAtIndex(0).objectReferenceValue = GameObject.Find("Bathtub");
        tub.GetArrayElementAtIndex(1).objectReferenceValue = GameObject.Find("Water");
        Transform belt = GameObject.Find("DuckBelt").transform;
        so.FindProperty("belt").objectReferenceValue = belt;
        so.FindProperty("beltTrack").objectReferenceValue = belt.Find("Belt").gameObject;
        SerializedProperty list = so.FindProperty("locations");
        list.arraySize = locations.Length;
        for (int i = 0; i < locations.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = locations[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static LocationDefinition Location(string file, string id, string title, string description, string icon, int ducks, float multiplier,
        DuckType featured, Color background, GameObject environment)
    {
        string path = LocationDir + file + ".asset";
        var location = AssetDatabase.LoadAssetAtPath<LocationDefinition>(path);
        if (location == null)
        {
            location = ScriptableObject.CreateInstance<LocationDefinition>();
            AssetDatabase.CreateAsset(location, path);
        }
        var so = new SerializedObject(location);
        so.FindProperty("id").stringValue = id;
        so.FindProperty("title").stringValue = title;
        so.FindProperty("description").stringValue = description;
        so.FindProperty("icon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Icons/" + icon + ".png");
        so.FindProperty("ducksRequired").intValue = ducks;
        so.FindProperty("coinMultiplier").floatValue = multiplier;
        so.FindProperty("featuredType").objectReferenceValue = featured;
        so.FindProperty("background").colorValue = background;
        so.FindProperty("environment").objectReferenceValue = environment;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(location);
        return location;
    }

    /// <summary>Builds a placeholder environment once; an existing prefab (e.g. the user's final model) is kept.</summary>
    static GameObject Environment(string name, System.Action<Transform> build)
    {
        string path = EnvironmentDir + name + ".prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;
        var root = new GameObject(name);
        build(root.transform);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static Material EnvMat(string name, Color color, float emission = 0f) => MakeMat(EnvironmentDir + name + ".mat", color, emission);

    // The user's bathroom (bath_day.glb). The model's tub water is lined up with the game's water level
    // (y −0.36, duck at the origin), the room is turned so the tub steps face the camera like the reference
    // shot, the toad in the tub is hidden (the duck takes its place) and the waiting ducks sit on the shelf.
    const float BathScale = 0.62f;
    static readonly Vector3 BathWaterTop = new Vector3(-1.314f, 1.25f, 0.493f); // model space, centre of the water surface

    static GameObject BuildBathDay() => Environment("BathDay", root =>
    {
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(EnvironmentDir + "BathDay/bath_day.glb"));
        model.transform.SetParent(root, false);
        model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        model.transform.localScale = Vector3.one * BathScale;
        model.transform.localPosition = new Vector3(0f, -0.36f, 0.1f) - model.transform.localRotation * (BathWaterTop * BathScale);
        string[] hidden = { "Jabka", "Utka", "UtkaNos", "Flyaga", "Flyaga_probka", "Shampun_battle", "Shampun", "Shampun_krishka" };
        foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
            if (System.Array.IndexOf(hidden, t.name) >= 0) t.gameObject.SetActive(false);

        var cameraPose = new GameObject("CameraPose").transform;
        cameraPose.SetParent(root, false);
        cameraPose.localPosition = new Vector3(0f, 0.95f, -3.35f);
        cameraPose.localRotation = Quaternion.LookRotation(new Vector3(0f, 0.15f, 0.2f) - cameraPose.localPosition);

        // Belt slots sit at (−0.45 − i·0.36, −0.12, 2.4) from the belt root: this puts them on the lower shelf.
        var beltPose = new GameObject("BeltPose").transform;
        beltPose.SetParent(root, false);
        beltPose.localPosition = new Vector3(0.85f, 0.89f, -1.69f);

        var layout = root.gameObject.AddComponent<DuckWash.Locations.EnvironmentLayout>();
        var so = new SerializedObject(layout);
        so.FindProperty("cameraPose").objectReferenceValue = cameraPose;
        so.FindProperty("beltPose").objectReferenceValue = beltPose;
        so.FindProperty("hideBeltTrack").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
    });

    static GameObject BuildPool() => Environment("KiddiePool", root =>
    {
        Part(PrimitiveType.Sphere, root, new Vector3(1.05f, -0.15f, 1.2f), Vector3.zero, Vector3.one * 0.35f, EnvMat("BallRed", new Color(0.95f, 0.3f, 0.3f)));
        Part(PrimitiveType.Sphere, root, new Vector3(-1.1f, -0.2f, 0.4f), Vector3.zero, Vector3.one * 0.3f, EnvMat("BallBlue", new Color(0.3f, 0.6f, 1f)));
        Part(PrimitiveType.Cylinder, root, new Vector3(1.1f, -0.3f, 2.4f), Vector3.zero, new Vector3(0.5f, 0.05f, 0.5f), EnvMat("RingPink", new Color(1f, 0.55f, 0.75f)));
        Part(PrimitiveType.Cylinder, root, new Vector3(0.9f, 0.5f, 3.2f), Vector3.zero, new Vector3(0.04f, 0.8f, 0.04f), EnvMat("Pole", new Color(0.9f, 0.9f, 0.9f)));
        Part(PrimitiveType.Cylinder, root, new Vector3(0.9f, 1.3f, 3.2f), Vector3.zero, new Vector3(1.1f, 0.04f, 1.1f), EnvMat("Umbrella", new Color(1f, 0.8f, 0.2f)));
    });

    static GameObject BuildSpring() => Environment("HotSpring", root =>
    {
        Material rock = EnvMat("Rock", new Color(0.45f, 0.45f, 0.48f));
        Part(PrimitiveType.Sphere, root, new Vector3(1.1f, -0.3f, 0.6f), new Vector3(0, 30, 0), new Vector3(0.5f, 0.3f, 0.45f), rock);
        Part(PrimitiveType.Sphere, root, new Vector3(-1.15f, -0.3f, 1.4f), new Vector3(0, 70, 0), new Vector3(0.55f, 0.35f, 0.5f), rock);
        Part(PrimitiveType.Sphere, root, new Vector3(1.0f, -0.25f, 2.6f), Vector3.zero, new Vector3(0.6f, 0.4f, 0.5f), rock);
        Part(PrimitiveType.Cube, root, new Vector3(0.95f, 0.45f, 3.1f), Vector3.zero, new Vector3(0.2f, 0.3f, 0.2f), EnvMat("Lantern", new Color(1f, 0.6f, 0.25f), 1.5f));
    });

    static GameObject BuildShip() => Environment("PirateShip", root =>
    {
        Material wood = EnvMat("Wood", new Color(0.45f, 0.28f, 0.14f));
        Part(PrimitiveType.Cube, root, new Vector3(0f, -0.55f, 1f), Vector3.zero, new Vector3(3.2f, 0.1f, 5f), wood);
        Part(PrimitiveType.Cylinder, root, new Vector3(1.05f, 1f, 3.2f), Vector3.zero, new Vector3(0.08f, 1.6f, 0.08f), wood);
        Part(PrimitiveType.Cube, root, new Vector3(1.05f, 1.4f, 3.15f), Vector3.zero, new Vector3(0.9f, 1f, 0.02f), EnvMat("Sail", new Color(0.95f, 0.92f, 0.85f)));
        Part(PrimitiveType.Cube, root, new Vector3(1.2f, 2.45f, 3.2f), Vector3.zero, new Vector3(0.35f, 0.22f, 0.02f), EnvMat("Flag", new Color(0.08f, 0.08f, 0.1f)));
    });

    static GameObject BuildSpace() => Environment("SpaceStation", root =>
    {
        Part(PrimitiveType.Sphere, root, new Vector3(1.2f, 1.4f, 4.5f), Vector3.zero, Vector3.one * 0.9f, EnvMat("PlanetPurple", new Color(0.6f, 0.35f, 1f), 0.6f));
        Part(PrimitiveType.Sphere, root, new Vector3(-1.3f, 0.9f, 3.8f), Vector3.zero, Vector3.one * 0.4f, EnvMat("PlanetCyan", new Color(0.3f, 0.9f, 1f), 0.6f));
        Material star = EnvMat("Star", new Color(1f, 1f, 0.85f), 3f);
        var random = new System.Random(7);
        for (int i = 0; i < 24; i++)
            Part(PrimitiveType.Sphere, root, new Vector3((float)random.NextDouble() * 3.6f - 1.8f, (float)random.NextDouble() * 2.2f + 0.2f, 3f + (float)random.NextDouble() * 2f),
                Vector3.zero, Vector3.one * 0.04f, star);
    });
}
