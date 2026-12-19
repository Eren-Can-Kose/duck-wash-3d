using DuckWash.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>Opens/closes the shop, switches its tabs (Upgrades, Items) and shows the coin balance.</summary>
    public class MarketPanel : MonoBehaviour
    {
        [SerializeField, Tooltip("Full-screen root; its backdrop image keeps touches from reaching the duck.")] GameObject panel;
        [SerializeField] Button openButton;
        [SerializeField] Button closeButton;
        [SerializeField] Button[] tabButtons;
        [SerializeField, Tooltip("Highlight shown on the selected tab, one per tab button.")] GameObject[] tabHighlights;
        [SerializeField, Tooltip("One page per tab button, same order.")] GameObject[] pages;
        [SerializeField] Wallet wallet;
        [SerializeField] TMP_Text balanceText;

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
            ModalPanel.RegisterExternal(panel);
        }

        void OnEnable()
        {
            wallet.Changed += ShowBalance;
            ShowBalance(wallet.Coins);
        }

        void OnDisable()
        {
            wallet.Changed -= ShowBalance;
        }

        public void Open() => panel.SetActive(true);

        public void Close() => panel.SetActive(false);

        public void ShowTab(int index)
        {
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].SetActive(i == index);
                tabHighlights[i].SetActive(i == index);
            }
        }

        void ShowBalance(int coins) => balanceText.text = coins.ToString("N0");
    }
}
