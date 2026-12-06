using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>
    /// Flat press feedback: while held, the button's fill turns ink and its labels and icons turn white
    /// (a colour invert, nothing moves). Also dims the button when it is not interactable.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class PressableButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        const float DisabledAlpha = 0.45f;

        [SerializeField, Tooltip("The flat fill; its children (labels, icons) are inverted with it.")] private Image fill;

        private Button button;
        private CanvasGroup group;
        private bool pressed;
        private bool lastInteractable = true;
        private Color fillColor;
        private readonly List<Graphic> content = new List<Graphic>();
        private readonly List<Color> contentColors = new List<Color>();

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
            if (fill == null || pressed || !button.interactable) return;
            pressed = true;
            fillColor = fill.color;
            fill.color = UiPalette.Ink;
            content.Clear();
            contentColors.Clear();
            foreach (Graphic graphic in fill.GetComponentsInChildren<Graphic>())
            {
                if (graphic == fill) continue;
                content.Add(graphic);
                contentColors.Add(graphic.color);
                graphic.color = new Color(1f, 1f, 1f, graphic.color.a);
            }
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
            if (fill != null) fill.color = fillColor;
            for (int i = 0; i < content.Count; i++)
                if (content[i] != null) content[i].color = contentColors[i];
        }

        private void ApplyAlpha(bool interactable)
        {
            lastInteractable = interactable;
            group.alpha = interactable ? 1f : DisabledAlpha;
        }
    }
}
