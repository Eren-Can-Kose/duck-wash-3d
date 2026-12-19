using DuckWash.Economy;
using DuckWash.Factory;
using DuckWash.UI;
using DuckWash.Upgrades;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Soft Ceramic factory UI: airy overview header, cute rounded diorama area plates,
/// top-rounded machine bottom sheets, goal strip and ending modal.
/// </summary>
public static partial class HudBuilder
{
    static readonly string[] FactorySections = { "StartScreen", "OverviewHeader", "AreaPlates", "CollectorPanel", "WasherPanel", "GoalStrip", "EndingPanel", "VirtualJoystick", "CarryBadge", "CleanPromptButton", "OnboardingBanner", "SettingsPanel", "ConsentPanel" };
    const float SheetHeight = 820f;

    static Button BuildOverview(GameObject hud)
    {
        Transform root = hud.transform;
        DestroyChildren(root, FactorySections);

        RectTransform header = Card("OverviewHeader", root, UiPalette.BorderDark, UiPalette.White, out RectTransform headerFill, 8f);
        Place(header, new Vector2(0f, 1f), Vector2.one,
            new Vector2(28f, -TopBarHeight - GoalBarHeight - 172f),
            new Vector2(-28f, -TopBarHeight - GoalBarHeight - 18f));
        TMP_Text title = Text("Title", headerFill, "DUCK WASH <color=#EA4C84>3D</color>", 72f, UiPalette.Ink, bold, TextAlignmentOptions.MidlineLeft);
        Place(title.rectTransform, Vector2.zero, Vector2.one, new Vector2(32f, 44f), new Vector2(-336f, -2f));
        TMP_Text tagline = Text("Tagline", headerFill, "BANYO FABRİKASI • DOKUN VE TEMİZLE", 24f, UiPalette.InkSoft, bold, TextAlignmentOptions.MidlineLeft);
        tagline.characterSpacing = 2.5f;
        Place(tagline.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(32f, 14f), new Vector2(-336f, 58f));

        Button sound = FlatButton("SoundButton", headerFill, new Vector2(92f, 92f), UiPalette.Tile);
        Anchor((RectTransform)sound.transform, new Vector2(1f, 0.5f), new Vector2(-262f, 0f), new Vector2(92f, 92f));
        Image soundIcon = Icon("Icon", Face(sound), "sound_on", 48f, Vector2.zero, UiPalette.Ink);
        TMP_Text soundLabel = Text("Label", Face(sound), "", 1f, Color.clear, bold, TextAlignmentOptions.Center);
        var toggle = sound.gameObject.AddComponent<SoundToggle>();
        var toggleSo = new SerializedObject(toggle);
        toggleSo.FindProperty("icon").objectReferenceValue = soundIcon;
        toggleSo.FindProperty("label").objectReferenceValue = soundLabel;
        toggleSo.FindProperty("onSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + "sound_on.png");
        toggleSo.FindProperty("offSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + "sound_off.png");
        toggleSo.ApplyModifiedPropertiesWithoutUndo();

        Button howTo = FlatButton("HowToButton", headerFill, new Vector2(92f, 92f), UiPalette.Tile);
        Anchor((RectTransform)howTo.transform, new Vector2(1f, 0.5f), new Vector2(-160f, 0f), new Vector2(92f, 92f));
        Icon("Icon", Face(howTo), "question", 48f, Vector2.zero, UiPalette.Pink);

        Button settings = FlatButton("SettingsButton", headerFill, new Vector2(92f, 92f), UiPalette.Tile);
        Anchor((RectTransform)settings.transform, new Vector2(1f, 0.5f), new Vector2(-58f, 0f), new Vector2(92f, 92f));
        Icon("Icon", Face(settings), "settings", 48f, Vector2.zero, UiPalette.Ink);

        RectTransform plates = Rect("AreaPlates", root);
        Place(plates, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Plate(plates, "Hand", "EL YIKAMA");
        Plate(plates, "Collector", "TOPLAYICI");
        Plate(plates, "Washer", "YIKAYICI");
        return howTo;
    }

    /// <summary>Soft ceramic diorama badge over an area: white top card + berry-plum status pill with 3D lip.</summary>
    static RectTransform Plate(Transform parent, string name, string label)
    {
        RectTransform plate = Card("Plate_" + name, parent, UiPalette.InkDark, UiPalette.Ink, out RectTransform fill, 8f);
        plate.sizeDelta = new Vector2(316f, 122f);
        RectTransform caption = Panel("Caption", fill, cardSprite, UiPalette.White);
        Place(caption, new Vector2(0f, 0.5f), Vector2.one, new Vector2(6f, 2f), new Vector2(-6f, -6f));
        TMP_Text title = Text("Title", caption, label, 28f, UiPalette.Ink, bold, TextAlignmentOptions.Center);
        title.characterSpacing = 5f;
        Place(title.rectTransform, Vector2.zero, Vector2.one, new Vector2(10f, 0f), new Vector2(-10f, 0f));
        TMP_Text status = Text("Status", fill, "", 36f, UiPalette.White, bold, TextAlignmentOptions.Center);
        status.enableAutoSizing = true;
        status.fontSizeMin = 24f;
        status.fontSizeMax = 36f;
        Place(status.rectTransform, Vector2.zero, new Vector2(1f, 0.5f), new Vector2(12f, 2f), new Vector2(-12f, 0f));
        return plate;
    }

    static RectTransform MachineSheet(Transform root, string name, string titleText, string icon, out TMP_Text stats, out RectTransform list)
    {
        RectTransform sheet = Panel(name, root, sheetSprite, UiPalette.White);
        sheet.GetComponent<Image>().raycastTarget = true;
        Place(sheet, Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, BottomBarHeight - RuleWidth), new Vector2(0f, BottomBarHeight - RuleWidth + SheetHeight));

        RectTransform header = Panel("Header", sheet, sheetSprite, UiPalette.Tile);
        Place(header, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -138f), Vector2.zero);
        Rule(header, RectTransform.Edge.Bottom, UiPalette.Border);
        RectTransform iconBg = Panel("IconBg", header, cardSprite, UiPalette.White);
        Anchor(iconBg, new Vector2(0f, 0.5f), new Vector2(78f, 0f), new Vector2(88f, 88f));
        Icon("Icon", iconBg, icon, 54f, Vector2.zero, UiPalette.Pink);
        TMP_Text title = Text("Title", header, titleText, 52f, UiPalette.Ink, bold, TextAlignmentOptions.MidlineLeft);
        title.fontStyle = FontStyles.UpperCase;
        Place(title.rectTransform, new Vector2(0f, 0.5f), Vector2.one, new Vector2(142f, -4f), new Vector2(-36f, -6f));
        stats = Text("Stats", header, "", 30f, UiPalette.InkSoft, semiBold, TextAlignmentOptions.TopLeft);
        stats.enableAutoSizing = true;
        stats.fontSizeMin = 22f;
        stats.fontSizeMax = 30f;
        Place(stats.rectTransform, Vector2.zero, new Vector2(1f, 0.5f), new Vector2(142f, 8f), new Vector2(-36f, 0f));

        RectTransform page = ScrollPage("Page", sheet, out list);
        page.offsetMax = new Vector2(-36f, -158f);
        return sheet;
    }

    static void UpgradeRows(RectTransform list, MachineUpgrades machines, Wallet wallet, System.Collections.Generic.IEnumerable<UpgradeDefinition> upgrades)
    {
        foreach (UpgradeDefinition upgrade in upgrades)
        {
            RectTransform row = Row("Row_" + upgrade.Id, list, out Image icon, out TMP_Text rowTitle, out TMP_Text desc);
            TMP_Text level = LevelPill(row);
            Button buy = ActionButton(row, "Yükselt", out TMP_Text _, out GameObject _, out TMP_Text cost);
            var view = row.gameObject.AddComponent<UpgradeButton>();
            var so = new SerializedObject(view);
            so.FindProperty("upgrade").objectReferenceValue = upgrade;
            so.FindProperty("manager").objectReferenceValue = machines;
            so.FindProperty("wallet").objectReferenceValue = wallet;
            so.FindProperty("iconImage").objectReferenceValue = icon;
            so.FindProperty("titleText").objectReferenceValue = rowTitle;
            so.FindProperty("levelText").objectReferenceValue = level;
            so.FindProperty("descriptionText").objectReferenceValue = desc;
            so.FindProperty("costText").objectReferenceValue = cost;
            so.FindProperty("buyButton").objectReferenceValue = buy;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static Button UnlockButton(RectTransform list, out TMP_Text label)
    {
        Button unlock = FlatButton("UnlockButton", list, new Vector2(900f, 144f), UiPalette.Pink);
        Layout(unlock.gameObject, -1f, 144f, 1f);
        label = Text("Label", Face(unlock), "Aç", 42f, UiPalette.White, bold, TextAlignmentOptions.Center);
        label.fontStyle = FontStyles.UpperCase;
        label.characterSpacing = 3f;
        label.enableAutoSizing = true;
        label.fontSizeMin = 26f;
        label.fontSizeMax = 42f;
        Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(24f, 0f), new Vector2(-24f, 0f));
        return unlock;
    }

    static void BuildFactoryUi(GameObject hud)
    {
        Transform root = hud.transform;
        var machines = Object.FindAnyObjectByType<MachineUpgrades>();
        var wallet = new SerializedObject(hud.GetComponent<GameHUD>()).FindProperty("wallet").objectReferenceValue as Wallet;

        RectTransform collectorPanel = MachineSheet(root, "CollectorPanel", "Toplayıcı", "collector", out TMP_Text collectorStats, out RectTransform collectorList);
        Button collectorUnlock = UnlockButton(collectorList, out TMP_Text collectorUnlockLabel);
        UpgradeRows(collectorList, machines, wallet, machines.Collector);

        RectTransform washerPanel = MachineSheet(root, "WasherPanel", "Yıkayıcı", "washer", out TMP_Text washerStats, out RectTransform washerList);
        Button unlock = UnlockButton(washerList, out TMP_Text unlockLabel);
        UpgradeRows(washerList, machines, wallet, machines.Washer);

        Button back = root.Find("TopBar/HomeButton").GetComponent<Button>();
        var view = EnsureOn<FactoryHud>(hud);
        var so = new SerializedObject(view);
        so.FindProperty("areas").objectReferenceValue = Object.FindAnyObjectByType<AreaView>();
        so.FindProperty("view").objectReferenceValue = Camera.main;
        so.FindProperty("glass").objectReferenceValue = Object.FindAnyObjectByType<GlassStorage>();
        so.FindProperty("collector").objectReferenceValue = Object.FindAnyObjectByType<CollectorMachine>();
        so.FindProperty("washer").objectReferenceValue = Object.FindAnyObjectByType<WasherMachine>();
        so.FindProperty("machines").objectReferenceValue = machines;
        so.FindProperty("wallet").objectReferenceValue = wallet;
        so.FindProperty("backButton").objectReferenceValue = back;
        so.FindProperty("overviewButton").objectReferenceValue = root.Find("BottomBar/OverviewButton").GetComponent<Button>();
        so.FindProperty("backGroup").objectReferenceValue = EnsureOn<CanvasGroup>(back.gameObject);
        SetArray(so.FindProperty("overviewGroups"), Groups(root, "OverviewHeader", "AreaPlates"));
        SetArray(so.FindProperty("handGroups"), Groups(root, "ProgressCard", "ControlsHint", "BoostBar", "OrderCard"));
        SetArray(so.FindProperty("collectorGroups"), Groups(root, "CollectorPanel"));
        SetArray(so.FindProperty("washerGroups"), Groups(root, "WasherPanel"));
        Transform plateRoot = root.Find("AreaPlates");
        Transform anchors = GameObject.Find("Factory/PlateAnchors").transform;
        string[] names = { "Hand", "Collector", "Washer" };
        var plates = new Object[3];
        var plateAnchors = new Object[3];
        var status = new Object[3];
        for (int i = 0; i < 3; i++)
        {
            Transform plate = plateRoot.Find("Plate_" + names[i]);
            plates[i] = plate;
            plateAnchors[i] = anchors.Find(names[i]);
            status[i] = plate.Find("Fill/Status").GetComponent<TMP_Text>();
        }
        SetArray(so.FindProperty("plates"), plates);
        SetArray(so.FindProperty("plateAnchors"), plateAnchors);
        SetArray(so.FindProperty("plateStatus"), status);
        so.FindProperty("collectorStats").objectReferenceValue = collectorStats;
        so.FindProperty("washerStats").objectReferenceValue = washerStats;
        so.FindProperty("unlockButton").objectReferenceValue = unlock;
        so.FindProperty("unlockLabel").objectReferenceValue = unlockLabel;
        so.FindProperty("collectorUnlockButton").objectReferenceValue = collectorUnlock;
        so.FindProperty("collectorUnlockLabel").objectReferenceValue = collectorUnlockLabel;
        so.ApplyModifiedPropertiesWithoutUndo();

        foreach (string name in new[] { "CollectorPanel", "WasherPanel" })
            root.Find(name).SetSiblingIndex(root.Find("CoinPopupTemplate").GetSiblingIndex());

        BuildGoal(hud);
        BuildStoreModals(hud);
        EnsureOn<SafeAreaFitter>(hud);
        EnsureOn<CanvasLocalizer>(hud);
        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(hud);
    }

    static void BuildGoal(GameObject hud)
    {
        Transform root = hud.transform;
        var goal = Object.FindAnyObjectByType<DuckWash.Progression.GoalTracker>();

        Transform topBar = root.Find("TopBar");
        TMP_Text label = Cell((RectTransform)topBar, "GoalCell", "HEDEF", out _);
        label.text = "0 / 1.000.000";
        // Remove right divider on the last cell
        Transform lastRule = topBar.Find("GoalCell/RuleRight");
        if (lastRule != null) Object.DestroyImmediate(lastRule.gameObject);

        RectTransform strip = Panel("GoalStrip", root, null, UiPalette.Border);
        Place(strip, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -TopBarHeight - GoalBarHeight), new Vector2(0f, -TopBarHeight));
        RectTransform track = Panel("Track", strip, null, UiPalette.Tile);
        Place(track, Vector2.zero, Vector2.one, new Vector2(0f, RuleWidth), Vector2.zero);
        RectTransform fill = Panel("Fill", track, stripe, Color.white);
        var image = fill.GetComponent<Image>();
        image.type = Image.Type.Tiled;
        image.pixelsPerUnitMultiplier = 0.55f;
        Place(fill, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
        strip.SetSiblingIndex(topBar.GetSiblingIndex() + 1);

        var bar = EnsureOn<GoalBar>(hud);
        var barSo = new SerializedObject(bar);
        barSo.FindProperty("goal").objectReferenceValue = goal;
        barSo.FindProperty("hud").objectReferenceValue = hud.GetComponent<GameHUD>();
        barSo.FindProperty("fill").objectReferenceValue = fill;
        barSo.FindProperty("label").objectReferenceValue = label;
        barSo.ApplyModifiedPropertiesWithoutUndo();

        RectTransform panel = Modal(hud, "EndingPanel", "trophy", "1.000.000 Ördek!", "Banyo fabrikası hedefine ulaştı", 980f, out RectTransform body, out Button close);
        TMP_Text stats = Text("Stats", body, "", 42f, UiPalette.Ink, semiBold, TextAlignmentOptions.TopLeft);
        stats.textWrappingMode = TextWrappingModes.Normal;
        stats.lineSpacing = 20f;
        Anchor(stats.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -450f), new Vector2(ModalWidth - 160f, 520f));
        Button resume = WideButton("ContinueButton", body, new Vector2(0f, 116f), new Vector2(600f, 144f), true, "Devam Et");

        var ending = EnsureOn<EndingPanel>(hud);
        ModalWire(ending, panel.gameObject, null, close);
        var so = new SerializedObject(ending);
        so.FindProperty("goal").objectReferenceValue = goal;
        so.FindProperty("collection").objectReferenceValue = Object.FindAnyObjectByType<DuckWash.Collection.CollectionManager>();
        so.FindProperty("statsText").objectReferenceValue = stats;
        so.FindProperty("continueButton").objectReferenceValue = resume;
        so.ApplyModifiedPropertiesWithoutUndo();
        panel.gameObject.SetActive(false);
        panel.SetAsLastSibling();
    }

    static void BuildStoreModals(GameObject hud)
    {
        Transform root = hud.transform;

        // 1. GDPR / ATT Consent Modal (queues before ads init on first launch; reopenable from Settings)
        RectTransform consentPanel = Modal(hud, "ConsentPanel", "settings", "Gizlilik ve Reklamlar", "Tercihini istediğin zaman Ayarlar'dan değiştirebilirsin", 960f, out RectTransform cBody, out Button cClose);
        if (cClose != null) cClose.gameObject.SetActive(false); // Force an explicit GDPR choice

        TMP_Text cInfo = Text("Info", cBody,
            "Duck Wash 3D ücretsizdir ve reklamlarla desteklenir. Sana daha uygun reklamlar göstermek için kişisel reklam izni verebilir veya yalnızca temel reklamları seçebilirsin.",
            34f, UiPalette.InkSoft, semiBold, TextAlignmentOptions.TopLeft);
        cInfo.textWrappingMode = TextWrappingModes.Normal;
        cInfo.lineSpacing = 14f;
        Place(cInfo.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(56f, -470f), new Vector2(-56f, -196f));

        Button acceptBtn = WideButton("AcceptButton", cBody, new Vector2(0f, 344f), new Vector2(880f, 126f), true, "Kabul Et ve Devam Et");
        Button basicBtn = WideButton("BasicAdsButton", cBody, new Vector2(0f, 198f), new Vector2(880f, 114f), false, "Yalnızca Temel Reklamlar");
        Button cPrivacyBtn = FlatButton("PrivacyLinkButton", cBody, new Vector2(520f, 72f), UiPalette.Tile);
        Anchor((RectTransform)cPrivacyBtn.transform, new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(520f, 72f));
        TMP_Text cPrivLabel = Text("Label", Face(cPrivacyBtn), "GİZLİLİK POLİTİKASI", 28f, UiPalette.InkSoft, bold, TextAlignmentOptions.Center);
        Place(cPrivLabel.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        var consent = EnsureOn<DuckWash.Ads.ConsentService>(hud);
        ModalWire(consent, consentPanel.gameObject, null, null);
        var cso = new SerializedObject(consent);
        cso.FindProperty("acceptButton").objectReferenceValue = acceptBtn;
        cso.FindProperty("basicAdsButton").objectReferenceValue = basicBtn;
        cso.FindProperty("privacyLinkButton").objectReferenceValue = cPrivacyBtn;
        cso.ApplyModifiedPropertiesWithoutUndo();
        consentPanel.gameObject.SetActive(false);
        consentPanel.SetAsLastSibling();

        // 2. Settings & Privacy Modal (opened from OverviewHeader/Fill/SettingsButton)
        RectTransform settingsPanel = Modal(hud, "SettingsPanel", "settings", "Ayarlar", "Ses, gizlilik ve kayıt seçenekleri", 1380f, out RectTransform sBody, out Button sClose);

        Button SettingsBtn(string name, float yFromTop, Color color, string text, out TMP_Text label)
        {
            Button b = FlatButton(name, sBody, new Vector2(880f, 98f), color);
            Anchor((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2(0f, -yFromTop), new Vector2(880f, 98f));
            Color textColor = color == UiPalette.Tile ? UiPalette.Ink : UiPalette.White;
            label = Text("Label", Face(b), text, 30f, textColor, bold, TextAlignmentOptions.Center);
            label.characterSpacing = 2f;
            Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(20f, 0f), new Vector2(-20f, 0f));
            return b;
        }

        Button sLang = SettingsBtn("LanguageRow", 232f, UiPalette.Tile, "DİL: TÜRKÇE", out TMP_Text sLangLabel);
        Button sSound = SettingsBtn("SoundRow", 346f, UiPalette.Tile, "SESLER: AÇIK", out TMP_Text sSoundLabel);
        Button sHaptics = SettingsBtn("HapticsRow", 460f, UiPalette.Tile, "TİTREŞİM: AÇIK", out TMP_Text sHapticsLabel);
        Button sConsent = SettingsBtn("ConsentRow", 574f, UiPalette.Tile, "REKLAM TERCİHİ: KİŞİSEL", out TMP_Text sConsentLabel);
        Button sPrivacy = SettingsBtn("PrivacyRow", 688f, UiPalette.Tile, "GİZLİLİK POLİTİKASI", out _);
        Button sRestore = SettingsBtn("RestoreRow", 802f, UiPalette.Ink, "SATIN ALIMLARI GERİ YÜKLE", out _);
        Button sReset = SettingsBtn("ResetRow", 916f, UiPalette.Pink, "İLERLEMEYİ SIFIRLA", out TMP_Text sResetLabel);

        TMP_Text sStatus = Text("Status", sBody, "", 28f, UiPalette.Pink, bold, TextAlignmentOptions.Center);
        sStatus.textWrappingMode = TextWrappingModes.Normal;
        Anchor(sStatus.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 134f), new Vector2(880f, 68f));

        TMP_Text sVersion = Text("Version", sBody, "Duck Wash 3D · v1.0.0", 26f, UiPalette.InkSoft, semiBold, TextAlignmentOptions.Center);
        Anchor(sVersion.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(880f, 44f));

        Transform settingsOpenTf = root.Find("OverviewHeader/Fill/SettingsButton");
        Button settingsOpen = settingsOpenTf != null ? settingsOpenTf.GetComponent<Button>() : null;

        var settingsView = EnsureOn<SettingsPanel>(hud);
        ModalWire(settingsView, settingsPanel.gameObject, settingsOpen, sClose);
        var sso = new SerializedObject(settingsView);
        sso.FindProperty("consent").objectReferenceValue = consent;
        sso.FindProperty("store").objectReferenceValue = Object.FindAnyObjectByType<DuckWash.Ads.StoreService>();
        sso.FindProperty("save").objectReferenceValue = Object.FindAnyObjectByType<DuckWash.Save.GameSave>();
        sso.FindProperty("languageButton").objectReferenceValue = sLang;
        sso.FindProperty("languageLabel").objectReferenceValue = sLangLabel;
        sso.FindProperty("soundButton").objectReferenceValue = sSound;
        sso.FindProperty("soundLabel").objectReferenceValue = sSoundLabel;
        sso.FindProperty("hapticsButton").objectReferenceValue = sHaptics;
        sso.FindProperty("hapticsLabel").objectReferenceValue = sHapticsLabel;
        sso.FindProperty("consentButton").objectReferenceValue = sConsent;
        sso.FindProperty("consentLabel").objectReferenceValue = sConsentLabel;
        sso.FindProperty("privacyButton").objectReferenceValue = sPrivacy;
        sso.FindProperty("restoreButton").objectReferenceValue = sRestore;
        sso.FindProperty("resetButton").objectReferenceValue = sReset;
        sso.FindProperty("resetLabel").objectReferenceValue = sResetLabel;
        sso.FindProperty("statusText").objectReferenceValue = sStatus;
        sso.FindProperty("versionText").objectReferenceValue = sVersion;
        sso.ApplyModifiedPropertiesWithoutUndo();
        settingsPanel.gameObject.SetActive(false);
        settingsPanel.SetAsLastSibling();
    }

    static Object[] Groups(Transform root, params string[] names)
    {
        var groups = new Object[names.Length];
        for (int i = 0; i < names.Length; i++) groups[i] = EnsureOn<CanvasGroup>(root.Find(names[i]).gameObject);
        return groups;
    }
}
