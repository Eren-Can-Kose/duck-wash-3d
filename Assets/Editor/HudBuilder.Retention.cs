using DuckWash.Items;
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

        Button collectionButton = BottomButton("CollectionButton", bottomBar, "duck", "Koleksiyon");
        BuildCollection(hud, collectionButton);
        Button dailyButton = BottomButton("DailyButton", bottomBar, "trophy", "Görevler");
        Button overviewButton = BottomButton("OverviewButton", bottomBar, "home", "Banyo");
        overviewButton.transform.SetSiblingIndex(0);
        BuildAdOverlay(hud);
        BuildBoostBar(hud);
        BuildWelcomeBack(hud);
        BuildOrderCard(hud);
        BuildDaily(hud, dailyButton);
        WireBottomNav(hud, bottomBar);

        // Modals stay on top of every HUD widget; the welcome-back sheet and the ad overlay above everything.
        foreach (string modal in new[] { "MarketPanel", "CollectionPanel", "HowToPanel", "DailyPanel", "WelcomeBackPanel", "AdOverlay" })
            root.Find(modal)?.SetAsLastSibling();
    }

    static void BuildBeforeAfter(GameObject hud, WashStation station)
    {
        RectTransform card = Panel("BeforeAfterCard", hud.transform, null, UiPalette.Ink);
        Anchor(card, new Vector2(0.5f, 0f), new Vector2(0f, 420f), new Vector2(640f, 380f));
        Inset("Fill", card, UiPalette.Tile);

        RawImage Snapshot(string name, string caption, float x)
        {
            RectTransform frame = Panel(name, card, null, UiPalette.Ink);
            Anchor(frame, new Vector2(0.5f, 0.5f), new Vector2(x, 24f), new Vector2(280f, 270f));
            RectTransform imageRect = Rect("Image", frame);
            Place(imageRect, Vector2.zero, Vector2.one, new Vector2(RuleWidth, RuleWidth), new Vector2(-RuleWidth, -RuleWidth));
            imageRect.gameObject.AddComponent<RectMask2D>();
            var image = imageRect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            TMP_Text label = Text("Caption", card, caption, 36f, UiPalette.Ink, bold, TextAlignmentOptions.Center);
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

    /// <summary>Full-width sheet resting on the bottom bar over a dim backdrop: ink rule on top, header (icon, title, subtitle, X) ruled below.</summary>
    static RectTransform Modal(GameObject hud, string name, string icon, string title, string subtitle, float height,
        out RectTransform body, out Button close)
    {
        // The dim stops at the bottom bar, which stays usable (BottomNav switches between sheets).
        RectTransform panel = Panel(name, hud.transform, null, UiPalette.Dim);
        panel.GetComponent<Image>().raycastTarget = true;
        Place(panel, Vector2.zero, Vector2.one, new Vector2(0f, BottomBarHeight - RuleWidth), Vector2.zero);

        body = Panel("Modal", panel, null, UiPalette.White);
        Place(body, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, height));
        Rule(body, RectTransform.Edge.Top);

        RectTransform header = Panel("Header", body, null, UiPalette.Tile);
        Place(header, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -160f), new Vector2(0f, -RuleWidth));
        Rule(header, RectTransform.Edge.Bottom);
        Icon("Icon", header, icon, 80f, Vector2.zero).rectTransform.Let(r => Anchor(r, new Vector2(0f, 0.5f), new Vector2(84f, 0f), new Vector2(80f, 80f)));
        TMP_Text titleText = Text("Title", header, title, 60f, UiPalette.Ink, bold, TextAlignmentOptions.MidlineLeft);
        titleText.fontStyle = FontStyles.UpperCase;
        titleText.enableAutoSizing = true;
        titleText.fontSizeMin = 36f;
        titleText.fontSizeMax = 60f;
        Place(titleText.rectTransform, new Vector2(0f, 0.5f), Vector2.one, new Vector2(150f, -6f), new Vector2(-150f, -8f));
        TMP_Text subtitleText = Text("Subtitle", header, subtitle, 30f, UiPalette.InkSoft, semiBold, TextAlignmentOptions.TopLeft);
        subtitleText.overflowMode = TextOverflowModes.Ellipsis;
        Place(subtitleText.rectTransform, Vector2.zero, new Vector2(1f, 0.5f), new Vector2(150f, 8f), new Vector2(-150f, -4f));
        close = CloseButton(header);
        Anchor((RectTransform)close.transform, new Vector2(1f, 0.5f), new Vector2(-84f, 0f), new Vector2(96f, 96f));
        return panel;
    }

    /// <summary>Ruled tile strip under the header (like the shop balance row): label left, pink value right.</summary>
    static TMP_Text InfoStrip(RectTransform body, float y, string label, out TMP_Text value)
    {
        RectTransform strip = Panel("Info", body, null, UiPalette.Ink);
        Anchor(strip, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(ModalWidth - 80f, 96f));
        Inset("Fill", strip, UiPalette.Tile);
        TMP_Text labelText = Text("Label", strip, label, 32f, UiPalette.Ink, bold, TextAlignmentOptions.MidlineLeft);
        labelText.fontStyle = FontStyles.UpperCase;
        labelText.characterSpacing = 4f;
        Place(labelText.rectTransform, Vector2.zero, Vector2.one, new Vector2(32f, 0f), new Vector2(-360f, 0f));
        value = Text("Value", strip, "", 42f, UiPalette.Pink, bold, TextAlignmentOptions.MidlineRight);
        Place(value.rectTransform, Vector2.zero, Vector2.one, new Vector2(400f, 0f), new Vector2(-32f, 0f));
        return labelText;
    }

    /// <summary>Bottom-bar cells and the sheet each one opens; Banyo (no sheet) is active otherwise.</summary>
    static void WireBottomNav(GameObject hud, Transform bottomBar)
    {
        string[] cells = { "OverviewButton", "ShopButton", "CollectionButton", "DailyButton" };
        string[] panels = { null, "MarketPanel", "CollectionPanel", "DailyPanel" };
        var faces = new Object[cells.Length];
        var sheets = new Object[cells.Length];
        for (int i = 0; i < cells.Length; i++)
        {
            faces[i] = bottomBar.Find(cells[i] + "/Face").GetComponent<Image>();
            sheets[i] = panels[i] != null ? hud.transform.Find(panels[i]).gameObject : null;
        }
        var nav = EnsureOn<BottomNav>(bottomBar.gameObject);
        var so = new SerializedObject(nav);
        SetArray(so.FindProperty("cells"), faces);
        SetArray(so.FindProperty("panels"), sheets);
        so.ApplyModifiedPropertiesWithoutUndo();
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

            RectTransform rarity = Panel("Rarity", row, null, UiPalette.Pink);
            Anchor(rarity, new Vector2(1f, 1f), new Vector2(-150f, -60f), new Vector2(220f, 52f));
            TMP_Text rarityText = Text("Text", rarity, "Epik", 28f, Color.white, bold, TextAlignmentOptions.Center);
            Place(rarityText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            TMP_Text mastery = Text("Mastery", row, "", 28f, UiPalette.Pink, bold, TextAlignmentOptions.Center);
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

    static Button SideBoost(string name, Transform parent, Vector2 position, string icon, string label, out TMP_Text labelText)
    {
        Button button = FlatButton(name, parent, new Vector2(170f, 140f), UiPalette.White);
        Anchor((RectTransform)button.transform, new Vector2(0f, 0f), position, new Vector2(170f, 140f));
        RectTransform face = Face(button);
        Icon("Icon", face, icon, 56f, new Vector2(0f, 22f));
        labelText = Text("Label", face, label, 30f, UiPalette.Ink, bold, TextAlignmentOptions.Center);
        labelText.enableAutoSizing = true;
        labelText.fontSizeMin = 20f;
        labelText.fontSizeMax = 28f;
        Anchor(labelText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -34f), new Vector2(156f, 40f));
        RectTransform tag = Panel("AdTag", button.transform, null, UiPalette.Pink);
        Anchor(tag, new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(116f, 36f));
        TMP_Text tagText = Text("Text", tag, "REKLAM", 24f, UiPalette.White, bold, TextAlignmentOptions.Center);
        tagText.characterSpacing = 4f;
        Place(tagText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return button;
    }

    static void BuildBoostBar(GameObject hud)
    {
        RectTransform bar = Rect("BoostBar", hud.transform);
        Place(bar, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        Button coins = SideBoost("CoinsBoost", bar, new Vector2(115f, 330f), "money_bag", "2x Altın", out TMP_Text coinsLabel);
        Button golden = SideBoost("GoldenBoost", bar, new Vector2(115f, 500f), "clover", "Altın Saat", out TMP_Text goldenLabel);

        // Köpürt!: ruled square with a radial aqua meter.
        RectTransform foamRoot = Panel("FoamButton", bar, null, UiPalette.Ink);
        Anchor(foamRoot, new Vector2(1f, 0f), new Vector2(-130f, 370f), new Vector2(200f, 200f));
        var foamImage = foamRoot.GetComponent<Image>();
        foamImage.raycastTarget = true;
        RectTransform fillRect = Panel("Meter", foamRoot, null, UiPalette.Aqua);
        Place(fillRect, Vector2.zero, Vector2.one, new Vector2(6f, 6f), new Vector2(-6f, -6f));
        var fill = fillRect.GetComponent<Image>();
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Radial360;
        fill.fillOrigin = (int)Image.Origin360.Top;
        fill.fillClockwise = true;
        RectTransform inner = Panel("Inner", foamRoot, null, UiPalette.White);
        Place(inner, Vector2.zero, Vector2.one, new Vector2(22f, 22f), new Vector2(-22f, -22f));
        Rule(inner, RectTransform.Edge.Top);
        Rule(inner, RectTransform.Edge.Bottom);
        Rule(inner, RectTransform.Edge.Left);
        Rule(inner, RectTransform.Edge.Right);
        Icon("Icon", inner, "bubbles", 70f, new Vector2(0f, 18f));
        TMP_Text foamLabel = Text("Label", inner, "%0", 30f, UiPalette.Ink, bold, TextAlignmentOptions.Center);
        Anchor(foamLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(150f, 40f));
        var foamButton = foamRoot.gameObject.AddComponent<Button>();
        foamButton.targetGraphic = foamImage;

        // Döner Tabla switch: above Köpürt!, shown once the item is owned.
        RectTransform switchRoot = Rect("TurntableSwitch", bar);
        Place(switchRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Button spinButton = FlatButton("Button", switchRoot, new Vector2(200f, 140f), UiPalette.Pink);
        Anchor((RectTransform)spinButton.transform, new Vector2(1f, 0f), new Vector2(-130f, 560f), new Vector2(200f, 140f));
        RectTransform spinFace = Face(spinButton);
        Icon("Icon", spinFace, "spin", 56f, new Vector2(0f, 22f), UiPalette.White);
        TMP_Text spinLabel = Text("Label", spinFace, "Tabla Açık", 28f, UiPalette.White, bold, TextAlignmentOptions.Center);
        spinLabel.enableAutoSizing = true;
        spinLabel.fontSizeMin = 20f;
        spinLabel.fontSizeMax = 28f;
        Anchor(spinLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -34f), new Vector2(186f, 40f));
        var spinToggle = EnsureOn<TurntableToggle>(switchRoot.gameObject);
        var spinSo = new SerializedObject(spinToggle);
        spinSo.FindProperty("spin").objectReferenceValue = Object.FindAnyObjectByType<AutoSpin>();
        spinSo.FindProperty("button").objectReferenceValue = spinButton;
        spinSo.FindProperty("face").objectReferenceValue = spinFace.GetComponent<Image>();
        spinSo.FindProperty("label").objectReferenceValue = spinLabel;
        spinSo.ApplyModifiedPropertiesWithoutUndo();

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

    /// <summary>Full-label button: pink (primary) or ink (secondary), white upper-case label.</summary>
    static Button WideButton(string name, Transform parent, Vector2 position, Vector2 size, bool amber, string label)
    {
        Button button = FlatButton(name, parent, size, amber ? UiPalette.Pink : UiPalette.Ink);
        Anchor((RectTransform)button.transform, new Vector2(0.5f, 0f), position, size);
        TMP_Text text = Text("Label", Face(button), label, 44f, UiPalette.White, bold, TextAlignmentOptions.Center);
        text.fontStyle = FontStyles.UpperCase;
        text.characterSpacing = 4f;
        text.enableAutoSizing = true;
        text.fontSizeMin = 24f;
        text.fontSizeMax = 42f;
        Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(16f, 8f), new Vector2(-16f, -8f));
        return button;
    }

    static void BuildWelcomeBack(GameObject hud)
    {
        RectTransform panel = Modal(hud, "WelcomeBackPanel", "robot", "Tekrar Hoş Geldin!", "Sen yokken de kazandın", 900f, out RectTransform body, out Button close);
        TMP_Text text = Text("Body", body, "", 36f, UiPalette.InkSoft, semiBold, TextAlignmentOptions.Center);
        text.textWrappingMode = TextWrappingModes.Normal;
        Anchor(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -260f), new Vector2(ModalWidth - 140f, 140f));
        TMP_Text amount = Text("Amount", body, "+0", 96f, UiPalette.Pink, bold, TextAlignmentOptions.MidlineRight);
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
        RectTransform overlay = Panel("AdOverlay", hud.transform, null, new Color(0.02f, 0.03f, 0.08f, 0.94f));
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
        RectTransform card = Panel("OrderCard", hud.transform, null, UiPalette.Ink);
        Place(card, new Vector2(0f, 1f), Vector2.one, new Vector2(24f, -TopBarHeight - GoalBarHeight - 280f), new Vector2(-24f, -TopBarHeight - GoalBarHeight - 166f));
        Inset("Fill", card, UiPalette.White);
        Icon("Icon", card, "money_bag", 52f, Vector2.zero).rectTransform.Let(r => Anchor(r, new Vector2(0f, 0.5f), new Vector2(54f, 4f), new Vector2(52f, 52f)));
        TMP_Text description = Text("Description", card, "Sipariş: 12 ördek yıka", 30f, UiPalette.Ink, bold, TextAlignmentOptions.MidlineLeft);
        description.enableAutoSizing = true;
        description.fontSizeMin = 22f;
        description.fontSizeMax = 30f;
        Place(description.rectTransform, new Vector2(0f, 0.35f), new Vector2(1f, 1f), new Vector2(96f, 0f), new Vector2(-330f, -6f));
        TMP_Text progress = Text("Progress", card, "0/12", 28f, UiPalette.Pink, bold, TextAlignmentOptions.MidlineRight);
        Place(progress.rectTransform, new Vector2(0f, 0.35f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(-220f, -6f));
        TMP_Text reward = Text("Reward", card, "+0", 32f, UiPalette.Pink, bold, TextAlignmentOptions.MidlineRight);
        Place(reward.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-200f, 0f), new Vector2(-82f, 0f));
        Icon("Coin", card, "coin", 48f, Vector2.zero).rectTransform.Let(r => Anchor(r, new Vector2(1f, 0.5f), new Vector2(-50f, 0f), new Vector2(48f, 48f)));

        RectTransform fill = StripeBar(card, "Bar", out RectTransform bar);
        Place(bar, Vector2.zero, new Vector2(1f, 0f), new Vector2(96f, 16f), new Vector2(-220f, 42f));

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
            RectTransform frame = Panel("Day" + i, body, null, UiPalette.Ink);
            Anchor(frame, new Vector2(0.5f, 1f), new Vector2((i - 3) * (136f - RuleWidth), -400f), new Vector2(136f, 170f));
            RectTransform tile = Inset("Tile", frame, UiPalette.White);
            TMP_Text dayLabel = Text("Label", tile, $"{i + 1}. Gün", 24f, UiPalette.Ink, bold, TextAlignmentOptions.Center);
            Anchor(dayLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(124f, 34f));
            Icon("Coin", tile, i == 6 ? "crown" : "coin", 48f, new Vector2(0f, 6f));
            TMP_Text reward = Text("Reward", tile, "0", 22f, UiPalette.Ink, bold, TextAlignmentOptions.Center);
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

        // Pink square on the bottom-bar cell.
        RectTransform badge = Badge(Face(openButton), out _);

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

    // ───────────────────────────── shop: looks + packs ─────────────────────────────

    static void BuildCosmeticRows(Transform list, Wallet wallet)
    {
        var manager = Object.FindAnyObjectByType<DuckWash.Cosmetics.CosmeticManager>();
        if (manager == null) return;
        foreach (DuckWash.Cosmetics.CosmeticDefinition cosmetic in manager.Cosmetics)
        {
            RectTransform row = Row("Row_" + cosmetic.Id, list, out Image icon, out TMP_Text title, out TMP_Text desc);
            icon.sprite = null;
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
