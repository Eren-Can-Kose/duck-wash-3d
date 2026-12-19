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
/// builds the room and machines from the Blender models (Assets/Models/Factory), the glass, both machines,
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
        SetupToys();

        var wallet = Object.FindAnyObjectByType<Wallet>();
        var items = Object.FindAnyObjectByType<ItemManager>();
        var brush = Object.FindAnyObjectByType<CleaningBrush>();
        var hud = Object.FindAnyObjectByType<GameHUD>();
        var save = Object.FindAnyObjectByType<GameSave>();
        Object duckPrefab = new SerializedObject(station).FindProperty("duckPrefab").objectReferenceValue;

        // ── data ──
        UpgradeDefinition rare = MoveRareChance();
        UpgradeDefinition cSpeed = Machine("CollectorSpeed", "collector.speed", "Toplama Hızı", "Ördek getirme aralığı.", "zap", 8, 7500, 2.2f);
        UpgradeDefinition cBatch = Machine("CollectorBatch", "collector.batch", "Toplu Getirme", "Bir seferde gelen ördek.", "duck", 1, 6000000, 2f);
        UpgradeDefinition gCap = Machine("GlassCapacity", "collector.glass", "Cam Kapasitesi", "Camın arkasında bekleyen ördek.", "sparkles", 30, 80, 1.4f);
        UpgradeDefinition wSpeed = Machine("WasherSpeed", "washer.speed", "Yıkama Hızı", "Bir ördeğin yıkanma süresi.", "zap", 8, 15000, 2.2f);
        UpgradeDefinition wSlots = Machine("WasherSlots", "washer.slots", "Paralel Yuva", "Aynı anda yıkanan ördek.", "bubbles", 3, 300000, 6f);
        UpgradeDefinition wValue = Machine("WasherValue", "washer.value", "Yıkama Değeri", "Makinede yıkanan ördeğin altını.", "money_bag", 30, 250, 1.6f);
        UpgradeDefinition wQueue = Machine("WasherQueue", "washer.queue", "Sıra Kapasitesi", "Yıkayıcı önünde bekleyen ördek.", "duck", 30, 100, 1.35f);
        ItemDefinition latch = FeedItem("6_Latch", "latch", "Kapı Mandalı", "Yıkamadan 2 sn sonra sıradaki ördek kendiliğinden gelir.", 2000, 2f);
        ItemDefinition springLid = FeedItem("7_SpringLid", "spring_lid", "Yaylı Kapak", "Sıradaki ördek 1 sn sonra gelir.", 25000, 1f);
        ItemDefinition flow = FeedItem("8_Flow", "flow", "Sürekli Akış", "Sıradaki ördek hemen gelir.", 250000, 0f);
        AssetDatabase.SaveAssets();
        ItemDefinition spin = SpinItem("9_Turntable", "turntable", "Döner Tabla", "Ördek kendi kendine döner; basılı tutarken kirli yerleri süngerin altına getirir ve 2 kat hızlı temizler.", 1200, 80f, 2f);
        AssetDatabase.SaveAssets();
        AddItems(items, spin, latch, springLid, flow);

        // ── scene ──
        Camera.main.clearFlags = CameraClearFlags.SolidColor;
        Camera.main.backgroundColor = new Color(0.984f, 0.937f, 0.953f); // tile background #FBEFF3
        GameObject factory = Child("Factory");
        BuildRoom(factory.transform);

        Transform glassRoot = ChildOf(factory.transform, "Glass");
        BuildGlass(glassRoot, glassLayer, out Collider glassCollider, out Transform glassOrigin, out Transform glassInlet);
        Transform collectorRoot = ChildOf(factory.transform, "Collector");
        collectorRoot.position = CollectorPosition;
        BuildCollector(collectorRoot, out Transform[] glassPath, out Transform[] washerPath);
        Transform washerRoot = ChildOf(factory.transform, "Washer");
        washerRoot.position = WasherPosition;
        BuildWasher(washerRoot, out Transform queueOrigin, out Transform queueInlet, out Transform popupPoint);

        Transform poses = ChildOf(factory.transform, "Poses");
        Transform[] poseArray =
        {
            Pose(poses, "Overview", new Vector3(0f, 15.2f, -3.4f), new Vector3(0f, FloorY, 4.1f)),
            Pose(poses, "Hand", new Vector3(0f, 1.55f, -3.1f), Quaternion.Euler(27.55f, 0f, 0f)),
            Pose(poses, "Collector", CollectorPosition + new Vector3(0f, 5.6f, -10.5f), Quaternion.Euler(32.5f, 0f, 0f)),
            Pose(poses, "Washer", WasherPosition + new Vector3(0f, 6.6f, -11.5f), Quaternion.Euler(40.8f, 0f, 0f)),
        };

        Transform hotspotRoot = ChildOf(factory.transform, "Hotspots");
        Collider[] hotspots =
        {
            Hotspot(hotspotRoot, "Hand", new Vector3(0f, -0.7f, 1.0f), new Vector3(2.8f, 2f, 7.2f), hotspotLayer),
            Hotspot(hotspotRoot, "Collector", CollectorPosition + new Vector3(0f, 1.3f, 0f), new Vector3(3f, 3f, 2.8f), hotspotLayer),
            Hotspot(hotspotRoot, "Washer", WasherPosition + new Vector3(0f, 1.3f, -0.4f), new Vector3(3f, 3f, 3.6f), hotspotLayer),
        };

        Transform plates = ChildOf(factory.transform, "PlateAnchors");
        Anchor(plates, "Hand", new Vector3(0f, 0.2f, -2.5f));
        Anchor(plates, "Collector", CollectorPosition + new Vector3(-0.35f, 2.2f, 0.6f));
        Anchor(plates, "Washer", WasherPosition + new Vector3(0.35f, 2.2f, 0.6f));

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
        var pipes = Ensure<PipeFlow>(collectorRoot.gameObject);
        Set(pipes, "collector", collector);
        Set(pipes, "duckPrefab", duckPrefab);
        var pso = new SerializedObject(pipes);
        SetArray(pso.FindProperty("glassPath"), glassPath);
        SetArray(pso.FindProperty("washerPath"), washerPath);
        pso.ApplyModifiedPropertiesWithoutUndo();
        WireAnimator(collectorRoot.gameObject, collector, null);
        WireAnimator(washerRoot.gameObject, null, washer);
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
        Set(autoFeed, "machines", machines);
        Set(autoFeed, "areas", areas);
        var autoSpin = Ensure<AutoSpin>(factory);
        Set(autoSpin, "brush", brush);
        Set(autoSpin, "items", items);

        Set(station, "glass", glass);
        var stSo = new SerializedObject(station);
        stSo.FindProperty("celebrateDuration").floatValue = 0.55f;
        stSo.FindProperty("splashDropDuration").floatValue = 0.28f;
        stSo.FindProperty("exitDuration").floatValue = 1.05f;
        stSo.FindProperty("exitOffset").vector3Value = new Vector3(0f, -1.65f, -1.05f);
        stSo.ApplyModifiedPropertiesWithoutUndo();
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
        Set(hud, "collector", collector);
        Set(hud, "washer", washer);
        Set(hud, "collection", Object.FindAnyObjectByType<CollectionManager>());
        Set(hud, "areas", areas);
        Set(hud, "washerPopupPoint", popupPoint);

        var goal = Ensure<DuckWash.Progression.GoalTracker>(progression);
        Set(goal, "station", station);
        Set(goal, "wallet", wallet);
        Set(goal, "glass", glass);

        // Controllable character, 1M Dirty Duck Mountain, panoramic back window, floor zones & carry upgrades
        SetupWorkerAndMountain(factory.transform, station, items, glass, collector, washer, areas, goal, duckPrefab);

        var store = Object.FindAnyObjectByType<DuckWash.Ads.StoreService>();
        if (store != null)
        {
            Set(store, "station", station);
            Set(store, "machines", machines);
            Set(store, "collection", Object.FindAnyObjectByType<CollectionManager>());
            var storeSo = new SerializedObject(store);
            storeSo.FindProperty("productIdPrefix").stringValue = "com.duckwashstudio.duckwash3d.";
            storeSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // Wire SoundBank + WashStation + ProgressChimes + CleaningFeedback + Item scrub loops to Assets/Audio/*.wav
        var feedback = Object.FindAnyObjectByType<DuckWash.Feedback.CleaningFeedback>();
        if (feedback != null)
        {
            AudioClip LoadClip(string file) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/" + file);

            // WashStation squeak + boss arrival
            Set(station, "squeakClip", LoadClip("squeak.wav"));
            Set(station, "bossClip", LoadClip("boss_arrive.wav"));

            // CleaningFeedback default scrub loop
            var feedbackSrc = feedback.GetComponent<AudioSource>();
            if (feedbackSrc != null)
            {
                feedbackSrc.clip = LoadClip("scrub_default.wav");
                feedbackSrc.loop = true;
                EditorUtility.SetDirty(feedbackSrc);
            }

            // ProgressChimes 25/50/75% + complete chimes
            var chimes = feedback.GetComponent<DuckWash.Feedback.ProgressChimes>();
            if (chimes != null)
            {
                Set(chimes, "chimeClip", LoadClip("progress_chime.wav"));
                Set(chimes, "completeClip", LoadClip("complete_chime.wav"));
            }

            // Tool scrub loops
            void WireToolLoop(string itemAsset, string wav)
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemDir + itemAsset);
                if (item == null) return;
                Set(item, "scrubLoop", LoadClip(wav));
                EditorUtility.SetDirty(item);
            }
            WireToolLoop("0_Toothbrush.asset", "scrub_toothbrush.wav");
            WireToolLoop("1_Sponge.asset", "scrub_sponge.wav");
            WireToolLoop("2_PressureWasher.asset", "scrub_pressure.wav");
            WireToolLoop("3_SonicBrush.asset", "scrub_sonic.wav");

            var soundBank = Ensure<DuckWash.Feedback.SoundBank>(feedback.gameObject);
            AudioSource MakeSource(string childName)
            {
                Transform child = ChildOf(feedback.transform, childName);
                var src = Ensure<AudioSource>(child.gameObject);
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                return src;
            }
            Set(soundBank, "sfxSource", MakeSource("SfxSource"));
            Set(soundBank, "bgmSource", MakeSource("BgmSource"));
            Set(soundBank, "washerLoopSource", MakeSource("WasherLoopSource"));
            Set(soundBank, "station", station);
            Set(soundBank, "wallet", wallet);
            Set(soundBank, "glassTap", glassTap);
            Set(soundBank, "collector", collector);
            Set(soundBank, "washer", washer);
            Set(soundBank, "foam", Object.FindAnyObjectByType<FoamAbility>());
            Set(soundBank, "orders", Object.FindAnyObjectByType<OrderManager>());
            Set(soundBank, "daily", Object.FindAnyObjectByType<DuckWash.Progression.DailyRewards>());
            Set(soundBank, "quests", Object.FindAnyObjectByType<DuckWash.Progression.QuestManager>());
            Set(soundBank, "goal", goal);
            Set(soundBank, "areas", areas);
            Set(soundBank, "upgrades", Object.FindAnyObjectByType<UpgradeManager>());
            Set(soundBank, "items", items);
            Set(soundBank, "machines", machines);
            Set(soundBank, "cosmetics", Object.FindAnyObjectByType<DuckWash.Cosmetics.CosmeticManager>());

            // Wire all 16 SoundBank audio clips
            Set(soundBank, "splashClip", LoadClip("splash.wav"));
            Set(soundBank, "coinClip", LoadClip("coin.wav"));
            Set(soundBank, "rareFoundClip", LoadClip("rare_found.wav"));
            Set(soundBank, "perfectWashClip", LoadClip("perfect_wash.wav"));
            Set(soundBank, "foamBurstClip", LoadClip("foam_burst.wav"));
            Set(soundBank, "orderCompleteClip", LoadClip("order_complete.wav"));
            Set(soundBank, "dailyRewardClip", LoadClip("daily_reward.wav"));
            Set(soundBank, "collectorKachunkClip", LoadClip("collector_kachunk.wav"));
            Set(soundBank, "washerHumLoop", LoadClip("washer_hum.wav"));
            Set(soundBank, "glassTapClip", LoadClip("glass_tap.wav"));
            Set(soundBank, "boilerSteamClip", LoadClip("boiler_steam.wav"));
            Set(soundBank, "buttonPopClip", LoadClip("button_pop.wav"));
            Set(soundBank, "buyClip", LoadClip("buy.wav"));
            Set(soundBank, "milestoneFanfareClip", LoadClip("milestone_fanfare.wav"));
            Set(soundBank, "endingMusicClip", LoadClip("ending_music.wav"));
            Set(soundBank, "bgmClip", LoadClip("bgm_bathroom.wav"));
        }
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

    static ItemDefinition SpinItem(string file, string id, string title, string description, int cost, float degreesPerSecond, float strength)
    {
        ItemDefinition item = FeedItem(file, id, title, description, cost, -1f);
        var so = new SerializedObject(item);
        so.FindProperty("icon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Icons/spin.png");
        so.FindProperty("spinSpeed").floatValue = degreesPerSecond;
        so.FindProperty("strengthMultiplier").floatValue = strength;
        so.ApplyModifiedPropertiesWithoutUndo();
        return item;
    }

    static void AddItems(ItemManager items, params ItemDefinition[] extra)
    {
        var so = new SerializedObject(items);
        SerializedProperty list = so.FindProperty("items");
        var all = new System.Collections.Generic.List<ItemDefinition>();
        for (int i = 0; i < list.arraySize; i++)
        {
            var existing = list.GetArrayElementAtIndex(i).objectReferenceValue as ItemDefinition;
            if (existing != null && !all.Contains(existing)) all.Add(existing);
        }
        foreach (ItemDefinition item in extra)
            if (item != null && !all.Contains(item)) all.Add(item);

        // Sort tools first by cost, then facilities by cost so affordable items like Döner Tabla (1.200) aren't buried below 250.000 items.
        all.Sort((a, b) =>
        {
            int kindCmp = a.Kind.CompareTo(b.Kind);
            return kindCmp != 0 ? kindCmp : a.Cost.CompareTo(b.Cost);
        });

        list.arraySize = all.Count;
        for (int i = 0; i < all.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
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

    // ───────────── models (Blender .glb behind prefabs) ─────────────

    /// <summary>The prefab of a factory model, made from its .glb on first use (a prefab variant of the import).</summary>
    static GameObject FactoryPrefab(string name)
    {
        string path = FactoryModelDir + name + ".prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab != null) return prefab;
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FactoryModelDir + name + ".glb"));
        prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
        Object.DestroyImmediate(instance);
        return prefab;
    }

    /// <summary>Replaces <paramref name="parent"/>'s "Model" child with a fresh instance of the factory model.</summary>
    static Transform PlaceModel(Transform parent, string name)
    {
        Transform model = FreshChild(parent, "Model");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(FactoryPrefab(name), model);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        return instance.transform;
    }

    static Transform FindDeep(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    /// <summary>The bathroom model: room, hand-wash tub, glass storage and decor. The old tub model is hidden and the tub
    /// colour cosmetic is pointed at the new tub; the water is fitted to the new tub's inside.</summary>
    static void BuildRoom(Transform factory)
    {
        Transform old = factory.Find("Room");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        Transform bathroom = PlaceModel(factory, "Bathroom");
        factory.Find("Model").name = "Room";

        GameObject oldTub = GameObject.Find("Bathtub");
        if (oldTub != null)
            foreach (Transform child in oldTub.transform) child.gameObject.SetActive(false);

        Transform tub = FindDeep(bathroom, "HandTub"), tubFloor = FindDeep(bathroom, "TubFloor");
        var cosmetics = Object.FindAnyObjectByType<DuckWash.Cosmetics.CosmeticManager>();
        if (tub != null && tubFloor != null && cosmetics != null)
        {
            var so = new SerializedObject(cosmetics);
            SetArray(so.FindProperty("tubRenderers"), new Object[] { tub.GetComponent<Renderer>(), tubFloor.GetComponent<Renderer>() });
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Glazed glossy porcelain finish on the tub + subtle chrome sheen on faucet parts + submerged chrome tub drain
        PolishPorcelainTub(bathroom);
        AddTubDrainDetails(bathroom);

        GameObject water = GameObject.Find("Water");
        if (water != null)
        {
            water.transform.position = new Vector3(0f, -0.36f, 0.48f);
            water.transform.localScale = new Vector3(1.66f, 4.45f, 1f);
            var mf = water.GetComponent<MeshFilter>();
            if (mf != null) mf.sharedMesh = SubdividedWaterMesh(32, 64);
        }
    }

    static void PolishPorcelainTub(Transform bathroom)
    {
        foreach (MeshRenderer mr in bathroom.GetComponentsInChildren<MeshRenderer>(true))
        {
            string n = mr.name.ToLowerInvariant();
            if (n == "handtub" || n == "tubfloor" || n == "tubplinth" || n == "tubrim")
            {
                var mat = mr.sharedMaterial;
                if (mat != null)
                {
                    if (mat.HasProperty("roughnessFactor")) mat.SetFloat("roughnessFactor", 0.11f);
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.89f);
                    if (mat.HasProperty("metallicFactor")) mat.SetFloat("metallicFactor", 0.0f);
                    EditorUtility.SetDirty(mat);
                }
            }
            else if (n.Contains("faucet") || n.Contains("tap") || n.Contains("spout") || n.Contains("rail"))
            {
                var mat = mr.sharedMaterial;
                if (mat != null)
                {
                    if (mat.HasProperty("roughnessFactor")) mat.SetFloat("roughnessFactor", 0.14f);
                    if (mat.HasProperty("metallicFactor")) mat.SetFloat("metallicFactor", 0.92f);
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.88f);
                    EditorUtility.SetDirty(mat);
                }
            }
        }
    }

    /// <summary>
    /// Adds a realistic submerged brushed-chrome bathtub drain, strainer crossbar, dark pipe recess,
    /// and chrome overflow plate under the faucet so the refracting bathwater reveals authentic physical depth.
    /// </summary>
    static void AddTubDrainDetails(Transform bathroom)
    {
        Transform drainRoot = FreshChild(bathroom, "TubDrainDetails");
        Material chrome = RealisticPbrGenerator.LitSolid("TubDrainChrome", new Color(0.84f, 0.87f, 0.90f), 0.95f, 0.96f);
        Material holeDark = RealisticPbrGenerator.LitSolid("TubDrainHole", new Color(0.04f, 0.06f, 0.08f), 0.2f, 0.2f);
        Material antiSlip = RealisticPbrGenerator.LitSolid("TubAntiSlip", new Color(0.76f, 0.80f, 0.83f), 0.48f, 0f);

        // Submerged chrome drain bezel + dark drain interior + strainer bars (clearly refracts through the water!)
        Vector3 drainPos = new Vector3(0f, -0.742f, 1.82f);
        Part(PrimitiveType.Cylinder, drainRoot, drainPos, Vector3.zero, new Vector3(0.28f, 0.010f, 0.28f), chrome);
        Part(PrimitiveType.Cylinder, drainRoot, drainPos + new Vector3(0f, 0.005f, 0f), Vector3.zero, new Vector3(0.19f, 0.008f, 0.19f), holeDark);
        Part(PrimitiveType.Cube, drainRoot, drainPos + new Vector3(0f, 0.011f, 0f), Vector3.zero, new Vector3(0.19f, 0.006f, 0.026f), chrome);
        Part(PrimitiveType.Cube, drainRoot, drainPos + new Vector3(0f, 0.011f, 0f), Vector3.zero, new Vector3(0.026f, 0.006f, 0.19f), chrome);

        // Recessed porcelain anti-slip bath ribs along the tub floor (visibly bend & shimmer under the refracting water!)
        for (int i = 0; i < 8; i++)
        {
            float z = -1.25f + i * 0.36f;
            Part(PrimitiveType.Cube, drainRoot, new Vector3(0f, -0.744f, z), Vector3.zero, new Vector3(0.96f, 0.006f, 0.075f), antiSlip);
        }

        // Chrome circular overflow plate on the inner faucet wall just above the waterline
        Part(PrimitiveType.Cylinder, drainRoot, new Vector3(0f, -0.18f, 2.66f), new Vector3(90f, 0f, 0f), new Vector3(0.15f, 0.015f, 0.15f), chrome);
        Part(PrimitiveType.Cube, drainRoot, new Vector3(0f, -0.20f, 2.645f), Vector3.zero, new Vector3(0.09f, 0.022f, 0.015f), holeDark);
    }

    /// <summary>Creates/updates a subdivided unit quad (-0.5..0.5 in XY) so the water shader has smooth vertex ripples.</summary>
    static Mesh SubdividedWaterMesh(int cols, int rows)
    {
        const string path = FactoryModelDir + "WaterSurfaceMesh.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh { name = "WaterSurfaceMesh" };
        else mesh.Clear();

        int vCount = (cols + 1) * (rows + 1);
        var verts = new Vector3[vCount];
        var norms = new Vector3[vCount];
        var uvs = new Vector2[vCount];
        int vi = 0;
        for (int y = 0; y <= rows; y++)
        {
            float v = (float)y / rows;
            for (int x = 0; x <= cols; x++)
            {
                float u = (float)x / cols;
                verts[vi] = new Vector3(u - 0.5f, v - 0.5f, 0f);
                norms[vi] = Vector3.back;
                uvs[vi] = new Vector2(u, v);
                vi++;
            }
        }
        var tris = new int[cols * rows * 6];
        int ti = 0;
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < cols; x++)
            {
                int i = y * (cols + 1) + x;
                tris[ti++] = i;
                tris[ti++] = i + cols + 1;
                tris[ti++] = i + 1;
                tris[ti++] = i + 1;
                tris[ti++] = i + cols + 1;
                tris[ti++] = i + cols + 2;
            }
        }
        mesh.vertices = verts;
        mesh.normals = norms;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateBounds();
        if (isNew) AssetDatabase.CreateAsset(mesh, path);
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    /// <summary>The glass collider, slot origin and inlet (the glass itself is part of the bathroom model).</summary>
    static void BuildGlass(Transform root, int glassLayer, out Collider collider, out Transform origin, out Transform inlet)
    {
        Transform oldModel = root.Find("Model");
        if (oldModel != null) Object.DestroyImmediate(oldModel.gameObject);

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

    /// <summary>The collector model and its pipe paths (points along the glass tubes, in collector space).</summary>
    static void BuildCollector(Transform root, out Transform[] glassPath, out Transform[] washerPath)
    {
        PlaceModel(root, "Collector");
        glassPath = PathPoints(root, "GlassPath", new Vector3(0f, 2.6f, 0f), new Vector3(0.6f, 2.2f, -0.65f), new Vector3(0.95f, 2.75f, -1.4f),
            new Vector3(1.25f, 2.6f, -2.3f), new Vector3(1.3f, 2.35f, -2.9f));
        washerPath = PathPoints(root, "WasherPath", new Vector3(0.3f, 0.85f, -0.1f), new Vector3(1.0f, 0.85f, -0.35f), new Vector3(2.2f, 1.05f, -0.55f),
            new Vector3(3.0f, 1.0f, -0.85f), new Vector3(3.6f, 0.9f, -1.0f));
    }

    static Transform[] PathPoints(Transform root, string name, params Vector3[] local)
    {
        Transform path = FreshChild(root, name);
        var points = new Transform[local.Length];
        for (int i = 0; i < local.Length; i++)
        {
            points[i] = new GameObject("P" + i).transform;
            points[i].SetParent(path, false);
            points[i].localPosition = local[i];
        }
        return points;
    }

    static void BuildWasher(Transform root, out Transform queueOrigin, out Transform queueInlet, out Transform popupPoint)
    {
        PlaceModel(root, "Washer");
        queueOrigin = ChildOf(root, "QueueOrigin");
        queueOrigin.SetPositionAndRotation(root.position + new Vector3(1.05f, 0.2f, -1.4f), Quaternion.Euler(0f, 180f, 0f));
        queueInlet = ChildOf(root, "QueueInlet");
        queueInlet.position = root.position + new Vector3(-1.6f, 0.9f, -1.0f);
        popupPoint = ChildOf(root, "PopupPoint");
        popupPoint.position = root.position + new Vector3(0f, 2.2f, -1f);
    }

    static void WireAnimator(GameObject machine, CollectorMachine collector, WasherMachine washer)
    {
        var animator = Ensure<MachineAnimator>(machine);
        Set(animator, "collector", collector);
        Set(animator, "washer", washer);
        Set(animator, "rotor", FindDeep(machine.transform, "Rotor"));
        Set(animator, "claw", FindDeep(machine.transform, "Claw"));
        Set(animator, "drum", FindDeep(machine.transform, "Drum"));
    }
}
