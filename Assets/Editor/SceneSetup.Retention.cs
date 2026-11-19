using DuckWash.Collection;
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
    }
}
