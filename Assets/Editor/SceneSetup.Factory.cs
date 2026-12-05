using DuckWash.Cleaning;
using DuckWash.Collection;
using DuckWash.Economy;
using DuckWash.Factory;
using DuckWash.Gameplay;
using DuckWash.Items;
using DuckWash.Save;
using DuckWash.UI;
using DuckWash.Upgrades;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The bathroom factory: removes the old locations, robot and belt, creates the machine and auto-feed data,
/// builds the room (placeholder shapes until the Blender models replace them), the glass, both machines,
/// the camera poses and hotspots, and wires every factory component.
/// World layout (top view): hand-wash tub at the origin, glass behind its far end (+z), collector top-left, washer top-right.
/// </summary>
public static partial class SceneSetup
{
    const string MachineDir = "Assets/Data/Machines/";
    const string ItemDir = "Assets/Data/Items/";
    const string FactoryModelDir = "Assets/Models/Factory/";
    const float FloorY = -1.65f;

    public static readonly Vector3 CollectorPosition = new Vector3(-2.6f, FloorY, 7.5f);
    public static readonly Vector3 WasherPosition = new Vector3(2.6f, FloorY, 7.5f);

    static void SetupFactory(WashStation station, GameObject progression)
    {
        RemoveOldSystems();
        int glassLayer = EnsureLayer("Glass");
        int hotspotLayer = EnsureLayer("Hotspot");
        EnsureFolder("Assets/Data", "Machines");
        EnsureFolder("Assets/Models", "Factory");
        EnsureFolder("Assets/Models/Factory", "Placeholder");

        var wallet = Object.FindAnyObjectByType<Wallet>();
        var items = Object.FindAnyObjectByType<ItemManager>();
        var brush = Object.FindAnyObjectByType<CleaningBrush>();
        var hud = Object.FindAnyObjectByType<GameHUD>();
        var save = Object.FindAnyObjectByType<GameSave>();
        Object duckPrefab = new SerializedObject(station).FindProperty("duckPrefab").objectReferenceValue;

        // ── data ──
        UpgradeDefinition rare = MoveRareChance();
        UpgradeDefinition cSpeed = Machine("CollectorSpeed", "collector.speed", "Toplama Hızı", "Ördek getirme aralığı.", "zap", 30, 60, 1.38f);
        UpgradeDefinition cBatch = Machine("CollectorBatch", "collector.batch", "Toplu Getirme", "Bir seferde gelen ördek.", "duck", 18, 150, 1.55f);
        UpgradeDefinition gCap = Machine("GlassCapacity", "collector.glass", "Cam Kapasitesi", "Camın arkasında bekleyen ördek.", "sparkles", 30, 80, 1.4f);
        UpgradeDefinition wSpeed = Machine("WasherSpeed", "washer.speed", "Yıkama Hızı", "Bir ördeğin yıkanma süresi.", "zap", 30, 120, 1.4f);
        UpgradeDefinition wSlots = Machine("WasherSlots", "washer.slots", "Paralel Yuva", "Aynı anda yıkanan ördek.", "bubbles", 6, 300, 2.6f);
        UpgradeDefinition wValue = Machine("WasherValue", "washer.value", "Yıkama Değeri", "Makinede yıkanan ördeğin altını.", "money_bag", 30, 200, 1.45f);
        UpgradeDefinition wQueue = Machine("WasherQueue", "washer.queue", "Sıra Kapasitesi", "Yıkayıcı önünde bekleyen ördek.", "duck", 30, 100, 1.35f);
        ItemDefinition latch = FeedItem("6_Latch", "latch", "Kapı Mandalı", "Yıkamadan 3 sn sonra sıradaki ördek kendiliğinden gelir.", 2000, 3f);
        ItemDefinition springLid = FeedItem("7_SpringLid", "spring_lid", "Yaylı Kapak", "Sıradaki ördek 1 sn sonra gelir.", 25000, 1f);
        ItemDefinition flow = FeedItem("8_Flow", "flow", "Sürekli Akış", "Sıradaki ördek hemen gelir.", 250000, 0f);
        AssetDatabase.SaveAssets();
        AddItems(items, latch, springLid, flow);

        // ── scene ──
        Camera.main.backgroundColor = new Color(0.984f, 0.937f, 0.953f); // tile background #FBEFF3
        GameObject factory = Child("Factory");
        BuildRoom(factory.transform);

        Transform glassRoot = ChildOf(factory.transform, "Glass");
        BuildGlass(glassRoot, glassLayer, out Collider glassCollider, out Transform glassOrigin, out Transform glassInlet);
        Transform collectorRoot = ChildOf(factory.transform, "Collector");
        collectorRoot.position = CollectorPosition;
        BuildCollectorPlaceholder(collectorRoot);
        Transform washerRoot = ChildOf(factory.transform, "Washer");
        washerRoot.position = WasherPosition;
        BuildWasherPlaceholder(washerRoot, out Transform queueOrigin, out Transform queueInlet, out Transform popupPoint);

        Transform poses = ChildOf(factory.transform, "Poses");
        Transform[] poseArray =
        {
            Pose(poses, "Overview", new Vector3(0f, 15.2f, -3.4f), new Vector3(0f, FloorY, 4.1f)),
            Pose(poses, "Hand", new Vector3(0f, 1.55f, -3.1f), Quaternion.Euler(27.55f, 0f, 0f)),
            Pose(poses, "Collector", CollectorPosition + new Vector3(0f, 3.6f, -7.6f), Quaternion.Euler(27f, 0f, 0f)),
            Pose(poses, "Washer", WasherPosition + new Vector3(0f, 3.6f, -7.6f), Quaternion.Euler(27f, 0f, 0f)),
        };

        Transform hotspotRoot = ChildOf(factory.transform, "Hotspots");
        Collider[] hotspots =
        {
            Hotspot(hotspotRoot, "Hand", new Vector3(0f, -0.7f, 1.0f), new Vector3(2.8f, 2f, 7.2f), hotspotLayer),
            Hotspot(hotspotRoot, "Collector", CollectorPosition + new Vector3(0f, 1.3f, 0f), new Vector3(3f, 3f, 2.8f), hotspotLayer),
            Hotspot(hotspotRoot, "Washer", WasherPosition + new Vector3(0f, 1.3f, -0.4f), new Vector3(3f, 3f, 3.6f), hotspotLayer),
        };

        Transform plates = ChildOf(factory.transform, "PlateAnchors");
        Anchor(plates, "Hand", new Vector3(0f, 0.3f, -1.2f));
        Anchor(plates, "Collector", CollectorPosition + new Vector3(0f, 0.3f, -1.9f));
        Anchor(plates, "Washer", WasherPosition + new Vector3(0f, 0.3f, -2.4f));

        // ── components ──
        var machines = Ensure<MachineUpgrades>(progression);
        var glass = Ensure<GlassStorage>(glassRoot.gameObject);
        var collector = Ensure<CollectorMachine>(collectorRoot.gameObject);
        var washer = Ensure<WasherMachine>(washerRoot.gameObject);
        var areas = Ensure<AreaView>(factory);
        var hotspotInput = Ensure<AreaHotspots>(factory);
        var glassTap = Ensure<GlassTap>(factory);
        var autoFeed = Ensure<AutoFeed>(factory);

        var mso = new SerializedObject(machines);
        mso.FindProperty("wallet").objectReferenceValue = wallet;
        mso.FindProperty("collectorSpeed").objectReferenceValue = cSpeed;
        mso.FindProperty("collectorBatch").objectReferenceValue = cBatch;
        mso.FindProperty("glassCapacity").objectReferenceValue = gCap;
        mso.FindProperty("rareChance").objectReferenceValue = rare;
        mso.FindProperty("washerSpeed").objectReferenceValue = wSpeed;
        mso.FindProperty("washerSlots").objectReferenceValue = wSlots;
        mso.FindProperty("washerValue").objectReferenceValue = wValue;
        mso.FindProperty("washerQueue").objectReferenceValue = wQueue;
        mso.FindProperty("station").objectReferenceValue = station;
        mso.FindProperty("glass").objectReferenceValue = glass;
        mso.ApplyModifiedPropertiesWithoutUndo();

        WireDisplay(glass, "display", duckPrefab, glassOrigin, glassInlet, 6, 24, 0.3f, 0.3f);
        WireDisplay(washer, "queueDisplay", duckPrefab, queueOrigin, queueInlet, 8, 24, 0.3f, 0.28f);

        Set(collector, "station", station);
        Set(collector, "glass", glass);
        Set(collector, "washer", washer);
        Set(collector, "upgrades", machines);
        Set(washer, "station", station);
        Set(washer, "upgrades", machines);
        Set(washer, "wallet", wallet);

        Set(areas, "view", Camera.main);
        Set(areas, "brush", brush);
        var aso = new SerializedObject(areas);
        SetArray(aso.FindProperty("poses"), poseArray);
        aso.ApplyModifiedPropertiesWithoutUndo();

        var hso = new SerializedObject(hotspotInput);
        hso.FindProperty("areas").objectReferenceValue = areas;
        hso.FindProperty("view").objectReferenceValue = Camera.main;
        SetArray(hso.FindProperty("hotspots"), hotspots);
        SerializedProperty targets = hso.FindProperty("targets");
        targets.arraySize = 3;
        targets.GetArrayElementAtIndex(0).enumValueIndex = (int)Area.Hand;
        targets.GetArrayElementAtIndex(1).enumValueIndex = (int)Area.Collector;
        targets.GetArrayElementAtIndex(2).enumValueIndex = (int)Area.Washer;
        hso.FindProperty("hotspotMask").intValue = 1 << hotspotLayer;
        hso.ApplyModifiedPropertiesWithoutUndo();

        var gso = new SerializedObject(glassTap);
        gso.FindProperty("areas").objectReferenceValue = areas;
        gso.FindProperty("view").objectReferenceValue = Camera.main;
        gso.FindProperty("station").objectReferenceValue = station;
        gso.FindProperty("glass").objectReferenceValue = glass;
        gso.FindProperty("hud").objectReferenceValue = hud;
        gso.FindProperty("glassCollider").objectReferenceValue = glassCollider;
        gso.FindProperty("glassMask").intValue = 1 << glassLayer;
        gso.ApplyModifiedPropertiesWithoutUndo();

        Set(autoFeed, "station", station);
        Set(autoFeed, "items", items);

        Set(station, "glass", glass);
        var bso = new SerializedObject(brush);
        bso.FindProperty("rayMask").intValue = ~(1 << hotspotLayer);
        bso.FindProperty("blockMask").intValue = 1 << glassLayer;
        bso.ApplyModifiedPropertiesWithoutUndo();

        Set(save, "machines", machines);
        Set(save, "glass", glass);
        Set(save, "washer", washer);
        Set(save, "collector", collector);

        var offline = Object.FindAnyObjectByType<OfflineEarnings>();
        Set(offline, "machines", machines);
        Set(offline, "glass", glass);
        Set(offline, "washer", washer);
        Set(offline, "collector", collector);

        Set(hud, "glass", glass);
        Set(hud, "washer", washer);
        Set(hud, "areas", areas);
        Set(hud, "washerPopupPoint", popupPoint);
    }

