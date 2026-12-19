using System.Collections;
using DuckWash.Cleaning;
using DuckWash.Collection;
using DuckWash.Economy;
using DuckWash.Factory;
using DuckWash.Gameplay;
using TMPro;
using UnityEngine;

namespace DuckWash.UI
{
    /// <summary>Coin counter, area/duck label, cleaning progress card, Kusursuz timer, "+coins" popups (hand and washer) and the first-time controls hint.</summary>
    public class GameHUD : MonoBehaviour
    {
        [SerializeField] WashStation station;
        [SerializeField] Wallet wallet;
        [SerializeField] GlassStorage glass;
        [SerializeField] CollectorMachine collector;
        [SerializeField] WasherMachine washer;
        [SerializeField] CollectionManager collection;
        [SerializeField] AreaView areas;
        [SerializeField, Tooltip("Washer coin popups rise from here.")] Transform washerPopupPoint;
        [SerializeField] TMP_Text coinText;
        [SerializeField] TMP_Text progressPercentText;
        [SerializeField] TMP_Text parTimerText;
        [SerializeField] TMP_Text duckStageText;
        [SerializeField] TMP_Text duckTitleText;
        [SerializeField] RectTransform progressFill;
        [SerializeField] GameObject controlsHint;
        [SerializeField] float coinPunchDuration = 0.25f;

        [Header("Controls hint bounce")]
        [SerializeField] float hintBounceHeight = 12f;
        [SerializeField] float hintBouncePeriod = 1f;

        [Header("Coin popup")]
        [SerializeField, Tooltip("Inactive text used as the template for '+N' popups; an optional child image is the coin icon.")] TMP_Text coinPopupTemplate;
        [SerializeField] float popupDuration = 0.95f;
        [SerializeField] float popupRise = 230f;

        [Header("Rare duck banner")]
        [SerializeField, Tooltip("Non-interactive group shown briefly when a rare duck arrives.")] CanvasGroup rareBanner;
        [SerializeField] TMP_Text rareBannerText;
        [SerializeField] TMP_Text rareBannerTitle;
        [SerializeField] float bannerDuration = 2.2f;

        [Header("Progress pulse")]
        [SerializeField, Tooltip("Scaled briefly at each 25 % step.")] RectTransform progressCard;
        [SerializeField] float pulseDuration = 0.3f;

        float coinPunchTime = -1f;
        float pulseTime = -1f;
        int shownReward = -1;
        DuckType shownType;
        Coroutine bannerRoutine;
        int shownPercent = -1;
        int shownDucks = -1, shownGlass = -1, shownCapacity = -1;
        bool shownWaiting;
        Area shownArea = (Area)(-1);
        float areaLabelTimer;
        Vector2 hintBasePosition;
        RectTransform hintRect;

        void Awake()
        {
            if (collector == null) collector = FindAnyObjectByType<CollectorMachine>();
            if (collection == null) collection = FindAnyObjectByType<CollectionManager>();
            hintRect = controlsHint.transform as RectTransform;
            if (hintRect != null) hintBasePosition = hintRect.anchoredPosition;
            rareBanner.gameObject.SetActive(false);
        }

        void OnEnable()
        {
            wallet.Changed += OnCoinsChanged;
            station.DuckCleaned += OnDuckCleaned;
            station.DuckArrived += OnDuckArrived;
            station.PerfectWash += OnPerfectWash;
            washer.DuckWashed += OnWasherWashed;
            SetCoinText(wallet.Coins);
        }

        void OnDisable()
        {
            wallet.Changed -= OnCoinsChanged;
            station.DuckCleaned -= OnDuckCleaned;
            station.DuckArrived -= OnDuckArrived;
            station.PerfectWash -= OnPerfectWash;
            washer.DuckWashed -= OnWasherWashed;
        }

        void OnWasherWashed(DuckType type, int coins)
        {
            if (areas.Current == Area.Washer && !areas.IsMoving && !ModalPanel.AnyOpen) StartCoroutine(PlayCoinPopup(washerPopupPoint.position, coins));
        }

        void OnDuckArrived(DuckType type)
        {
            string multiplier = $"<color=#E0457B>×{type.RewardMultiplier:0.#}</color>";
            if (type.IsBoss) ShowBanner("BOSS GELDİ!", $"{type.Title} {multiplier}");
            else if (type.IsSecret) ShowBanner("GİZLİ ÖRDEK!", $"{type.Title} {multiplier}");
            else if (type.IsRare) ShowBanner("NADİR ÖRDEK!", $"{type.Title} {multiplier}");
        }

