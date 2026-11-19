using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>
    /// Soap bubbles rising through this rect, like the prototype's background layer:
    /// random size and column, 6–13 s per trip, fade in over the first 15 % and out over the last 15 %.
    /// </summary>
    public class BubbleLayer : MonoBehaviour
    {
        [SerializeField] int count = 18;
        [SerializeField, Tooltip("Inactive bubble image cloned for each bubble.")] Image bubbleTemplate;
        [SerializeField] Vector2 sizeRange = new Vector2(40f, 130f);
        [SerializeField] Vector2 durationRange = new Vector2(6f, 13f);

        struct Bubble
        {
            public RectTransform rect;
            public Graphic[] graphics;
            public float x, size, duration, phase;
        }

        Bubble[] bubbles;
        RectTransform area;

        void Start()
        {
            area = (RectTransform)transform;
            bubbles = new Bubble[count];
            for (int i = 0; i < count; i++)
            {
                Image image = Instantiate(bubbleTemplate, area);
                image.gameObject.SetActive(true);
                var rect = image.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0f, 0f);
                bubbles[i] = new Bubble
                {
                    rect = rect,
                    graphics = image.GetComponentsInChildren<Graphic>(),
                    x = Random.Range(0f, 0.96f),
                    size = Random.Range(sizeRange.x, sizeRange.y),
                    duration = Random.Range(durationRange.x, durationRange.y),
                    phase = Random.value,
                };
                rect.sizeDelta = Vector2.one * bubbles[i].size;
            }
        }

        void Update()
        {
            Rect bounds = area.rect;
            for (int i = 0; i < bubbles.Length; i++)
            {
                ref Bubble b = ref bubbles[i];
                float t = Mathf.Repeat(b.phase + Time.unscaledTime / b.duration, 1f);
                float rise = bounds.height + b.size * 2f;
                b.rect.anchoredPosition = new Vector2(b.x * bounds.width, -b.size + t * rise);
                b.rect.localScale = Vector3.one * Mathf.Lerp(0.75f, 1.15f, t);

                float alpha = t < 0.15f ? Mathf.Lerp(0f, 0.75f, t / 0.15f)
                    : t < 0.85f ? Mathf.Lerp(0.75f, 0.65f, (t - 0.15f) / 0.7f)
                    : Mathf.Lerp(0.65f, 0f, (t - 0.85f) / 0.15f);
                foreach (Graphic graphic in b.graphics) graphic.canvasRenderer.SetAlpha(alpha);
            }
        }
    }
}
