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
/// The old MarketPanel subtree is left alone (only its open button is rewired).
/// </summary>
public static class HudBuilder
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
        "TopBar", "ProgressCard", "ControlsHint", "BottomBar", "CoinPopupTemplate",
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
        BuildHud(hud);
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

    static void BuildHud(GameObject hud)
    {
        Transform root = hud.transform;
        DestroyChildren(root, OwnedHudSections);

        var gameHud = hud.GetComponent<GameHUD>();
        var market = hud.GetComponent<MarketPanel>();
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

        // Bottom bar: 3-column grid, Dükkan in column 1 (columns 2–3 come later)
        RectTransform bottomBar = Rect("BottomBar", root);
        bottomBar.anchorMin = bottomBar.anchorMax = new Vector2(0.5f, 0f);
        bottomBar.pivot = new Vector2(0.5f, 0f);
        bottomBar.sizeDelta = new Vector2(3f * 340f + 2f * 20f, 170f);
        bottomBar.anchoredPosition = new Vector2(0f, 60f);
        var grid = bottomBar.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(340f, 170f);
        grid.spacing = new Vector2(20f, 0f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 3;
        grid.childAlignment = TextAnchor.UpperLeft;

        Button shop = Button3D("ShopButton", bottomBar, new Vector2(340f, 170f),
            UiPalette.Amber300, UiPalette.Amber500, UiPalette.Amber700, Color.white, 8f);
        RectTransform shopFace = Face(shop);
        Icon("Icon", shopFace, "cart", 72f, new Vector2(0f, 24f));
        TMP_Text shopLabel = Text("Label", shopFace, "Dükkan", 40f, UiPalette.Amber950, bold, TextAlignmentOptions.Center);
        Anchor(shopLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(300f, 56f));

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

        // Wire GameHUD
        hudSo.FindProperty("coinText").objectReferenceValue = coins;
        hudSo.FindProperty("progressPercentText").objectReferenceValue = percent;
        hudSo.FindProperty("duckStageText").objectReferenceValue = stage;
        hudSo.FindProperty("duckTitleText").objectReferenceValue = title;
        hudSo.FindProperty("progressFill").objectReferenceValue = fill;
        hudSo.FindProperty("controlsHint").objectReferenceValue = hint.gameObject;
        hudSo.FindProperty("coinPopupTemplate").objectReferenceValue = popup;
        hudSo.ApplyModifiedPropertiesWithoutUndo();

        // The (old) shop opens from the new Dükkan button
        var marketSo = new SerializedObject(market);
        marketSo.FindProperty("openButton").objectReferenceValue = shop;
        marketSo.ApplyModifiedPropertiesWithoutUndo();

        // Order: HUD widgets, popup template, then the shop panel last so modals cover the HUD.
        topBar.SetSiblingIndex(0);
        card.SetSiblingIndex(1);
        hint.SetSiblingIndex(2);
        bottomBar.SetSiblingIndex(3);
        popup.transform.SetSiblingIndex(4);
        var panelGo = marketSo.FindProperty("panel").objectReferenceValue as GameObject;
        if (panelGo != null && panelGo.transform.parent == root) panelGo.transform.SetAsLastSibling();

        LayoutRebuilder.ForceRebuildLayoutImmediate(hud.GetComponent<RectTransform>());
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
