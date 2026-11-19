using DuckWash.Ads;
using DuckWash.Collection;
using DuckWash.Economy;
using DuckWash.Save;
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

    static readonly string[] RetentionSections = { "BeforeAfterCard", "CollectionPanel", "BoostBar", "WelcomeBackPanel", "AdOverlay", "OrderCard", "DailyPanel", "MapPanel" };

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
        Button dailyButton = BottomButton("DailyButton", bottomBar, "trophy", "Görevler", Emerald300, Emerald500, Emerald700, Color.white);
        Button mapButton = BottomButton("MapButton", bottomBar, "splash", "Harita", UiPalette.Sky400, UiPalette.Sky600, UiPalette.Sky700, Color.white);
        BuildAdOverlay(hud);
        BuildBoostBar(hud);
        BuildWelcomeBack(hud);
        BuildOrderCard(hud);
        BuildDaily(hud, dailyButton);
        BuildMap(hud, mapButton);
        WireStartGroups(hud, "BoostBar", "OrderCard");

        // Modals stay on top of every HUD widget; the welcome-back sheet and the ad overlay above the start screen.
        foreach (string modal in new[] { "MarketPanel", "CollectionPanel", "StartScreen", "HowToPanel", "MapPanel", "DailyPanel", "WelcomeBackPanel", "AdOverlay" })
            root.Find(modal)?.SetAsLastSibling();
    }

    static void BuildBeforeAfter(GameObject hud, WashStation station)
    {
        RectTransform card = Panel("BeforeAfterCard", hud.transform, roundRect, Color.white, CardRadius);
        Anchor(card, new Vector2(0.5f, 0f), new Vector2(0f, 420f), new Vector2(640f, 380f));
        RectTransform fill = Panel("Fill", card, roundRect, Sky50, CardRadius - 8f);
        Place(fill, Vector2.zero, Vector2.one, new Vector2(8f, 8f), new Vector2(-8f, -8f));

        RawImage Snapshot(string name, string caption, float x)
        {
            RectTransform frame = Panel(name, card, roundRect, UiPalette.Sky200, 28f);
            Anchor(frame, new Vector2(0.5f, 0.5f), new Vector2(x, 24f), new Vector2(280f, 270f));
            RectTransform imageRect = Rect("Image", frame);
            Place(imageRect, Vector2.zero, Vector2.one, new Vector2(6f, 6f), new Vector2(-6f, -6f));
            imageRect.gameObject.AddComponent<RectMask2D>();
            var image = imageRect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            TMP_Text label = Text("Caption", card, caption, 36f, UiPalette.Slate800, bold, TextAlignmentOptions.Center);
            Anchor(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(x, 40f), new Vector2(300f, 50f));
            return image;
        }

        RawImage before = Snapshot("Before", "Önce", -150f);
        RawImage after = Snapshot("After", "Sonra", 150f);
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

    // ───────────────────────────── boosts, welcome back, ads ─────────────────────────────

    /// <summary>Adds extra HUD widgets to the start screen's fade list so they hide behind it like the rest of the HUD.</summary>
    static void WireStartGroups(GameObject hud, params string[] names)
    {
        var so = new SerializedObject(hud.GetComponent<StartScreen>());
        SerializedProperty groups = so.FindProperty("hudGroups");
        foreach (string name in names)
        {
            var group = EnsureOn<CanvasGroup>(hud.transform.Find(name).gameObject);
            groups.arraySize++;
            groups.GetArrayElementAtIndex(groups.arraySize - 1).objectReferenceValue = group;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Button SideBoost(string name, Transform parent, Vector2 position, string icon, string label, out TMP_Text labelText)
    {
        Button button = Button3D(name, parent, new Vector2(170f, 140f), UiPalette.Amber300, UiPalette.Amber500, UiPalette.Amber700, Color.white, 6f);
        Anchor((RectTransform)button.transform, new Vector2(0f, 0f), position, new Vector2(170f, 140f));
        RectTransform face = Face(button);
        Icon("Icon", face, icon, 56f, new Vector2(0f, 22f));
        labelText = Text("Label", face, label, 28f, UiPalette.Amber950, bold, TextAlignmentOptions.Center);
        labelText.enableAutoSizing = true;
        labelText.fontSizeMin = 20f;
        labelText.fontSizeMax = 28f;
        Anchor(labelText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -34f), new Vector2(156f, 40f));
        RectTransform tag = Panel("AdTag", face, pill, UiPalette.Sky600, 16f);
        Anchor(tag, new Vector2(0.5f, 1f), new Vector2(0f, 4f), new Vector2(110f, 34f));
        TMP_Text tagText = Text("Text", tag, "Reklam", 22f, Color.white, bold, TextAlignmentOptions.Center);
        Place(tagText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return button;
    }

    static void BuildBoostBar(GameObject hud)
    {
        RectTransform bar = Rect("BoostBar", hud.transform);
        Place(bar, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        Button coins = SideBoost("CoinsBoost", bar, new Vector2(115f, 330f), "money_bag", "2x Altın", out TMP_Text coinsLabel);
        Button golden = SideBoost("GoldenBoost", bar, new Vector2(115f, 500f), "clover", "Altın Saat", out TMP_Text goldenLabel);

        // Köpürt!: round button with a radial meter.
        RectTransform foamRoot = Panel("FoamButton", bar, circle, UiPalette.Sky200, 0f);
        Anchor(foamRoot, new Vector2(1f, 0f), new Vector2(-130f, 370f), new Vector2(200f, 200f));
        var foamImage = foamRoot.GetComponent<Image>();
        foamImage.raycastTarget = true;
        RectTransform fillRect = Panel("Meter", foamRoot, circle, UiPalette.Cyan400, 0f);
        Place(fillRect, Vector2.zero, Vector2.one, new Vector2(6f, 6f), new Vector2(-6f, -6f));
        var fill = fillRect.GetComponent<Image>();
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Radial360;
        fill.fillOrigin = (int)Image.Origin360.Top;
        fill.fillClockwise = true;
        RectTransform inner = Panel("Inner", foamRoot, circle, Color.white, 0f);
        Place(inner, Vector2.zero, Vector2.one, new Vector2(22f, 22f), new Vector2(-22f, -22f));
        Icon("Icon", inner, "bubbles", 70f, new Vector2(0f, 18f));
        TMP_Text foamLabel = Text("Label", inner, "%0", 30f, UiPalette.Sky700, bold, TextAlignmentOptions.Center);
        Anchor(foamLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(150f, 40f));
        var foamButton = foamRoot.gameObject.AddComponent<Button>();
        foamButton.targetGraphic = foamImage;

        var view = EnsureOn<BoostBar>(hud);
        var so = new SerializedObject(view);
        so.FindProperty("foam").objectReferenceValue = Object.FindAnyObjectByType<FoamAbility>();
        so.FindProperty("boosts").objectReferenceValue = Object.FindAnyObjectByType<BoostManager>();
        so.FindProperty("ads").objectReferenceValue = hud.GetComponent<AdService>();
        so.FindProperty("foamButton").objectReferenceValue = foamButton;
        so.FindProperty("foamFill").objectReferenceValue = fill;
        so.FindProperty("foamLabel").objectReferenceValue = foamLabel;
        so.FindProperty("foamPulse").objectReferenceValue = foamRoot;
        so.FindProperty("coinsButton").objectReferenceValue = coins;
        so.FindProperty("coinsLabel").objectReferenceValue = coinsLabel;
        so.FindProperty("goldenButton").objectReferenceValue = golden;
        so.FindProperty("goldenLabel").objectReferenceValue = goldenLabel;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Button WideButton(string name, Transform parent, Vector2 position, Vector2 size, bool amber, string label)
    {
        Button button = amber
            ? Button3D(name, parent, size, UiPalette.Amber300, UiPalette.Amber500, UiPalette.Amber700, Color.white, 8f)
            : Button3D(name, parent, size, UiPalette.Sky400, UiPalette.Sky600, UiPalette.Sky700, Color.white, 8f);
        Anchor((RectTransform)button.transform, new Vector2(0.5f, 0f), position, size);
        TMP_Text text = Text("Label", Face(button), label, 42f, amber ? UiPalette.Amber950 : Color.white, bold, TextAlignmentOptions.Center);
        text.enableAutoSizing = true;
        text.fontSizeMin = 24f;
        text.fontSizeMax = 42f;
        Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(16f, 8f), new Vector2(-16f, -8f));
        return button;
    }

    static void BuildWelcomeBack(GameObject hud)
    {
        RectTransform panel = Modal(hud, "WelcomeBackPanel", "robot", "Tekrar Hoş Geldin!", "Sen yokken de kazandın", 900f, out RectTransform body, out Button close);
        TMP_Text text = Text("Body", body, "", 36f, UiPalette.Slate500, semiBold, TextAlignmentOptions.Center);
        text.textWrappingMode = TextWrappingModes.Normal;
        Anchor(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -260f), new Vector2(ModalWidth - 140f, 140f));
        TMP_Text amount = Text("Amount", body, "+0", 96f, UiPalette.Amber700, bold, TextAlignmentOptions.MidlineRight);
        Anchor(amount.rectTransform, new Vector2(0.5f, 1f), new Vector2(-70f, -420f), new Vector2(500f, 130f));
        Icon("Coin", body, "coin", 96f, Vector2.zero).rectTransform.Let(r => Anchor(r, new Vector2(0.5f, 1f), new Vector2(250f, -420f), new Vector2(96f, 96f)));
        Button collect = WideButton("CollectButton", body, new Vector2(-240f, 120f), new Vector2(440f, 150f), false, "Topla");
        Button doubled = WideButton("DoubleButton", body, new Vector2(240f, 120f), new Vector2(440f, 150f), true, "2x Topla (Reklam)");

        var view = EnsureOn<WelcomeBackPanel>(hud);
        ModalWire(view, panel.gameObject, null, close);
        var so = new SerializedObject(view);
        so.FindProperty("offline").objectReferenceValue = Object.FindAnyObjectByType<OfflineEarnings>();
        so.FindProperty("wallet").objectReferenceValue = Object.FindAnyObjectByType<Wallet>();
        so.FindProperty("ads").objectReferenceValue = hud.GetComponent<AdService>();
        so.FindProperty("bodyText").objectReferenceValue = text;
        so.FindProperty("amountText").objectReferenceValue = amount;
        so.FindProperty("collectButton").objectReferenceValue = collect;
        so.FindProperty("doubleButton").objectReferenceValue = doubled;
        so.ApplyModifiedPropertiesWithoutUndo();
        panel.gameObject.SetActive(false);
    }

    static void BuildAdOverlay(GameObject hud)
    {
        RectTransform overlay = Panel("AdOverlay", hud.transform, null, new Color(0.02f, 0.03f, 0.08f, 0.94f), 0f);
        overlay.GetComponent<Image>().raycastTarget = true;
        Place(overlay, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        TMP_Text text = Text("Text", overlay, "Reklam (test)", 56f, Color.white, bold, TextAlignmentOptions.Center);
        text.textWrappingMode = TextWrappingModes.Normal;
        Anchor(text.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 500f));

        var ads = EnsureOn<AdService>(hud);
        var so = new SerializedObject(ads);
        so.FindProperty("station").objectReferenceValue = Object.FindAnyObjectByType<WashStation>();
        so.FindProperty("overlay").objectReferenceValue = overlay.gameObject;
        so.FindProperty("overlayText").objectReferenceValue = text;
        so.ApplyModifiedPropertiesWithoutUndo();
        overlay.gameObject.SetActive(false);
    }

    // ───────────────────────────── orders ─────────────────────────────

    static void BuildOrderCard(GameObject hud)
    {
        RectTransform card = Panel("OrderCard", hud.transform, roundRect, White85, 36f);
        Anchor(card, new Vector2(0.5f, 1f), new Vector2(0f, -400f), new Vector2(1000f, 96f));
        Icon("Icon", card, "money_bag", 52f, Vector2.zero).rectTransform.Let(r => Anchor(r, new Vector2(0f, 0.5f), new Vector2(54f, 4f), new Vector2(52f, 52f)));
        TMP_Text description = Text("Description", card, "Sipariş: 12 ördek yıka", 30f, UiPalette.Slate800, bold, TextAlignmentOptions.MidlineLeft);
        description.enableAutoSizing = true;
        description.fontSizeMin = 22f;
        description.fontSizeMax = 30f;
        Place(description.rectTransform, new Vector2(0f, 0.35f), new Vector2(1f, 1f), new Vector2(96f, 0f), new Vector2(-330f, -6f));
        TMP_Text progress = Text("Progress", card, "0/12", 28f, UiPalette.Sky600, bold, TextAlignmentOptions.MidlineRight);
        Place(progress.rectTransform, new Vector2(0f, 0.35f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(-220f, -6f));
        TMP_Text reward = Text("Reward", card, "+0", 32f, UiPalette.Amber700, bold, TextAlignmentOptions.MidlineRight);
        Place(reward.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-200f, 0f), new Vector2(-82f, 0f));
        Icon("Coin", card, "coin", 48f, Vector2.zero).rectTransform.Let(r => Anchor(r, new Vector2(1f, 0.5f), new Vector2(-50f, 0f), new Vector2(48f, 48f)));

        RectTransform bar = Panel("Bar", card, pill, Slate200, 10f);
        Place(bar, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(96f, 14f), new Vector2(-220f, 32f));
        RectTransform fill = Panel("Fill", bar, pill, UiPalette.Emerald400, 8f);
        Place(fill, Vector2.zero, new Vector2(0f, 1f), new Vector2(3f, 3f), new Vector2(-3f, -3f));

        var view = EnsureOn<OrderCard>(hud);
        var so = new SerializedObject(view);
        so.FindProperty("orders").objectReferenceValue = Object.FindAnyObjectByType<OrderManager>();
        so.FindProperty("hud").objectReferenceValue = hud.GetComponent<GameHUD>();
        so.FindProperty("descriptionText").objectReferenceValue = description;
        so.FindProperty("progressText").objectReferenceValue = progress;
        so.FindProperty("rewardText").objectReferenceValue = reward;
        so.FindProperty("progressFill").objectReferenceValue = fill;
        so.ApplyModifiedPropertiesWithoutUndo();
        card.SetSiblingIndex(2);
    }

    // ───────────────────────────── daily calendar + quests ─────────────────────────────

    static void BuildDaily(GameObject hud, Button openButton)
    {
        var daily = Object.FindAnyObjectByType<DuckWash.Progression.DailyRewards>();
        var quests = Object.FindAnyObjectByType<DuckWash.Progression.QuestManager>();
        RectTransform panel = Modal(hud, "DailyPanel", "trophy", "Görevler", "Her gün gel, ödülleri topla", 1560f, out RectTransform body, out Button close);
        InfoStrip(body, -232f, "Günlük Giriş Ödülü", out TMP_Text streak);
        streak.fontSize = 30f;

        var tiles = new Object[7];
        var rewards = new Object[7];
        for (int i = 0; i < 7; i++)
        {
            RectTransform tile = Panel("Day" + i, body, roundRect, Color.white, 24f);
            Anchor(tile, new Vector2(0.5f, 1f), new Vector2((i - 3) * 136f, -400f), new Vector2(128f, 170f));
            TMP_Text dayLabel = Text("Label", tile, $"{i + 1}. Gün", 24f, UiPalette.Slate800, bold, TextAlignmentOptions.Center);
            Anchor(dayLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(124f, 34f));
            Icon("Coin", tile, i == 6 ? "crown" : "coin", 48f, new Vector2(0f, 6f));
            TMP_Text reward = Text("Reward", tile, "0", 22f, UiPalette.Amber700, bold, TextAlignmentOptions.Center);
            reward.enableAutoSizing = true;
            reward.fontSizeMin = 14f;
            reward.fontSizeMax = 22f;
            Anchor(reward.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(122f, 48f));
            tiles[i] = tile.GetComponent<Image>();
            rewards[i] = reward;
        }

        Button claim = WideButton("ClaimButton", body, new Vector2(-240f, 0f), new Vector2(440f, 120f), false, "Ödülü Al");
        Button doubled = WideButton("DoubleButton", body, new Vector2(240f, 0f), new Vector2(440f, 120f), true, "2x Al (Reklam)");
        foreach (Button b in new[] { claim, doubled })
        {
            var rect = (RectTransform)b.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -575f);
        }

        RectTransform page = ScrollPage("Quests", body, out RectTransform list);
        page.offsetMax = new Vector2(-32f, -660f);
        const int count = 5; // 3 daily + 2 weekly (QuestManager)
        var titles = new Object[count];
        var progress = new Object[count];
        var buttons = new Object[count];
        var labels = new Object[count];
        for (int i = 0; i < count; i++)
        {
            RectTransform row = Row("Quest" + i, list, out Image icon, out TMP_Text title, out TMP_Text desc);
            row.GetComponent<LayoutElement>().preferredHeight = 170f;
            icon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + (i < 3 ? "sparkles" : "trophy") + ".png");
            Button action = ActionButton(row, "Al", out TMP_Text label, out GameObject price, out TMP_Text _);
            price.SetActive(false);
            Object.DestroyImmediate(price);
            ((RectTransform)action.transform).sizeDelta = new Vector2(200f, 110f);
            titles[i] = title;
            progress[i] = desc;
            buttons[i] = action;
            labels[i] = label;
        }

        // Red dot on the bottom-bar button.
        RectTransform badge = Panel("Badge", Face(openButton), circle, Color.white, 0f);
        Anchor(badge, new Vector2(1f, 1f), new Vector2(-6f, -6f), new Vector2(44f, 44f));
        RectTransform dot = Panel("Dot", badge, circle, UiPalette.Rose500, 0f);
        Place(dot, Vector2.zero, Vector2.one, new Vector2(6f, 6f), new Vector2(-6f, -6f));

        var view = EnsureOn<DailyPanel>(hud);
        ModalWire(view, panel.gameObject, openButton, close);
        var so = new SerializedObject(view);
        so.FindProperty("daily").objectReferenceValue = daily;
        so.FindProperty("quests").objectReferenceValue = quests;
        so.FindProperty("ads").objectReferenceValue = hud.GetComponent<AdService>();
        so.FindProperty("badge").objectReferenceValue = badge.gameObject;
        so.FindProperty("streakText").objectReferenceValue = streak;
        SetArray(so.FindProperty("dayTiles"), tiles);
        SetArray(so.FindProperty("dayRewards"), rewards);
        so.FindProperty("claimButton").objectReferenceValue = claim;
        so.FindProperty("doubleButton").objectReferenceValue = doubled;
        so.FindProperty("claimLabel").objectReferenceValue = Face(claim).Find("Label").GetComponent<TMP_Text>();
        SetArray(so.FindProperty("questTitles"), titles);
        SetArray(so.FindProperty("questProgress"), progress);
        SetArray(so.FindProperty("questButtons"), buttons);
        SetArray(so.FindProperty("questLabels"), labels);
        so.ApplyModifiedPropertiesWithoutUndo();
        panel.gameObject.SetActive(false);
    }

    // ───────────────────────────── map ─────────────────────────────

    static void BuildMap(GameObject hud, Button openButton)
    {
        var locations = Object.FindAnyObjectByType<DuckWash.Locations.LocationManager>();
        var station = Object.FindAnyObjectByType<WashStation>();
        RectTransform panel = Modal(hud, "MapPanel", "splash", "Harita", "Yeni yerler daha çok altın kazandırır", 1500f, out RectTransform body, out Button close);
        InfoStrip(body, -232f, "Şu an:", out TMP_Text current);

        RectTransform page = ScrollPage("Page", body, out RectTransform list);
        page.offsetMax = new Vector2(-32f, -310f);
        foreach (DuckWash.Locations.LocationDefinition location in locations.Locations)
        {
            RectTransform row = Row("Row_" + location.Id, list, out Image icon, out TMP_Text title, out TMP_Text desc);
            Button go = ActionButton(row, "Git", out TMP_Text label, out GameObject price, out TMP_Text _);
            Object.DestroyImmediate(price);
            var view = row.gameObject.AddComponent<MapRow>();
            var so = new SerializedObject(view);
            so.FindProperty("location").objectReferenceValue = location;
            so.FindProperty("manager").objectReferenceValue = locations;
            so.FindProperty("station").objectReferenceValue = station;
            so.FindProperty("iconImage").objectReferenceValue = icon;
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("descriptionText").objectReferenceValue = desc;
            so.FindProperty("goButton").objectReferenceValue = go;
            so.FindProperty("goLabel").objectReferenceValue = label;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        var map = EnsureOn<MapPanel>(hud);
        ModalWire(map, panel.gameObject, openButton, close);
        var mapSo = new SerializedObject(map);
        mapSo.FindProperty("locations").objectReferenceValue = locations;
        mapSo.FindProperty("currentText").objectReferenceValue = current;
        mapSo.ApplyModifiedPropertiesWithoutUndo();
        panel.gameObject.SetActive(false);
    }

    // ───────────────────────────── shop: looks + packs ─────────────────────────────

    static void BuildCosmeticRows(Transform list, Wallet wallet)
    {
        var manager = Object.FindAnyObjectByType<DuckWash.Cosmetics.CosmeticManager>();
        if (manager == null) return;
        foreach (DuckWash.Cosmetics.CosmeticDefinition cosmetic in manager.Cosmetics)
        {
            RectTransform row = Row("Row_" + cosmetic.Id, list, out Image icon, out TMP_Text title, out TMP_Text desc);
            icon.sprite = circle;
            icon.rectTransform.sizeDelta = new Vector2(84f, 84f);
            Button action = ActionButton(row, "Satın Al", out TMP_Text label, out GameObject price, out TMP_Text cost);
            var view = row.gameObject.AddComponent<CosmeticRow>();
            var so = new SerializedObject(view);
            so.FindProperty("cosmetic").objectReferenceValue = cosmetic;
            so.FindProperty("manager").objectReferenceValue = manager;
            so.FindProperty("wallet").objectReferenceValue = wallet;
            so.FindProperty("swatch").objectReferenceValue = icon;
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("descriptionText").objectReferenceValue = desc;
            so.FindProperty("actionButton").objectReferenceValue = action;
            so.FindProperty("actionLabel").objectReferenceValue = label;
            so.FindProperty("priceGroup").objectReferenceValue = price;
            so.FindProperty("costText").objectReferenceValue = cost;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static void BuildPackRows(Transform list)
    {
        var store = Object.FindAnyObjectByType<StoreService>();
        if (store == null) return;
        var packs = new[]
        {
            (StoreService.Product.NoAds, "Reklamsız", "Ara reklamlar tamamen kapanır. Ödüllü reklamlar isteğe bağlı kalır.", "sound_off", "79,99 TL"),
            (StoreService.Product.StarterPack, "Başlangıç Paketi", "2.000 altın + Sonic Fırça. Hesap başına bir kez.", "zap", "49,99 TL"),
            (StoreService.Product.CoinsSmall, "Altın Kesesi", "5.000 altın.", "money_bag", "39,99 TL"),
            (StoreService.Product.CoinsBig, "Altın Sandığı", "25.000 altın.", "crown", "149,99 TL"),
        };
        foreach (var (product, name, text, iconName, price) in packs)
        {
            RectTransform row = Row("Row_" + StoreService.Id(product), list, out Image icon, out TMP_Text title, out TMP_Text desc);
            icon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + iconName + ".png");
            title.text = name;
            desc.text = text;
            Button buy = ActionButton(row, price, out TMP_Text label, out GameObject priceGroup, out TMP_Text _);
            Object.DestroyImmediate(priceGroup);
            var view = row.gameObject.AddComponent<PackRow>();
            var so = new SerializedObject(view);
            so.FindProperty("store").objectReferenceValue = store;
            so.FindProperty("product").enumValueIndex = (int)product;
            so.FindProperty("price").stringValue = price;
            so.FindProperty("buyButton").objectReferenceValue = buy;
            so.FindProperty("buyLabel").objectReferenceValue = label;
            so.FindProperty("descriptionText").objectReferenceValue = desc;
            so.FindProperty("description").stringValue = text;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        RectTransform restore = Row("Row_Restore", list, out Image restoreIcon, out TMP_Text restoreTitle, out TMP_Text restoreDesc);
        restoreIcon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + "clover.png");
        restoreTitle.text = "Satın Alımları Geri Yükle";
        Button restoreButton = ActionButton(restore, "Geri Yükle", out TMP_Text _, out GameObject restorePrice, out TMP_Text _);
        Object.DestroyImmediate(restorePrice);
        var restoreView = restore.gameObject.AddComponent<RestoreRow>();
        var rso = new SerializedObject(restoreView);
        rso.FindProperty("store").objectReferenceValue = store;
        rso.FindProperty("restoreButton").objectReferenceValue = restoreButton;
        rso.FindProperty("messageText").objectReferenceValue = restoreDesc;
        rso.ApplyModifiedPropertiesWithoutUndo();
    }
}
