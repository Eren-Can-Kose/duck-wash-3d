using System;
using System.Collections.Generic;
using System.Linq;
using DuckWash.Collection;
using DuckWash.Economy;
using DuckWash.Factory;
using DuckWash.Gameplay;
using DuckWash.Items;
using UnityEngine;
using UnityEngine.Purchasing;
using IapProduct = UnityEngine.Purchasing.Product;

namespace DuckWash.Ads
{
    /// <summary>
    /// In-app purchases through Unity IAP 5. Store product IDs are <see cref="productIdPrefix"/> + <see cref="Id"/>
    /// (e.g. com.duckwash.no_ads) and must match the products created in Google Play Console / App Store Connect.
    /// Rewards are granted on the pending order, saved, and only then confirmed, so an interrupted purchase is
    /// re-delivered instead of lost. Transaction IDs are remembered so a re-delivered order never pays twice.
    /// In the editor, or while the store is unreachable in the editor, purchases succeed instantly as tests.
    /// One-time products are remembered in PlayerPrefs (iap.&lt;id&gt;); "Reklamsız" turns interstitials off.
    /// </summary>
    public class StoreService : MonoBehaviour
    {
        public enum Product { NoAds, StarterPack, CoinsSmall, CoinsBig }

        const string KeyPrefix = "iap.";
        const string LedgerKey = "iap.tx";
        const int LedgerSize = 50;

        [SerializeField] Wallet wallet;
        [SerializeField] ItemManager items;
        [SerializeField] AdService ads;
        [SerializeField] WashStation station;
        [SerializeField] MachineUpgrades machines;
        [SerializeField] CollectionManager collection;
        [SerializeField, Tooltip("Tool given by the starter pack.")] ItemDefinition starterTool;
        [SerializeField, Tooltip("Store product IDs are this prefix + no_ads / starter_pack / coins_small / coins_big.")]
        string productIdPrefix = "com.duckwash.";

        PurchasingController controller;
        string storeName;
        Product? buying; // stores handle one purchase at a time

        /// <summary>Fires whenever ownership, prices or the in-progress state change.</summary>
        public event Action Changed;

        /// <summary>Text for the player after a purchase attempt ("Satın alındı!", "Satın alma iptal edildi" …).</summary>
        public event Action<string> Message;

        /// <summary>True once the real store has returned products; false means test purchases.</summary>
        public bool IsLive => storeName != null && controller.GetProducts(storeName).Count > 0;

        public static string Id(Product product) => product switch
        {
            Product.NoAds => "no_ads",
            Product.StarterPack => "starter_pack",
            Product.CoinsSmall => "coins_small",
            _ => "coins_big",
        };

        public static bool IsOneTime(Product product) => product == Product.NoAds || product == Product.StarterPack;

        public bool IsOwned(Product product) => IsOneTime(product) && PlayerPrefs.GetInt(KeyPrefix + Id(product), 0) == 1;

        public bool IsBuying(Product product) => buying == product;

        /// <summary>True while any purchase is waiting for the store; no other purchase can start then.</summary>
        public bool IsBusy => buying != null;

        /// <summary>The store's localized price ("₺79,99"), or null until products are fetched.</summary>
        public string PriceOf(Product product)
        {
            IapProduct p = StoreProduct(product);
            return p != null && p.availableToPurchase ? p.metadata.localizedPriceString : null;
        }

        string StoreId(Product product) => productIdPrefix + Id(product);

        void Awake()
        {
            if (station == null) station = FindAnyObjectByType<WashStation>();
            if (machines == null) machines = FindAnyObjectByType<MachineUpgrades>();
            if (collection == null) collection = FindAnyObjectByType<CollectionManager>();
            ads.NoAds = IsOwned(Product.NoAds);
            Connect();
        }

        /// <summary>Coins granted by a coin pack: scales with current factory + showcase hourly income (with GDD floors).</summary>
        public int CoinsFor(Product product)
        {
            if (product != Product.CoinsSmall && product != Product.CoinsBig) return 0;
            double perHour = 0;
            if (collection != null) perHour += collection.IncomePerMinute * 60.0;
            if (machines != null && machines.WasherUnlocked && station != null)
            {
                FactoryState st = machines.State(0, 0, station.RewardFor(null));
                FactoryResult sim = FactoryMath.Simulate(st, 3600);
                perHour += sim.coins;
            }
            if (product == Product.CoinsSmall)
            {
                int scaled = RoundNice(perHour * 2.0, 500);
                return Mathf.Max(5000, scaled);
            }
            else
            {
                int scaled = RoundNice(perHour * 12.0, 1000);
                return Mathf.Max(25000, scaled);
            }
        }

        static int RoundNice(double value, int step)
        {
            if (value <= 0) return 0;
            double clamped = Math.Min(value, int.MaxValue - step);
            return (int)(Math.Round(clamped / step) * step);
        }

