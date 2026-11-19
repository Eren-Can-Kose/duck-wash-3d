using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>
    /// Base for full-screen modals: an open button, a close button and a root whose backdrop is a raycast target,
    /// so touches never reach the duck while it is open.
    /// </summary>
    public abstract class ModalPanel : MonoBehaviour
    {
        [SerializeField] protected GameObject panel;
        [SerializeField, Tooltip("Optional: some modals open themselves.")] protected Button openButton;
        [SerializeField] protected Button closeButton;

        public bool IsOpen => panel.activeSelf;

        protected virtual void Awake()
        {
            if (openButton != null) openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);
            panel.SetActive(false);
        }

        public void Open()
        {
            panel.SetActive(true);
            OnOpened();
        }

        public void Close() => panel.SetActive(false);

        protected virtual void OnOpened() { }
    }
}
