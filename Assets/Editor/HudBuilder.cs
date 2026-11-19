using DuckWash.Economy;
using DuckWash.Items;
using DuckWash.UI;
using DuckWash.Upgrades;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the restyled UI under the "HUD" canvas in Game.unity (Duck Wash/Build UI).
/// Each section it owns is destroyed and recreated, so running it again gives the same hierarchy.
/// Sibling order: HUD widgets, coin popup template, shop modal, start screen, how-to modal (opened from the start screen).
/// </summary>
public static partial class HudBuilder
{
    const string IconDir = "Assets/UI/Icons/";
    const string SpriteDir = "Assets/UI/Sprites/";
    const string BoldFontPath = "Assets/UI/Fonts/Fredoka-Bold SDF.asset";
    const string SemiBoldFontPath = "Assets/UI/Fonts/Fredoka-SemiBold SDF.asset";
    const string PopupMaterialPath = "Assets/UI/Fonts/Fredoka-Bold SDF Popup.mat";

    const float SideMargin = 40f;
    const float CardRadius = 44f;   // rounded-2xl at 1080 px wide
    const float DepthOffset = 12f;

    // Prototype shades used only here.
    static readonly Color Slate200 = Hex(0xE2E8F0);
    static readonly Color Slate400 = Hex(0x94A3B8);
    static readonly Color Slate700 = Hex(0x334155);
    static readonly Color Slate900 = Hex(0x0F172A);
    static readonly Color Amber400 = Hex(0xFBBF24);
    static readonly Color White85 = new Color(1f, 1f, 1f, 0.85f);

    static readonly string[] OwnedHudSections =
    {
        "TopBar", "ProgressCard", "ControlsHint", "BottomBar", "CoinPopupTemplate", "RareBanner",
        // pre-restyle objects replaced by the sections above
        "CoinIcon", "CoinText", "ProgressBar", "MarketButton",
    };

    static TMP_FontAsset bold, semiBold;
    static Sprite roundRect, pill, circle;

