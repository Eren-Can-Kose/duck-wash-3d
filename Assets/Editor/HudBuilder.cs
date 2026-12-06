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
/// Builds the UI (direction A, "bathroom tile": flat fills, ink rules, white and pink) under the "HUD" canvas in Game.unity (Duck Wash/Build UI).
/// Each section it owns is destroyed and recreated, so running it again gives the same hierarchy.
/// Sibling order: HUD widgets, machine panels, coin popup template, modals (how-to is opened from the overview header).
/// </summary>
public static partial class HudBuilder
{
    const string IconDir = "Assets/UI/Icons/";
    const string SpriteDir = "Assets/UI/Sprites/";
    const string FontDir = "Assets/UI/Fonts/";
    const string BoldFont = "BarlowCondensed-ExtraBold";
    const string SemiBoldFont = "BarlowCondensed-SemiBold";
    /// <summary>Every glyph the UI may show: ASCII, Turkish letters and the few symbols the texts use.</summary>
    const string FontCharacters = "ÇĞİÖŞÜçğıöşüâîû•×·…–—‘’“”°₺%";

    /// <summary>The ink rule around cells, sheets and buttons (2 px in the mockup at its 360 px width).</summary>
    const float RuleWidth = 6f;
    const float TopBarHeight = 150f;
    const float GoalBarHeight = 34f;
    const float BottomBarHeight = 170f;

    static readonly string[] OwnedHudSections =
    {
        "TopBar", "ProgressCard", "ControlsHint", "BottomBar", "CoinPopupTemplate", "RareBanner",
        // pre-restyle objects replaced by the sections above
        "CoinIcon", "CoinText", "ProgressBar", "MarketButton",
    };

