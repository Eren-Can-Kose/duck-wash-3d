using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>Opens/closes the market and switches between its tabs (Upgrades, Items).</summary>
    public class MarketPanel : MonoBehaviour
    {
        [SerializeField, Tooltip("Full-screen root; its blocker image keeps touches from reaching the duck.")] GameObject panel;
        [SerializeField] Button openButton;
        [SerializeField] Button closeButton;
        [SerializeField] Button[] tabButtons;
        [SerializeField, Tooltip("One page per tab button, same order.")] GameObject[] pages;
        [SerializeField] Color activeTabColor = new Color(1f, 0.8f, 0.2f);
        [SerializeField] Color inactiveTabColor = new Color(0.85f, 0.85f, 0.85f);

        void Awake()
        {
            openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);
            for (int i = 0; i < tabButtons.Length; i++)
            {
                int index = i;
                tabButtons[i].onClick.AddListener(() => ShowTab(index));
            }
            ShowTab(0);
            panel.SetActive(false);
        }

        public void Open() => panel.SetActive(true);

        public void Close() => panel.SetActive(false);

        public void ShowTab(int index)
        {
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].SetActive(i == index);
                tabButtons[i].image.color = i == index ? activeTabColor : inactiveTabColor;
            }
        }
    }
}