    // ───────────── cleanup ─────────────

    static void RemoveOldSystems()
    {
        foreach (string name in new[] { "Locations", "MiniRobot", "DuckBelt" })
        {
            GameObject old = GameObject.Find(name);
            if (old != null) Object.DestroyImmediate(old);
        }
        foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
    }

    // ───────────── data ─────────────

    static UpgradeDefinition MoveRareChance()
    {
        const string oldPath = "Assets/Data/Upgrades/RareChance.asset", newPath = MachineDir + "CollectorRare.asset";
        if (AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(newPath) == null && AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(oldPath) != null)
            AssetDatabase.MoveAsset(oldPath, newPath);
        var rare = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(newPath);
        var so = new SerializedObject(rare);
        so.FindProperty("id").stringValue = "collector.rare";
        so.FindProperty("title").stringValue = "Nadir Oyuncak Şansı";
        so.FindProperty("description").stringValue = "Toplayıcının nadir oyuncak getirme şansı.";
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(rare);
        return rare;
    }

    static UpgradeDefinition Machine(string file, string id, string title, string description, string icon, int maxLevel, int baseCost, float growth)
    {
        string path = MachineDir + file + ".asset";
        var upgrade = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(path);
        if (upgrade == null)
        {
            upgrade = ScriptableObject.CreateInstance<UpgradeDefinition>();
            AssetDatabase.CreateAsset(upgrade, path);
        }
        var so = new SerializedObject(upgrade);
        so.FindProperty("id").stringValue = id;
        so.FindProperty("title").stringValue = title;
        so.FindProperty("description").stringValue = description;
        so.FindProperty("icon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Icons/" + icon + ".png");
        so.FindProperty("maxLevel").intValue = maxLevel;
        so.FindProperty("baseCost").intValue = baseCost;
        so.FindProperty("costGrowth").floatValue = growth;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(upgrade);
        return upgrade;
    }

