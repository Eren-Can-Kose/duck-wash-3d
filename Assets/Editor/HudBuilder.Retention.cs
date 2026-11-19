using DuckWash.Collection;
using DuckWash.Gameplay;
using DuckWash.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>HUD sections of the retention bundle (feel, boss, collection, abilities, orders, daily, map, ads).</summary>
public static partial class HudBuilder
{
    static readonly Color Purple300 = Hex(0xD8B4FE);
    static readonly Color Purple500 = Hex(0xA855F7);
    static readonly Color Purple700 = Hex(0x7E22CE);
    static readonly Color Purple950 = Hex(0x3B0764);
    static readonly Color Emerald300 = Hex(0x6EE7B7);
    static readonly Color Emerald500 = Hex(0x10B981);
    static readonly Color Emerald700 = Hex(0x047857);
    static readonly Color Emerald950 = Hex(0x022C22);

    static readonly string[] RetentionSections = { "BeforeAfterCard", "CollectionPanel" };

    static void BuildRetention(GameObject hud)
    {
        Transform root = hud.transform;
        DestroyChildren(root, RetentionSections);
        var station = Object.FindAnyObjectByType<WashStation>();
        Transform bottomBar = root.Find("BottomBar");

        var hudSo = new SerializedObject(hud.GetComponent<GameHUD>());
        hudSo.FindProperty("progressCard").objectReferenceValue = root.Find("ProgressCard");
        hudSo.ApplyModifiedPropertiesWithoutUndo();

        BuildBeforeAfter(hud, station);

        Button collectionButton = BottomButton("CollectionButton", bottomBar, "duck", "Koleksiyon", Purple300, Purple500, Purple700, Color.white);
        BuildCollection(hud, collectionButton);

        // Modals stay on top of every HUD widget.
        foreach (string modal in new[] { "MarketPanel", "CollectionPanel", "StartScreen", "HowToPanel" })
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

    // ───────────────────────────── shared modal ─────────────────────────────

    /// <summary>Shop-style bottom sheet: dim backdrop, sky border, header with icon, title, subtitle and ✕.</summary>
    static RectTransform Modal(GameObject hud, string name, string icon, string title, string subtitle, float height,
        out RectTransform body, out Button close)
    {
        RectTransform panel = Panel(name, hud.transform, null, WithAlpha(Slate900, 0.6f), 0f);
        panel.GetComponent<Image>().raycastTarget = true;
        Place(panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        RectTransform modal = Panel("Modal", panel, roundRect, UiPalette.Sky200, 56f);
        modal.anchorMin = modal.anchorMax = new Vector2(0.5f, 0f);
        modal.pivot = new Vector2(0.5f, 0f);
        modal.sizeDelta = new Vector2(ModalWidth, height);
        modal.anchoredPosition = new Vector2(0f, 30f);
        body = Panel("Body", modal, roundRect, Color.white, 48f);
        Place(body, Vector2.zero, Vector2.one, new Vector2(8f, 8f), new Vector2(-8f, -8f));

        RectTransform b = body;
        Icon("Icon", body, icon, 84f, Vector2.zero).rectTransform.Let(r => Anchor(r, new Vector2(0f, 1f), new Vector2(84f, -84f), new Vector2(84f, 84f)));
        TMP_Text titleText = Text("Title", body, title, 56f, UiPalette.Slate800, bold, TextAlignmentOptions.MidlineLeft);
        Anchor(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(440f, -64f), new Vector2(560f, 64f));
        TMP_Text subtitleText = Text("Subtitle", body, subtitle, 30f, Slate400, semiBold, TextAlignmentOptions.MidlineLeft);
        Anchor(subtitleText.rectTransform, new Vector2(0f, 1f), new Vector2(440f, -112f), new Vector2(560f, 40f));
        close = CircleButton("CloseButton", body, 90f, UiPalette.Rose500);
        Anchor((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(-84f, -84f), new Vector2(90f, 90f));
        TMP_Text x = Text("X", close.transform, "X", 44f, Color.white, bold, TextAlignmentOptions.Center);
        Place(x.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RectTransform divider = Panel("Divider", b, null, UiPalette.Slate100, 0f);
        Anchor(divider, new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(ModalWidth - 80f, 4f));
        return panel;
    }

    /// <summary>Amber info strip under the modal header (like the shop balance row): label left, value right.</summary>
    static TMP_Text InfoStrip(RectTransform body, float y, string label, out TMP_Text value)
    {
        RectTransform strip = Panel("Info", body, roundRect, Amber200, 36f);
        Anchor(strip, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(ModalWidth - 80f, 96f));
        RectTransform fill = Panel("Fill", strip, roundRect, Amber50, 32f);
        Place(fill, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
        TMP_Text labelText = Text("Label", strip, label, 32f, Amber900, bold, TextAlignmentOptions.MidlineLeft);
        Place(labelText.rectTransform, Vector2.zero, Vector2.one, new Vector2(32f, 0f), new Vector2(-360f, 0f));
        value = Text("Value", strip, "", 38f, UiPalette.Amber700, bold, TextAlignmentOptions.MidlineRight);
        Place(value.rectTransform, Vector2.zero, Vector2.one, new Vector2(400f, 0f), new Vector2(-32f, 0f));
        return labelText;
    }

    static void ModalWire(Component view, GameObject panel, Button open, Button close)
    {
        var so = new SerializedObject(view);
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("openButton").objectReferenceValue = open;
        so.FindProperty("closeButton").objectReferenceValue = close;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static T EnsureOn<T>(GameObject go) where T : Component
    {
        var component = go.GetComponent<T>();
        return component != null ? component : go.AddComponent<T>();
    }

    // ───────────────────────────── collection ─────────────────────────────

    static void BuildCollection(GameObject hud, Button openButton)
    {
        var collection = Object.FindAnyObjectByType<CollectionManager>();
        RectTransform panel = Modal(hud, "CollectionPanel", "trophy", "Koleksiyon", "Ördeklerini keşfet, ustalaş, vitrinden kazan", 1500f,
            out RectTransform body, out Button close);
        TMP_Text summary = InfoStrip(body, -232f, "Keşfedilen: 0/8", out TMP_Text income);

        RectTransform page = ScrollPage("Page", body, out RectTransform list);
        page.offsetMax = new Vector2(-32f, -310f);

        foreach (DuckType type in System.Linq.Enumerable.ThenBy(System.Linq.Enumerable.OrderBy(collection.Types, t => t.IsSecret), t => t.Rarity))
        {
            RectTransform row = Row("Row_" + type.Id, list, out Image icon, out TMP_Text title, out TMP_Text desc);
            icon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + "duck.png");
            desc.rectTransform.offsetMax = new Vector2(-290f, desc.rectTransform.offsetMax.y);
            title.rectTransform.offsetMax = new Vector2(-300f, title.rectTransform.offsetMax.y);

            RectTransform rarity = Panel("Rarity", row, pill, Purple500, 24f);
            Anchor(rarity, new Vector2(1f, 1f), new Vector2(-150f, -60f), new Vector2(220f, 52f));
            TMP_Text rarityText = Text("Text", rarity, "Epik", 28f, Color.white, bold, TextAlignmentOptions.Center);
            Place(rarityText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            TMP_Text mastery = Text("Mastery", row, "", 28f, UiPalette.Amber700, bold, TextAlignmentOptions.Center);
            Anchor(mastery.rectTransform, new Vector2(1f, 1f), new Vector2(-150f, -118f), new Vector2(240f, 44f));

            var view = row.gameObject.AddComponent<CollectionRow>();
            var so = new SerializedObject(view);
            so.FindProperty("type").objectReferenceValue = type;
            so.FindProperty("collection").objectReferenceValue = collection;
            so.FindProperty("iconImage").objectReferenceValue = icon;
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("descriptionText").objectReferenceValue = desc;
            so.FindProperty("rarityPill").objectReferenceValue = rarity.GetComponent<Image>();
            so.FindProperty("rarityText").objectReferenceValue = rarityText;
            so.FindProperty("masteryText").objectReferenceValue = mastery;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        var view2 = EnsureOn<CollectionPanel>(hud);
        ModalWire(view2, panel.gameObject, openButton, close);
        var panelSo = new SerializedObject(view2);
        panelSo.FindProperty("collection").objectReferenceValue = collection;
        panelSo.FindProperty("summaryText").objectReferenceValue = summary;
        panelSo.FindProperty("incomeText").objectReferenceValue = income;
        panelSo.ApplyModifiedPropertiesWithoutUndo();
        panel.gameObject.SetActive(false);
    }
}
