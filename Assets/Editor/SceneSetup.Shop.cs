using DuckWash.Ads;
using DuckWash.Cosmetics;
using DuckWash.Economy;
using DuckWash.Items;
using DuckWash.UI;
using UnityEditor;
using UnityEngine;

public static partial class SceneSetup
{
    const string CosmeticDir = "Assets/Data/Cosmetics/";

    static void SetupShopExtras(GameObject progression)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Data/Cosmetics")) AssetDatabase.CreateFolder("Assets/Data", "Cosmetics");
        var defs = new[]
        {
            Cosmetic("tub_classic", "Klasik Beyaz", CosmeticCategory.Tub, 0, Color.white, Color.white),
            Cosmetic("tub_baby_blue", "Bebek Mavisi", CosmeticCategory.Tub, 300, new Color(0.6f, 0.8f, 1f), Color.white),
            Cosmetic("tub_candy", "Pembe Şeker", CosmeticCategory.Tub, 300, new Color(1f, 0.7f, 0.85f), Color.white),
            Cosmetic("tub_gold", "Altın Küvet", CosmeticCategory.Tub, 5000, new Color(1f, 0.8f, 0.3f), Color.white),
            Cosmetic("water_classic", "Klasik Su", CosmeticCategory.Water, 0, Color.white, Color.white),
            Cosmetic("water_tropic", "Tropik Turkuaz", CosmeticCategory.Water, 400, new Color(0.4f, 1f, 0.9f, 0.55f), new Color(0.05f, 0.6f, 0.6f, 0.7f)),
            Cosmetic("water_lavender", "Lavanta", CosmeticCategory.Water, 400, new Color(0.85f, 0.7f, 1f, 0.55f), new Color(0.5f, 0.3f, 0.9f, 0.7f)),
            Cosmetic("water_lava", "Lav", CosmeticCategory.Water, 2500, new Color(1f, 0.6f, 0.3f, 0.6f), new Color(0.8f, 0.15f, 0.05f, 0.75f)),
            Cosmetic("foam_classic", "Klasik Köpük", CosmeticCategory.Foam, 0, Color.white, Color.white),
            Cosmetic("foam_pink", "Pembe Köpük", CosmeticCategory.Foam, 250, new Color(1f, 0.75f, 0.9f), Color.white),
            Cosmetic("foam_mint", "Nane Köpük", CosmeticCategory.Foam, 250, new Color(0.7f, 1f, 0.85f), Color.white),
            Cosmetic("foam_gold", "Altın Köpük", CosmeticCategory.Foam, 3000, new Color(1f, 0.85f, 0.3f), Color.white),
            Cosmetic("tool_classic", "Orijinal Alet", CosmeticCategory.Tool, 0, Color.clear, Color.white),
            Cosmetic("tool_neon", "Neon Yeşil", CosmeticCategory.Tool, 500, new Color(0.3f, 1f, 0.4f), Color.white),
            Cosmetic("tool_night", "Gece Moru", CosmeticCategory.Tool, 500, new Color(0.45f, 0.25f, 0.8f), Color.white),
            Cosmetic("tool_gold", "Altın Kaplama", CosmeticCategory.Tool, 4000, new Color(1f, 0.78f, 0.2f), Color.white),
        };
        AssetDatabase.SaveAssets();

        var manager = Ensure<CosmeticManager>(progression);
        var so = new SerializedObject(manager);
        SerializedProperty list = so.FindProperty("cosmetics");
        list.arraySize = defs.Length;
        for (int i = 0; i < defs.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = defs[i];
        so.FindProperty("wallet").objectReferenceValue = Object.FindAnyObjectByType<Wallet>();
        Renderer[] tub = GameObject.Find("Bathtub").GetComponentsInChildren<Renderer>();
        SerializedProperty tubList = so.FindProperty("tubRenderers");
        tubList.arraySize = tub.Length;
        for (int i = 0; i < tub.Length; i++) tubList.GetArrayElementAtIndex(i).objectReferenceValue = tub[i];
        so.FindProperty("water").objectReferenceValue = GameObject.Find("Water").GetComponent<Renderer>();
        so.FindProperty("foam").objectReferenceValue = GameObject.Find("Feedback").transform.Find("Foam").GetComponent<ParticleSystem>();
        so.FindProperty("itemVisuals").objectReferenceValue = Object.FindAnyObjectByType<ItemVisuals>();
        so.ApplyModifiedPropertiesWithoutUndo();

        Set(Object.FindAnyObjectByType<DuckWash.Save.GameSave>(), "cosmetics", manager);

        var store = Ensure<StoreService>(progression);
        Set(store, "wallet", Object.FindAnyObjectByType<Wallet>());
        Set(store, "items", Object.FindAnyObjectByType<ItemManager>());
        Set(store, "ads", Object.FindAnyObjectByType<GameHUD>().GetComponent<AdService>());
        Set(store, "starterTool", AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Data/Items/3_SonicBrush.asset"));
    }

    static CosmeticDefinition Cosmetic(string id, string title, CosmeticCategory category, int cost, Color color, Color second)
    {
        string path = CosmeticDir + id + ".asset";
        var cosmetic = AssetDatabase.LoadAssetAtPath<CosmeticDefinition>(path);
        if (cosmetic == null)
        {
            cosmetic = ScriptableObject.CreateInstance<CosmeticDefinition>();
            AssetDatabase.CreateAsset(cosmetic, path);
        }
        var so = new SerializedObject(cosmetic);
        so.FindProperty("id").stringValue = id;
        so.FindProperty("title").stringValue = title;
        so.FindProperty("category").enumValueIndex = (int)category;
        so.FindProperty("cost").intValue = cost;
        so.FindProperty("color").colorValue = color;
        so.FindProperty("secondColor").colorValue = second;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(cosmetic);
        return cosmetic;
    }
}
