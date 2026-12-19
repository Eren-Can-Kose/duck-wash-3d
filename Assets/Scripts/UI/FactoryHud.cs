using DuckWash.Economy;
using DuckWash.Factory;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>
    /// Shows the UI of the current area: the overview header and area plates, the hand-washing widgets, or a machine panel.
    /// Everything fades out when a zoom starts and the new area's UI fades in when it ends; hidden groups take no touches.
    /// Area plates follow their 3D anchors and show live status ("CAM 6/10", "8 ördek/dk", "DOLU", "KİLİTLİ · 500").
    /// A locked machine's sheet shows its unlock button: first the ducks still to clean, then the price.
    /// </summary>
    public class FactoryHud : MonoBehaviour
    {
        [SerializeField] AreaView areas;
        [SerializeField] Camera view;
        [SerializeField] GlassStorage glass;
        [SerializeField] CollectorMachine collector;
        [SerializeField] WasherMachine washer;
        [SerializeField] MachineUpgrades machines;
        [SerializeField] Wallet wallet;

        [Header("Navigation")]
        [SerializeField] Button backButton;
        [SerializeField, Tooltip("Bottom bar button that zooms out to the bathroom.")] Button overviewButton;
        [SerializeField] CanvasGroup backGroup;

        [Header("Groups per area")]
        [SerializeField] CanvasGroup[] overviewGroups;
        [SerializeField] CanvasGroup[] handGroups;
        [SerializeField] CanvasGroup[] collectorGroups;
        [SerializeField] CanvasGroup[] washerGroups;
        [SerializeField] float fadeSpeed = 8f;

        [Header("Area plates (Hand, Collector, Washer)")]
        [SerializeField] RectTransform[] plates;
        [SerializeField] Transform[] plateAnchors;
        [SerializeField] TMP_Text[] plateStatus;

        [Header("Machine panels")]
        [SerializeField] TMP_Text collectorStats;
        [SerializeField] TMP_Text washerStats;
        [SerializeField] Button unlockButton;
        [SerializeField] TMP_Text unlockLabel;
        [SerializeField] Button collectorUnlockButton;
        [SerializeField] TMP_Text collectorUnlockLabel;

        float refreshTimer;
        LayoutElement backLayout;

        void Awake()
        {
            backButton.onClick.AddListener(areas.Back);
            if (overviewButton != null) overviewButton.onClick.AddListener(areas.Back);
            unlockButton.onClick.AddListener(() => machines.TryUnlockWasher());
            collectorUnlockButton.onClick.AddListener(() => machines.TryUnlockCollector());
            backLayout = backButton.GetComponent<LayoutElement>();
            foreach (CanvasGroup group in All()) Set(group, 0f);
            Set(backGroup, 0f);
            if (backLayout != null) backLayout.ignoreLayout = true;
            backButton.gameObject.SetActive(false);
        }

        void Update()
        {
            float step = fadeSpeed * Time.unscaledDeltaTime;
            Fade(overviewGroups, Showing(Area.Overview), step);
            Fade(handGroups, Showing(Area.Hand), step);
            Fade(collectorGroups, Showing(Area.Collector), step);
            Fade(washerGroups, Showing(Area.Washer), step);
            bool showBack = !areas.IsMoving && areas.Current != Area.Overview;
            if (backButton.gameObject.activeSelf != showBack)
            {
                if (backLayout != null) backLayout.ignoreLayout = !showBack;
                backButton.gameObject.SetActive(showBack);
                Set(backGroup, showBack ? 1f : 0f);
            }

            if (areas.Current == Area.Overview) PlacePlates();
            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer > 0f) return;
            refreshTimer = 0.2f;
            RefreshTexts();
        }

        bool Showing(Area area) => !areas.IsMoving && areas.Current == area;

        void PlacePlates()
        {
            for (int i = 0; i < plates.Length; i++)
            {
                Vector3 sp = view.WorldToScreenPoint(plateAnchors[i].position);
                bool inFront = sp.z > 0.4f;
                if (plates[i].gameObject.activeSelf != inFront) plates[i].gameObject.SetActive(inFront);
                if (inFront) plates[i].position = sp;
            }
        }

        void RefreshTexts()
        {
            bool full = collector.Paused;
            string collectorRate = $"{collector.DucksPerMinute:0.#} ördek/dk";
            plateStatus[0].text = $"CAM {glass.Count}/{glass.Capacity}";
            plateStatus[1].text = !machines.CollectorUnlocked ? $"KİLİTLİ · {MachineUpgrades.CollectorUnlockCost}" : full ? "DOLU" : collectorRate;
            plateStatus[2].text = washer.Unlocked ? $"{washer.DucksPerMinute:0.#} ördek/dk" : $"KİLİTLİ · {MachineUpgrades.WasherUnlockCost}";

            collectorStats.text = machines.CollectorUnlocked
                ? $"{collectorRate} • Cam {glass.Count}/{glass.Capacity} • Toplam {collector.Produced:N0}" + (full ? " • <color=#E0457B>DOLU</color>" : "")
                    + (machines.AutoDeliver ? " • Otomatik" : " • İlk yükseltmede otomatik")
                : "Kilitli • Açınca ördekleri kendisi getirir";
            washerStats.text = washer.Unlocked
                ? $"{washer.DucksPerMinute:0.#} ördek/dk • Yıkanıyor {washer.Working} • Sıra {washer.QueueCount}/{washer.QueueCapacity}"
                : $"Kilitli • Sırada {washer.QueueCount} ördek bekliyor";

            ShowUnlock(unlockButton, unlockLabel, machines.WasherUnlocked, machines.DucksMissing(true),
                MachineUpgrades.WasherUnlockDucks, MachineUpgrades.WasherUnlockCost, "Yıkayıcıyı Aç");
            ShowUnlock(collectorUnlockButton, collectorUnlockLabel, machines.CollectorUnlocked, machines.DucksMissing(false),
                MachineUpgrades.CollectorUnlockDucks, MachineUpgrades.CollectorUnlockCost, "Toplayıcıyı Aç");
        }

        void ShowUnlock(Button button, TMP_Text label, bool unlocked, int ducksMissing, int ducksNeeded, int cost, string action)
        {
            button.gameObject.SetActive(!unlocked);
            if (unlocked) return;
            button.interactable = ducksMissing == 0 && wallet.Coins >= cost;
            label.text = ducksMissing > 0
                ? $"{ducksNeeded} ördek temizle · {ducksNeeded - ducksMissing}/{ducksNeeded}"
                : $"{action} · {cost}";
        }

        System.Collections.Generic.IEnumerable<CanvasGroup> All()
        {
            foreach (CanvasGroup group in overviewGroups) yield return group;
            foreach (CanvasGroup group in handGroups) yield return group;
            foreach (CanvasGroup group in collectorGroups) yield return group;
            foreach (CanvasGroup group in washerGroups) yield return group;
        }

        static void Fade(CanvasGroup[] groups, bool visible, float step)
        {
            foreach (CanvasGroup group in groups) FadeOne(group, visible, step);
        }

        static void FadeOne(CanvasGroup group, bool visible, float step)
        {
            float alpha = visible ? Mathf.Min(1f, group.alpha + step) : Mathf.Max(0f, group.alpha - step * 2f);
            if (!Mathf.Approximately(alpha, group.alpha)) Set(group, alpha);
        }

        static void Set(CanvasGroup group, float alpha)
        {
            group.alpha = alpha;
            bool on = alpha > 0.5f;
            group.interactable = group.blocksRaycasts = on;
        }
    }
}
