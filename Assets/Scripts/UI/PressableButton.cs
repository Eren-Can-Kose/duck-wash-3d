using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>
    /// Gives a Button a chunky 3D press: the face image moves down by pressDepth while the
    /// darker depth image behind it stays put. Also dims the button when it is not interactable.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class PressableButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        const float DisabledAlpha = 0.55f;

        [SerializeField] private RectTransform face;
        [SerializeField] private float pressDepth = 10f;

        private Button button;
        private CanvasGroup group;
        private bool pressed;
        private bool lastInteractable = true;

        private void Awake()
        {
            button = GetComponent<Button>();
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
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
            if (face == null || pressed || !button.interactable) return;
            pressed = true;
            face.anchoredPosition += new Vector2(0f, -pressDepth);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Release();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Release();
        }

        private void Release()
        {
            if (!pressed) return;
            pressed = false;
            if (face != null) face.anchoredPosition += new Vector2(0f, pressDepth);
        }

        private void ApplyAlpha(bool interactable)
        {
            lastInteractable = interactable;
            group.alpha = interactable ? 1f : DisabledAlpha;
        }
    }
}
