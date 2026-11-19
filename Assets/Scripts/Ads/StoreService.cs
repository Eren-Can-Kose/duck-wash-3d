using System;
using DuckWash.Economy;
using DuckWash.Items;
using UnityEngine;

namespace DuckWash.Ads
{
    /// <summary>
    /// Stand-in for in-app purchases (no store SDK yet): every purchase succeeds at once and is logged as a test.
    /// Replace Purchase's body with the store SDK call once one is approved; products and rewards stay here.
    /// One-time products are remembered in PlayerPrefs (iap.&lt;id&gt;); "Reklamsız" turns interstitials off.
    /// </summary>
    public class StoreService : MonoBehaviour
    {
        public enum Product { NoAds, StarterPack, CoinsSmall, CoinsBig }

        const string KeyPrefix = "iap.";

        [SerializeField] Wallet wallet;
        [SerializeField] ItemManager items;
        [SerializeField] AdService ads;
        [SerializeField, Tooltip("Tool given by the starter pack.")] ItemDefinition starterTool;

        public event Action Changed;

        public static string Id(Product product) => product switch
        {
            Product.NoAds => "no_ads",
            Product.StarterPack => "starter_pack",
            Product.CoinsSmall => "coins_small",
            _ => "coins_big",
        };

        public static bool IsOneTime(Product product) => product == Product.NoAds || product == Product.StarterPack;

        public bool IsOwned(Product product) => IsOneTime(product) && PlayerPrefs.GetInt(KeyPrefix + Id(product), 0) == 1;

        void Awake() => ads.NoAds = IsOwned(Product.NoAds);

        public bool Purchase(Product product)
        {
            if (IsOwned(product)) return false;
            Debug.Log($"[TEST] Store purchase: {Id(product)} (no real payment — store SDK not installed).");

            switch (product)
            {
                case Product.NoAds: ads.NoAds = true; break;
                case Product.StarterPack:
                    wallet.Add(2000);
                    if (starterTool != null) items.Grant(starterTool);
                    break;
                case Product.CoinsSmall: wallet.Add(5000); break;
                case Product.CoinsBig: wallet.Add(25000); break;
            }
            if (IsOneTime(product)) PlayerPrefs.SetInt(KeyPrefix + Id(product), 1);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return true;
        }
    }
}