        async void Connect()
        {
            try
            {
                string store = UnityIAPServices.GetDefaultStore();
                controller = new PurchasingController(store);
                controller.OnStoreConnected += name =>
                {
                    controller.FetchProducts(Definitions(), name);
                };
                controller.OnStoreDisconnected += (name, failure) => Debug.LogWarning($"[IAP] {name} disconnected: {failure.Message}");
                controller.OnProductsFetched += (name, products) =>
                {
                    storeName = name;
                    controller.FetchPurchases(name);
                    Changed?.Invoke();
                };
                controller.OnProductsFetchFailed += (name, failure) => Debug.LogWarning($"[IAP] Product fetch failed: {failure.FailureReason}");
                controller.OnPurchasePending += (name, order) => OnPending(order);
                controller.OnPurchaseConfirmed += (name, order) =>
                {
                    if (order is FailedOrder failed) Debug.LogWarning($"[IAP] Confirm failed: {failed.FailureReason} {failed.Details}");
                };
                controller.OnPurchaseFailed += (name, failed) => Finish(failed.FailureReason == PurchaseFailureReason.UserCancelled
                    ? "Satın alma iptal edildi"
                    : "Satın alma başarısız oldu");
                controller.OnPurchaseDeferred += (name, deferred) => Finish("Satın alma onay bekliyor");
                controller.OnPurchasesFetched += (name, orders) =>
                {
                    // Re-apply one-time products bought on another install (non-consumables come back here).
                    // Grant skips anything this save already owns, so this only pays out on a fresh save.
                    foreach (ConfirmedOrder order in orders.ConfirmedOrders)
                        if (ProductOf(order) is Product p && IsOneTime(p)) Grant(p);
                };
                controller.OnPurchasesFetchFailed += (name, failure) => Debug.LogWarning($"[IAP] Purchases fetch failed: {failure.Message}");
                await controller.Connect();
            }
            catch (Exception e)
            {
                controller = null;
                Debug.LogWarning($"[IAP] Store unavailable: {e.Message}");
            }
        }

        List<ProductDefinition> Definitions() => ((Product[])Enum.GetValues(typeof(Product)))
            .Select(p => new ProductDefinition(StoreId(p), IsOneTime(p) ? ProductType.NonConsumable : ProductType.Consumable))
            .ToList();

        IapProduct StoreProduct(Product product) => storeName == null ? null : controller.GetProductById(StoreId(product), storeName);

        Product? ProductOf(Order order)
        {
            string id = order?.CartOrdered?.Items().FirstOrDefault()?.Product?.definition?.id;
            foreach (Product p in Enum.GetValues(typeof(Product)))
                if (StoreId(p) == id) return p;
            return null;
        }

        /// <summary>Starts a purchase. Returns false when it cannot start (already owned or another purchase is running).</summary>
        public bool Purchase(Product product)
        {
            if (IsOwned(product) || IsBusy) return false;

            IapProduct storeProduct = StoreProduct(product);
            if (storeProduct == null || !storeProduct.availableToPurchase)
            {
                if (!Application.isEditor)
                {
                    Message?.Invoke("Mağazaya bağlanılamadı");
                    return false;
                }
                Debug.Log($"[TEST] Store purchase: {Id(product)} (editor, store not connected).");
                Grant(product);
                Message?.Invoke("Satın alındı! (test)");
                return true;
            }

            buying = product;
            Changed?.Invoke();
            controller.PurchaseProduct(storeProduct);
            return true;
        }

        /// <summary>Asks the store to re-send one-time purchases (required on iOS).</summary>
        public void Restore()
        {
            if (storeName == null)
            {
                Message?.Invoke("Mağazaya bağlanılamadı");
                return;
            }
            controller.RestoreTransactions((name, success, error) =>
                Message?.Invoke(success ? "Satın alımlar geri yüklendi" : "Geri yükleme başarısız oldu"));
        }

        void OnPending(PendingOrder order)
        {
            Product? product = ProductOf(order);
            string tx = order.Info?.TransactionID;
            bool alreadyPaid = !string.IsNullOrEmpty(tx) && Ledger().Contains(tx);
            if (product is Product p && !alreadyPaid)
            {
                Grant(p);
                if (!string.IsNullOrEmpty(tx)) Remember(tx);
            }
            PlayerPrefs.Save();
            controller.ConfirmPurchase(order);
            if (product is Product) Finish("Satın alındı!");
        }

        void Finish(string message)
        {
            buying = null;
            Message?.Invoke(message);
            Changed?.Invoke();
        }

        void Grant(Product product)
        {
            if (IsOwned(product)) return;
            switch (product)
            {
                case Product.StarterPack:
                    wallet.Add(2000);
                    if (starterTool != null) items.Grant(starterTool);
                    break;
                case Product.CoinsSmall: wallet.Add(CoinsFor(Product.CoinsSmall)); break;
                case Product.CoinsBig: wallet.Add(CoinsFor(Product.CoinsBig)); break;
            }
            if (IsOneTime(product)) SetOwned(product);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        void SetOwned(Product product)
        {
            if (IsOwned(product)) return;
            PlayerPrefs.SetInt(KeyPrefix + Id(product), 1);
            if (product == Product.NoAds) ads.NoAds = true;
            Changed?.Invoke();
        }

        static List<string> Ledger()
        {
            string raw = PlayerPrefs.GetString(LedgerKey, "");
            return raw.Length == 0 ? new List<string>() : raw.Split('|').ToList();
        }

        static void Remember(string tx)
        {
            List<string> ledger = Ledger();
            ledger.Add(tx);
            if (ledger.Count > LedgerSize) ledger.RemoveRange(0, ledger.Count - LedgerSize);
            PlayerPrefs.SetString(LedgerKey, string.Join("|", ledger));
        }
    }
}
