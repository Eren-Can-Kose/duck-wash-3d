using DuckWash.Feedback;
using DuckWash.Gameplay;
using DuckWash.Items;
using DuckWash.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Adds and wires the non-UI systems of the retention bundle in Game.unity (Duck Wash/Setup Systems).
/// Idempotent: existing components are reused, references are reassigned.
/// </summary>
public static partial class SceneSetup
{
    [MenuItem("Duck Wash/Setup Systems")]
    public static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("SceneSetup: exit Play mode first.");
            return;
        }

        var station = Object.FindAnyObjectByType<WashStation>();
        var feedback = Object.FindAnyObjectByType<CleaningFeedback>();
        var items = Object.FindAnyObjectByType<ItemManager>();
        var hud = Object.FindAnyObjectByType<GameHUD>();

        SetupFeel(station, feedback, items, hud);
        SetupRetention(station, hud);
        SetupVfx(feedback);
        SetupStylizedTools();
        SetupAtmosphere();
        ToyPortraitGenerator.Generate();

        EditorSceneManager.MarkSceneDirty(station.gameObject.scene);
        Debug.Log("SceneSetup: systems, atmosphere, stylized tools & portraits wired.");
    }

    static partial void SetupRetention(WashStation station, GameHUD hud);

    static void SetupFeel(WashStation station, CleaningFeedback feedback, ItemManager items, GameHUD hud)
    {
        Set(feedback, "items", items);

        var chimes = Ensure<ProgressChimes>(feedback.gameObject);
        Transform chimeChild = feedback.transform.Find("ChimeSource");
        if (chimeChild == null)
        {
            chimeChild = new GameObject("ChimeSource").transform;
            chimeChild.SetParent(feedback.transform, false);
        }
        var chimeSource = Ensure<AudioSource>(chimeChild.gameObject);
        chimeSource.playOnAwake = false;
        chimeSource.spatialBlend = 0f;

        var feedbackSo = new SerializedObject(feedback);
        Set(chimes, "station", station);
        Set(chimes, "hud", hud);
        Set(chimes, "sparkle", feedbackSo.FindProperty("sparkle").objectReferenceValue);
        Set(chimes, "sfxSource", chimeSource);
    }

    public static T Ensure<T>(GameObject go) where T : Component
    {
        var component = go.GetComponent<T>();
        return component != null ? component : go.AddComponent<T>();
    }

    public static void Set(Object target, string property, Object value)
    {
        var so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(property);
        if (prop == null)
        {
            Debug.LogError($"SceneSetup: {target.GetType().Name} has no field '{property}'.");
            return;
        }
        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