    static ItemDefinition FeedItem(string file, string id, string title, string description, int cost, float delay)
    {
        string path = ItemDir + file + ".asset";
        var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemDefinition>();
            AssetDatabase.CreateAsset(item, path);
        }
        var so = new SerializedObject(item);
        so.FindProperty("id").stringValue = id;
        so.FindProperty("title").stringValue = title;
        so.FindProperty("description").stringValue = description;
        so.FindProperty("icon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Icons/play.png");
        so.FindProperty("kind").enumValueIndex = (int)ItemDefinition.ItemKind.Facility;
        so.FindProperty("cost").intValue = cost;
        so.FindProperty("feedDelay").floatValue = delay;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(item);
        return item;
    }

    static void AddItems(ItemManager items, params ItemDefinition[] extra)
    {
        var so = new SerializedObject(items);
        SerializedProperty list = so.FindProperty("items");
        foreach (ItemDefinition item in extra)
        {
            bool listed = false;
            for (int i = 0; i < list.arraySize; i++) listed |= list.GetArrayElementAtIndex(i).objectReferenceValue == item;
            if (listed) continue;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = item;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ───────────── scene helpers ─────────────

    static int EnsureLayer(string name)
    {
        int layer = LayerMask.NameToLayer(name);
        if (layer >= 0) return layer;
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty slot = layers.GetArrayElementAtIndex(i);
            if (!string.IsNullOrEmpty(slot.stringValue)) continue;
            slot.stringValue = name;
            tagManager.ApplyModifiedPropertiesWithoutUndo();
            return i;
        }
        Debug.LogError("SceneSetup: no free layer for " + name);
        return 0;
    }

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }

    static Transform ChildOf(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        if (child == null)
        {
            child = new GameObject(name).transform;
            child.SetParent(parent, false);
        }
        return child;
    }

    /// <summary>Destroys and recreates a child, for generated content.</summary>
    static Transform FreshChild(Transform parent, string name)
    {
        Transform old = parent.Find(name);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var child = new GameObject(name).transform;
        child.SetParent(parent, false);
        return child;
    }

    static Transform Pose(Transform parent, string name, Vector3 position, Vector3 lookAt) =>
        Pose(parent, name, position, Quaternion.LookRotation(lookAt - position));

    static Transform Pose(Transform parent, string name, Vector3 position, Quaternion rotation)
    {
        Transform pose = ChildOf(parent, name);
        pose.SetPositionAndRotation(position, rotation);
        return pose;
    }

    static Transform Anchor(Transform parent, string name, Vector3 position)
    {
        Transform anchor = ChildOf(parent, name);
        anchor.position = position;
        return anchor;
    }

    static Collider Hotspot(Transform parent, string name, Vector3 center, Vector3 size, int layer)
    {
        Transform t = ChildOf(parent, name);
        t.gameObject.layer = layer;
        t.position = center;
        var box = Ensure<BoxCollider>(t.gameObject);
        box.size = size;
        box.center = Vector3.zero;
        return box;
    }

    static void WireDisplay(Object owner, string field, Object duckPrefab, Transform origin, Transform inlet, int columns, int maxShown, float spacing, float scale)
    {
        var so = new SerializedObject(owner);
        SerializedProperty display = so.FindProperty(field);
        display.FindPropertyRelative("duckPrefab").objectReferenceValue = duckPrefab;
        display.FindPropertyRelative("origin").objectReferenceValue = origin;
        display.FindPropertyRelative("inlet").objectReferenceValue = inlet;
        display.FindPropertyRelative("columns").intValue = columns;
        display.FindPropertyRelative("maxShown").intValue = maxShown;
        display.FindPropertyRelative("spacing").floatValue = spacing;
        display.FindPropertyRelative("duckScale").floatValue = scale;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetArray(SerializedProperty property, Object[] values)
    {
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    static Material FactoryMat(string name, Color color, float smoothness = 0.35f)
    {
        Material material = MakeMat(FactoryModelDir + "Placeholder/" + name + ".mat", color, 0f);
        material.SetFloat("_Smoothness", smoothness);
        return material;
    }

    static Material GlassMat()
    {
        Material material = FactoryMat("GlassAqua", new Color(0.5f, 0.77f, 0.85f, 0.28f), 0.9f);
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 0f);
        material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        return material;
    }

    // ───────────── placeholder geometry (replaced by the Blender models in Round 2) ─────────────

    static readonly Color TileWhite = new Color(0.98f, 0.96f, 0.97f);
    static readonly Color BlushPink = new Color(0.97f, 0.8f, 0.86f);
    static readonly Color Pink = new Color(0.88f, 0.27f, 0.48f);

    static void BuildRoom(Transform factory)
    {
        Transform room = FreshChild(factory, "Room");
        Material white = FactoryMat("TileWhite", TileWhite);
        Material blush = FactoryMat("TileBlush", BlushPink);
        Material pink = FactoryMat("Pink", Pink);
        // Floor: white with a blush checker band, 10 × 15 m.
        Part(PrimitiveType.Cube, room, new Vector3(0f, FloorY - 0.05f, 3f), Vector3.zero, new Vector3(10f, 0.1f, 15f), white);
        for (int x = -4; x <= 4; x += 2)
            for (int z = -4; z <= 10; z += 2)
                Part(PrimitiveType.Cube, room, new Vector3(x + ((z / 2) % 2 == 0 ? 0.5f : -0.5f), FloorY - 0.04f, z + 0.5f), Vector3.zero, new Vector3(1f, 0.1f, 1f), blush);
        // Walls: blush back wall, white side walls with a pink band.
        Part(PrimitiveType.Cube, room, new Vector3(0f, FloorY + 2f, 10.5f), Vector3.zero, new Vector3(10f, 4f, 0.2f), blush);
        foreach (float side in new[] { -5.1f, 5.1f })
        {
            Part(PrimitiveType.Cube, room, new Vector3(side, FloorY + 2f, 3f), Vector3.zero, new Vector3(0.2f, 4f, 15f), white);
            Part(PrimitiveType.Cube, room, new Vector3(side * 0.99f, FloorY + 0.6f, 3f), Vector3.zero, new Vector3(0.05f, 0.2f, 15f), pink);
        }
        // Steps in front of the tub.
        Part(PrimitiveType.Cube, room, new Vector3(0f, FloorY + 0.15f, -2.35f), Vector3.zero, new Vector3(1.6f, 0.3f, 0.5f), white);
        Part(PrimitiveType.Cube, room, new Vector3(0f, FloorY + 0.45f, -2.05f), Vector3.zero, new Vector3(1.6f, 0.3f, 0.3f), white);
    }

    static void BuildGlass(Transform root, int glassLayer, out Collider collider, out Transform origin, out Transform inlet)
    {
        Transform model = FreshChild(root, "Model");
        Material white = FactoryMat("TileWhite", TileWhite);
        Material pink = FactoryMat("Pink", Pink);
        // Shelf the ducks wait on, and the glass in a pink frame.
        Part(PrimitiveType.Cube, model, new Vector3(0f, -0.95f, 3.85f), Vector3.zero, new Vector3(2.3f, 1.4f, 1.6f), white);
        Part(PrimitiveType.Cube, model, new Vector3(0f, 0.25f, 3.05f), Vector3.zero, new Vector3(2.2f, 1f, 0.03f), GlassMat());
        Part(PrimitiveType.Cube, model, new Vector3(0f, 0.78f, 3.05f), Vector3.zero, new Vector3(2.3f, 0.07f, 0.08f), pink);
        foreach (float x in new[] { -1.12f, 1.12f })
            Part(PrimitiveType.Cube, model, new Vector3(x, 0.25f, 3.05f), Vector3.zero, new Vector3(0.07f, 1.06f, 0.08f), pink);

        Transform hit = ChildOf(root, "GlassCollider");
        hit.gameObject.layer = glassLayer;
        hit.position = new Vector3(0f, 0.25f, 3.05f);
        var box = Ensure<BoxCollider>(hit.gameObject);
        box.size = new Vector3(2.2f, 1f, 0.1f);
        collider = box;

        origin = ChildOf(root, "SlotOrigin");
        origin.SetPositionAndRotation(new Vector3(-0.75f, -0.2f, 3.35f), Quaternion.Euler(0f, 0f, 0f));
        inlet = ChildOf(root, "Inlet");
        inlet.position = new Vector3(-1.3f, 0.7f, 4.6f);
    }

    static void BuildCollectorPlaceholder(Transform root)
    {
        Transform model = FreshChild(root, "Model");
        Material white = FactoryMat("TileWhite", TileWhite);
        Material pink = FactoryMat("Pink", Pink);
        Material blush = FactoryMat("TileBlush", BlushPink);
        Part(PrimitiveType.Cube, model, new Vector3(0f, 1.1f, 0f), Vector3.zero, new Vector3(2.2f, 2.2f, 1.8f), white);
        Part(PrimitiveType.Cylinder, model, new Vector3(0f, 2.55f, 0f), Vector3.zero, new Vector3(1.6f, 0.35f, 1.6f), pink);
        Part(PrimitiveType.Cube, model, new Vector3(0f, 1.1f, -0.92f), Vector3.zero, new Vector3(1.4f, 0.8f, 0.05f), blush);
        // Pipes toward the glass (front-right) and the washer queue (right).
        Part(PrimitiveType.Cylinder, model, new Vector3(0.95f, 2.3f, -1.4f), new Vector3(90f, 0f, -35f), new Vector3(0.22f, 1.2f, 0.22f), pink);
        Part(PrimitiveType.Cylinder, model, new Vector3(2.6f, 0.9f, -1.0f), new Vector3(0f, 0f, 90f), new Vector3(0.22f, 1.5f, 0.22f), pink);
    }

    static void BuildWasherPlaceholder(Transform root, out Transform queueOrigin, out Transform queueInlet, out Transform popupPoint)
    {
        Transform model = FreshChild(root, "Model");
        Material white = FactoryMat("TileWhite", TileWhite);
        Material pink = FactoryMat("Pink", Pink);
        Part(PrimitiveType.Cube, model, new Vector3(0f, 1.2f, 0f), Vector3.zero, new Vector3(2.3f, 2.4f, 1.8f), white);
        Part(PrimitiveType.Cylinder, model, new Vector3(0f, 1.3f, -0.92f), new Vector3(90f, 0f, 0f), new Vector3(1.3f, 0.04f, 1.3f), pink);
        Part(PrimitiveType.Cylinder, model, new Vector3(0f, 1.3f, -0.96f), new Vector3(90f, 0f, 0f), new Vector3(1.05f, 0.02f, 1.05f), GlassMat());

        queueOrigin = ChildOf(root, "QueueOrigin");
        queueOrigin.SetPositionAndRotation(root.position + new Vector3(1.05f, 0.2f, -1.4f), Quaternion.Euler(0f, 180f, 0f));
        queueInlet = ChildOf(root, "QueueInlet");
        queueInlet.position = root.position + new Vector3(-1.6f, 0.9f, -1.0f);
        popupPoint = ChildOf(root, "PopupPoint");
        popupPoint.position = root.position + new Vector3(0f, 2.2f, -1f);
    }
}
