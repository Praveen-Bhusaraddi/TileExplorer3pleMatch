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
                    fallbackDisplayPrice = "₹199.00",
                    kind = StoreProductKind.CoinPack,
                    coinGrant = 1500
                },
                new StoreProductDefinition
                {
                    productId = Coins4000Id,
                    title = "4,000 Coins",
                    description = "Royal chest of 4,000 coins",
                    fallbackDisplayPrice = "₹399.00",
                    kind = StoreProductKind.CoinPack,
                    coinGrant = 4000
                },
                new StoreProductDefinition
                {
                    productId = Coins10000Id,
                    title = "10,000 Coins",
                    description = "Grand vault of 10,000 coins",
                    fallbackDisplayPrice = "₹799.00",
                    kind = StoreProductKind.CoinPack,
                    coinGrant = 10000
                },
                new StoreProductDefinition
                {
                    productId = BoosterPackId,
                    title = "Super Bundle",
                    description = "1,200 Coins, 3 Undos, 3 Wands, 3 Shuffles",
                    fallbackDisplayPrice = "₹239.00",
                    kind = StoreProductKind.BoosterBundle,
                    coinGrant = 1200,
                    hintsGrant = 3,
                    undosGrant = 3,
                    shufflesGrant = 3,
                    hammersGrant = 0
                },
                new StoreProductDefinition
                {
                    productId = AdFreeLifetimeId,
                    title = "Remove ADS",
                    description = "Permanent removal of forced interstitial & banner ads + 300 Coins",
                    fallbackDisplayPrice = "₹239.00",
                    kind = StoreProductKind.RemoveAdsLifetime,
                    coinGrant = 300
                },
                new StoreProductDefinition
                {
                    productId = PremiumMonthlyId,
                    title = "Mega Bundle",
                    description = "3,000 Coins, 6 Undos, 6 Wands, 6 Shuffles",
                    fallbackDisplayPrice = "₹479.00",
                    kind = StoreProductKind.SubscriptionMonthly,
                    coinGrant = 3000,
                    hintsGrant = 6,
                    undosGrant = 6,
                    shufflesGrant = 6,
                    hammersGrant = 0
                },
                new StoreProductDefinition
                {
                    productId = PremiumYearlyId,
                    title = "Brilliance Bundle",
                    description = "6,800 Coins, 12 Undos, 12 Wands, 12 Shuffles",
                    fallbackDisplayPrice = "₹959.00",
                    kind = StoreProductKind.SubscriptionYearly,
                    coinGrant = 6800,
                    hintsGrant = 12,
                    undosGrant = 12,
                    shufflesGrant = 12,
                    hammersGrant = 0
                }
            };
        }
    }
}
