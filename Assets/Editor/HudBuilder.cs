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
/// Builds the Soft Ceramic / Nintendo Pastel UI under the "HUD" canvas in Game.unity (Duck Wash/Build UI).
/// Rounded ceramic tiles, soft rose-grout borders, tactile 3D bottom-lip buttons, and breathable HUD hierarchy.
/// </summary>
public static partial class HudBuilder
{
    const string IconDir = "Assets/UI/Icons/";
    const string PortraitDir = "Assets/UI/Portraits/";
    const string SpriteDir = "Assets/UI/Sprites/";
    const string FontDir = "Assets/UI/Fonts/";
    const string BoldFont = "BarlowCondensed-ExtraBold";
    const string SemiBoldFont = "BarlowCondensed-SemiBold";
    const string FontCharacters = "ÇĞİÖŞÜçğıöşüâîû•×·…–—‘’“”°₺%";

    const float RuleWidth = 3f;
    const float LipDepth = 9f;
    const float TopBarHeight = 132f;
    const float GoalBarHeight = 24f;
    const float BottomBarHeight = 160f;
    const float ModalWidth = 1080f;
    const float RowHeight = 204f;

    static readonly string[] OwnedHudSections =
    {
        "TopBar", "ProgressCard", "ControlsHint", "BottomBar", "CoinPopupTemplate", "RareBanner",
        "CoinIcon", "CoinText", "ProgressBar", "MarketButton",
    };

