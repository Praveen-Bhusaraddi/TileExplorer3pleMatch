using System;
using System.Collections.Generic;
using UnityEngine;

namespace TileExplorer.Monetization
{
    public enum StoreProductKind
    {
        CoinPack = 0,
        BoosterBundle = 1,
        RemoveAdsLifetime = 2,
        SubscriptionMonthly = 3,
        SubscriptionYearly = 4
    }

    [Serializable]
    public sealed class StoreProductDefinition
    {
        public string productId;
        public string title;
        public string description;
        public string fallbackDisplayPrice;
        public StoreProductKind kind;
        public int coinGrant;
        public int hintsGrant;
        public int undosGrant;
        public int shufflesGrant;
        public int hammersGrant;

        public bool IsSubscription =>
            kind == StoreProductKind.SubscriptionMonthly || kind == StoreProductKind.SubscriptionYearly;
    }

    /// <summary>
    /// Store catalog defining Section 8.2/8.3 products.
    /// Fallback prices are UI placeholders only until native store pricing loads from Google Play / App Store.
    /// Authoritative grants & entitlements are enforced exclusively by the Supabase backend.
    /// </summary>
    [CreateAssetMenu(fileName = "StoreCatalog", menuName = "TileExplorer/Monetization/Store Product Catalog")]
    public sealed class StoreProductCatalogSO : ScriptableObject
    {
        public const string Coins500Id = "coins_500";
        public const string Coins1500Id = "coins_1500";
        public const string Coins4000Id = "coins_4000";
        public const string Coins10000Id = "coins_10000";
        public const string BoosterPackId = "booster_pack";
        public const string AdFreeLifetimeId = "ad_free_lifetime";
        public const string PremiumMonthlyId = "tile_explorer_premium_monthly";
        public const string PremiumYearlyId = "tile_explorer_premium_yearly";

        [SerializeField]
        private List<StoreProductDefinition> products = new List<StoreProductDefinition>();

        public IReadOnlyList<StoreProductDefinition> Products
        {
            get
            {
                if (products == null || products.Count == 0)
                {
                    PopulateDefaultProducts();
                }

                return products;
            }
        }

        public bool TryGetProduct(string productId, out StoreProductDefinition product)
        {
            IReadOnlyList<StoreProductDefinition> list = Products;
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].productId, productId, StringComparison.Ordinal))
                {
                    product = list[i];
                    return true;
                }
            }

            product = null;
            return false;
        }

        public void PopulateDefaultProducts()
        {
            products = new List<StoreProductDefinition>
            {
                new StoreProductDefinition
                {
                    productId = Coins500Id,
                    title = "500 Coins",
                    description = "Handy pouch of 500 coins",
                    fallbackDisplayPrice = "INR 29",
                    kind = StoreProductKind.CoinPack,
                    coinGrant = 500
                },
                new StoreProductDefinition
                {
                    productId = Coins1500Id,
                    title = "1,500 Coins",
                    description = "Explorer satchel of 1,500 coins",
                    fallbackDisplayPrice = "INR 79",
                    kind = StoreProductKind.CoinPack,
                    coinGrant = 1500
                },
                new StoreProductDefinition
                {
                    productId = Coins4000Id,
                    title = "4,000 Coins",
                    description = "Royal chest of 4,000 coins",
                    fallbackDisplayPrice = "INR 149",
                    kind = StoreProductKind.CoinPack,
                    coinGrant = 4000
                },
                new StoreProductDefinition
                {
                    productId = Coins10000Id,
                    title = "10,000 Coins",
                    description = "Grand vault of 10,000 coins",
                    fallbackDisplayPrice = "INR 299",
                    kind = StoreProductKind.CoinPack,
                    coinGrant = 10000
                },
                new StoreProductDefinition
                {
                    productId = BoosterPackId,
                    title = "Booster Bundle",
                    description = "5 Hints, 5 Undos, 3 Shuffles, 2 Hammers + 250 Coins",
                    fallbackDisplayPrice = "INR 49",
                    kind = StoreProductKind.BoosterBundle,
                    coinGrant = 250,
                    hintsGrant = 5,
                    undosGrant = 5,
                    shufflesGrant = 3,
                    hammersGrant = 2
                },
                new StoreProductDefinition
                {
                    productId = AdFreeLifetimeId,
                    title = "Remove Forced Ads",
                    description = "Permanent removal of forced interstitial & banner ads (optional rewarded ads stay available)",
                    fallbackDisplayPrice = "INR 149",
                    kind = StoreProductKind.RemoveAdsLifetime
                },
                new StoreProductDefinition
                {
                    productId = PremiumMonthlyId,
                    title = "Tile Explorer Plus (Monthly)",
                    description = "No forced ads, monthly subscriber bonus coins, store-managed auto-renewal",
                    fallbackDisplayPrice = "INR 59/mo",
                    kind = StoreProductKind.SubscriptionMonthly,
                    coinGrant = 200
                },
                new StoreProductDefinition
                {
                    productId = PremiumYearlyId,
                    title = "Tile Explorer Plus (Annual)",
                    description = "No forced ads, annual subscriber bonus coins, best value auto-renewal",
                    fallbackDisplayPrice = "INR 399/yr",
                    kind = StoreProductKind.SubscriptionYearly,
                    coinGrant = 500
                }
            };
        }
    }
}
