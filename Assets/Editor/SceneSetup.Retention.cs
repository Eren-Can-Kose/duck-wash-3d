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

        SetupBoosts(station, progression, collection);
        SetupStartOrders(station, progression);

        var wallet2 = Object.FindAnyObjectByType<Wallet>();
        var daily = Ensure<DuckWash.Progression.DailyRewards>(progression);
        Set(daily, "station", station);
        Set(daily, "wallet", wallet2);
        Set(daily, "day7Duck", AssetDatabase.LoadAssetAtPath<DuckType>(DuckTypeDir + "3_Gold.asset"));
        var quests = Ensure<DuckWash.Progression.QuestManager>(progression);
        Set(quests, "station", station);
        Set(quests, "wallet", wallet2);
        Set(quests, "foam", Object.FindAnyObjectByType<FoamAbility>());

        SetupShopExtras(progression);
        SetupFactory(station, progression);
    }

    static void SetupStartOrders(WashStation station, GameObject progression)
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

    }

    static GameObject Child(string name)
    {
        GameObject go = GameObject.Find(name);
        return go != null ? go : new GameObject(name);
    }

    static void SetupBoosts(WashStation station, GameObject progression, CollectionManager collection)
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

        Set(upgrades, "boosts", boosts);
        Set(Object.FindAnyObjectByType<GameSave>(), "foam", foam);

        var offline = Ensure<OfflineEarnings>(progression);
        Set(offline, "collection", collection);
        Set(offline, "station", station);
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
