using DuckWash.Ads;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>Shop row for one store product (test purchases until a store SDK is added).</summary>
    public class PackRow : MonoBehaviour
    {
        [SerializeField] StoreService store;
        [SerializeField] StoreService.Product product;
        [SerializeField] string price = "79,99 TL";
        [SerializeField] Button buyButton;
        [SerializeField] TMP_Text buyLabel;

        void Awake() => buyButton.onClick.AddListener(() => store.Purchase(product));

        void OnEnable()
        {
            store.Changed += Refresh;
            Refresh();
        }

        void OnDisable() => store.Changed -= Refresh;

        void Refresh()
        {
            bool owned = store.IsOwned(product);
            buyButton.interactable = !owned;
            buyLabel.text = owned ? "Alındı" : price;
        }
    }
}
