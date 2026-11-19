using DuckWash.Cleaning;
using DuckWash.Collection;
using DuckWash.Items;
using DuckWash.Upgrades;
using DuckWash.Economy;
using DuckWash.Gameplay;
using DuckWash.Save;
using DuckWash.UI;
using UnityEditor;
using UnityEngine;

public static partial class SceneSetup
{
    const string DuckTypeDir = "Assets/Data/DuckTypes/";

    static partial void SetupRetention(WashStation station, GameHUD hud)
    {
        GameObject progression = Object.FindAnyObjectByType<GameSave>().gameObject;
        var wallet = Object.FindAnyObjectByType<Wallet>();

        var collection = Ensure<CollectionManager>(progression);
        Set(collection, "station", station);
        Set(collection, "wallet", wallet);
        Set(collection, "nightDuck", AssetDatabase.LoadAssetAtPath<DuckType>(DuckTypeDir + "5_Night.asset"));
        Set(collection, "shadowDuck", AssetDatabase.LoadAssetAtPath<DuckType>(DuckTypeDir + "6_Shadow.asset"));
        Set(collection, "rainbowDuck", AssetDatabase.LoadAssetAtPath<DuckType>(DuckTypeDir + "7_Rainbow.asset"));
        Set(Object.FindAnyObjectByType<GameSave>(), "collection", collection);

        var stationSo = new SerializedObject(station);
        SerializedProperty secrets = stationSo.FindProperty("secretTypes");
        string[] secretFiles = { "5_Night", "6_Shadow", "7_Rainbow" };
        secrets.arraySize = secretFiles.Length;
        for (int i = 0; i < secretFiles.Length; i++)
            secrets.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<DuckType>(DuckTypeDir + secretFiles[i] + ".asset");
        stationSo.ApplyModifiedPropertiesWithoutUndo();

        SetupBoostsAndRobot(station, progression, collection);
        SetupStartBeltOrders(station, progression);

        var wallet2 = Object.FindAnyObjectByType<Wallet>();
        var daily = Ensure<DuckWash.Progression.DailyRewards>(progression);
        Set(daily, "station", station);
        Set(daily, "wallet", wallet2);
        Set(daily, "day7Duck", AssetDatabase.LoadAssetAtPath<DuckType>(DuckTypeDir + "3_Gold.asset"));
        var quests = Ensure<DuckWash.Progression.QuestManager>(progression);
        Set(quests, "station", station);
        Set(quests, "wallet", wallet2);
        Set(quests, "foam", Object.FindAnyObjectByType<FoamAbility>());

        SetupLocations(station);
        SetupShopExtras(progression);
    }