    [MenuItem("Duck Wash/Build UI")]
    public static void BuildUI()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("HudBuilder: exit Play mode before building the UI.");
            return;
        }

        GameObject hud = GameObject.Find("HUD");
        if (hud == null || hud.GetComponent<Canvas>() == null)
        {
            Debug.LogError("HudBuilder: no 'HUD' canvas in the open scene.");
            return;
        }

        LoadAssets();
        ConfigureCanvas(hud);
        Button shopButton = BuildHud(hud);
        BuildShop(hud, shopButton);
        Button howToButton = BuildStart(hud, hud.transform.Find("TopBar/HomeButton").GetComponent<Button>());
        BuildHowTo(hud, howToButton);
        BuildRetention(hud);
        EditorSceneManager.MarkSceneDirty(hud.scene);
        Debug.Log("HudBuilder: UI built.");
    }

    static void LoadAssets()
    {
        bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BoldFontPath);
        semiBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SemiBoldFontPath);
        roundRect = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "RoundRect.png");
        pill = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "Pill.png");
        circle = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "Circle.png");
    }

    static void ConfigureCanvas(GameObject hud)
    {
        var scaler = hud.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
    }

    // ───────────────────────────── HUD ─────────────────────────────

    static Button BuildHud(GameObject hud)
    {
        Transform root = hud.transform;
        DestroyChildren(root, OwnedHudSections);

        var gameHud = hud.GetComponent<GameHUD>();
        var hudSo = new SerializedObject(gameHud);
        var wallet = hudSo.FindProperty("wallet").objectReferenceValue as Wallet;

        // Top bar: home button | duck label (flex) | coin pill
        RectTransform topBar = Rect("TopBar", root);
        topBar.anchorMin = new Vector2(0f, 1f);
        topBar.anchorMax = new Vector2(1f, 1f);
        topBar.pivot = new Vector2(0.5f, 0.5f);
        topBar.offsetMin = new Vector2(SideMargin, 0f);
        topBar.offsetMax = new Vector2(-SideMargin, 0f);
        topBar.sizeDelta = new Vector2(topBar.sizeDelta.x, 130f);
        topBar.anchoredPosition = new Vector2(0f, -110f);
        var row = topBar.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 20f;
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = row.childForceExpandHeight = false;

        Button home = Button3D("HomeButton", topBar, new Vector2(130f, 130f),
            Color.white, UiPalette.Slate100, Slate400, UiPalette.Sky200, 7f);
        Icon("Icon", Face(home), "home", 72f, Vector2.zero);
        Layout(home.gameObject, 130f, 130f, 0f);

        RectTransform duckLabel = Panel("DuckLabel", topBar, roundRect, White85, CardRadius);
        Layout(duckLabel.gameObject, -1f, 130f, 1f).minWidth = 200f;
        TMP_Text stage = Text("Stage", duckLabel, "Ördek #1", 30f, UiPalette.Sky600, bold, TextAlignmentOptions.Center);
        stage.fontStyle = FontStyles.UpperCase;
        stage.characterSpacing = 6f;
        Place(stage.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(20f, -4f), new Vector2(-20f, -8f));
        TMP_Text title = Text("Title", duckLabel, "Klasik Sarı Ördek", 40f, UiPalette.Slate800, bold, TextAlignmentOptions.Center);
        title.overflowMode = TextOverflowModes.Ellipsis;
        Place(title.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(20f, 10f), new Vector2(-20f, 4f));

        RectTransform coinPill = Panel("CoinPill", topBar, roundRect, Color.white, CardRadius);
        Layout(coinPill.gameObject, -1f, 120f, 0f);
        RectTransform coinFill = Panel("Fill", coinPill, roundRect, Amber400, CardRadius - 8f);
        Place(coinFill, Vector2.zero, Vector2.one, new Vector2(8f, 8f), new Vector2(-8f, -8f));
        coinFill.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        var coinRow = coinPill.gameObject.AddComponent<HorizontalLayoutGroup>();
        coinRow.padding = new RectOffset(32, 36, 8, 8);
        coinRow.spacing = 12f;
        coinRow.childAlignment = TextAnchor.MiddleCenter;
        coinRow.childControlWidth = coinRow.childControlHeight = true;
        coinRow.childForceExpandWidth = coinRow.childForceExpandHeight = false;
        Image coinIcon = Icon("Icon", coinPill, "coin", 64f, Vector2.zero);
        Layout(coinIcon.gameObject, 64f, 64f, 0f);
        TMP_Text coins = Text("CoinText", coinPill, "0 <size=70%>(+10)</size>", 52f, UiPalette.Amber950, bold, TextAlignmentOptions.Center);

        // Progress card
        RectTransform card = Panel("ProgressCard", root, roundRect, White85, CardRadius);
        Anchor(card, new Vector2(0.5f, 1f), new Vector2(0f, -270f), new Vector2(1000f, 120f));
        Image bubbles = Icon("Icon", card, "bubbles", 40f, Vector2.zero);
        Anchor(bubbles.rectTransform, new Vector2(0f, 1f), new Vector2(50f, -34f), new Vector2(40f, 40f));
        TMP_Text label = Text("Label", card, "Temizlik Oranı (Hedef: %85)", 30f, Slate700, bold, TextAlignmentOptions.MidlineLeft);
        Anchor(label.rectTransform, new Vector2(0f, 1f), new Vector2(390f, -34f), new Vector2(600f, 44f));
        TMP_Text percent = Text("Percent", card, "%0", 34f, UiPalette.Sky600, bold, TextAlignmentOptions.MidlineRight);
        Anchor(percent.rectTransform, new Vector2(1f, 1f), new Vector2(-120f, -34f), new Vector2(180f, 44f));

        RectTransform bar = Panel("Bar", card, pill, Slate200, 18f);
        bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0f);
        bar.pivot = new Vector2(0.5f, 0f);
        bar.sizeDelta = new Vector2(960f, 36f);
        bar.anchoredPosition = new Vector2(0f, 20f);
        RectTransform fillArea = Rect("FillArea", bar);
        Place(fillArea, Vector2.zero, Vector2.one, new Vector2(6f, 6f), new Vector2(-6f, -6f));
        RectTransform fill = Panel("Fill", fillArea, pill, Color.white, 12f);
        Place(fill, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
        fill.gameObject.AddComponent<UiGradient>().Set(UiGradient.Direction.Horizontal, UiPalette.Sky400, UiPalette.Cyan400, UiPalette.Emerald400);

        // Controls hint (dark pill above the bottom bar)
        RectTransform hint = Panel("ControlsHint", root, pill, Color.white, 40f);
        hint.anchorMin = hint.anchorMax = new Vector2(0.5f, 0f);
        hint.pivot = new Vector2(0.5f, 0f);
        hint.anchoredPosition = new Vector2(0f, 280f);
        RectTransform hintFill = Panel("Fill", hint, pill, new Color(Slate900.r, Slate900.g, Slate900.b, 0.88f), 35f);
        Place(hintFill, Vector2.zero, Vector2.one, new Vector2(5f, 5f), new Vector2(-5f, -5f));
        hintFill.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        var hintRow = hint.gameObject.AddComponent<HorizontalLayoutGroup>();
        hintRow.padding = new RectOffset(36, 40, 18, 18);
        hintRow.spacing = 12f;
        hintRow.childAlignment = TextAnchor.MiddleCenter;
        hintRow.childControlWidth = hintRow.childControlHeight = true;
        hintRow.childForceExpandWidth = hintRow.childForceExpandHeight = false;
        var hintFit = hint.gameObject.AddComponent<ContentSizeFitter>();
        hintFit.horizontalFit = hintFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        Image pointer = Icon("Icon", hint, "point_up", 44f, Vector2.zero);
        Layout(pointer.gameObject, 44f, 44f, 0f);
        Text("Text", hint, "Ördeği sürterek temizle, boşlukta sürükleyip döndür!", 30f, Color.white, bold, TextAlignmentOptions.Center);

        // Bottom bar: 4-column grid — Dükkan, Koleksiyon, Görevler, Harita (the last three are added by BuildRetention).
        RectTransform bottomBar = Rect("BottomBar", root);
        bottomBar.anchorMin = bottomBar.anchorMax = new Vector2(0.5f, 0f);
        bottomBar.pivot = new Vector2(0.5f, 0f);
        bottomBar.sizeDelta = new Vector2(4f * BottomCell + 3f * 20f, 170f);
        bottomBar.anchoredPosition = new Vector2(0f, 60f);
        var grid = bottomBar.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(BottomCell, 170f);
        grid.spacing = new Vector2(20f, 0f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        grid.childAlignment = TextAnchor.UpperLeft;

        Button shop = BottomButton("ShopButton", bottomBar, "cart", "Dükkan", UiPalette.Amber300, UiPalette.Amber500, UiPalette.Amber700, UiPalette.Amber950);
        RectTransform shopFace = Face(shop);

        RectTransform badge = Panel("Badge", shopFace, circle, Color.white, 0f);
        Anchor(badge, new Vector2(1f, 1f), new Vector2(-6f, -6f), new Vector2(44f, 44f));
        RectTransform badgeDot = Panel("Dot", badge, circle, UiPalette.Rose500, 0f);
        Place(badgeDot, Vector2.zero, Vector2.one, new Vector2(6f, 6f), new Vector2(-6f, -6f));

        var shopBadge = shop.gameObject.AddComponent<ShopBadge>();
        var badgeSo = new SerializedObject(shopBadge);
        badgeSo.FindProperty("upgrades").objectReferenceValue = Object.FindAnyObjectByType<UpgradeManager>();
        badgeSo.FindProperty("items").objectReferenceValue = Object.FindAnyObjectByType<ItemManager>();
        badgeSo.FindProperty("wallet").objectReferenceValue = wallet;
        badgeSo.FindProperty("dot").objectReferenceValue = badge.gameObject;
        badgeSo.ApplyModifiedPropertiesWithoutUndo();

        // Coin popup template ("+N" with a coin icon to its right)
        TMP_Text popup = Text("CoinPopupTemplate", root, "+10", 72f, Amber400, bold, TextAlignmentOptions.Center);
        Anchor(popup.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 110f));
        var popupMaterial = PopupMaterial();
        if (popupMaterial != null) popup.fontSharedMaterial = popupMaterial;
        var popupGroup = popup.gameObject.AddComponent<CanvasGroup>();
        popupGroup.interactable = popupGroup.blocksRaycasts = false;
        Icon("Coin", popup.rectTransform, "coin", 72f, new Vector2(80f, 0f));
        popup.gameObject.SetActive(false);

        // Rare duck banner (under the progress card; never blocks touches)
        RectTransform banner = Panel("RareBanner", root, roundRect, Color.white, CardRadius);
        Anchor(banner, new Vector2(0.5f, 1f), new Vector2(0f, -560f), new Vector2(760f, 170f));
        RectTransform bannerFill = Panel("Fill", banner, roundRect, Color.white, CardRadius - 8f);
        Place(bannerFill, Vector2.zero, Vector2.one, new Vector2(8f, 8f), new Vector2(-8f, -8f));
        bannerFill.gameObject.AddComponent<UiGradient>().Set(UiGradient.Direction.Vertical, UiPalette.Amber300, UiPalette.Amber500);
        TMP_Text bannerTitle = Text("Title", banner, "NADİR ÖRDEK!", 52f, UiPalette.Amber950, bold, TextAlignmentOptions.Center);
        Anchor(bannerTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(520f, 70f));
        Icon("SparkleLeft", banner, "sparkles", 60f, new Vector2(-280f, 30f));
        Icon("SparkleRight", banner, "sparkles", 60f, new Vector2(280f, 30f));
        TMP_Text bannerText = Text("Text", banner, "Kral Altın Ördek ×12", 38f, UiPalette.Slate800, bold, TextAlignmentOptions.Center);
        Anchor(bannerText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -38f), new Vector2(700f, 56f));
        var bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
        bannerGroup.interactable = bannerGroup.blocksRaycasts = false;
        banner.gameObject.SetActive(false);

        // Wire GameHUD
        hudSo.FindProperty("rareBanner").objectReferenceValue = bannerGroup;
        hudSo.FindProperty("rareBannerText").objectReferenceValue = bannerText;
        hudSo.FindProperty("rareBannerTitle").objectReferenceValue = bannerTitle;
        hudSo.FindProperty("coinText").objectReferenceValue = coins;
        hudSo.FindProperty("progressPercentText").objectReferenceValue = percent;
        hudSo.FindProperty("duckStageText").objectReferenceValue = stage;
        hudSo.FindProperty("duckTitleText").objectReferenceValue = title;
        hudSo.FindProperty("progressFill").objectReferenceValue = fill;
        hudSo.FindProperty("controlsHint").objectReferenceValue = hint.gameObject;
        hudSo.FindProperty("coinPopupTemplate").objectReferenceValue = popup;
        hudSo.ApplyModifiedPropertiesWithoutUndo();

        // Order: HUD widgets, popup template; modals are appended after these by later sections.
        topBar.SetSiblingIndex(0);
        card.SetSiblingIndex(1);
        hint.SetSiblingIndex(2);
        bottomBar.SetSiblingIndex(3);
        popup.transform.SetSiblingIndex(4);
        banner.SetSiblingIndex(5);

        LayoutRebuilder.ForceRebuildLayoutImmediate(hud.GetComponent<RectTransform>());
        return shop;
    }

    // ───────────────────────────── Shop (Dükkan) ─────────────────────────────

    static readonly Color Slate50 = Hex(0xF8FAFC);
    static readonly Color Sky100 = Hex(0xE0F2FE);
    static readonly Color Sky500 = Hex(0x0EA5E9);
    static readonly Color Amber50 = Hex(0xFFFBEB);
    static readonly Color Amber200 = Hex(0xFDE68A);
    static readonly Color Amber900 = Hex(0x78350F);

    const float ModalWidth = 1040f;
    const float RowHeight = 220f;

    static void BuildShop(GameObject hud, Button openButton)
    {
        Transform root = hud.transform;
        DestroyChildren(root, new[] { "MarketPanel" });

        var market = hud.GetComponent<MarketPanel>();
        var hudSo = new SerializedObject(hud.GetComponent<GameHUD>());
        var wallet = hudSo.FindProperty("wallet").objectReferenceValue as Wallet;
        var upgrades = Object.FindAnyObjectByType<UpgradeManager>();
        var items = Object.FindAnyObjectByType<ItemManager>();

        // Full-screen dim backdrop: a raycast target, so touches never reach the duck while the shop is open.
        RectTransform panel = Panel("MarketPanel", root, null, new Color(Slate900.r, Slate900.g, Slate900.b, 0.6f), 0f);
        panel.GetComponent<Image>().raycastTarget = true;
        Place(panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // Modal: sky-200 border, white body, anchored to the bottom like the prototype on phones.
        RectTransform modal = Panel("Modal", panel, roundRect, UiPalette.Sky200, 56f);
        modal.anchorMin = modal.anchorMax = new Vector2(0.5f, 0f);
        modal.pivot = new Vector2(0.5f, 0f);
        modal.sizeDelta = new Vector2(ModalWidth, 1500f);
        modal.anchoredPosition = new Vector2(0f, 30f);
        RectTransform body = Panel("Body", modal, roundRect, Color.white, 48f);
        Place(body, Vector2.zero, Vector2.one, new Vector2(8f, 8f), new Vector2(-8f, -8f));

        // Header
        Icon("Icon", body, "cart", 84f, Vector2.zero).rectTransform.Let(r => Anchor(r, new Vector2(0f, 1f), new Vector2(84f, -84f), new Vector2(84f, 84f)));
        TMP_Text title = Text("Title", body, "Dükkan", 56f, UiPalette.Slate800, bold, TextAlignmentOptions.MidlineLeft);
        Anchor(title.rectTransform, new Vector2(0f, 1f), new Vector2(440f, -64f), new Vector2(560f, 64f));
        TMP_Text subtitle = Text("Subtitle", body, "Ekipmanını ve otomasyonu geliştir", 30f, Slate400, semiBold, TextAlignmentOptions.MidlineLeft);
        Anchor(subtitle.rectTransform, new Vector2(0f, 1f), new Vector2(440f, -112f), new Vector2(560f, 40f));
        Button close = CircleButton("CloseButton", body, 90f, UiPalette.Rose500);
        Anchor((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(-84f, -84f), new Vector2(90f, 90f));
        TMP_Text x = Text("X", close.transform, "X", 44f, Color.white, bold, TextAlignmentOptions.Center);
        Place(x.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RectTransform divider = Panel("Divider", body, null, UiPalette.Slate100, 0f);
        Anchor(divider, new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(ModalWidth - 80f, 4f));

        // Balance row
        RectTransform balance = Panel("Balance", body, roundRect, Amber200, 36f);
        Anchor(balance, new Vector2(0.5f, 1f), new Vector2(0f, -232f), new Vector2(ModalWidth - 80f, 96f));
        RectTransform balanceFill = Panel("Fill", balance, roundRect, Amber50, 32f);
        Place(balanceFill, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
        TMP_Text balanceLabel = Text("Label", balance, "Mevcut Altın Bakiyesi:", 32f, Amber900, bold, TextAlignmentOptions.MidlineLeft);
        Place(balanceLabel.rectTransform, Vector2.zero, Vector2.one, new Vector2(32f, 0f), new Vector2(-300f, 0f));
        TMP_Text balanceValue = Text("Value", balance, "0", 40f, UiPalette.Amber700, bold, TextAlignmentOptions.MidlineRight);
        Place(balanceValue.rectTransform, Vector2.zero, Vector2.one, new Vector2(400f, 0f), new Vector2(-96f, 0f));
        Icon("Coin", balance, "coin", 52f, Vector2.zero).rectTransform.Let(r => Anchor(r, new Vector2(1f, 0.5f), new Vector2(-52f, 0f), new Vector2(52f, 52f)));

        // Tabs: white 3D pills; the selected one shows an amber highlight face.
        string[] tabNames = { "Güçlendirme", "Eşyalar", "Görünüm", "Paketler" };
        int tabCount = tabNames.Length;
        const float tabWidth = 232f;
        var tabs = new Button[tabCount];
        var highlights = new GameObject[tabCount];
        for (int i = 0; i < tabCount; i++)
        {
            Button tab = Button3D("Tab" + i, body, new Vector2(tabWidth, 110f), Color.white, UiPalette.Slate100, Slate400, UiPalette.Sky200, 6f);
            Anchor((RectTransform)tab.transform, new Vector2(0.5f, 1f), new Vector2((i - (tabCount - 1) * 0.5f) * (tabWidth + 8f), -360f), new Vector2(tabWidth, 110f));
            RectTransform face = Face(tab);
            RectTransform highlight = Panel("Active", face, roundRect, Color.white, CardRadius - 6f);
            Place(highlight, Vector2.zero, Vector2.one, new Vector2(6f, 6f), new Vector2(-6f, -6f));
            highlight.gameObject.AddComponent<UiGradient>().Set(UiGradient.Direction.Vertical, UiPalette.Amber300, UiPalette.Amber500);
            TMP_Text label = Text("Label", face, tabNames[i], 34f, UiPalette.Slate800, bold, TextAlignmentOptions.Center);
            label.enableAutoSizing = true;
            label.fontSizeMin = 22f;
            label.fontSizeMax = 34f;
            Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(10f, 0f), new Vector2(-10f, 0f));
            tabs[i] = tab;
            highlights[i] = highlight.gameObject;
        }

        // Pages: scrolling lists of rows.
        RectTransform upgradesPage = ScrollPage("UpgradesPage", body, out RectTransform upgradeList);
        RectTransform itemsPage = ScrollPage("ItemsPage", body, out RectTransform itemList);
        RectTransform looksPage = ScrollPage("LooksPage", body, out RectTransform lookList);
        RectTransform packsPage = ScrollPage("PacksPage", body, out RectTransform packList);
        BuildCosmeticRows(lookList, wallet);
        BuildPackRows(packList);

        foreach (UpgradeDefinition upgrade in upgrades.Definitions)
        {
            RectTransform row = Row("Row_" + upgrade.Id, upgradeList, out Image icon, out TMP_Text rowTitle, out TMP_Text desc);
            TMP_Text level = LevelPill(row);
            Button buy = ActionButton(row, "Yükselt", out TMP_Text _, out GameObject _, out TMP_Text cost);

            var view = row.gameObject.AddComponent<UpgradeButton>();
            var so = new SerializedObject(view);
            so.FindProperty("upgrade").objectReferenceValue = upgrade;
            so.FindProperty("manager").objectReferenceValue = upgrades;
            so.FindProperty("wallet").objectReferenceValue = wallet;
            so.FindProperty("items").objectReferenceValue = items;
            so.FindProperty("iconImage").objectReferenceValue = icon;
            so.FindProperty("titleText").objectReferenceValue = rowTitle;
            so.FindProperty("levelText").objectReferenceValue = level;
            so.FindProperty("descriptionText").objectReferenceValue = desc;
            so.FindProperty("costText").objectReferenceValue = cost;
            so.FindProperty("buyButton").objectReferenceValue = buy;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        foreach (ItemDefinition item in items.Items)
        {
            RectTransform row = Row("Row_" + item.Id, itemList, out Image icon, out TMP_Text rowTitle, out TMP_Text desc);
            Button action = ActionButton(row, "Satın Al", out TMP_Text actionLabel, out GameObject price, out TMP_Text cost);

            var view = row.gameObject.AddComponent<ItemButton>();
            var so = new SerializedObject(view);
            so.FindProperty("item").objectReferenceValue = item;
            so.FindProperty("manager").objectReferenceValue = items;
            so.FindProperty("wallet").objectReferenceValue = wallet;
            so.FindProperty("iconImage").objectReferenceValue = icon;
            so.FindProperty("titleText").objectReferenceValue = rowTitle;
            so.FindProperty("descriptionText").objectReferenceValue = desc;
            so.FindProperty("actionButton").objectReferenceValue = action;
            so.FindProperty("actionLabel").objectReferenceValue = actionLabel;
            so.FindProperty("priceGroup").objectReferenceValue = price;
            so.FindProperty("costText").objectReferenceValue = cost;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        var marketSo = new SerializedObject(market);
        marketSo.FindProperty("panel").objectReferenceValue = panel.gameObject;
        marketSo.FindProperty("openButton").objectReferenceValue = openButton;
        marketSo.FindProperty("closeButton").objectReferenceValue = close;
        SetArray(marketSo.FindProperty("tabButtons"), tabs);
        SetArray(marketSo.FindProperty("tabHighlights"), highlights);
        SetArray(marketSo.FindProperty("pages"), new Object[] { upgradesPage.gameObject, itemsPage.gameObject, looksPage.gameObject, packsPage.gameObject });
        marketSo.FindProperty("wallet").objectReferenceValue = wallet;
        marketSo.FindProperty("balanceText").objectReferenceValue = balanceValue;
        marketSo.ApplyModifiedPropertiesWithoutUndo();

        // Edit-mode preview state: first tab selected, panel hidden (MarketPanel.Awake does the same at runtime).
        upgradesPage.gameObject.SetActive(true);
        itemsPage.gameObject.SetActive(false);
        looksPage.gameObject.SetActive(false);
        packsPage.gameObject.SetActive(false);
        for (int i = 1; i < tabCount; i++) highlights[i].SetActive(false);
        panel.SetAsLastSibling();
        panel.gameObject.SetActive(false);
    }

    // ───────────────────────────── Start screen ─────────────────────────────

    static readonly Color Sky300 = Hex(0x7DD3FC);
    static readonly Color Sky900 = Hex(0x0C4A6E);
    static readonly Color Sky50 = Hex(0xF0F9FF);
    static readonly Color Purple50 = Hex(0xFAF5FF);

    /// <summary>Builds the title screen; returns its "Nasıl Oynanır?" button for the how-to modal.</summary>
    static Button BuildStart(GameObject hud, Button homeButton)
    {
        Transform root = hud.transform;
        DestroyChildren(root, new[] { "StartScreen" });

        // Backdrop: sky-200 → white → sky-300 wash over the 3D scene; raycast target so the duck can't be touched.
        RectTransform screen = Panel("StartScreen", root, null, Color.white, 0f);
        Place(screen, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var backdrop = screen.GetComponent<Image>();
        backdrop.raycastTarget = true;
        screen.gameObject.AddComponent<UiGradient>().Set(UiGradient.Direction.Vertical,
            WithAlpha(UiPalette.Sky200, 0.97f), WithAlpha(Color.white, 0.3f), WithAlpha(Sky300, 0.97f));

        // Rising bubbles behind the cards.
        RectTransform bubbleArea = Rect("Bubbles", screen);
        Place(bubbleArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RectTransform bubble = Panel("BubbleTemplate", bubbleArea, circle, new Color(1f, 1f, 1f, 0.55f), 0f);
        RectTransform shine = Panel("Shine", bubble, circle, new Color(1f, 1f, 1f, 0.9f), 0f);
        Place(shine, new Vector2(0.2f, 0.55f), new Vector2(0.45f, 0.8f), Vector2.zero, Vector2.zero);
        RectTransform rim = Panel("Rim", bubble, circle, WithAlpha(UiPalette.Sky200, 0.35f), 0f);
        Place(rim, new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.9f), Vector2.zero, Vector2.zero);
        bubble.gameObject.SetActive(false);
        var layer = bubbleArea.gameObject.AddComponent<BubbleLayer>();
        var layerSo = new SerializedObject(layer);
        layerSo.FindProperty("bubbleTemplate").objectReferenceValue = bubble.GetComponent<Image>();
        layerSo.ApplyModifiedPropertiesWithoutUndo();

        // Top bar: sound toggle (left), how-to (right).
        Button sound = Button3D("SoundButton", screen, new Vector2(380f, 120f),
            Color.white, UiPalette.Slate100, Slate400, UiPalette.Sky200, 7f);
        Anchor((RectTransform)sound.transform, new Vector2(0f, 1f), new Vector2(SideMargin + 190f, -110f), new Vector2(380f, 120f));
        Image soundIcon = Icon("Icon", Face(sound), "sound_on", 60f, new Vector2(-110f, 0f));
        TMP_Text soundLabel = Text("Label", Face(sound), "Ses Açık", 38f, Slate900, bold, TextAlignmentOptions.MidlineLeft);
        Anchor(soundLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(50f, 0f), new Vector2(220f, 60f));
        var toggle = sound.gameObject.AddComponent<SoundToggle>();
        var toggleSo = new SerializedObject(toggle);
        toggleSo.FindProperty("icon").objectReferenceValue = soundIcon;
        toggleSo.FindProperty("label").objectReferenceValue = soundLabel;
        toggleSo.FindProperty("onSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + "sound_on.png");
        toggleSo.FindProperty("offSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + "sound_off.png");
        toggleSo.ApplyModifiedPropertiesWithoutUndo();

        Button howTo = Button3D("HowToButton", screen, new Vector2(460f, 120f),
            Color.white, UiPalette.Slate100, Slate400, UiPalette.Sky200, 7f);
        Anchor((RectTransform)howTo.transform, new Vector2(1f, 1f), new Vector2(-SideMargin - 230f, -110f), new Vector2(460f, 120f));
        Icon("Icon", Face(howTo), "question", 56f, new Vector2(-165f, 0f));
        TMP_Text howToLabel = Text("Label", Face(howTo), "Nasıl Oynanır?", 38f, Slate900, bold, TextAlignmentOptions.MidlineLeft);
        Anchor(howToLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(40f, 0f), new Vector2(320f, 60f));

        // Logo card under the duck (the 3D duck stays visible in the middle of the screen).
        RectTransform logo = Panel("Logo", screen, roundRect, Color.white, 64f);
        Anchor(logo, new Vector2(0.5f, 0.5f), new Vector2(0f, -330f), new Vector2(900f, 290f));
        RectTransform logoFill = Panel("Fill", logo, roundRect, WithAlpha(Color.white, 0.9f), 52f);
        Place(logoFill, Vector2.zero, Vector2.one, new Vector2(12f, 12f), new Vector2(-12f, -12f));
        TMP_Text logoTitle = Text("Title", logo, "DUCK WASH <color=#F59E0B>3D</color>", 112f, UiPalette.Sky600, bold, TextAlignmentOptions.Center);
        Anchor(logoTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(860f, 140f));
        TMP_Text tagline = Text("Tagline", logo, "KÖPÜRT • TEMİZLE • FABRİKAYI BÜYÜT", 32f, UiPalette.Slate500, bold, TextAlignmentOptions.Center);
        tagline.characterSpacing = 4f;
        Anchor(tagline.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -78f), new Vector2(700f, 50f));
        Icon("BubblesLeft", logo, "bubbles", 44f, new Vector2(-380f, -78f));
        Icon("BubblesRight", logo, "bubbles", 44f, new Vector2(380f, -78f));

        // Big amber OYNA button + caption.
        Button play = Button3D("PlayButton", screen, new Vector2(780f, 190f),
            UiPalette.Amber300, UiPalette.Amber500, UiPalette.Amber700, Color.white, 9f);
        Anchor((RectTransform)play.transform, new Vector2(0.5f, 0f), new Vector2(0f, 330f), new Vector2(780f, 190f));
        TMP_Text playLabel = Text("Label", Face(play), "OYNA", 80f, UiPalette.Amber950, bold, TextAlignmentOptions.Center);
        playLabel.characterSpacing = 10f;
        Place(playLabel.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        TMP_Text caption = Text("Caption", screen, "Bütçe sadece bir diş fırçasına yetti. Gerisi sende!", 30f, WithAlpha(Sky900, 0.7f), bold, TextAlignmentOptions.Center);
        Anchor(caption.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 180f), new Vector2(900f, 50f));

        var start = hud.GetComponent<StartScreen>();
        if (start == null) start = hud.AddComponent<StartScreen>();
        var startSo = new SerializedObject(start);
        startSo.FindProperty("root").objectReferenceValue = screen;
        startSo.FindProperty("playButton").objectReferenceValue = play;
        startSo.FindProperty("homeButton").objectReferenceValue = homeButton;
        string[] hudWidgets = { "TopBar", "ProgressCard", "ControlsHint", "BottomBar" };
        var groups = new Object[hudWidgets.Length];
        for (int i = 0; i < hudWidgets.Length; i++)
        {
            GameObject widget = root.Find(hudWidgets[i]).gameObject;
            var group = widget.GetComponent<CanvasGroup>();
            if (group == null) group = widget.AddComponent<CanvasGroup>();
            groups[i] = group;
        }
        SetArray(startSo.FindProperty("hudGroups"), groups);
        startSo.ApplyModifiedPropertiesWithoutUndo();

        screen.SetAsLastSibling();
        return howTo;
    }

    // ───────────────────────────── How-to modal ─────────────────────────────

    static void BuildHowTo(GameObject hud, Button openButton)
    {
        Transform root = hud.transform;
        DestroyChildren(root, new[] { "HowToPanel" });

        RectTransform panel = Panel("HowToPanel", root, null, WithAlpha(Slate900, 0.6f), 0f);
        panel.GetComponent<Image>().raycastTarget = true;
        Place(panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        RectTransform card = Panel("Card", panel, roundRect, UiPalette.Sky200, 56f);
        Anchor(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 1260f));
        RectTransform body = Panel("Body", card, roundRect, Color.white, 48f);
        Place(body, Vector2.zero, Vector2.one, new Vector2(8f, 8f), new Vector2(-8f, -8f));

        Icon("Icon", body, "bubbles", 64f, Vector2.zero).rectTransform.Let(r => Anchor(r, new Vector2(0f, 1f), new Vector2(76f, -84f), new Vector2(64f, 64f)));
        TMP_Text title = Text("Title", body, "Nasıl Oynanır?", 56f, UiPalette.Slate800, bold, TextAlignmentOptions.MidlineLeft);
        Anchor(title.rectTransform, new Vector2(0f, 1f), new Vector2(420f, -84f), new Vector2(600f, 70f));
        Button close = CircleButton("CloseButton", body, 84f, UiPalette.Rose500);
        Anchor((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(-80f, -84f), new Vector2(84f, 84f));
        TMP_Text x = Text("X", close.transform, "X", 42f, Color.white, bold, TextAlignmentOptions.Center);
        Place(x.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        HowToRow(body, 0, Sky50, "sponge", "1. Ovalayarak Temizle",
            "Parmağını kirli ördeğin üzerinde gezdir; çamur silinir, köpükler çıkar. Boş alanda sürükleyerek ördeği döndür.");
        HowToRow(body, 1, Amber50, "cart", "2. Fabrikayı Güçlendir",
            "Altınlarla temizlik gücünü, fırça alanını ve ördek değerini artır; Dükkan'dan daha iyi aletler al.");
        HowToRow(body, 2, Purple50, "crown", "3. Nadir Ördekleri Keşfet",
            "Nadir, boss ve gizli ördekleri bul; koleksiyonunu tamamla, vitrinden pasif gelir kazan!");

        Button done = Button3D("DoneButton", body, new Vector2(880f, 140f),
            UiPalette.Sky400, UiPalette.Sky600, UiPalette.Sky700, Color.white, 8f);
        Anchor((RectTransform)done.transform, new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(880f, 140f));
        TMP_Text doneLabel = Text("Label", Face(done), "Harika, Başlayalım!", 48f, Color.white, bold, TextAlignmentOptions.Center);
        Place(doneLabel.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        var howTo = hud.GetComponent<HowToPanel>();
        if (howTo == null) howTo = hud.AddComponent<HowToPanel>();
        var so = new SerializedObject(howTo);
        so.FindProperty("panel").objectReferenceValue = panel.gameObject;
        so.FindProperty("openButton").objectReferenceValue = openButton;
        so.FindProperty("closeButton").objectReferenceValue = close;
        so.FindProperty("doneButton").objectReferenceValue = done;
        so.ApplyModifiedPropertiesWithoutUndo();

        panel.SetAsLastSibling();
        panel.gameObject.SetActive(false);
    }

    static void HowToRow(RectTransform body, int index, Color color, string icon, string heading, string text)
    {
        RectTransform row = Panel("Row" + index, body, roundRect, color, 40f);
        Anchor(row, new Vector2(0.5f, 1f), new Vector2(0f, -330f - index * 290f), new Vector2(880f, 260f));
        Icon("Icon", row, icon, 84f, Vector2.zero).rectTransform.Let(r => Anchor(r, new Vector2(0f, 1f), new Vector2(80f, -80f), new Vector2(84f, 84f)));
        TMP_Text h = Text("Heading", row, heading, 40f, UiPalette.Slate800, bold, TextAlignmentOptions.MidlineLeft);
        Place(h.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(150f, -110f), new Vector2(-30f, -40f));
        TMP_Text t = Text("Text", row, text, 30f, UiPalette.Slate500, semiBold, TextAlignmentOptions.TopLeft);
        t.textWrappingMode = TextWrappingModes.Normal;
        Place(t.rectTransform, Vector2.zero, new Vector2(1f, 1f), new Vector2(150f, 24f), new Vector2(-36f, -118f));
    }

    static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

    /// <summary>Viewport (masked) + vertical list below the tabs; returns the page root and its content.</summary>
    static RectTransform ScrollPage(string name, Transform parent, out RectTransform content)
    {
        RectTransform page = Rect(name, parent);
        Place(page, Vector2.zero, Vector2.one, new Vector2(32f, 32f), new Vector2(-32f, -440f));
        var scroll = page.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        RectTransform viewport = Rect("Viewport", page);
        Place(viewport, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        viewport.gameObject.AddComponent<RectMask2D>();
        var hit = viewport.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);

        content = Rect("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.offsetMin = content.offsetMax = Vector2.zero;
        var list = content.gameObject.AddComponent<VerticalLayoutGroup>();
        list.spacing = 24f;
        list.padding = new RectOffset(0, 0, 0, 24);
        list.childControlWidth = list.childControlHeight = true;
        list.childForceExpandWidth = true;
        list.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewport;
        scroll.content = content;
        return page;
    }

    /// <summary>Shop row: slate card, sky icon tile on the left, title + description in the middle.</summary>
    static RectTransform Row(string name, Transform list, out Image icon, out TMP_Text title, out TMP_Text description)
    {
        RectTransform row = Panel(name, list, roundRect, UiPalette.Slate100, 40f);
        Layout(row.gameObject, -1f, RowHeight, 1f);
        RectTransform fill = Panel("Fill", row, roundRect, Slate50, 36f);
        Place(fill, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));

        RectTransform tile = Panel("IconTile", row, roundRect, Sky100, 36f);
        Anchor(tile, new Vector2(0f, 0.5f), new Vector2(98f, 0f), new Vector2(136f, 136f));
        icon = Icon("Icon", tile, "sparkles", 92f, Vector2.zero);

        title = Text("Title", row, "", 38f, UiPalette.Slate800, bold, TextAlignmentOptions.BottomLeft);
        title.enableAutoSizing = true;
        title.fontSizeMin = 28f;
        title.fontSizeMax = 38f;
        title.overflowMode = TextOverflowModes.Ellipsis;
        Place(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(190f, 14f), new Vector2(-400f, -24f));

        description = Text("Description", row, "", 28f, UiPalette.Slate500, semiBold, TextAlignmentOptions.TopLeft);
        description.textWrappingMode = TextWrappingModes.Normal;
        description.overflowMode = TextOverflowModes.Ellipsis;
        description.lineSpacing = -8f;
        Place(description.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(190f, 20f), new Vector2(-270f, 0f));
        return row;
    }

    /// <summary>Sky-500 "Sv.N" pill to the right of the row title.</summary>
    static TMP_Text LevelPill(RectTransform row)
    {
        RectTransform pillRect = Panel("Level", row, pill, Sky500, 24f);
        pillRect.anchorMin = pillRect.anchorMax = new Vector2(1f, 1f);
        pillRect.pivot = new Vector2(0f, 1f);
        pillRect.sizeDelta = new Vector2(112f, 48f);
        pillRect.anchoredPosition = new Vector2(-388f, -42f);
        TMP_Text level = Text("Text", pillRect, "Sv.1", 28f, Color.white, bold, TextAlignmentOptions.Center);
        Place(level.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return level;
    }

    /// <summary>Amber 3D button on the right of a row: label on top, coin + price below.</summary>
    static Button ActionButton(RectTransform row, string labelText, out TMP_Text label, out GameObject priceGroup, out TMP_Text cost)
    {
        Button button = Button3D("Action", row, new Vector2(230f, 150f), UiPalette.Amber300, UiPalette.Amber500, UiPalette.Amber700, Color.white, 6f);
        Anchor((RectTransform)button.transform, new Vector2(1f, 0.5f), new Vector2(-140f, 6f), new Vector2(230f, 150f));
        RectTransform face = Face(button);

        // Label and price stack vertically and stay centred together; hiding the price re-centres the label.
        RectTransform content = Rect("Content", face);
        Place(content, Vector2.zero, Vector2.one, new Vector2(12f, 14f), new Vector2(-12f, -10f));
        var stack = content.gameObject.AddComponent<VerticalLayoutGroup>();
        stack.spacing = 2f;
        stack.childAlignment = TextAnchor.MiddleCenter;
        stack.childControlWidth = stack.childControlHeight = true;
        stack.childForceExpandWidth = true;
        stack.childForceExpandHeight = false;

        label = Text("Label", content, labelText, 34f, UiPalette.Amber950, bold, TextAlignmentOptions.Center);
        label.enableAutoSizing = true;
        label.fontSizeMin = 24f;
        label.fontSizeMax = 34f;
        Layout(label.gameObject, -1f, 48f, 1f);

        RectTransform price = Rect("Price", content);
        Layout(price.gameObject, -1f, 48f, 1f);
        var priceRow = price.gameObject.AddComponent<HorizontalLayoutGroup>();
        priceRow.spacing = 8f;
        priceRow.childAlignment = TextAnchor.MiddleCenter;
        priceRow.childControlWidth = priceRow.childControlHeight = true;
        priceRow.childForceExpandWidth = priceRow.childForceExpandHeight = false;
        Image coin = Icon("Coin", price, "coin", 38f, Vector2.zero);
        Layout(coin.gameObject, 38f, 38f, 0f);
        cost = Text("Cost", price, "0", 32f, UiPalette.Amber950, bold, TextAlignmentOptions.Center);
        priceGroup = price.gameObject;
        return button;
    }

    const float BottomCell = 240f;

    /// <summary>Bottom-bar 3D button: icon on top, label below.</summary>
    static Button BottomButton(string name, Transform bar, string icon, string label, Color top, Color bottom, Color depth, Color text)
    {
        Button button = Button3D(name, bar, new Vector2(BottomCell, 170f), top, bottom, depth, Color.white, 8f);
        RectTransform face = Face(button);
        Icon("Icon", face, icon, 68f, new Vector2(0f, 26f));
        TMP_Text labelText = Text("Label", face, label, 32f, text, bold, TextAlignmentOptions.Center);
        labelText.enableAutoSizing = true;
        labelText.fontSizeMin = 22f;
        labelText.fontSizeMax = 32f;
        Anchor(labelText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(BottomCell - 24f, 50f));
        return button;
    }

    static Button CircleButton(string name, Transform parent, float size, Color color)
    {
        RectTransform rect = Panel(name, parent, circle, color, 0f);
        rect.sizeDelta = new Vector2(size, size);
        var image = rect.GetComponent<Image>();
        image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        return button;
    }

    static void SetArray(SerializedProperty property, Object[] values)
    {
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    static T Let<T>(this T value, System.Action<T> action)
    {
        action(value);
        return value;
    }

    // ───────────────────────────── helpers ─────────────────────────────

    /// <summary>
    /// 3D button: root (Button + PressableButton, invisible raycast target) → Depth (darker, offset down)
    /// → Face (border colour) → Fill (vertical gradient). Content goes under the Face.
    /// </summary>
    public static Button Button3D(string name, Transform parent, Vector2 size, Color top, Color bottom, Color depth, Color border, float borderWidth)
    {
        RectTransform root = Rect(name, parent);
        root.sizeDelta = size;
        var hit = root.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);
        hit.raycastTarget = true;

        RectTransform depthRect = Panel("Depth", root, roundRect, depth, CardRadius);
        Place(depthRect, Vector2.zero, Vector2.one, new Vector2(0f, -DepthOffset), new Vector2(0f, -DepthOffset));

        RectTransform face = Panel("Face", root, roundRect, border, CardRadius);
        Place(face, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RectTransform fill = Panel("Fill", face, roundRect, Color.white, CardRadius - borderWidth);
        Place(fill, Vector2.zero, Vector2.one, new Vector2(borderWidth, borderWidth), new Vector2(-borderWidth, -borderWidth));
        fill.gameObject.AddComponent<UiGradient>().Set(UiGradient.Direction.Vertical, top, bottom);

        var button = root.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.targetGraphic = hit;
        var pressable = root.gameObject.AddComponent<PressableButton>();
        var so = new SerializedObject(pressable);
        so.FindProperty("face").objectReferenceValue = face;
        so.ApplyModifiedPropertiesWithoutUndo();
        return button;
    }

    public static RectTransform Face(Button button) => (RectTransform)button.transform.Find("Face");

    static void DestroyChildren(Transform parent, string[] names)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            if (System.Array.IndexOf(names, child.name) >= 0) Object.DestroyImmediate(child.gameObject);
        }
    }

    public static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    /// <summary>Decorative image (no raycast). radius = desired corner radius in canvas units.</summary>
    public static RectTransform Panel(string name, Transform parent, Sprite sprite, Color color, float radius)
    {
        RectTransform rect = Rect(name, parent);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        if (sprite != null && sprite.border != Vector4.zero)
        {
            image.type = Image.Type.Sliced;
            float spriteRadius = sprite == pill ? 32f : 24f;
            image.pixelsPerUnitMultiplier = radius > 0f ? spriteRadius / radius : 1f;
        }
        return rect;
    }

    public static Image Icon(string name, Transform parent, string icon, float size, Vector2 position)
    {
        RectTransform rect = Rect(name, parent);
        rect.sizeDelta = new Vector2(size, size);
        rect.anchoredPosition = position;
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + icon + ".png");
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    public static TMP_Text Text(string name, Transform parent, string text, float size, Color color, TMP_FontAsset font, TextAlignmentOptions alignment)
    {
        RectTransform rect = Rect(name, parent);
        var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        return tmp;
    }

    static LayoutElement Layout(GameObject go, float width, float height, float flexibleWidth)
    {
        var element = go.AddComponent<LayoutElement>();
        if (width >= 0f) element.minWidth = element.preferredWidth = width;
        element.preferredHeight = height;
        element.flexibleWidth = flexibleWidth;
        return element;
    }

    static void Anchor(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    /// <summary>Fredoka Bold material with a soft drop shadow, for the floating "+N" coins.</summary>
    static Material PopupMaterial()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(PopupMaterialPath);
        if (material != null || bold == null) return material;
        material = new Material(bold.material) { name = "Fredoka-Bold SDF Popup" };
        material.EnableKeyword("UNDERLAY_ON");
        material.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.35f));
        material.SetFloat("_UnderlayOffsetX", 0f);
        material.SetFloat("_UnderlayOffsetY", -0.6f);
        material.SetFloat("_UnderlaySoftness", 0.6f);
        material.SetFloat("_UnderlayDilate", 0.1f);
        AssetDatabase.CreateAsset(material, PopupMaterialPath);
        return material;
    }

    static Color Hex(int rgb)
    {
        return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
