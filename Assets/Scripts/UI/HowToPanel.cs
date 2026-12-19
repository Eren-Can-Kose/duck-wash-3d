using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>"Nasıl Oynanır?" modal: opened from the start screen, closed by ✕ or "Harika, Başlayalım!".</summary>
    public class HowToPanel : MonoBehaviour
    {
        [SerializeField, Tooltip("Full-screen root with a raycast-target backdrop.")] GameObject panel;
        [SerializeField] Button openButton;
        [SerializeField] Button closeButton;
        [SerializeField] Button doneButton;

        void Awake()
        {
            openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);
            doneButton.onClick.AddListener(Close);
            panel.SetActive(false);
            ModalPanel.RegisterExternal(panel);
        }

        public void Open() => panel.SetActive(true);

        public void Close() => panel.SetActive(false);
    }
}