    static TMP_FontAsset bold, semiBold;
    static Sprite stripe, cardSprite, pillSprite, sheetSprite;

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
        Button howToButton = BuildOverview(hud);
        BuildHowTo(hud, howToButton);
        BuildRetention(hud);
        BuildFactoryUi(hud);
        EditorSceneManager.MarkSceneDirty(hud.scene);
        Debug.Log("HudBuilder: Soft Ceramic UI built.");
    }

    static void LoadAssets()
    {
        bold = FontAsset(BoldFont);
        semiBold = FontAsset(SemiBoldFont);
        stripe = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "Stripe.png");
        cardSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "Card.png");
        pillSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "Pill.png");
        sheetSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "Sheet.png");
        if (stripe == null || cardSprite == null || pillSprite == null || sheetSprite == null)
        {
            UiSpriteGenerator.Generate();
            stripe = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "Stripe.png");
            cardSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "Card.png");
            pillSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "Pill.png");
            sheetSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "Sheet.png");
        }
    }

    static TMP_FontAsset FontAsset(string name)
    {
        string path = FontDir + name + " SDF.asset";
        var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (asset != null) return asset;

        var font = AssetDatabase.LoadAssetAtPath<Font>(FontDir + name + ".ttf");
        asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024,
            AtlasPopulationMode.Dynamic, true);
        var characters = new System.Text.StringBuilder(FontCharacters);
        for (char c = ' '; c <= '~'; c++) characters.Append(c);
        if (!asset.TryAddCharacters(characters.ToString(), out string missing) && !string.IsNullOrEmpty(missing))
            Debug.LogWarning($"HudBuilder: {name} has no glyph for \"{missing}\".");
        asset.atlasPopulationMode = AtlasPopulationMode.Static;
        asset.name = name + " SDF";
        AssetDatabase.CreateAsset(asset, path);
        asset.atlasTexture.name = name + " Atlas";
        asset.material.name = name + " Material";
        AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
        AssetDatabase.AddObjectToAsset(asset.material, asset);
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        return asset;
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

        // Top strip: airy white ceramic bar with soft rose-grout dividers.
        RectTransform topBar = Panel("TopBar", root, null, UiPalette.White);
        Place(topBar, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -TopBarHeight), Vector2.zero);
        Rule(topBar, RectTransform.Edge.Bottom, UiPalette.Border);
        var row = topBar.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(0, 0, 0, (int)RuleWidth);
        row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = true;

        Button home = FlatButton("HomeButton", topBar, new Vector2(118f, TopBarHeight), UiPalette.Tile, false);
        RectTransform homeFace = Face(home);
        Place(homeFace, Vector2.zero, Vector2.one, new Vector2(14f, 18f), new Vector2(-14f, -18f));
        Icon("Icon", homeFace, "back", 52f, Vector2.zero, UiPalette.Ink);
        Rule((RectTransform)home.transform, RectTransform.Edge.Right, UiPalette.Border);
        Layout(home.gameObject, 118f, -1f, 0f);

        TMP_Text coins = Cell(topBar, "CoinCell", "ALTIN", out _);
        coins.text = "0 <size=70%>(+10)</size>";
        TMP_Text title = Cell(topBar, "DuckLabel", "BANYO FABRİKASI", out TMP_Text stage);
        title.text = "Klasik Sarı Ördek";

        // Progress card (hand area): compact soft-ceramic floating card under the goal bar.
        RectTransform card = Card("ProgressCard", root, UiPalette.BorderDark, UiPalette.White, out RectTransform cardFill);
        Place(card, new Vector2(0f, 1f), Vector2.one,
            new Vector2(28f, -TopBarHeight - GoalBarHeight - 122f),
            new Vector2(-28f, -TopBarHeight - GoalBarHeight - 16f));
        Image bubbles = Icon("Icon", cardFill, "bubbles", 38f, Vector2.zero, UiPalette.Pink);
        Anchor(bubbles.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(38f, 38f));
        TMP_Text label = Text("Label", cardFill, "TEMİZLİK · HEDEF %85", 28f, UiPalette.Ink, bold, TextAlignmentOptions.MidlineLeft);
        label.characterSpacing = 2f;
        Place(label.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(72f, -52f), new Vector2(-430f, -6f));
        TMP_Text parTimer = Text("ParTimer", cardFill, "", 26f, UiPalette.InkSoft, bold, TextAlignmentOptions.MidlineRight);
        parTimer.characterSpacing = 1f;
        Place(parTimer.rectTransform, new Vector2(0.45f, 1f), Vector2.one, new Vector2(0f, -52f), new Vector2(-132f, -6f));
        TMP_Text percent = Text("Percent", cardFill, "%0", 36f, UiPalette.Pink, bold, TextAlignmentOptions.MidlineRight);
        Place(percent.rectTransform, new Vector2(1f, 1f), Vector2.one, new Vector2(-132f, -52f), new Vector2(-22f, -6f));
        RectTransform fill = StripeBar(cardFill, "Bar", out RectTransform bar);
        Place(bar, Vector2.zero, new Vector2(1f, 0f), new Vector2(22f, 14f), new Vector2(-22f, 44f));
        RectTransform targetMark = Panel("Target85", bar.Find("Track"), pillSprite, UiPalette.Ink);
        targetMark.anchorMin = new Vector2(0.85f, 0f);
        targetMark.anchorMax = new Vector2(0.85f, 1f);
        targetMark.pivot = new Vector2(0.5f, 0.5f);
        targetMark.sizeDelta = new Vector2(6f, 0f);
        targetMark.anchoredPosition = Vector2.zero;

        // Controls hint: sleek berry-plum capsule pill above the bottom bar.
        RectTransform hint = Panel("ControlsHint", root, pillSprite, UiPalette.Ink);
        hint.anchorMin = hint.anchorMax = new Vector2(0.5f, 0f);
        hint.pivot = new Vector2(0.5f, 0f);
        hint.anchoredPosition = new Vector2(0f, BottomBarHeight + 100f);
        var hintRow = hint.gameObject.AddComponent<HorizontalLayoutGroup>();
        hintRow.padding = new RectOffset(34, 38, 16, 16);
        hintRow.spacing = 14f;
        hintRow.childAlignment = TextAnchor.MiddleCenter;
        hintRow.childControlWidth = hintRow.childControlHeight = true;
        hintRow.childForceExpandWidth = hintRow.childForceExpandHeight = false;
        var hintFit = hint.gameObject.AddComponent<ContentSizeFitter>();
        hintFit.horizontalFit = hintFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        Image pointer = Icon("Icon", hint, "point_up", 40f, Vector2.zero, UiPalette.White);
        Layout(pointer.gameObject, 40f, 40f, 0f);
        Text("Text", hint, "Ördeği sürterek temizle, boşlukta sürükleyip döndür!", 30f, UiPalette.White, semiBold, TextAlignmentOptions.Center);

        // Bottom bar: clean white ceramic dock with floating rounded pink active pill.
        RectTransform bottomBar = Panel("BottomBar", root, null, UiPalette.White);
        Place(bottomBar, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, BottomBarHeight));
        bottomBar.GetComponent<Image>().raycastTarget = true;
        Rule(bottomBar, RectTransform.Edge.Top, UiPalette.Border);
        var cells = bottomBar.gameObject.AddComponent<HorizontalLayoutGroup>();
        cells.padding = new RectOffset(14, 14, 14, 14);
        cells.spacing = 10f;
        cells.childControlWidth = cells.childControlHeight = true;
        cells.childForceExpandWidth = cells.childForceExpandHeight = true;

        Button shop = BottomButton("ShopButton", bottomBar, "cart", "Dükkan");
        Badge(Face(shop), out GameObject badge);

        var shopBadge = shop.gameObject.AddComponent<ShopBadge>();
        var badgeSo = new SerializedObject(shopBadge);
        badgeSo.FindProperty("upgrades").objectReferenceValue = Object.FindAnyObjectByType<UpgradeManager>();
        badgeSo.FindProperty("items").objectReferenceValue = Object.FindAnyObjectByType<ItemManager>();
        badgeSo.FindProperty("wallet").objectReferenceValue = wallet;
        badgeSo.FindProperty("dot").objectReferenceValue = badge;
        badgeSo.ApplyModifiedPropertiesWithoutUndo();

        // Coin popup template ("+N" with a warm gold coin icon).
        TMP_Text popup = Text("CoinPopupTemplate", root, "+10", 78f, UiPalette.Pink, bold, TextAlignmentOptions.Center);
        Anchor(popup.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 110f));
        var popupGroup = popup.gameObject.AddComponent<CanvasGroup>();
        popupGroup.interactable = popupGroup.blocksRaycasts = false;
        Icon("Coin", popup.rectTransform, "coin", 68f, new Vector2(84f, 0f), UiPalette.Gold);
        popup.gameObject.SetActive(false);

        // Banner (rare duck, milestones, orders): berry-pink ceramic card with 3D lip.
        RectTransform banner = Card("RareBanner", root, UiPalette.PinkDark, UiPalette.Pink, out RectTransform bannerFill);
        Anchor(banner, new Vector2(0.5f, 1f), new Vector2(0f, -520f), new Vector2(820f, 172f));
        TMP_Text bannerTitle = Text("Title", bannerFill, "NADİR OYUNCAK!", 58f, UiPalette.White, bold, TextAlignmentOptions.Center);
        bannerTitle.characterSpacing = 3f;
        Anchor(bannerTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(560f, 70f));
        Icon("SparkleLeft", bannerFill, "sparkles", 56f, new Vector2(-310f, 30f), UiPalette.White);
        Icon("SparkleRight", bannerFill, "sparkles", 56f, new Vector2(310f, 30f), UiPalette.White);
        TMP_Text bannerText = Text("Text", bannerFill, "Kral Altın Balina ×12", 36f, UiPalette.White, semiBold, TextAlignmentOptions.Center);
        bannerText.enableAutoSizing = true;
        bannerText.fontSizeMin = 24f;
        bannerText.fontSizeMax = 36f;
        Anchor(bannerText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -38f), new Vector2(760f, 52f));
        var bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
        bannerGroup.interactable = bannerGroup.blocksRaycasts = false;
        banner.gameObject.SetActive(false);

        // Wire GameHUD
        hudSo.FindProperty("rareBanner").objectReferenceValue = bannerGroup;
        hudSo.FindProperty("rareBannerText").objectReferenceValue = bannerText;
        hudSo.FindProperty("rareBannerTitle").objectReferenceValue = bannerTitle;
        hudSo.FindProperty("coinText").objectReferenceValue = coins;
        hudSo.FindProperty("progressPercentText").objectReferenceValue = percent;
        hudSo.FindProperty("parTimerText").objectReferenceValue = parTimer;
        hudSo.FindProperty("duckStageText").objectReferenceValue = stage;
        hudSo.FindProperty("duckTitleText").objectReferenceValue = title;
        hudSo.FindProperty("progressFill").objectReferenceValue = fill;
        hudSo.FindProperty("controlsHint").objectReferenceValue = hint.gameObject;
        hudSo.FindProperty("coinPopupTemplate").objectReferenceValue = popup;
        hudSo.ApplyModifiedPropertiesWithoutUndo();

        topBar.SetSiblingIndex(0);
        card.SetSiblingIndex(1);
        hint.SetSiblingIndex(2);
        bottomBar.SetSiblingIndex(3);
        popup.transform.SetSiblingIndex(4);
        banner.SetSiblingIndex(5);

        LayoutRebuilder.ForceRebuildLayoutImmediate(hud.GetComponent<RectTransform>());
        return shop;
    }

    static TMP_Text Cell(RectTransform strip, string name, string caption, out TMP_Text captionText)
    {
        RectTransform cell = Panel(name, strip, null, UiPalette.White);
        Layout(cell.gameObject, -1f, -1f, 1f);
        Rule(cell, RectTransform.Edge.Right, UiPalette.Border);
        captionText = Text("Caption", cell, caption, 24f, UiPalette.InkSoft, semiBold, TextAlignmentOptions.TopLeft);
        captionText.characterSpacing = 4f;
        captionText.fontStyle = FontStyles.UpperCase;
        captionText.enableAutoSizing = true;
        captionText.fontSizeMin = 17f;
        captionText.fontSizeMax = 24f;
        captionText.overflowMode = TextOverflowModes.Ellipsis;
        Place(captionText.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(22f, -50f), new Vector2(-18f, -14f));
        TMP_Text value = Text("Value", cell, "", 50f, UiPalette.Ink, bold, TextAlignmentOptions.BottomLeft);
        value.enableAutoSizing = true;
        value.fontSizeMin = 28f;
        value.fontSizeMax = 50f;
        value.overflowMode = TextOverflowModes.Ellipsis;
        Place(value.rectTransform, Vector2.zero, Vector2.one, new Vector2(22f, 14f), new Vector2(-18f, -50f));
        return value;
    }

    static RectTransform StripeBar(Transform parent, string name, out RectTransform bar)
    {
        bar = Panel(name, parent, pillSprite, UiPalette.Border);
        RectTransform track = Panel("Track", bar, pillSprite, UiPalette.Tile);
        Place(track, Vector2.zero, Vector2.one, new Vector2(3f, 3f), new Vector2(-3f, -3f));
        track.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        RectTransform fill = Panel("Fill", track, stripe, Color.white);
        var image = fill.GetComponent<Image>();
        image.type = Image.Type.Tiled;
        image.pixelsPerUnitMultiplier = 0.55f;
        Place(fill, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
        return fill;
    }

    /// <summary>Soft ceramic card: rounded outer lip/border + raised white/tinted face.</summary>
    static RectTransform Card(string name, Transform parent, Color borderColor, Color fillColor, out RectTransform fill, float lipBottom = 6f)
    {
        RectTransform outer = Panel(name, parent, cardSprite, borderColor);
        fill = Panel("Fill", outer, cardSprite, fillColor);
        Place(fill, Vector2.zero, Vector2.one, new Vector2(3f, lipBottom), new Vector2(-3f, -3f));
        fill.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        return outer;
    }

    static RectTransform Inset(string name, Transform parent, Color color)
    {
        RectTransform inset = Panel(name, parent, cardSprite, color);
        Place(inset, Vector2.zero, Vector2.one, new Vector2(RuleWidth, RuleWidth), new Vector2(-RuleWidth, -RuleWidth));
        inset.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        return inset;
    }

    static void Rule(RectTransform rect, RectTransform.Edge edge, Color? color = null)
    {
        RectTransform line = Panel("Rule" + edge, rect, null, color ?? UiPalette.Border);
        line.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        bool vertical = edge == RectTransform.Edge.Left || edge == RectTransform.Edge.Right;
        line.anchorMin = new Vector2(edge == RectTransform.Edge.Right ? 1f : 0f, edge == RectTransform.Edge.Top ? 1f : 0f);
        line.anchorMax = new Vector2(edge == RectTransform.Edge.Left ? 0f : 1f, edge == RectTransform.Edge.Bottom ? 0f : 1f);
        line.pivot = new Vector2(edge == RectTransform.Edge.Right ? 1f : 0f, edge == RectTransform.Edge.Top ? 1f : 0f);
        line.sizeDelta = vertical ? new Vector2(RuleWidth, 0f) : new Vector2(0f, RuleWidth);
        line.anchoredPosition = Vector2.zero;
    }

    /// <summary>Rounded pink notification dot in the top-right corner of a bottom-bar cell.</summary>
    static RectTransform Badge(Transform face, out GameObject badge)
    {
        RectTransform rect = Panel("Badge", face, pillSprite, UiPalette.White);
        Anchor(rect, new Vector2(1f, 1f), new Vector2(-30f, -24f), new Vector2(32f, 32f));
        RectTransform dot = Panel("Dot", rect, pillSprite, UiPalette.Pink);
        Place(dot, Vector2.zero, Vector2.one, new Vector2(5f, 5f), new Vector2(-5f, -5f));
        badge = rect.gameObject;
        return rect;
    }

    // ───────────────────────────── Shop (Dükkan) ─────────────────────────────

    static void BuildShop(GameObject hud, Button openButton)
    {
        Transform root = hud.transform;
        DestroyChildren(root, new[] { "MarketPanel" });

        var market = hud.GetComponent<MarketPanel>();
        var hudSo = new SerializedObject(hud.GetComponent<GameHUD>());
        var wallet = hudSo.FindProperty("wallet").objectReferenceValue as Wallet;
        var upgrades = Object.FindAnyObjectByType<UpgradeManager>();
        var items = Object.FindAnyObjectByType<ItemManager>();

        RectTransform panel = Modal(hud, "MarketPanel", "cart", "Dükkan", "Ekipmanını ve otomasyonu geliştir", 1500f, out RectTransform body, out Button close);
        InfoStrip(body, -226f, "Mevcut Altın Bakiyesi", out TMP_Text balanceValue);

        // Segmented ceramic tab bar inside a soft blush tray.
        string[] tabNames = { "Güçlendirme", "Eşyalar", "Görünüm", "Paketler" };
        int tabCount = tabNames.Length;
        RectTransform tabTray = Panel("TabTray", body, cardSprite, UiPalette.Tile);
        Anchor(tabTray, new Vector2(0.5f, 1f), new Vector2(0f, -346f), new Vector2(ModalWidth - 72f, 102f));
        var tabRow = tabTray.gameObject.AddComponent<HorizontalLayoutGroup>();
        tabRow.padding = new RectOffset(8, 8, 8, 8);
        tabRow.spacing = 8f;
        tabRow.childControlWidth = tabRow.childControlHeight = true;
        tabRow.childForceExpandWidth = tabRow.childForceExpandHeight = true;

        var tabs = new Button[tabCount];
        var highlights = new GameObject[tabCount];
        for (int i = 0; i < tabCount; i++)
        {
            Button tab = FlatButton("Tab" + i, tabTray, Vector2.zero, new Color(1f, 1f, 1f, 0f), false);
            RectTransform face = Face(tab);
            TabLabel(face, tabNames[i], UiPalette.InkSoft);
            RectTransform highlight = Panel("Active", face, cardSprite, UiPalette.Pink);
            Place(highlight, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            TabLabel(highlight, tabNames[i], UiPalette.White);
            tabs[i] = tab;
            highlights[i] = highlight.gameObject;
        }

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

        upgradesPage.gameObject.SetActive(true);
        itemsPage.gameObject.SetActive(false);
        looksPage.gameObject.SetActive(false);
        packsPage.gameObject.SetActive(false);
        for (int i = 1; i < tabCount; i++) highlights[i].SetActive(false);
        panel.SetAsLastSibling();
        panel.gameObject.SetActive(false);
    }

    // ───────────────────────────── How-to modal ─────────────────────────────

    static void BuildHowTo(GameObject hud, Button openButton)
    {
        Transform root = hud.transform;
        DestroyChildren(root, new[] { "HowToPanel" });

        RectTransform panel = Modal(hud, "HowToPanel", "question", "Nasıl Oynanır?", "Üç adımda banyo fabrikası", 1340f, out RectTransform body, out Button close);

        HowToRow(body, 0, UiPalette.Tile, "sponge", "1. Küvete Dokun ve Temizle",
            "Banyodaki küvete dokun, cam hazneden gelen kirli ördekleri ovarak %85 temizle ve altın kazan!");
        HowToRow(body, 1, UiPalette.Tile, "washer", "2. Makineleri Aç ve Hızlan",
            "Toplayıcı ve Yıkayıcı makinelerini açıp yükselt; 1.000.000 kirli ördek yığınını adım adım erit!");
        HowToRow(body, 2, UiPalette.Tile, "crown", "3. Oyuncakları Keşfet",
            "Nadir, boss ve gizli banyo oyuncaklarını bul; koleksiyonunda ustalaş ve vitrinden sürekli pasif gelir kazan!");

        Button done = WideButton("DoneButton", body, new Vector2(0f, 108f), new Vector2(880f, 136f), true, "Harika, Başlayalım!");

        var howTo = EnsureOn<HowToPanel>(hud);
        ModalWire(howTo, panel.gameObject, openButton, close);
        var so = new SerializedObject(howTo);
        so.FindProperty("doneButton").objectReferenceValue = done;
        so.ApplyModifiedPropertiesWithoutUndo();

        panel.SetAsLastSibling();
        panel.gameObject.SetActive(false);
    }

    static void HowToRow(RectTransform body, int index, Color color, string icon, string heading, string text)
    {
        RectTransform row = Card("Row" + index, body, UiPalette.Border, color, out RectTransform fill, 5f);
        Anchor(row, new Vector2(0.5f, 1f), new Vector2(0f, -326f - index * 284f), new Vector2(ModalWidth - 76f, 256f));
        RectTransform iconBg = Panel("IconBg", fill, cardSprite, UiPalette.White);
        Anchor(iconBg, new Vector2(0f, 0.5f), new Vector2(84f, 0f), new Vector2(116f, 116f));
        Icon("Icon", iconBg, icon, 68f, Vector2.zero, UiPalette.Pink);
        TMP_Text h = Text("Heading", fill, heading, 38f, UiPalette.Ink, bold, TextAlignmentOptions.MidlineLeft);
        Place(h.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(164f, -104f), new Vector2(-28f, -34f));
        TMP_Text t = Text("Text", fill, text, 29f, UiPalette.InkSoft, semiBold, TextAlignmentOptions.TopLeft);
        t.textWrappingMode = TextWrappingModes.Normal;
        Place(t.rectTransform, Vector2.zero, new Vector2(1f, 1f), new Vector2(164f, 20f), new Vector2(-32f, -110f));
    }

    static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

    static RectTransform ScrollPage(string name, Transform parent, out RectTransform content)
    {
        RectTransform page = Rect(name, parent);
        Place(page, Vector2.zero, Vector2.one, new Vector2(36f, 28f), new Vector2(-36f, -424f));
        var scroll = page.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        RectTransform viewport = Rect("Viewport", page);
        Place(viewport, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-18f, 0f));
        viewport.gameObject.AddComponent<RectMask2D>();
        var hit = viewport.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);

        content = Rect("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.offsetMin = content.offsetMax = Vector2.zero;
        var list = content.gameObject.AddComponent<VerticalLayoutGroup>();
        list.spacing = 18f;
        list.padding = new RectOffset(0, 0, 4, 24);
        list.childControlWidth = list.childControlHeight = true;
        list.childForceExpandWidth = true;
        list.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        RectTransform barRect = Panel("Scrollbar", page, pillSprite, UiPalette.Tile);
        Place(barRect, new Vector2(1f, 0f), Vector2.one, new Vector2(-10f, 0f), Vector2.zero);
        RectTransform sliding = Rect("SlidingArea", barRect);
        Place(sliding, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RectTransform handle = Panel("Handle", sliding, pillSprite, UiPalette.PinkLight);
        Place(handle, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var scrollbar = barRect.gameObject.AddComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = handle.GetComponent<Image>();

        scroll.viewport = viewport;
        scroll.content = content;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
        scroll.verticalScrollbarSpacing = 8f;
        return page;
    }

    static RectTransform Row(string name, Transform list, out Image icon, out TMP_Text title, out TMP_Text description)
    {
        RectTransform row = Card(name, list, UiPalette.Border, UiPalette.White, out RectTransform fill, 6f);
        Layout(row.gameObject, -1f, RowHeight, 1f);

        RectTransform tile = Panel("IconTile", fill, cardSprite, UiPalette.Tile);
        Place(tile, Vector2.zero, new Vector2(0f, 1f), new Vector2(16f, 16f), new Vector2(164f, -16f));
        icon = Icon("Icon", tile, "sparkles", 82f, Vector2.zero, UiPalette.Ink);

        title = Text("Title", fill, "", 38f, UiPalette.Ink, bold, TextAlignmentOptions.BottomLeft);
        title.enableAutoSizing = true;
        title.fontSizeMin = 26f;
        title.fontSizeMax = 38f;
        title.overflowMode = TextOverflowModes.Ellipsis;
        Place(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(186f, 10f), new Vector2(-386f, -18f));

        description = Text("Description", fill, "", 28f, UiPalette.InkSoft, semiBold, TextAlignmentOptions.TopLeft);
        description.textWrappingMode = TextWrappingModes.Normal;
        description.overflowMode = TextOverflowModes.Ellipsis;
        description.lineSpacing = -6f;
        Place(description.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(186f, 16f), new Vector2(-264f, 0f));
        return row;
    }

    static TMP_Text LevelPill(RectTransform row)
    {
        Transform fill = row.Find("Fill");
        RectTransform block = Panel("Level", fill, pillSprite, UiPalette.Tile);
        block.anchorMin = block.anchorMax = new Vector2(1f, 1f);
        block.pivot = new Vector2(0f, 1f);
        block.sizeDelta = new Vector2(106f, 44f);
        block.anchoredPosition = new Vector2(-376f, -34f);
        TMP_Text level = Text("Text", block, "Sv.1", 26f, UiPalette.Pink, bold, TextAlignmentOptions.Center);
        Place(level.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return level;
    }

    /// <summary>Tactile 3D ceramic price button tucked neatly on the right side of a row.</summary>
    static Button ActionButton(RectTransform row, string labelText, out TMP_Text label, out GameObject priceGroup, out TMP_Text cost)
    {
        Transform rowFill = row.Find("Fill");
        Button button = FlatButton("Action", rowFill, new Vector2(232f, 150f), UiPalette.Ink);
        var rect = (RectTransform)button.transform;
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(1f, 0.5f);
        rect.offsetMin = new Vector2(-248f, 18f);
        rect.offsetMax = new Vector2(-16f, -18f);
        RectTransform face = Face(button);

        RectTransform content = Rect("Content", face);
        Place(content, Vector2.zero, Vector2.one, new Vector2(10f, 8f), new Vector2(-10f, -8f));
        var stack = content.gameObject.AddComponent<VerticalLayoutGroup>();
        stack.spacing = 2f;
        stack.childAlignment = TextAnchor.MiddleCenter;
        stack.childControlWidth = stack.childControlHeight = true;
        stack.childForceExpandWidth = true;
        stack.childForceExpandHeight = false;

        label = Text("Label", content, labelText, 34f, UiPalette.White, bold, TextAlignmentOptions.Center);
        label.enableAutoSizing = true;
        label.fontSizeMin = 22f;
        label.fontSizeMax = 34f;
        label.fontStyle = FontStyles.UpperCase;
        Layout(label.gameObject, -1f, 44f, 1f);

        RectTransform price = Rect("Price", content);
        Layout(price.gameObject, -1f, 44f, 1f);
        var priceRow = price.gameObject.AddComponent<HorizontalLayoutGroup>();
        priceRow.spacing = 8f;
        priceRow.childAlignment = TextAnchor.MiddleCenter;
        priceRow.childControlWidth = priceRow.childControlHeight = true;
        priceRow.childForceExpandWidth = priceRow.childForceExpandHeight = false;
        Image coin = Icon("Coin", price, "coin", 34f, Vector2.zero, UiPalette.Gold);
        Layout(coin.gameObject, 34f, 34f, 0f);
        cost = Text("Cost", price, "0", 34f, UiPalette.White, bold, TextAlignmentOptions.Center);
        priceGroup = price.gameObject;
        return button;
    }

    static Button BottomButton(string name, Transform bar, string icon, string label)
    {
        Button button = FlatButton(name, bar, Vector2.zero, new Color(1f, 1f, 1f, 0f), false);
        RectTransform face = Face(button);
        var faceImg = face.GetComponent<Image>();
        faceImg.sprite = cardSprite;
        faceImg.type = Image.Type.Sliced;
        Icon("Icon", face, icon, 56f, new Vector2(0f, 22f), UiPalette.InkSoft);
        TMP_Text labelText = Text("Label", face, label, 30f, UiPalette.InkSoft, bold, TextAlignmentOptions.Center);
        labelText.characterSpacing = 2f;
        labelText.fontStyle = FontStyles.UpperCase;
        labelText.enableAutoSizing = true;
        labelText.fontSizeMin = 20f;
        labelText.fontSizeMax = 30f;
        Anchor(labelText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -38f), new Vector2(230f, 42f));
        return button;
    }

    static Button CloseButton(Transform parent)
    {
        Button button = FlatButton("CloseButton", parent, new Vector2(88f, 88f), UiPalette.Pink);
        TMP_Text x = Text("X", Face(button), "X", 44f, UiPalette.White, bold, TextAlignmentOptions.Center);
        Place(x.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return button;
    }

    static void TabLabel(Transform parent, string text, Color color)
    {
        TMP_Text label = Text("Label", parent, text, 32f, color, bold, TextAlignmentOptions.Center);
        label.fontStyle = FontStyles.UpperCase;
        label.enableAutoSizing = true;
        label.fontSizeMin = 20f;
        label.fontSizeMax = 32f;
        Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 0f), new Vector2(-8f, 0f));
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

    static Color LipFor(Color fill)
    {
        if (fill == UiPalette.Pink) return UiPalette.PinkDark;
        if (fill == UiPalette.Ink) return UiPalette.InkDark;
        if (fill == UiPalette.Aqua) return UiPalette.AquaDark;
        return UiPalette.BorderDark;
    }

    /// <summary>
    /// Tactile ceramic keycap button: rounded 9-sliced base lip + raised Face that depresses when tapped.
    /// </summary>
    public static Button FlatButton(string name, Transform parent, Vector2 size, Color fill, bool ruled = true)
    {
        RectTransform root = Rect(name, parent);
        root.sizeDelta = size;
        var hit = root.gameObject.AddComponent<Image>();
        if (ruled)
        {
            hit.sprite = cardSprite;
            hit.type = Image.Type.Sliced;
            hit.color = LipFor(fill);
        }
        else
        {
            hit.color = new Color(1f, 1f, 1f, 0f);
        }
        hit.raycastTarget = true;

        RectTransform face = Panel("Face", root, cardSprite, fill);
        if (ruled)
            Place(face, Vector2.zero, Vector2.one, new Vector2(3f, LipDepth), new Vector2(-3f, -3f));
        else
            Place(face, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        var button = root.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.targetGraphic = hit;
        var pressable = root.gameObject.AddComponent<PressableButton>();
        var so = new SerializedObject(pressable);
        so.FindProperty("fill").objectReferenceValue = face.GetComponent<Image>();
        so.FindProperty("lip").objectReferenceValue = hit;
        so.FindProperty("hasLip").boolValue = ruled;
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

    public static RectTransform Panel(string name, Transform parent, Sprite sprite, Color color)
    {
        RectTransform rect = Rect(name, parent);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        if (sprite != null && sprite.border.sqrMagnitude > 0f) image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    public static Image Icon(string name, Transform parent, string icon, float size, Vector2 position, Color? color = null)
    {
        RectTransform rect = Rect(name, parent);
        rect.sizeDelta = new Vector2(size, size);
        rect.anchoredPosition = position;
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + icon + ".png");
        image.color = color ?? UiPalette.Ink;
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
}
