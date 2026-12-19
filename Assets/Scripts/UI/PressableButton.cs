using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>
    /// Tactile ceramic keycap feedback: while held, the button's Face pushes down into its darker 3D lip
    /// (with a subtle scale squash on lipless cells), and pops back up on release.
    /// Also dims the button when non-interactable, or highlights it in berry-pink when equipped.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class PressableButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        const float DisabledAlpha = 0.48f;
        const float PressDropPixels = 6f;

        [SerializeField, Tooltip("The raised face; pushes down into the lip while held.")] private Image fill;
        [SerializeField, Tooltip("Optional darker base/lip image behind the face.")] private Image lip;
        [SerializeField, Tooltip("True for 3D ceramic lip buttons; false for flat nav cells.")] private bool hasLip = true;

        private Button button;
        private CanvasGroup group;
        private RectTransform faceRect;
        private Vector2 restOffsetMin, restOffsetMax;
        private bool offsetsSaved;
        private bool pressed;
        private bool lastInteractable = true;
        private bool keepFullAlpha;
        private Color defaultFill, defaultLip;
        private bool defaultsSaved;

        /// <summary>Highlights a non-interactable "active/equipped" button in berry-pink at full opacity instead of dimmed grey.</summary>
        public void SetEquippedVisual(bool equipped)
        {
            CacheDefaults();
            keepFullAlpha = equipped;
            if (fill != null) fill.color = equipped ? UiPalette.Pink : defaultFill;
            if (lip != null) lip.color = equipped ? UiPalette.PinkDark : defaultLip;
            if (group != null && button != null) ApplyAlpha(button.interactable);
        }

        private void Awake()
        {
            button = GetComponent<Button>();
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            CacheDefaults();
        }

        private void CacheDefaults()
        {
            if (defaultsSaved) return;
            if (fill != null)
            {
                faceRect = fill.rectTransform;
                defaultFill = fill.color;
                restOffsetMin = faceRect.offsetMin;
                restOffsetMax = faceRect.offsetMax;
                offsetsSaved = true;
            }
            if (lip == null) lip = GetComponent<Image>();
            if (lip != null) defaultLip = lip.color;
            defaultsSaved = true;
        }

        private void OnEnable()
        {
            if (button == null) Awake();
            ApplyAlpha(button.interactable);
        }

        private void OnDisable()
        {
            Release();
        }

        private void Update()
        {
            bool interactable = button.interactable;
            if (interactable != lastInteractable) ApplyAlpha(interactable);
            if (!interactable) Release();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (fill == null || pressed || !button.interactable) return;
            DuckWash.Feedback.SoundBank.PlayButtonPop();
            CacheDefaults();
            pressed = true;
            if (hasLip && offsetsSaved)
            {
                faceRect.offsetMin = new Vector2(restOffsetMin.x, Mathf.Max(0f, restOffsetMin.y - PressDropPixels));
                faceRect.offsetMax = new Vector2(restOffsetMax.x, restOffsetMax.y - PressDropPixels);
            }
            else if (faceRect != null)
            {
                faceRect.localScale = Vector3.one * 0.95f;
            }
        }

        public void OnPointerUp(PointerEventData eventData) => Release();

        public void OnPointerExit(PointerEventData eventData) => Release();

        private void Release()
        {
            if (!pressed) return;
            pressed = false;
            if (faceRect == null) return;
            if (hasLip && offsetsSaved)
            {
                faceRect.offsetMin = restOffsetMin;
                faceRect.offsetMax = restOffsetMax;
            }
            else
            {
                faceRect.localScale = Vector3.one;
            }
        }

        private void ApplyAlpha(bool interactable)
        {
            lastInteractable = interactable;
            group.alpha = (interactable || keepFullAlpha) ? 1f : DisabledAlpha;
        }
    }
}