        void OnPerfectWash(int bonus) => ShowBanner("KUSURSUZ!", $"Hızlı yıkama bonusu <color=#E0457B>+{bonus:N0}</color>");

        /// <summary>Shows the banner card (title + line) briefly; a newer banner replaces an older one.</summary>
        public void ShowBanner(string title, string text)
        {
            if (bannerRoutine != null) StopCoroutine(bannerRoutine);
            bannerRoutine = StartCoroutine(PlayBanner(title, text));
        }

        /// <summary>Banner card: pops in, holds, fades out. Never blocks touches.</summary>
        IEnumerator PlayBanner(string title, string text)
        {
            if (rareBannerTitle != null) rareBannerTitle.text = title;
            rareBannerText.text = text;
            rareBanner.gameObject.SetActive(true);
            var rect = (RectTransform)rareBanner.transform;
            for (float time = 0f; time < bannerDuration; time += Time.deltaTime)
            {
                float t = time / bannerDuration;
                float pop = Mathf.Clamp01(time / 0.25f);
                rect.localScale = Vector3.one * (pop < 1f ? Mathf.Lerp(0.6f, 1.08f, pop) : Mathf.Lerp(1.08f, 1f, Mathf.Clamp01((time - 0.25f) / 0.15f)));
                rareBanner.alpha = t < 0.8f ? Mathf.Clamp01(time / 0.15f) : 1f - (t - 0.8f) / 0.2f;
                yield return null;
            }
            rareBanner.gameObject.SetActive(false);
            bannerRoutine = null;
        }

        void Update()
        {
            float progress = station.CurrentDuck != null ? station.CurrentDuck.Progress : 0f;
            progressFill.anchorMax = new Vector2(progress, 1f);

            int percent = Mathf.FloorToInt(progress * 100f);
            if (percent != shownPercent)
            {
                shownPercent = percent;
                progressPercentText.text = $"%{percent}";
            }

            if (parTimerText != null)
            {
                if (station.IsWithinParTime)
                {
                    int streak = collection != null ? collection.PerfectStreak : 0;
                    string streakTag = streak > 0 ? $" • SERİ {streak}/3" : "";
                    parTimerText.text = $"KUSURSUZ {station.ParTimeRemaining:0.0}sn{streakTag}";
                    parTimerText.color = station.ParTimeRemaining <= 3f ? UiPalette.Pink : UiPalette.InkSoft;
                }
                else
                {
                    parTimerText.text = "";
                }
            }

            Area currentArea = areas != null ? areas.Current : Area.Hand;
            areaLabelTimer -= Time.unscaledDeltaTime;
            bool areaChanged = currentArea != shownArea;
            if (areaChanged || areaLabelTimer <= 0f || station.DucksCleaned != shownDucks || glass.Count != shownGlass || glass.Capacity != shownCapacity ||
                station.WaitingForDuck != shownWaiting || (station.CurrentType != null && station.CurrentType != shownType))
            {
                shownArea = currentArea;
                areaLabelTimer = 0.25f;
                shownDucks = station.DucksCleaned;
                shownGlass = glass.Count;
                shownCapacity = glass.Capacity;
                shownWaiting = station.WaitingForDuck;
                shownType = station.CurrentType;
                UpdateAreaCell(currentArea);
            }

            if (controlsHint.activeSelf && station.DucksCleaned > 0) controlsHint.SetActive(false);
            if (controlsHint.activeSelf && hintRect != null)
            {
                float wave = Mathf.Sin(Time.time * 2f * Mathf.PI / hintBouncePeriod);
                hintRect.anchoredPosition = hintBasePosition + Vector2.up * (wave * hintBounceHeight);
            }

            if (station.CurrentReward != shownReward) SetCoinText(wallet.Coins);

            if (pulseTime >= 0f && progressCard != null)
            {
                pulseTime += Time.deltaTime;
                float t = Mathf.Clamp01(pulseTime / pulseDuration);
                progressCard.localScale = Vector3.one * (1f + Mathf.Sin(t * Mathf.PI) * 0.06f);
                if (t >= 1f) pulseTime = -1f;
            }

            if (coinPunchTime >= 0f)
            {
                coinPunchTime += Time.deltaTime;
                float t = Mathf.Clamp01(coinPunchTime / coinPunchDuration);
                coinText.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(t * Mathf.PI) * 0.3f);
                if (t >= 1f) coinPunchTime = -1f;
            }
        }

