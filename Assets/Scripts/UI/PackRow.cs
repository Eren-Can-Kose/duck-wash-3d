using DuckWash.Ads;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>Shop row for one store product: shows the store's localized price once it is known.</summary>
    public class PackRow : MonoBehaviour
    {
        [SerializeField] StoreService store;
        [SerializeField] StoreService.Product product;
        [SerializeField, Tooltip("Shown until the store returns its localized price.")] string price = "79,99 TL";
        [SerializeField] Button buyButton;
        [SerializeField] TMP_Text buyLabel;
        [SerializeField] TMP_Text descriptionText;
        [SerializeField, TextArea] string description;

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
            bool buying = store.IsBuying(product);
            buyButton.interactable = !owned && !store.IsBusy;
            buyLabel.text = owned ? "Alındı" : buying ? "..." : store.PriceOf(product) ?? price;
            string body = product == StoreService.Product.CoinsSmall || product == StoreService.Product.CoinsBig
                ? $"{store.CoinsFor(product):N0} altın (fabrika gelirine göre ölçeklenir)."
                : description;
            descriptionText.text = store.IsLive ? body : body + " <color=#3A223099>(test)</color>";
        }
    }
}
