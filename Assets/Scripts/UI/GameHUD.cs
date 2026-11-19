using System.Collections;
using DuckWash.Cleaning;
using DuckWash.Economy;
using DuckWash.Gameplay;
using TMPro;
using UnityEngine;

namespace DuckWash.UI
{
    /// <summary>Coin counter, duck label, cleaning progress card, "+coins" popups and the first-time controls hint.</summary>
    public class GameHUD : MonoBehaviour
    {
        const string DuckTitle = "Klasik Sarı Ördek";

        [SerializeField] WashStation station;
        [SerializeField] Wallet wallet;
        [SerializeField] TMP_Text coinText;
        [SerializeField] TMP_Text progressPercentText;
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

        float coinPunchTime = -1f;
        int shownCoinsPerDuck = -1;
        int shownPercent = -1;
        int shownDucks = -1;
        Vector2 hintBasePosition;
        RectTransform hintRect;

        void Awake()
        {
            hintRect = controlsHint.transform as RectTransform;
            if (hintRect != null) hintBasePosition = hintRect.anchoredPosition;
            duckTitleText.text = DuckTitle;
        }

        void OnEnable()
        {
            wallet.Changed += OnCoinsChanged;
            station.DuckCleaned += OnDuckCleaned;
            SetCoinText(wallet.Coins);
        }

        void OnDisable()
        {
            wallet.Changed -= OnCoinsChanged;
            station.DuckCleaned -= OnDuckCleaned;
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

            if (station.DucksCleaned != shownDucks)
            {
                shownDucks = station.DucksCleaned;
                duckStageText.text = $"Ördek #{station.DucksCleaned + 1}";
            }

            if (controlsHint.activeSelf && station.DucksCleaned > 0) controlsHint.SetActive(false);
            if (controlsHint.activeSelf && hintRect != null)
            {
                float wave = Mathf.Sin(Time.time * 2f * Mathf.PI / hintBouncePeriod);
                hintRect.anchoredPosition = hintBasePosition + Vector2.up * (wave * hintBounceHeight);
            }

            if (station.CoinsPerDuck != shownCoinsPerDuck) SetCoinText(wallet.Coins);

            if (coinPunchTime >= 0f)
            {
                coinPunchTime += Time.deltaTime;
                float t = Mathf.Clamp01(coinPunchTime / coinPunchDuration);
                coinText.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(t * Mathf.PI) * 0.3f);
                if (t >= 1f) coinPunchTime = -1f;
            }
        }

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
            shownCoinsPerDuck = station.CoinsPerDuck;
            coinText.text = $"{coins:N0} <size=70%><color=#451A03B3>(+{shownCoinsPerDuck:N0})</color></size>";
        }
    }
}
