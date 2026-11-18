using DuckWash.Economy;
using DuckWash.Items;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>One market item card: buys the item, or equips an owned tool when tapped.</summary>
    [RequireComponent(typeof(Button))]
    public class ItemButton : MonoBehaviour
    {
        [SerializeField] ItemDefinition item;
        [SerializeField] ItemManager manager;
        [SerializeField] Wallet wallet;
        [SerializeField] Text titleText;
        [SerializeField] Text descriptionText;
        [SerializeField] Text statusText;
        [SerializeField, Tooltip("Shown next to the price only while the item is for sale.")] GameObject coinIcon;

        Button button;

        void Awake()
        {
            button = GetComponent<Button>();
        }

        void OnEnable()
        {
            button.onClick.AddListener(OnClick);
            wallet.Changed += OnCoinsChanged;
            manager.Changed += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            button.onClick.RemoveListener(OnClick);
            wallet.Changed -= OnCoinsChanged;
            manager.Changed -= Refresh;
        }

        void OnClick()
        {
            if (manager.IsOwned(item)) manager.Equip(item);
            else manager.TryBuy(item);
        }

        void OnCoinsChanged(int _) => Refresh();

        void Refresh()
        {
            titleText.text = item.Title;
            descriptionText.text = item.Description;

            bool owned = manager.IsOwned(item);
            bool isTool = item.Kind == ItemDefinition.ItemKind.Tool;
            if (coinIcon != null) coinIcon.SetActive(!owned);
            if (!owned)
            {
                statusText.text = item.Cost.ToString("N0");
                button.interactable = wallet.Coins >= item.Cost;
            }
            else if (isTool && manager.EquippedTool != item)
            {
                statusText.text = "KUŞAN";
                button.interactable = true;
            }
            else
            {
                statusText.text = isTool ? "KULLANILIYOR" : "SAHİPSİN";
                button.interactable = false;
            }
        }
    }
}