    static TMP_FontAsset bold, semiBold;
    static Sprite stripe;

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
        Debug.Log("HudBuilder: UI built.");
    }

    static void LoadAssets()
    {
        bold = FontAsset(BoldFont);
        semiBold = FontAsset(SemiBoldFont);
        stripe = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "Stripe.png");
        if (stripe == null)
        {
            UiSpriteGenerator.Generate();
            stripe = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "Stripe.png");
        }
    }

    /// <summary>The TMP SDF asset for a Barlow Condensed weight, made from its .ttf (static atlas) when missing.</summary>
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

        // Top strip: equal ruled cells — back | coins | duck/area | goal (the goal cell is added by BuildGoal).
        RectTransform topBar = Panel("TopBar", root, null, UiPalette.White);
        Place(topBar, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -TopBarHeight), Vector2.zero);
        Rule(topBar, RectTransform.Edge.Bottom);
        var row = topBar.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(0, 0, 0, (int)RuleWidth);
        row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = true;

        Button home = FlatButton("HomeButton", topBar, new Vector2(TopBarHeight, TopBarHeight), UiPalette.White, false);
        Icon("Icon", Face(home), "back", 64f, Vector2.zero);
        Rule((RectTransform)home.transform, RectTransform.Edge.Right);
        Layout(home.gameObject, TopBarHeight, -1f, 0f);

        TMP_Text coins = Cell(topBar, "CoinCell", "ALTIN", out _);
        coins.text = "0 <size=70%>(+10)</size>";
        TMP_Text title = Cell(topBar, "DuckLabel", "ÖRDEK #1", out TMP_Text stage);
        title.text = "Klasik Sarı Ördek";

        // Progress card (hand area): ruled white card under the goal bar.
        RectTransform card = Panel("ProgressCard", root, null, UiPalette.Ink);
        Place(card, new Vector2(0f, 1f), Vector2.one, new Vector2(24f, -TopBarHeight - GoalBarHeight - 150f), new Vector2(-24f, -TopBarHeight - GoalBarHeight - 24f));
        RectTransform cardFill = Inset("Fill", card, UiPalette.White);
        Image bubbles = Icon("Icon", cardFill, "bubbles", 44f, Vector2.zero);
        Anchor(bubbles.rectTransform, new Vector2(0f, 1f), new Vector2(46f, -34f), new Vector2(44f, 44f));
        TMP_Text label = Text("Label", cardFill, "TEMİZLİK ORANI · HEDEF %85", 32f, UiPalette.Ink, bold, TextAlignmentOptions.MidlineLeft);
        label.characterSpacing = 4f;
        Place(label.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(84f, -60f), new Vector2(-200f, -8f));
        TMP_Text percent = Text("Percent", cardFill, "%0", 40f, UiPalette.Pink, bold, TextAlignmentOptions.MidlineRight);
        Place(percent.rectTransform, new Vector2(1f, 1f), Vector2.one, new Vector2(-200f, -60f), new Vector2(-24f, -8f));
        RectTransform fill = StripeBar(cardFill, "Bar", out RectTransform bar);
        Place(bar, Vector2.zero, new Vector2(1f, 0f), new Vector2(24f, 18f), new Vector2(-24f, 54f));

        // Controls hint: ink strip above the bottom bar.
        RectTransform hint = Panel("ControlsHint", root, null, UiPalette.Ink);
        hint.anchorMin = hint.anchorMax = new Vector2(0.5f, 0f);
        hint.pivot = new Vector2(0.5f, 0f);
        hint.anchoredPosition = new Vector2(0f, BottomBarHeight + 110f);
        var hintRow = hint.gameObject.AddComponent<HorizontalLayoutGroup>();
        hintRow.padding = new RectOffset(32, 36, 16, 16);
        hintRow.spacing = 14f;
        hintRow.childAlignment = TextAnchor.MiddleCenter;
        hintRow.childControlWidth = hintRow.childControlHeight = true;
        hintRow.childForceExpandWidth = hintRow.childForceExpandHeight = false;
        var hintFit = hint.gameObject.AddComponent<ContentSizeFitter>();
        hintFit.horizontalFit = hintFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        Image pointer = Icon("Icon", hint, "point_up", 44f, Vector2.zero, UiPalette.White);
        Layout(pointer.gameObject, 44f, 44f, 0f);
        Text("Text", hint, "Ördeği sürterek temizle, boşlukta sürükleyip döndür!", 32f, UiPalette.White, semiBold, TextAlignmentOptions.Center);

        // Bottom bar: four equal ruled cells — Banyo, Dükkan, Koleksiyon, Görevler (BuildRetention adds three and orders them).
        RectTransform bottomBar = Panel("BottomBar", root, null, UiPalette.White);
        Place(bottomBar, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, BottomBarHeight));
        bottomBar.GetComponent<Image>().raycastTarget = true;
        Rule(bottomBar, RectTransform.Edge.Top);
        var cells = bottomBar.gameObject.AddComponent<HorizontalLayoutGroup>();
        cells.padding = new RectOffset(0, 0, (int)RuleWidth, 0);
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

        // Coin popup template ("+N" with a coin icon to its right), flat pink.
        TMP_Text popup = Text("CoinPopupTemplate", root, "+10", 80f, UiPalette.Pink, bold, TextAlignmentOptions.Center);
        Anchor(popup.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 110f));
        var popupGroup = popup.gameObject.AddComponent<CanvasGroup>();
        popupGroup.interactable = popupGroup.blocksRaycasts = false;
        Icon("Coin", popup.rectTransform, "coin", 72f, new Vector2(84f, 0f), UiPalette.Pink);
        popup.gameObject.SetActive(false);

        // Banner (rare duck, milestones, orders): pink ruled plate under the progress card; never blocks touches.
        RectTransform banner = Panel("RareBanner", root, null, UiPalette.Ink);
        Anchor(banner, new Vector2(0.5f, 1f), new Vector2(0f, -560f), new Vector2(820f, 180f));
        Inset("Fill", banner, UiPalette.Pink);
        TMP_Text bannerTitle = Text("Title", banner, "NADİR ÖRDEK!", 60f, UiPalette.White, bold, TextAlignmentOptions.Center);
        bannerTitle.characterSpacing = 4f;
        Anchor(bannerTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 32f), new Vector2(560f, 72f));
        Icon("SparkleLeft", banner, "sparkles", 60f, new Vector2(-320f, 32f), UiPalette.White);
        Icon("SparkleRight", banner, "sparkles", 60f, new Vector2(320f, 32f), UiPalette.White);
        TMP_Text bannerText = Text("Text", banner, "Kral Altın Balina ×12", 38f, UiPalette.White, semiBold, TextAlignmentOptions.Center);
        bannerText.enableAutoSizing = true;
        bannerText.fontSizeMin = 24f;
        bannerText.fontSizeMax = 38f;
        Anchor(bannerText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(780f, 56f));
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

    /// <summary>A top-strip cell: small spaced caption over a big value, ruled on its right. Returns the value text.</summary>
    static TMP_Text Cell(RectTransform strip, string name, string caption, out TMP_Text captionText)
    {
        RectTransform cell = Panel(name, strip, null, UiPalette.White);
        Layout(cell.gameObject, -1f, -1f, 1f);
        Rule(cell, RectTransform.Edge.Right);
        captionText = Text("Caption", cell, caption, 26f, UiPalette.InkSoft, semiBold, TextAlignmentOptions.TopLeft);
        captionText.characterSpacing = 6f;
        captionText.fontStyle = FontStyles.UpperCase;
        captionText.enableAutoSizing = true;
        captionText.fontSizeMin = 18f;
        captionText.fontSizeMax = 26f;
        captionText.overflowMode = TextOverflowModes.Ellipsis;
        Place(captionText.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(24f, -58f), new Vector2(-24f, -18f));
        TMP_Text value = Text("Value", cell, "", 56f, UiPalette.Ink, bold, TextAlignmentOptions.BottomLeft);
        value.enableAutoSizing = true;
        value.fontSizeMin = 30f;
        value.fontSizeMax = 56f;
        value.overflowMode = TextOverflowModes.Ellipsis;
        Place(value.rectTransform, Vector2.zero, Vector2.one, new Vector2(24f, 18f), new Vector2(-24f, -60f));
        return value;
    }

    /// <summary>A ruled bar with a tiled pink stripe fill stretched from the left (anchorMax.x = progress). Returns the fill.</summary>
    static RectTransform StripeBar(Transform parent, string name, out RectTransform bar)
    {
        bar = Panel(name, parent, null, UiPalette.Ink);
        RectTransform track = Inset("Track", bar, UiPalette.Tile);
        RectTransform fill = Panel("Fill", track, stripe, Color.white);
        var image = fill.GetComponent<Image>();
        image.type = Image.Type.Tiled;
        image.pixelsPerUnitMultiplier = 0.2f;
        Place(fill, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
        return fill;
    }

    /// <summary>A flat child filling <paramref name="parent"/> inside a rule-wide margin (the parent's colour shows as the rule).</summary>
    static RectTransform Inset(string name, Transform parent, Color color)
    {
        RectTransform inset = Panel(name, parent, null, color);
        Place(inset, Vector2.zero, Vector2.one, new Vector2(RuleWidth, RuleWidth), new Vector2(-RuleWidth, -RuleWidth));
        inset.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        return inset;
    }

    /// <summary>A rule-wide ink line along one edge of <paramref name="rect"/>.</summary>
    static void Rule(RectTransform rect, RectTransform.Edge edge)
    {
        RectTransform line = Panel("Rule" + edge, rect, null, UiPalette.Ink);
        line.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        bool vertical = edge == RectTransform.Edge.Left || edge == RectTransform.Edge.Right;
        line.anchorMin = new Vector2(edge == RectTransform.Edge.Right ? 1f : 0f, edge == RectTransform.Edge.Top ? 1f : 0f);
        line.anchorMax = new Vector2(edge == RectTransform.Edge.Left ? 0f : 1f, edge == RectTransform.Edge.Bottom ? 0f : 1f);
        line.pivot = new Vector2(edge == RectTransform.Edge.Right ? 1f : 0f, edge == RectTransform.Edge.Top ? 1f : 0f);
        line.sizeDelta = vertical ? new Vector2(RuleWidth, 0f) : new Vector2(0f, RuleWidth);
        line.anchoredPosition = Vector2.zero;
    }

    /// <summary>Notification square in the top-right corner of a bottom-bar cell.</summary>
    static RectTransform Badge(Transform face, out GameObject badge)
    {
        RectTransform rect = Panel("Badge", face, null, UiPalette.Ink);
        Anchor(rect, new Vector2(1f, 1f), new Vector2(-40f, -32f), new Vector2(36f, 36f));
        Inset("Dot", rect, UiPalette.Pink);
        badge = rect.gameObject;
        return rect;
    }

    // ───────────────────────────── Shop (Dükkan) ─────────────────────────────


    const float ModalWidth = 1080f;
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

        // Full-width sheet over a dim backdrop (a raycast target, so touches never reach the duck while the shop is open).
        RectTransform panel = Modal(hud, "MarketPanel", "cart", "Dükkan", "Ekipmanını ve otomasyonu geliştir", 1500f, out RectTransform body, out Button close);
        InfoStrip(body, -232f, "Mevcut Altın Bakiyesi", out TMP_Text balanceValue);

        // Tabs: a row of equal ruled cells; the selected one is filled pink with a white label.
        string[] tabNames = { "Güçlendirme", "Eşyalar", "Görünüm", "Paketler" };
        int tabCount = tabNames.Length;
        float tabWidth = (ModalWidth - 80f + (tabCount - 1) * RuleWidth) / tabCount;
        var tabs = new Button[tabCount];
        var highlights = new GameObject[tabCount];
        for (int i = 0; i < tabCount; i++)
        {
            Button tab = FlatButton("Tab" + i, body, new Vector2(tabWidth, 100f), UiPalette.White);
            Anchor((RectTransform)tab.transform, new Vector2(0.5f, 1f), new Vector2((i - (tabCount - 1) * 0.5f) * (tabWidth - RuleWidth), -350f), new Vector2(tabWidth, 100f));
            RectTransform face = Face(tab);
            TabLabel(face, tabNames[i], UiPalette.Ink);
            RectTransform highlight = Panel("Active", face, null, UiPalette.Pink);
            Place(highlight, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            TabLabel(highlight, tabNames[i], UiPalette.White);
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

    // ───────────────────────────── How-to modal ─────────────────────────────


    static void BuildHowTo(GameObject hud, Button openButton)
    {
        Transform root = hud.transform;
        DestroyChildren(root, new[] { "HowToPanel" });

        RectTransform panel = Modal(hud, "HowToPanel", "question", "Nasıl Oynanır?", "Üç adımda banyo fabrikası", 1340f, out RectTransform body, out Button close);

        HowToRow(body, 0, UiPalette.Tile, "sponge", "1. Ovalayarak Temizle",
            "Parmağını kirli ördeğin üzerinde gezdir; çamur silinir, köpükler çıkar. Boş alanda sürükleyerek ördeği döndür.");
        HowToRow(body, 1, UiPalette.Tile, "cart", "2. Fabrikayı Güçlendir",
            "Altınlarla temizlik gücünü, fırça alanını ve ördek değerini artır; Dükkan'dan daha iyi aletler al.");
        HowToRow(body, 2, UiPalette.Tile, "crown", "3. Nadir Ördekleri Keşfet",
            "Nadir, boss ve gizli ördekleri bul; koleksiyonunu tamamla, vitrinden pasif gelir kazan!");

        Button done = WideButton("DoneButton", body, new Vector2(0f, 110f), new Vector2(880f, 140f), true, "Harika, Başlayalım!");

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
        RectTransform row = Panel("Row" + index, body, null, UiPalette.Ink);
        Anchor(row, new Vector2(0.5f, 1f), new Vector2(0f, -330f - index * 290f), new Vector2(ModalWidth - 80f, 260f));
        Inset("Fill", row, color);
        Icon("Icon", row, icon, 84f, Vector2.zero).rectTransform.Let(r => Anchor(r, new Vector2(0f, 1f), new Vector2(80f, -80f), new Vector2(84f, 84f)));
        TMP_Text h = Text("Heading", row, heading, 40f, UiPalette.Ink, bold, TextAlignmentOptions.MidlineLeft);
        Place(h.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(150f, -110f), new Vector2(-30f, -40f));
        TMP_Text t = Text("Text", row, text, 30f, UiPalette.InkSoft, semiBold, TextAlignmentOptions.TopLeft);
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

    static RectTransform Row(string name, Transform list, out Image icon, out TMP_Text title, out TMP_Text description)
    {
        RectTransform row = Panel(name, list, null, UiPalette.Ink);
        Layout(row.gameObject, -1f, RowHeight, 1f);
        Inset("Fill", row, UiPalette.White);

        RectTransform tile = Panel("IconTile", row, null, UiPalette.Tile);
        Place(tile, Vector2.zero, new Vector2(0f, 1f), new Vector2(RuleWidth, RuleWidth), new Vector2(RuleWidth + 160f, -RuleWidth));
        Rule(tile, RectTransform.Edge.Right);
        icon = Icon("Icon", tile, "sparkles", 88f, Vector2.zero);

        title = Text("Title", row, "", 40f, UiPalette.Ink, bold, TextAlignmentOptions.BottomLeft);
        title.enableAutoSizing = true;
        title.fontSizeMin = 28f;
        title.fontSizeMax = 40f;
        title.overflowMode = TextOverflowModes.Ellipsis;
        Place(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(196f, 14f), new Vector2(-400f, -24f));

        description = Text("Description", row, "", 30f, UiPalette.InkSoft, semiBold, TextAlignmentOptions.TopLeft);
        description.textWrappingMode = TextWrappingModes.Normal;
        description.overflowMode = TextOverflowModes.Ellipsis;
        description.lineSpacing = -8f;
        Place(description.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(196f, 20f), new Vector2(-270f, 0f));
        return row;
    }

    /// <summary>Ink "Sv.N" block to the right of the row title.</summary>
    static TMP_Text LevelPill(RectTransform row)
    {
        RectTransform block = Panel("Level", row, null, UiPalette.Ink);
        block.anchorMin = block.anchorMax = new Vector2(1f, 1f);
        block.pivot = new Vector2(0f, 1f);
        block.sizeDelta = new Vector2(112f, 48f);
        block.anchoredPosition = new Vector2(-388f, -42f);
        TMP_Text level = Text("Text", block, "Sv.1", 30f, UiPalette.White, bold, TextAlignmentOptions.Center);
        Place(level.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return level;
    }

    /// <summary>The dark price block filling the right end of a row: label on top, coin + price below.</summary>
    static Button ActionButton(RectTransform row, string labelText, out TMP_Text label, out GameObject priceGroup, out TMP_Text cost)
    {
        Button button = FlatButton("Action", row, new Vector2(250f, RowHeight), UiPalette.Ink);
        var rect = (RectTransform)button.transform;
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(1f, 0.5f);
        rect.sizeDelta = new Vector2(250f, 0f);
        rect.anchoredPosition = Vector2.zero;
        RectTransform face = Face(button);

        // Label and price stack vertically and stay centred together; hiding the price re-centres the label.
        RectTransform content = Rect("Content", face);
        Place(content, Vector2.zero, Vector2.one, new Vector2(12f, 10f), new Vector2(-12f, -10f));
        var stack = content.gameObject.AddComponent<VerticalLayoutGroup>();
        stack.spacing = 2f;
        stack.childAlignment = TextAnchor.MiddleCenter;
        stack.childControlWidth = stack.childControlHeight = true;
        stack.childForceExpandWidth = true;
        stack.childForceExpandHeight = false;

        label = Text("Label", content, labelText, 36f, UiPalette.White, bold, TextAlignmentOptions.Center);
        label.enableAutoSizing = true;
        label.fontSizeMin = 24f;
        label.fontSizeMax = 36f;
        label.fontStyle = FontStyles.UpperCase;
        Layout(label.gameObject, -1f, 48f, 1f);

        RectTransform price = Rect("Price", content);
        Layout(price.gameObject, -1f, 48f, 1f);
        var priceRow = price.gameObject.AddComponent<HorizontalLayoutGroup>();
        priceRow.spacing = 8f;
        priceRow.childAlignment = TextAnchor.MiddleCenter;
        priceRow.childControlWidth = priceRow.childControlHeight = true;
        priceRow.childForceExpandWidth = priceRow.childForceExpandHeight = false;
        Image coin = Icon("Coin", price, "coin", 38f, Vector2.zero, UiPalette.PinkLight);
        Layout(coin.gameObject, 38f, 38f, 0f);
        cost = Text("Cost", price, "0", 36f, UiPalette.White, bold, TextAlignmentOptions.Center);
        priceGroup = price.gameObject;
        return button;
    }

    /// <summary>Bottom-bar cell: white, ruled on its right, icon over an upper-case label (BottomNav fills the active one pink).</summary>
    static Button BottomButton(string name, Transform bar, string icon, string label)
    {
        Button button = FlatButton(name, bar, Vector2.zero, UiPalette.White, false);
        RectTransform face = Face(button);
        Rule((RectTransform)button.transform, RectTransform.Edge.Right);
        Icon("Icon", face, icon, 64f, new Vector2(0f, 24f));
        TMP_Text labelText = Text("Label", face, label, 34f, UiPalette.Ink, bold, TextAlignmentOptions.Center);
        labelText.characterSpacing = 4f;
        labelText.fontStyle = FontStyles.UpperCase;
        labelText.enableAutoSizing = true;
        labelText.fontSizeMin = 22f;
        labelText.fontSizeMax = 34f;
        Anchor(labelText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -42f), new Vector2(250f, 48f));
        return button;
    }

    /// <summary>Square pink close button with a white X.</summary>
    static Button CloseButton(Transform parent)
    {
        Button button = FlatButton("CloseButton", parent, new Vector2(96f, 96f), UiPalette.Pink);
        TMP_Text x = Text("X", Face(button), "X", 48f, UiPalette.White, bold, TextAlignmentOptions.Center);
        Place(x.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return button;
    }

    static void TabLabel(Transform parent, string text, Color color)
    {
        TMP_Text label = Text("Label", parent, text, 36f, color, bold, TextAlignmentOptions.Center);
        label.fontStyle = FontStyles.UpperCase;
        label.enableAutoSizing = true;
        label.fontSizeMin = 22f;
        label.fontSizeMax = 36f;
        Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(10f, 0f), new Vector2(-10f, 0f));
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
    /// Flat button: root (Button + PressableButton, invisible raycast target) → Face (flat fill, inset by the ink rule
    /// when <paramref name="ruled"/>). Content goes under the Face, which PressableButton inverts while held.
    /// </summary>
    public static Button FlatButton(string name, Transform parent, Vector2 size, Color fill, bool ruled = true)
    {
        RectTransform root = Rect(name, parent);
        root.sizeDelta = size;
        var hit = root.gameObject.AddComponent<Image>();
        hit.color = ruled ? UiPalette.Ink : new Color(1f, 1f, 1f, 0f);
        hit.raycastTarget = true;

        RectTransform face = Panel("Face", root, null, fill);
        float inset = ruled ? RuleWidth : 0f;
        Place(face, Vector2.zero, Vector2.one, new Vector2(inset, inset), new Vector2(-inset, -inset));

        var button = root.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.targetGraphic = hit;
        var pressable = root.gameObject.AddComponent<PressableButton>();
        var so = new SerializedObject(pressable);
        so.FindProperty("fill").objectReferenceValue = face.GetComponent<Image>();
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

    /// <summary>Flat decorative image (no raycast); a null sprite is a plain fill.</summary>
    public static RectTransform Panel(string name, Transform parent, Sprite sprite, Color color)
    {
        RectTransform rect = Rect(name, parent);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    /// <summary>A line icon, tinted ink unless another colour is given.</summary>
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
