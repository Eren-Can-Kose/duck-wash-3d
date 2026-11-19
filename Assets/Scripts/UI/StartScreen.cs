using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>
    /// Title screen shown at launch. OYNA slides it up out of view; the HUD's home button slides it back.
    /// Only the UI is toggled: the duck being cleaned and its progress are left as they are.
    /// While visible its full-screen backdrop is a raycast target, so touches never reach the duck.
    /// </summary>
    public class StartScreen : MonoBehaviour
    {
        [SerializeField] RectTransform root;
        [SerializeField] Button playButton;
        [SerializeField] Button homeButton;
        [SerializeField] float slideDuration = 0.55f;
        [SerializeField, Tooltip("Gameplay HUD widgets, hidden while the start screen covers them and faded in as it slides away.")]
        CanvasGroup[] hudGroups;

        Coroutine slide;

        void Awake()
        {
            playButton.onClick.AddListener(Hide);
            homeButton.onClick.AddListener(Show);
            root.anchoredPosition = Vector2.zero;
            root.gameObject.SetActive(true);
            SetHudAlpha(0f);
        }

        public void Hide() => Slide(0f, root.rect.height, false);

        public void Show()
        {
            root.gameObject.SetActive(true);
            Slide(root.rect.height, 0f, true);
        }

        void Slide(float fromY, float toY, bool visibleAtEnd)
        {
            if (slide != null) StopCoroutine(slide);
            slide = StartCoroutine(SlideRoutine(fromY, toY, visibleAtEnd));
        }

        IEnumerator SlideRoutine(float fromY, float toY, bool visibleAtEnd)
        {
            for (float time = 0f; time < slideDuration; time += Time.unscaledDeltaTime)
            {
                float t = time / slideDuration;
                float eased = 1f - (1f - t) * (1f - t) * (1f - t);
                root.anchoredPosition = new Vector2(0f, Mathf.Lerp(fromY, toY, eased));
                SetHudAlpha(visibleAtEnd ? 1f - eased : eased);
                yield return null;
            }

            root.anchoredPosition = new Vector2(0f, toY);
            SetHudAlpha(visibleAtEnd ? 0f : 1f);
            root.gameObject.SetActive(visibleAtEnd);
            slide = null;
        }

        void SetHudAlpha(float alpha)
        {
            foreach (CanvasGroup group in hudGroups) group.alpha = alpha;
        }
    }
}
