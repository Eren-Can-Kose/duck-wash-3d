using DuckWash.Gameplay;
using DuckWash.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>HUD sections of the retention bundle (feel, boss, collection, abilities, orders, daily, map, ads).</summary>
public static partial class HudBuilder
{
    static readonly string[] RetentionSections = { "BeforeAfterCard" };

    static void BuildRetention(GameObject hud)
    {
        Transform root = hud.transform;
        DestroyChildren(root, RetentionSections);
        var station = Object.FindAnyObjectByType<WashStation>();

        var hudSo = new SerializedObject(hud.GetComponent<GameHUD>());
        hudSo.FindProperty("progressCard").objectReferenceValue = root.Find("ProgressCard");
        hudSo.ApplyModifiedPropertiesWithoutUndo();

        BuildBeforeAfter(hud, station);

        // Modals stay on top of every HUD widget.
        foreach (string modal in new[] { "MarketPanel", "StartScreen", "HowToPanel" })
            root.Find(modal)?.SetAsLastSibling();
    }

    static void BuildBeforeAfter(GameObject hud, WashStation station)
    {
        RectTransform card = Panel("BeforeAfterCard", hud.transform, roundRect, Color.white, CardRadius);
        Anchor(card, new Vector2(0.5f, 0f), new Vector2(0f, 420f), new Vector2(700f, 380f));
        RectTransform fill = Panel("Fill", card, roundRect, Sky50, CardRadius - 8f);
        Place(fill, Vector2.zero, Vector2.one, new Vector2(8f, 8f), new Vector2(-8f, -8f));

        RawImage Snapshot(string name, string caption, float x)
        {
            RectTransform frame = Panel(name, card, roundRect, UiPalette.Sky200, 28f);
            Anchor(frame, new Vector2(0.5f, 0.5f), new Vector2(x, 24f), new Vector2(300f, 270f));
            RectTransform imageRect = Rect("Image", frame);
            Place(imageRect, Vector2.zero, Vector2.one, new Vector2(6f, 6f), new Vector2(-6f, -6f));
            imageRect.gameObject.AddComponent<RectMask2D>();
            var image = imageRect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            TMP_Text label = Text("Caption", card, caption, 36f, UiPalette.Slate800, bold, TextAlignmentOptions.Center);
            Anchor(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(x, 40f), new Vector2(300f, 50f));
            return image;
        }

        RawImage before = Snapshot("Before", "Önce", -165f);
        RawImage after = Snapshot("After", "Sonra", 165f);
        var group = card.gameObject.AddComponent<CanvasGroup>();
        group.interactable = group.blocksRaycasts = false;

        var view = hud.GetComponent<BeforeAfterCard>();
        if (view == null) view = hud.AddComponent<BeforeAfterCard>();
        var so = new SerializedObject(view);
        so.FindProperty("station").objectReferenceValue = station;
        so.FindProperty("card").objectReferenceValue = group;
        so.FindProperty("beforeImage").objectReferenceValue = before;
        so.FindProperty("afterImage").objectReferenceValue = after;
        so.ApplyModifiedPropertiesWithoutUndo();
        card.gameObject.SetActive(false);
    }
}
