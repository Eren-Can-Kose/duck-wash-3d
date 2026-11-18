using System.Collections;
using DuckWash.Cleaning;
using DuckWash.Economy;
using DuckWash.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>Coin counter, cleaning progress bar, "+coins" popups and the first-time controls hint.</summary>
    public class GameHUD : MonoBehaviour
    {
        [SerializeField] WashStation station;
        [SerializeField] Wallet wallet;
        [SerializeField] Text coinText;
        [SerializeField] RectTransform progressFill;
        [SerializeField] GameObject controlsHint;
        [SerializeField] float coinPunchDuration = 0.25f;

        [Header("Coin popup")]
        [SerializeField, Tooltip("Inactive Text used as the template for '+N' popups.")] Text coinPopupTemplate;
        [SerializeField] float popupDuration = 0.9f;
        [SerializeField] float popupRise = 220f;

        float coinPunchTime = -1f;
        int shownCoinsPerDuck = -1;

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

            if (controlsHint.activeSelf && station.DucksCleaned > 0) controlsHint.SetActive(false);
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
            Text popup = Instantiate(coinPopupTemplate, coinPopupTemplate.transform.parent);
            popup.text = $"+{coins}";
            popup.gameObject.SetActive(true);

            var rect = popup.rectTransform;
            rect.position = Camera.main.WorldToScreenPoint(worldPosition + Vector3.up * 0.6f);
            Vector3 start = rect.position;
            float rise = popupRise * rect.lossyScale.y;
            Color color = popup.color;

            for (float time = 0f; time < popupDuration; time += Time.deltaTime)
            {
                float t = time / popupDuration;
                rect.position = start + Vector3.up * (rise * (1f - (1f - t) * (1f - t)));
                rect.localScale = Vector3.one * (t < 0.15f ? Mathf.Lerp(0.5f, 1.2f, t / 0.15f) : Mathf.Lerp(1.2f, 1f, (t - 0.15f) / 0.85f));
                popup.color = new Color(color.r, color.g, color.b, t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f);
                yield return null;
            }

            Destroy(popup.gameObject);
        }

        /// <summary>Total coins, with what the current duck pays in brackets: "1,250 (+12)".</summary>
        void SetCoinText(int coins)
        {
            shownCoinsPerDuck = station.CoinsPerDuck;
            int smallSize = Mathf.RoundToInt(coinText.fontSize * 0.6f);
            coinText.text = $"{coins:N0} <size={smallSize}><color=#FFF3B0>(+{shownCoinsPerDuck:N0})</color></size>";
        }
    }
}
