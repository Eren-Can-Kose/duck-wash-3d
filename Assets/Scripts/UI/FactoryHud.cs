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

        float refreshTimer;

        void Awake()
        {
            backButton.onClick.AddListener(areas.Back);
            if (overviewButton != null) overviewButton.onClick.AddListener(areas.Back);
            unlockButton.onClick.AddListener(() => machines.TryUnlockWasher());
            foreach (CanvasGroup group in All()) Set(group, 0f);
            Set(backGroup, 0f);
        }

        void Update()
        {
            float step = fadeSpeed * Time.unscaledDeltaTime;
            Fade(overviewGroups, Showing(Area.Overview), step);
            Fade(handGroups, Showing(Area.Hand), step);
            Fade(collectorGroups, Showing(Area.Collector), step);
            Fade(washerGroups, Showing(Area.Washer), step);
            FadeOne(backGroup, !areas.IsMoving && areas.Current != Area.Overview, step);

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
                plates[i].position = view.WorldToScreenPoint(plateAnchors[i].position);
        }

        void RefreshTexts()
        {
            bool full = collector.Paused;
            string collectorRate = $"{collector.DucksPerMinute:0.#} ördek/dk";
            plateStatus[0].text = $"CAM {glass.Count}/{glass.Capacity}";
            plateStatus[1].text = full ? "DOLU" : collectorRate;
            plateStatus[2].text = washer.Unlocked ? $"{washer.DucksPerMinute:0.#} ördek/dk" : $"KİLİTLİ · {MachineUpgrades.WasherUnlockCost}";

            collectorStats.text = $"{collectorRate} • Cam {glass.Count}/{glass.Capacity} • Toplam {collector.Produced:N0}" + (full ? " • <color=#E0457B>DOLU</color>" : "");
            washerStats.text = washer.Unlocked
                ? $"{washer.DucksPerMinute:0.#} ördek/dk • Yıkanıyor {washer.Working} • Sıra {washer.QueueCount}/{washer.QueueCapacity}"
                : $"Kilitli • Sırada {washer.QueueCount} ördek bekliyor";

            unlockButton.gameObject.SetActive(!washer.Unlocked);
            unlockButton.interactable = wallet.Coins >= MachineUpgrades.WasherUnlockCost;
            unlockLabel.text = $"Yıkayıcıyı Aç · {MachineUpgrades.WasherUnlockCost}";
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
