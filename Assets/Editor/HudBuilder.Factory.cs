using DuckWash.Economy;
using DuckWash.Factory;
using DuckWash.UI;
using DuckWash.Upgrades;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The factory UI: the overview header (title, sound, how-to) and area plates, the collector and washer panels
/// (stats + upgrade rows, washer unlock) and the FactoryHud that shows each area's UI. Replaces the old start screen.
/// </summary>
public static partial class HudBuilder
{
    static readonly string[] FactorySections = { "StartScreen", "OverviewHeader", "AreaPlates", "CollectorPanel", "WasherPanel", "GoalStrip", "EndingPanel" };
    const float SheetHeight = 820f;

    /// <summary>Builds the overview header and plates; returns the "Nasıl Oynanır?" button for the how-to modal.</summary>
    static Button BuildOverview(GameObject hud)
    {
        Transform root = hud.transform;
        DestroyChildren(root, FactorySections);

        RectTransform header = Panel("OverviewHeader", root, roundRect, White85, CardRadius);
        Anchor(header, new Vector2(0.5f, 1f), new Vector2(0f, -300f), new Vector2(1000f, 180f));
        TMP_Text title = Text("Title", header, "DUCK WASH <color=#E0457B>3D</color>", 76f, UiPalette.Slate800, bold, TextAlignmentOptions.MidlineLeft);
        Place(title.rectTransform, Vector2.zero, Vector2.one, new Vector2(40f, 50f), new Vector2(-300f, 0f));
        TMP_Text tagline = Text("Tagline", header, "BANYO FABRİKASI • BİR ALANA DOKUN", 28f, UiPalette.Slate500, bold, TextAlignmentOptions.MidlineLeft);
        tagline.characterSpacing = 4f;
        Place(tagline.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(40f, 20f), new Vector2(-300f, 70f));

        Button sound = Button3D("SoundButton", header, new Vector2(120f, 120f), Color.white, UiPalette.Slate100, Slate400, UiPalette.Sky200, 6f);
        Anchor((RectTransform)sound.transform, new Vector2(1f, 0.5f), new Vector2(-220f, 6f), new Vector2(120f, 120f));
        Image soundIcon = Icon("Icon", Face(sound), "sound_on", 64f, Vector2.zero);
        TMP_Text soundLabel = Text("Label", Face(sound), "", 1f, Color.clear, bold, TextAlignmentOptions.Center);
        var toggle = sound.gameObject.AddComponent<SoundToggle>();
        var toggleSo = new SerializedObject(toggle);
        toggleSo.FindProperty("icon").objectReferenceValue = soundIcon;
        toggleSo.FindProperty("label").objectReferenceValue = soundLabel;
        toggleSo.FindProperty("onSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + "sound_on.png");
        toggleSo.FindProperty("offSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + "sound_off.png");
        toggleSo.ApplyModifiedPropertiesWithoutUndo();

        Button howTo = Button3D("HowToButton", header, new Vector2(120f, 120f), Color.white, UiPalette.Slate100, Slate400, UiPalette.Sky200, 6f);
        Anchor((RectTransform)howTo.transform, new Vector2(1f, 0.5f), new Vector2(-84f, 6f), new Vector2(120f, 120f));
        Icon("Icon", Face(howTo), "question", 64f, Vector2.zero);

        RectTransform plates = Rect("AreaPlates", root);
        Place(plates, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Plate(plates, "Hand", "EL YIKAMA");
        Plate(plates, "Collector", "TOPLAYICI");
        Plate(plates, "Washer", "YIKAYICI");
        return howTo;
    }

    static RectTransform Plate(Transform parent, string name, string label)
    {
        RectTransform plate = Panel("Plate_" + name, parent, roundRect, UiPalette.Slate800, 20f);
        plate.sizeDelta = new Vector2(330f, 120f);
        plate.GetComponent<Image>().raycastTarget = false;
        TMP_Text title = Text("Title", plate, label, 30f, Color.white, bold, TextAlignmentOptions.Center);
        title.characterSpacing = 6f;
        Place(title.rectTransform, new Vector2(0f, 0.5f), Vector2.one, new Vector2(10f, 0f), new Vector2(-10f, -8f));
        TMP_Text status = Text("Status", plate, "", 36f, Amber400, bold, TextAlignmentOptions.Center);
        Place(status.rectTransform, Vector2.zero, new Vector2(1f, 0.5f), new Vector2(10f, 8f), new Vector2(-10f, 0f));
        return plate;
    }

    /// <summary>A machine sheet above the bottom bar: title, live stats, upgrade rows.</summary>
    static RectTransform MachineSheet(Transform root, string name, string titleText, string icon, out TMP_Text stats, out RectTransform list)
    {
        RectTransform sheet = Panel(name, root, roundRect, UiPalette.Sky200, 56f);
        sheet.GetComponent<Image>().raycastTarget = true;
        sheet.anchorMin = sheet.anchorMax = new Vector2(0.5f, 0f);
        sheet.pivot = new Vector2(0.5f, 0f);
        sheet.sizeDelta = new Vector2(ModalWidth, SheetHeight);
        sheet.anchoredPosition = new Vector2(0f, 250f);
        RectTransform body = Panel("Body", sheet, roundRect, Color.white, 48f);
        Place(body, Vector2.zero, Vector2.one, new Vector2(8f, 8f), new Vector2(-8f, -8f));

        Icon("Icon", body, icon, 72f, Vector2.zero).rectTransform.Let(r => Anchor(r, new Vector2(0f, 1f), new Vector2(76f, -70f), new Vector2(72f, 72f)));
        TMP_Text title = Text("Title", body, titleText, 50f, UiPalette.Slate800, bold, TextAlignmentOptions.MidlineLeft);
        Anchor(title.rectTransform, new Vector2(0f, 1f), new Vector2(440f, -56f), new Vector2(620f, 60f));
        stats = Text("Stats", body, "", 30f, UiPalette.Slate500, bold, TextAlignmentOptions.MidlineLeft);
        stats.enableAutoSizing = true;
        stats.fontSizeMin = 22f;
        stats.fontSizeMax = 30f;
        Anchor(stats.rectTransform, new Vector2(0f, 1f), new Vector2(480f, -104f), new Vector2(880f, 40f));
        RectTransform divider = Panel("Divider", body, null, UiPalette.Slate100, 0f);
        Anchor(divider, new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(ModalWidth - 80f, 4f));

        RectTransform page = ScrollPage("Page", body, out list);
        page.offsetMax = new Vector2(-32f, -160f);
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

    /// <summary>Machine panels and the FactoryHud wiring; runs after BuildRetention (bottom bar complete).</summary>
    static void BuildFactoryUi(GameObject hud)
    {
        Transform root = hud.transform;
        var machines = Object.FindAnyObjectByType<MachineUpgrades>();
        var wallet = new SerializedObject(hud.GetComponent<GameHUD>()).FindProperty("wallet").objectReferenceValue as Wallet;

        RectTransform collectorPanel = MachineSheet(root, "CollectorPanel", "Toplayıcı", "duck", out TMP_Text collectorStats, out RectTransform collectorList);
        UpgradeRows(collectorList, machines, wallet, machines.Collector);

        RectTransform washerPanel = MachineSheet(root, "WasherPanel", "Yıkayıcı", "bubbles", out TMP_Text washerStats, out RectTransform washerList);
        Button unlock = Button3D("UnlockButton", washerList, new Vector2(900f, 150f), UiPalette.Amber300, UiPalette.Amber500, UiPalette.Amber700, Color.white, 8f);
        Layout(unlock.gameObject, -1f, 150f, 1f);
        TMP_Text unlockLabel = Text("Label", Face(unlock), "Yıkayıcıyı Aç · 500", 44f, UiPalette.Amber950, bold, TextAlignmentOptions.Center);
        Place(unlockLabel.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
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
            status[i] = plate.Find("Status").GetComponent<TMP_Text>();
        }
        SetArray(so.FindProperty("plates"), plates);
        SetArray(so.FindProperty("plateAnchors"), plateAnchors);
        SetArray(so.FindProperty("plateStatus"), status);
        so.FindProperty("collectorStats").objectReferenceValue = collectorStats;
        so.FindProperty("washerStats").objectReferenceValue = washerStats;
        so.FindProperty("unlockButton").objectReferenceValue = unlock;
        so.FindProperty("unlockLabel").objectReferenceValue = unlockLabel;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Panels sit above the HUD widgets but below the modals.
        foreach (string name in new[] { "CollectorPanel", "WasherPanel" })
            root.Find(name).SetSiblingIndex(root.Find("CoinPopupTemplate").GetSiblingIndex());

        BuildGoal(hud);
    }

    /// <summary>The goal strip at the top ("8.214 / 1.000.000" over a thin bar) and the one-time ending modal.</summary>
    static void BuildGoal(GameObject hud)
    {
        Transform root = hud.transform;
        var goal = Object.FindAnyObjectByType<DuckWash.Progression.GoalTracker>();

        RectTransform strip = Panel("GoalStrip", root, pill, WithAlpha(Slate900, 0.75f), 22f);
        Anchor(strip, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(1000f, 40f));
        RectTransform fillArea = Rect("FillArea", strip);
        Place(fillArea, Vector2.zero, Vector2.one, new Vector2(5f, 5f), new Vector2(-5f, -5f));
        RectTransform fill = Panel("Fill", fillArea, pill, UiPalette.Rose500, 16f);
        Place(fill, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
        TMP_Text label = Text("Label", strip, "0 / 1.000.000", 26f, Color.white, bold, TextAlignmentOptions.Center);
        Place(label.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        strip.GetComponent<Image>().raycastTarget = false;

        var bar = EnsureOn<GoalBar>(hud);
        var barSo = new SerializedObject(bar);
        barSo.FindProperty("goal").objectReferenceValue = goal;
        barSo.FindProperty("hud").objectReferenceValue = hud.GetComponent<GameHUD>();
        barSo.FindProperty("fill").objectReferenceValue = fill;
        barSo.FindProperty("label").objectReferenceValue = label;
        barSo.ApplyModifiedPropertiesWithoutUndo();

        RectTransform panel = Modal(hud, "EndingPanel", "trophy", "1.000.000 Ördek!", "Banyo fabrikası hedefine ulaştı", 1000f, out RectTransform body, out Button close);
        TMP_Text stats = Text("Stats", body, "", 40f, Slate700, semiBold, TextAlignmentOptions.TopLeft);
        stats.textWrappingMode = TextWrappingModes.Normal;
        stats.lineSpacing = 20f;
        Anchor(stats.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -470f), new Vector2(ModalWidth - 160f, 560f));
        Button resume = WideButton("ContinueButton", body, new Vector2(0f, 120f), new Vector2(600f, 150f), true, "Devam Et");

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

    static Object[] Groups(Transform root, params string[] names)
    {
        var groups = new Object[names.Length];
        for (int i = 0; i < names.Length; i++) groups[i] = EnsureOn<CanvasGroup>(root.Find(names[i]).gameObject);
        return groups;
    }
}
