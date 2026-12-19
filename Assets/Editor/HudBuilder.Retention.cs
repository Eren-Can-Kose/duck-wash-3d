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

/// <summary>Soft Ceramic / Nintendo Pastel retention HUD sections (before/after, 3D portrait collection, boosts, orders, daily, cosmetics, packs).</summary>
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

        foreach (string modal in new[] { "MarketPanel", "CollectionPanel", "HowToPanel", "DailyPanel", "WelcomeBackPanel", "AdOverlay" })
            root.Find(modal)?.SetAsLastSibling();
    }

    static void BuildBeforeAfter(GameObject hud, WashStation station)
    {
        RectTransform card = Card("BeforeAfterCard", hud.transform, UiPalette.BorderDark, UiPalette.Tile, out RectTransform cardFill, 8f);
        Anchor(card, new Vector2(0.5f, 0f), new Vector2(0f, 410f), new Vector2(640f, 380f));

        RawImage Snapshot(string name, string caption, float x)
        {
            RectTransform frame = Panel(name, cardFill, cardSprite, UiPalette.White);
            Anchor(frame, new Vector2(0.5f, 0.5f), new Vector2(x, 22f), new Vector2(280f, 268f));
            RectTransform imageRect = Rect("Image", frame);
            Place(imageRect, Vector2.zero, Vector2.one, new Vector2(8f, 8f), new Vector2(-8f, -8f));
            imageRect.gameObject.AddComponent<RectMask2D>();
            var image = imageRect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            TMP_Text label = Text("Caption", cardFill, caption, 34f, UiPalette.Ink, bold, TextAlignmentOptions.Center);
            Anchor(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(x, 36f), new Vector2(280f, 46f));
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
        so.FindProperty("areas").objectReferenceValue = Object.FindAnyObjectByType<DuckWash.Factory.AreaView>();
        so.FindProperty("card").objectReferenceValue = group;
        so.FindProperty("beforeImage").objectReferenceValue = before;
        so.FindProperty("afterImage").objectReferenceValue = after;
        so.ApplyModifiedPropertiesWithoutUndo();
        card.gameObject.SetActive(false);
    }

    // ───────────────────────────── shared modal ─────────────────────────────

    static RectTransform Modal(GameObject hud, string name, string icon, string title, string subtitle, float height,
        out RectTransform body, out Button close)
    {
        RectTransform panel = Panel(name, hud.transform, null, UiPalette.Dim);
        panel.GetComponent<Image>().raycastTarget = true;
        Place(panel, Vector2.zero, Vector2.one, new Vector2(0f, BottomBarHeight - RuleWidth), Vector2.zero);

        body = Panel("Modal", panel, sheetSprite, UiPalette.White);
        Place(body, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, height));

        RectTransform header = Panel("Header", body, sheetSprite, UiPalette.Tile);
        Place(header, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -156f), Vector2.zero);
        Rule(header, RectTransform.Edge.Bottom, UiPalette.Border);
        RectTransform iconBg = Panel("IconBg", header, cardSprite, UiPalette.White);
        Anchor(iconBg, new Vector2(0f, 0.5f), new Vector2(82f, 0f), new Vector2(96f, 96f));
        Icon("Icon", iconBg, icon, 60f, Vector2.zero, UiPalette.Pink);
        TMP_Text titleText = Text("Title", header, title, 56f, UiPalette.Ink, bold, TextAlignmentOptions.MidlineLeft);
        titleText.fontStyle = FontStyles.UpperCase;
        titleText.enableAutoSizing = true;
        titleText.fontSizeMin = 34f;
        titleText.fontSizeMax = 56f;
        Place(titleText.rectTransform, new Vector2(0f, 0.5f), Vector2.one, new Vector2(150f, -6f), new Vector2(-148f, -8f));
        TMP_Text subtitleText = Text("Subtitle", header, subtitle, 28f, UiPalette.InkSoft, semiBold, TextAlignmentOptions.TopLeft);
        subtitleText.overflowMode = TextOverflowModes.Ellipsis;
        Place(subtitleText.rectTransform, Vector2.zero, new Vector2(1f, 0.5f), new Vector2(150f, 10f), new Vector2(-148f, -4f));
        close = CloseButton(header);
        Anchor((RectTransform)close.transform, new Vector2(1f, 0.5f), new Vector2(-82f, 0f), new Vector2(88f, 88f));
        return panel;
    }

    static TMP_Text InfoStrip(RectTransform body, float y, string label, out TMP_Text value)
    {
        RectTransform strip = Card("Info", body, UiPalette.Border, UiPalette.Tile, out RectTransform fill, 4f);
        Anchor(strip, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(ModalWidth - 72f, 90f));
        TMP_Text labelText = Text("Label", fill, label, 30f, UiPalette.Ink, bold, TextAlignmentOptions.MidlineLeft);
        labelText.fontStyle = FontStyles.UpperCase;
        labelText.characterSpacing = 3f;
        Place(labelText.rectTransform, Vector2.zero, Vector2.one, new Vector2(28f, 0f), new Vector2(-340f, 0f));
        value = Text("Value", fill, "", 40f, UiPalette.Pink, bold, TextAlignmentOptions.MidlineRight);
        Place(value.rectTransform, Vector2.zero, Vector2.one, new Vector2(360f, 0f), new Vector2(-28f, 0f));
        return labelText;
    }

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

    // ───────────────────────────── collection (3D portraits!) ─────────────────────────────

    static void BuildCollection(GameObject hud, Button openButton)
    {
        var collection = Object.FindAnyObjectByType<CollectionManager>();
        RectTransform panel = Modal(hud, "CollectionPanel", "duck", "Koleksiyon", "Oyuncakları keşfet, ustalaş, vitrinden kazan", 1500f,
            out RectTransform body, out Button close);
        TMP_Text summary = InfoStrip(body, -226f, "Keşfedilen: 0/8", out TMP_Text income);

        RectTransform page = ScrollPage("Page", body, out RectTransform list);
        page.offsetMax = new Vector2(-36f, -300f);

        foreach (DuckType type in System.Linq.Enumerable.ThenBy(System.Linq.Enumerable.OrderBy(collection.Types, t => t.IsSecret), t => t.Rarity))
        {
            RectTransform row = Row("Row_" + type.Id, list, out Image icon, out TMP_Text title, out TMP_Text desc);
            Sprite portrait = AssetDatabase.LoadAssetAtPath<Sprite>(PortraitDir + type.Id + ".png");
            icon.sprite = portrait != null ? portrait : AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + "duck.png");
            icon.rectTransform.sizeDelta = portrait != null ? new Vector2(132f, 132f) : new Vector2(82f, 82f);
            icon.color = Color.white;
            desc.rectTransform.offsetMax = new Vector2(-276f, desc.rectTransform.offsetMax.y);
            title.rectTransform.offsetMax = new Vector2(-286f, title.rectTransform.offsetMax.y);

            Transform rowFill = row.Find("Fill");
            RectTransform rarity = Panel("Rarity", rowFill, pillSprite, UiPalette.Pink);
            Anchor(rarity, new Vector2(1f, 1f), new Vector2(-140f, -52f), new Vector2(204f, 48f));
            TMP_Text rarityText = Text("Text", rarity, "Epik", 26f, Color.white, bold, TextAlignmentOptions.Center);
            Place(rarityText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            TMP_Text mastery = Text("Mastery", rowFill, "", 26f, UiPalette.Pink, bold, TextAlignmentOptions.Center);
            Anchor(mastery.rectTransform, new Vector2(1f, 1f), new Vector2(-140f, -104f), new Vector2(220f, 38f));

            var pips = new Object[CollectionManager.MasteryThresholds.Length];
            for (int p = 0; p < pips.Length; p++)
            {
                RectTransform pipFrame = Panel("Pip" + p, rowFill, pillSprite, UiPalette.BorderDark);
                Anchor(pipFrame, new Vector2(1f, 1f), new Vector2(-188f + p * 32f, -148f), new Vector2(24f, 24f));
                RectTransform pipFill = Panel("Fill", pipFrame, pillSprite, UiPalette.Tile);
                Place(pipFill, Vector2.zero, Vector2.one, new Vector2(3f, 3f), new Vector2(-3f, -3f));
                pips[p] = pipFill.GetComponent<Image>();
            }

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
            SetArray(so.FindProperty("masteryPips"), pips);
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
        Button button = FlatButton(name, parent, new Vector2(166f, 138f), UiPalette.White);
        Anchor((RectTransform)button.transform, new Vector2(0f, 0f), position, new Vector2(166f, 138f));
        RectTransform face = Face(button);
        Icon("Icon", face, icon, 52f, new Vector2(0f, 18f), UiPalette.Pink);
        labelText = Text("Label", face, label, 28f, UiPalette.Ink, bold, TextAlignmentOptions.Center);
        labelText.enableAutoSizing = true;
        labelText.fontSizeMin = 20f;
        labelText.fontSizeMax = 26f;
        Anchor(labelText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -34f), new Vector2(148f, 38f));
        RectTransform tag = Panel("AdTag", button.transform, pillSprite, UiPalette.Pink);
        Anchor(tag, new Vector2(0.5f, 1f), new Vector2(0f, 4f), new Vector2(114f, 34f));
        TMP_Text tagText = Text("Text", tag, "REKLAM", 22f, UiPalette.White, bold, TextAlignmentOptions.Center);
        tagText.characterSpacing = 3f;
        Place(tagText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return button;
    }

    static void BuildBoostBar(GameObject hud)
    {
        RectTransform bar = Rect("BoostBar", hud.transform);
        Place(bar, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        Button coins = SideBoost("CoinsBoost", bar, new Vector2(112f, 316f), "money_bag", "2x Altın", out TMP_Text coinsLabel);
        Button golden = SideBoost("GoldenBoost", bar, new Vector2(112f, 484f), "clover", "Altın Saat", out TMP_Text goldenLabel);

        // Köpürt!: chunky rounded ceramic button with spa-aqua radial meter & 3D lip.
        RectTransform foamRoot = Panel("FoamButton", bar, cardSprite, UiPalette.AquaDark);
        Anchor(foamRoot, new Vector2(1f, 0f), new Vector2(-128f, 356f), new Vector2(196f, 196f));
        var foamImage = foamRoot.GetComponent<Image>();
        foamImage.raycastTarget = true;
        RectTransform meterTrack = Panel("Track", foamRoot, cardSprite, UiPalette.Tile);
        Place(meterTrack, Vector2.zero, Vector2.one, new Vector2(4f, 10f), new Vector2(-4f, -4f));
        RectTransform fillRect = Panel("Meter", meterTrack, cardSprite, UiPalette.Aqua);
        Place(fillRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var fill = fillRect.GetComponent<Image>();
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Radial360;
        fill.fillOrigin = (int)Image.Origin360.Top;
        fill.fillClockwise = true;
        RectTransform inner = Panel("Inner", meterTrack, cardSprite, UiPalette.White);
        Place(inner, Vector2.zero, Vector2.one, new Vector2(16f, 16f), new Vector2(-16f, -16f));
        Icon("Icon", inner, "bubbles", 66f, new Vector2(0f, 18f), UiPalette.Aqua);
        TMP_Text foamLabel = Text("Label", inner, "%0", 28f, UiPalette.Ink, bold, TextAlignmentOptions.Center);
        Anchor(foamLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -38f), new Vector2(144f, 38f));
        var foamButton = foamRoot.gameObject.AddComponent<Button>();
        foamButton.targetGraphic = foamImage;

        // Döner Tabla switch: tactile ceramic button above Köpürt!.
        RectTransform switchRoot = Rect("TurntableSwitch", bar);
        Place(switchRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Button spinButton = FlatButton("Button", switchRoot, new Vector2(196f, 134f), UiPalette.Pink);
        Anchor((RectTransform)spinButton.transform, new Vector2(1f, 0f), new Vector2(-128f, 540f), new Vector2(196f, 134f));
        RectTransform spinFace = Face(spinButton);
        Icon("Icon", spinFace, "spin", 52f, new Vector2(0f, 20f), UiPalette.White);
        TMP_Text spinLabel = Text("Label", spinFace, "Tabla Açık", 26f, UiPalette.White, bold, TextAlignmentOptions.Center);
        spinLabel.enableAutoSizing = true;
        spinLabel.fontSizeMin = 20f;
        spinLabel.fontSizeMax = 26f;
        Anchor(spinLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -32f), new Vector2(176f, 38f));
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

    static Button WideButton(string name, Transform parent, Vector2 position, Vector2 size, bool primary, string label)
    {
        Button button = FlatButton(name, parent, size, primary ? UiPalette.Pink : UiPalette.Ink);
        Anchor((RectTransform)button.transform, new Vector2(0.5f, 0f), position, size);
        TMP_Text text = Text("Label", Face(button), label, 40f, UiPalette.White, bold, TextAlignmentOptions.Center);
        text.fontStyle = FontStyles.UpperCase;
        text.characterSpacing = 3f;
        text.enableAutoSizing = true;
        text.fontSizeMin = 24f;
        text.fontSizeMax = 40f;
        Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(16f, 6f), new Vector2(-16f, -6f));
        return button;
    }

    static void BuildWelcomeBack(GameObject hud)
    {
        RectTransform panel = Modal(hud, "WelcomeBackPanel", "bubbles", "Tekrar Hoş Geldin!", "Sen yokken de kazandın", 880f, out RectTransform body, out Button close);
        TMP_Text text = Text("Body", body, "", 36f, UiPalette.InkSoft, semiBold, TextAlignmentOptions.Center);
        text.textWrappingMode = TextWrappingModes.Normal;
        Anchor(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -252f), new Vector2(ModalWidth - 140f, 130f));
        TMP_Text amount = Text("Amount", body, "+0", 96f, UiPalette.Pink, bold, TextAlignmentOptions.MidlineRight);
        Anchor(amount.rectTransform, new Vector2(0.5f, 1f), new Vector2(-64f, -408f), new Vector2(500f, 130f));
        Icon("Coin", body, "coin", 92f, Vector2.zero, UiPalette.Gold).rectTransform.Let(r => Anchor(r, new Vector2(0.5f, 1f), new Vector2(246f, -408f), new Vector2(92f, 92f)));
        Button collect = WideButton("CollectButton", body, new Vector2(-236f, 114f), new Vector2(436f, 144f), false, "Topla");
        Button doubled = WideButton("DoubleButton", body, new Vector2(236f, 114f), new Vector2(436f, 144f), true, "2x Topla (Reklam)");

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
        RectTransform overlay = Panel("AdOverlay", hud.transform, null, new Color(0.14f, 0.08f, 0.13f, 0.94f));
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
        RectTransform card = Card("OrderCard", hud.transform, UiPalette.BorderDark, UiPalette.White, out RectTransform fillCard, 6f);
        Place(card, new Vector2(0f, 1f), Vector2.one,
            new Vector2(28f, -TopBarHeight - GoalBarHeight - 230f),
            new Vector2(-28f, -TopBarHeight - GoalBarHeight - 134f));
        Icon("Icon", fillCard, "money_bag", 44f, Vector2.zero, UiPalette.Gold).rectTransform.Let(r => Anchor(r, new Vector2(0f, 0.5f), new Vector2(46f, 2f), new Vector2(44f, 44f)));
        TMP_Text description = Text("Description", fillCard, "Sipariş: 12 ördek yıka", 28f, UiPalette.Ink, bold, TextAlignmentOptions.MidlineLeft);
        description.enableAutoSizing = true;
        description.fontSizeMin = 20f;
        description.fontSizeMax = 28f;
        Place(description.rectTransform, new Vector2(0f, 0.38f), new Vector2(1f, 1f), new Vector2(84f, 0f), new Vector2(-310f, -4f));
        TMP_Text progress = Text("Progress", fillCard, "0/12", 26f, UiPalette.Pink, bold, TextAlignmentOptions.MidlineRight);
        Place(progress.rectTransform, new Vector2(0f, 0.38f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(-206f, -4f));
        TMP_Text reward = Text("Reward", fillCard, "+0", 30f, UiPalette.Pink, bold, TextAlignmentOptions.MidlineRight);
        Place(reward.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-190f, 0f), new Vector2(-74f, 0f));
        Icon("Coin", fillCard, "coin", 42f, Vector2.zero, UiPalette.Gold).rectTransform.Let(r => Anchor(r, new Vector2(1f, 0.5f), new Vector2(-44f, 0f), new Vector2(42f, 42f)));

        RectTransform fill = StripeBar(fillCard, "Bar", out RectTransform bar);
        Place(bar, Vector2.zero, new Vector2(1f, 0f), new Vector2(84f, 12f), new Vector2(-206f, 34f));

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
        InfoStrip(body, -226f, "Günlük Giriş Ödülü", out TMP_Text streak);
        streak.fontSize = 28f;

        var tiles = new Object[7];
        var rewards = new Object[7];
        for (int i = 0; i < 7; i++)
        {
            RectTransform frame = Card("Day" + i, body, UiPalette.Border, UiPalette.White, out RectTransform tile, 5f);
            Anchor(frame, new Vector2(0.5f, 1f), new Vector2((i - 3) * 142f, -388f), new Vector2(132f, 168f));
            TMP_Text dayLabel = Text("Label", tile, $"{i + 1}. Gün", 23f, UiPalette.Ink, bold, TextAlignmentOptions.Center);
            Anchor(dayLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(120f, 32f));
            Icon("Coin", tile, i == 6 ? "crown" : "coin", 46f, new Vector2(0f, 6f), i == 6 ? UiPalette.Gold : UiPalette.Gold);
            TMP_Text reward = Text("Reward", tile, "0", 22f, UiPalette.Ink, bold, TextAlignmentOptions.Center);
            reward.enableAutoSizing = true;
            reward.fontSizeMin = 14f;
            reward.fontSizeMax = 22f;
            Anchor(reward.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(118f, 46f));
            tiles[i] = tile.GetComponent<Image>();
            rewards[i] = reward;
        }

        Button claim = WideButton("ClaimButton", body, new Vector2(-236f, 0f), new Vector2(436f, 118f), false, "Ödülü Al");
        Button doubled = WideButton("DoubleButton", body, new Vector2(236f, 0f), new Vector2(436f, 118f), true, "2x Al (Reklam)");
        foreach (Button b in new[] { claim, doubled })
        {
            var rect = (RectTransform)b.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -562f);
        }

        RectTransform page = ScrollPage("Quests", body, out RectTransform list);
        page.offsetMax = new Vector2(-36f, -644f);
        list.GetComponent<VerticalLayoutGroup>().spacing = 14f;
        const int count = 5;
        var titles = new Object[count];
        var progress = new Object[count];
        var buttons = new Object[count];
        var labels = new Object[count];
        for (int i = 0; i < count; i++)
        {
            RectTransform row = Row("Quest" + i, list, out Image icon, out TMP_Text title, out TMP_Text desc);
            row.GetComponent<LayoutElement>().preferredHeight = 152f;
            icon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + (i < 3 ? "sparkles" : "trophy") + ".png");
            icon.color = i < 3 ? UiPalette.Pink : UiPalette.Gold;
            Button action = ActionButton(row, "Al", out TMP_Text label, out GameObject price, out TMP_Text _);
            price.SetActive(false);
            Object.DestroyImmediate(price);
            var actionRect = (RectTransform)action.transform;
            actionRect.offsetMin = new Vector2(-206f, 18f);
            actionRect.offsetMax = new Vector2(-16f, -18f);
            titles[i] = title;
            progress[i] = desc;
            buttons[i] = action;
            labels[i] = label;
        }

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
            icon.sprite = cardSprite;
            icon.type = Image.Type.Sliced;
            icon.rectTransform.sizeDelta = new Vector2(90f, 90f);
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
            icon.color = product == StoreService.Product.CoinsBig || product == StoreService.Product.CoinsSmall ? UiPalette.Gold : UiPalette.Pink;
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
        restoreIcon.color = UiPalette.Aqua;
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