    static void SetupStartBeltOrders(WashStation station, GameObject progression)
    {
        var orders = Ensure<OrderManager>(progression);
        Set(orders, "station", station);
        Set(orders, "wallet", Object.FindAnyObjectByType<Wallet>());
        Set(orders, "foam", Object.FindAnyObjectByType<FoamAbility>());
        Set(Object.FindAnyObjectByType<GameSave>(), "orders", orders);

        // Toothbrush first in the item list, so new players start with it.
        var items = Object.FindAnyObjectByType<ItemManager>();
        var toothbrush = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Data/Items/0_Toothbrush.asset");
        var itemsSo = new SerializedObject(items);
        SerializedProperty list = itemsSo.FindProperty("items");
        var ordered = new System.Collections.Generic.List<Object> { toothbrush };
        for (int i = 0; i < list.arraySize; i++)
        {
            Object item = list.GetArrayElementAtIndex(i).objectReferenceValue;
            if (item != null && item != toothbrush) ordered.Add(item);
        }
        list.arraySize = ordered.Count;
        for (int i = 0; i < ordered.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = ordered[i];
        itemsSo.ApplyModifiedPropertiesWithoutUndo();

        // Belt behind the tub's far end, left of the faucet: three slots, next duck nearest the tub centre.
        GameObject beltGo = Child("DuckBelt");
        var belt = Ensure<DuckBelt>(beltGo);
        var slots = new Object[3];
        for (int i = 0; i < 3; i++)
        {
            Transform slot = beltGo.transform.Find("Slot" + i);
            if (slot == null)
            {
                slot = new GameObject("Slot" + i).transform;
                slot.SetParent(beltGo.transform, false);
            }
            slot.position = new Vector3(-0.45f - i * 0.36f, -0.12f, 2.4f);
            slots[i] = slot;
        }
        Transform oldBelt = beltGo.transform.Find("Belt");
        if (oldBelt != null) Object.DestroyImmediate(oldBelt.gameObject);
        {
            Material beltMat = MakeMat("Assets/Models/Items/BeltRubber.mat", new Color(0.18f, 0.2f, 0.24f), 0f);
            Material railMat = MakeMat("Assets/Models/Items/BeltRail.mat", new Color(0.75f, 0.78f, 0.82f), 0f);
            var beltRoot = new GameObject("Belt").transform;
            beltRoot.SetParent(beltGo.transform, false);
            Part(PrimitiveType.Cube, beltRoot, new Vector3(-0.85f, -0.24f, 2.4f), Vector3.zero, new Vector3(1.3f, 0.06f, 0.36f), beltMat);
            Part(PrimitiveType.Cube, beltRoot, new Vector3(-0.85f, -0.2f, 2.23f), Vector3.zero, new Vector3(1.3f, 0.08f, 0.03f), railMat);
            Part(PrimitiveType.Cube, beltRoot, new Vector3(-0.85f, -0.2f, 2.57f), Vector3.zero, new Vector3(1.3f, 0.08f, 0.03f), railMat);
        }
        var beltSo = new SerializedObject(belt);
        beltSo.FindProperty("station").objectReferenceValue = station;
        beltSo.FindProperty("duckPrefab").objectReferenceValue = new SerializedObject(station).FindProperty("duckPrefab").objectReferenceValue;
        SerializedProperty slotProp = beltSo.FindProperty("slots");
        slotProp.arraySize = 3;
        for (int i = 0; i < 3; i++) slotProp.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
        beltSo.ApplyModifiedPropertiesWithoutUndo();
    }

    static GameObject Child(string name)
    {
        GameObject go = GameObject.Find(name);
        return go != null ? go : new GameObject(name);
    }

    static void SetupBoostsAndRobot(WashStation station, GameObject progression, CollectionManager collection)
    {
        var upgrades = Object.FindAnyObjectByType<UpgradeManager>();
        var items = Object.FindAnyObjectByType<ItemManager>();
        var brush = Object.FindAnyObjectByType<CleaningBrush>();

        GameObject boostsGo = Child("Boosts");
        var boosts = Ensure<BoostManager>(boostsGo);
        Set(boosts, "station", station);
        var foam = Ensure<FoamAbility>(boostsGo);
        Set(foam, "brush", brush);
        Set(foam, "boosts", boosts);

        // Mini Robot: placeholder model built from primitives (no colliders).
        GameObject robotGo = Child("MiniRobot");
        var robot = Ensure<MiniRobot>(robotGo);
        Transform model = robotGo.transform.Find("Model");
        if (model == null) model = BuildRobotModel(robotGo.transform);
        var robotItem = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Data/Items/5_MiniRobot.asset");
        Set(robot, "station", station);
        Set(robot, "items", items);
        Set(robot, "robotItem", robotItem);
        Set(robot, "model", model);

        var itemsSo = new SerializedObject(items);
        SerializedProperty list = itemsSo.FindProperty("items");
        bool listed = false;
        for (int i = 0; i < list.arraySize; i++) listed |= list.GetArrayElementAtIndex(i).objectReferenceValue == robotItem;
        if (!listed)
        {
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = robotItem;
            itemsSo.ApplyModifiedPropertiesWithoutUndo();
        }

        Set(upgrades, "boosts", boosts);
        Set(upgrades, "robot", robot);
        Set(upgrades, "robotSpeed", AssetDatabase.LoadAssetAtPath<UpgradeDefinition>("Assets/Data/Upgrades/RobotSpeed.asset"));
        Set(Object.FindAnyObjectByType<GameSave>(), "foam", foam);

        var offline = Ensure<OfflineEarnings>(progression);
        Set(offline, "collection", collection);
        Set(offline, "robot", robot);
        Set(offline, "station", station);
    }

    static Transform BuildRobotModel(Transform parent)
    {
        var model = new GameObject("Model").transform;
        model.SetParent(parent, false);
        Material body = MakeMat("Assets/Models/Items/RobotBody.mat", new Color(0.85f, 0.9f, 0.95f), 0f);
        Material eye = MakeMat("Assets/Models/Items/RobotEye.mat", new Color(0.2f, 0.9f, 1f), 2f);
        Part(PrimitiveType.Sphere, model, Vector3.zero, Vector3.zero, new Vector3(0.28f, 0.24f, 0.28f), body);
        Part(PrimitiveType.Cube, model, new Vector3(0f, 0f, 0.12f), Vector3.zero, new Vector3(0.2f, 0.09f, 0.04f), MakeMat("Assets/Models/Items/RobotVisor.mat", new Color(0.1f, 0.12f, 0.18f), 0f));
        Part(PrimitiveType.Sphere, model, new Vector3(-0.05f, 0f, 0.14f), Vector3.zero, Vector3.one * 0.045f, eye);
        Part(PrimitiveType.Sphere, model, new Vector3(0.05f, 0f, 0.14f), Vector3.zero, Vector3.one * 0.045f, eye);
        Part(PrimitiveType.Cylinder, model, new Vector3(0f, 0.16f, 0f), Vector3.zero, new Vector3(0.015f, 0.05f, 0.015f), body);
        Part(PrimitiveType.Sphere, model, new Vector3(0f, 0.22f, 0f), Vector3.zero, Vector3.one * 0.04f, eye);
        Part(PrimitiveType.Cylinder, model, new Vector3(0f, -0.14f, 0f), Vector3.zero, new Vector3(0.1f, 0.02f, 0.1f), eye);
        return model;
    }

    public static Material MakeMat(string path, Color color, float emission)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        if (emission > 0f)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * emission);
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    public static GameObject Part(PrimitiveType type, Transform parent, Vector3 position, Vector3 euler, Vector3 scale, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localEulerAngles = euler;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }
}
