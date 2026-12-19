using DuckWash.Economy;
using DuckWash.Items;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>One shop row for a market item: its button buys the item, or equips an owned tool.</summary>
    public class ItemButton : MonoBehaviour
    {
        [SerializeField] ItemDefinition item;
        [SerializeField] ItemManager manager;
        [SerializeField] Wallet wallet;
        [SerializeField] Image iconImage;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text descriptionText;
        [SerializeField] Button actionButton;
        [SerializeField] TMP_Text actionLabel;
        [SerializeField, Tooltip("Coin icon + price, shown only while the item is for sale.")] GameObject priceGroup;
        [SerializeField] TMP_Text costText;

        void OnEnable()
        {
            actionButton.onClick.AddListener(OnClick);
            wallet.Changed += OnCoinsChanged;
            manager.Changed += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            actionButton.onClick.RemoveListener(OnClick);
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
            iconImage.sprite = item.Icon;
            titleText.text = item.Title;
            descriptionText.text = item.Description;

            bool owned = manager.IsOwned(item);
            bool isTool = item.Kind == ItemDefinition.ItemKind.Tool;
            priceGroup.SetActive(!owned);
            costText.text = item.Cost.ToString("N0");

            var pressable = actionButton.GetComponent<PressableButton>();
            if (!owned)
            {
                actionLabel.text = "Satın Al";
                actionButton.interactable = wallet.Coins >= item.Cost;
                if (pressable != null) pressable.SetEquippedVisual(false);
            }
            else if (isTool && manager.EquippedTool != item)
            {
                actionLabel.text = "Kuşan";
                actionButton.interactable = true;
                if (pressable != null) pressable.SetEquippedVisual(false);
            }
            else
            {
                actionLabel.text = isTool ? "Kullanılıyor" : "Sahipsin";
                actionButton.interactable = false;
                if (pressable != null) pressable.SetEquippedVisual(true);
            }
        }
    }
}