        void UpdateAreaCell(Area area)
        {
            switch (area)
            {
                case Area.Overview:
                    duckStageText.text = "BANYO FABRİKASI";
                    duckTitleText.text = $"Cam {shownGlass}/{shownCapacity}";
                    break;
                case Area.Collector:
                    duckStageText.text = "TOPLAYICI";
                    duckTitleText.text = collector != null && collector.DucksPerMinute > 0f
                        ? (collector.Paused ? "DOLU" : $"{collector.DucksPerMinute:0.#} ördek/dk")
                        : "Kilitli";
                    break;
                case Area.Washer:
                    duckStageText.text = "YIKAYICI";
                    duckTitleText.text = washer != null && washer.Unlocked
                        ? $"{washer.DucksPerMinute:0.#} ördek/dk"
                        : "Kilitli";
                    break;
                default:
                    duckStageText.text = $"Ördek #{shownDucks + 1:N0} • Cam {shownGlass}/{shownCapacity}";
                    duckTitleText.text = shownWaiting ? (shownGlass > 0 ? "Cama dokun!" : "Cam boş") : (shownType != null ? shownType.Title : "");
                    break;
            }
        }

        /// <summary>Briefly enlarges the progress card (25/50/75 % steps).</summary>
        public void PulseProgress() => pulseTime = 0f;

        void OnCoinsChanged(int coins)
        {
            SetCoinText(coins);
            coinPunchTime = 0f;
        }

        void OnDuckCleaned(CleanableSurface duck, int coins)
        {
            StartCoroutine(PlayCoinPopup(duck.transform.position, coins));
        }

        IEnumerator PlayCoinPopup(Vector3 worldPosition, int coins)
        {
            TMP_Text popup = Instantiate(coinPopupTemplate, coinPopupTemplate.transform.parent);
            popup.transform.SetSiblingIndex(coinPopupTemplate.transform.GetSiblingIndex());
            popup.text = $"+{coins}";
            popup.gameObject.SetActive(true);
            PlaceIcon(popup);

            var group = popup.GetComponent<CanvasGroup>();
            var rect = popup.rectTransform;
            rect.position = Camera.main.WorldToScreenPoint(worldPosition + Vector3.up * 0.6f);
            Vector3 start = rect.position;
            float rise = popupRise * rect.lossyScale.y;
            Color color = popup.color;

            for (float time = 0f; time < popupDuration; time += Time.deltaTime)
            {
                float t = time / popupDuration;
                rect.position = start + Vector3.up * (rise * (1f - (1f - t) * (1f - t)));
                rect.localScale = Vector3.one * (t < 0.2f ? Mathf.Lerp(0.7f, 1.18f, t / 0.2f) : Mathf.Lerp(1.18f, 1f, (t - 0.2f) / 0.8f));
                float alpha = t < 0.2f ? t / 0.2f : 1f - (t - 0.2f) / 0.8f;
                if (group != null) group.alpha = alpha;
                else popup.color = new Color(color.r, color.g, color.b, alpha);
                yield return null;
            }

            Destroy(popup.gameObject);
        }

        /// <summary>Puts the popup's coin icon (first child, if any) just right of the "+N" text.</summary>
        static void PlaceIcon(TMP_Text popup)
        {
            if (popup.transform.childCount == 0) return;
            var icon = popup.transform.GetChild(0) as RectTransform;
            if (icon == null) return;
            float textWidth = popup.GetPreferredValues(popup.text).x;
            float offset = (textWidth + icon.rect.width) * 0.5f + 8f;
            icon.anchoredPosition = new Vector2(offset, icon.anchoredPosition.y);
        }

        /// <summary>Total coins, with what the current duck pays in a smaller bracket: "1,250 (+12)".</summary>
        void SetCoinText(int coins)
        {
            shownReward = station.CurrentReward;
            coinText.text = $"{coins:N0} <size=70%><color=#3A223099>(+{shownReward:N0})</color></size>";
        }
    }
}
