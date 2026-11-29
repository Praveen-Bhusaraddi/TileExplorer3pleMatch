using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TileExplorer.Backend;
using TileExplorer.Core;
using TileExplorer.Persistence;
using UnityEngine;

namespace TileExplorer.Monetization
{
    public enum StoreAdapterResultStatus
    {
        Succeeded = 0,
        Cancelled = 1,
        Pending = 2,
        Failed = 3,
        StoreUnavailable = 4
    }

    public readonly struct StoreCheckoutReceipt
    {
        public StoreAdapterResultStatus Status { get; }
        public string StoreName { get; }
        public string ProductId { get; }
        public string StoreTransactionId { get; }
        public string PurchaseToken { get; }
        public bool IsSandboxReceipt { get; }
        public string ErrorMessage { get; }

        public StoreCheckoutReceipt(
            StoreAdapterResultStatus status,
            string storeName,
            string productId,
            string storeTransactionId,
            string purchaseToken,
            bool isSandboxReceipt,
            string errorMessage)
        {
            Status = status;
            StoreName = storeName ?? "google_play";
            ProductId = productId ?? string.Empty;
            StoreTransactionId = storeTransactionId ?? string.Empty;
            PurchaseToken = purchaseToken ?? string.Empty;
            IsSandboxReceipt = isSandboxReceipt;
            ErrorMessage = errorMessage ?? string.Empty;
        }
    }

    public interface IStoreClientAdapter
    {
        bool IsStoreAvailable { get; }
        string StoreName { get; }
        Task<StoreCheckoutReceipt> PurchaseAsync(string productId);
        Task<IReadOnlyList<StoreCheckoutReceipt>> RestoreTransactionsAsync();
    }

    /// <summary>
    /// Development/Editor sandbox store billing adapter generating sandbox_* receipts that STILL
    /// require server verification before granting coins or entitlements.
    /// Production store builds must wire Unity IAP (#if UNITY_PURCHASING) with Google Play / StoreKit 2.
    /// </summary>
    public sealed class SandboxStoreClientAdapter : IStoreClientAdapter
    {
        private readonly List<StoreCheckoutReceipt> ownedNonConsumablesAndSubs = new List<StoreCheckoutReceipt>();

        public bool IsStoreAvailable { get; set; } = true;
        public string StoreName => Application.platform == RuntimePlatform.IPhonePlayer ? "apple_app_store" : "google_play";

        public Task<StoreCheckoutReceipt> PurchaseAsync(string productId)
        {
            if (!IsStoreAvailable)
            {
                return Task.FromResult(new StoreCheckoutReceipt(
                    StoreAdapterResultStatus.StoreUnavailable, StoreName, productId, string.Empty, string.Empty, true,
                    "Native store billing is not connected."));
            }

            string txId = $"sandbox_{productId}_{Guid.NewGuid():N}".Substring(0, 36);
            var receipt = new StoreCheckoutReceipt(
                StoreAdapterResultStatus.Succeeded,
                StoreName,
                productId,
                txId,
                $"sandbox_token_{txId}",
                isSandboxReceipt: true,
                errorMessage: string.Empty);

            if (string.Equals(productId, StoreProductCatalogSO.AdFreeLifetimeId, StringComparison.Ordinal) ||
                productId.StartsWith("tile_explorer_premium_", StringComparison.Ordinal))
            {
                ownedNonConsumablesAndSubs.Add(receipt);
            }

            return Task.FromResult(receipt);
        }

        public Task<IReadOnlyList<StoreCheckoutReceipt>> RestoreTransactionsAsync()
        {
            return Task.FromResult<IReadOnlyList<StoreCheckoutReceipt>>(ownedNonConsumablesAndSubs.ToArray());
        }
    }

    public enum StorePurchaseOutcomeState
    {
        Verified = 0,
        DuplicateAlreadyGranted = 1,
        Cancelled = 2,
        Pending = 3,
        VerificationUnavailable = 4,
        Failed = 5,
        Restored = 6
    }

    public readonly struct StorePurchaseOutcome
    {
        public StorePurchaseOutcomeState State { get; }
        public string ProductId { get; }
        public string Message { get; }

        public StorePurchaseOutcome(StorePurchaseOutcomeState state, string productId, string message)
        {
            State = state;
            ProductId = productId ?? string.Empty;
            Message = message ?? string.Empty;
        }
    }

    public interface IStorePurchaseService
    {
        StoreProductCatalogSO Catalog { get; }
        bool IsStoreAvailable { get; }
        bool IsRemoveAdsActive { get; }
        bool IsPremiumPlusActive { get; }
        string LastStatusMessage { get; }

        void SetStoreAdapter(IStoreClientAdapter adapter);
        Task<StorePurchaseOutcome> PurchaseProductAsync(string productId);
        Task<StorePurchaseOutcome> RestorePurchasesAsync();
        Task<bool> RefreshEntitlementsAsync();
    }

    /// <summary>
    /// Enforces secure purchase fulfillment: store checkout never unlocks items client-side;
    /// every receipt must pass IMonetizationBackendGateway server verification before entitlements update.
    /// </summary>
    public sealed class StorePurchaseService : IStorePurchaseService
    {
        private readonly ILocalSaveService saveService;
        private readonly IMonetizationBackendGateway backendGateway;
        private readonly IAnalyticsService analytics;
        private IStoreClientAdapter storeAdapter;

        public StoreProductCatalogSO Catalog { get; }
        public bool IsStoreAvailable => storeAdapter != null && storeAdapter.IsStoreAvailable;
        public bool IsRemoveAdsActive => saveService.IsAdFreeEffective(DateTime.UtcNow);
        public bool IsPremiumPlusActive => saveService.IsPremiumActive(DateTime.UtcNow);
        public string LastStatusMessage { get; private set; } = string.Empty;

        public StorePurchaseService(
            ILocalSaveService saveService,
            StoreProductCatalogSO catalog,
            IMonetizationBackendGateway backendGateway,
            IStoreClientAdapter storeAdapter = null,
            IAnalyticsService analytics = null)
        {
            this.saveService = saveService ?? throw new ArgumentNullException(nameof(saveService));
            Catalog = catalog;
            this.backendGateway = backendGateway;
            this.storeAdapter = storeAdapter ?? new SandboxStoreClientAdapter();
            this.analytics = analytics ?? RuntimeServices.Analytics;
        }

        public void SetStoreAdapter(IStoreClientAdapter adapter)
        {
            storeAdapter = adapter ?? throw new ArgumentNullException(nameof(adapter));
        }

        public async Task<StorePurchaseOutcome> PurchaseProductAsync(string productId)
        {
            if (Catalog != null && !Catalog.TryGetProduct(productId, out StoreProductDefinition productDef))
            {
                LastStatusMessage = $"Unknown product: {productId}";
                return new StorePurchaseOutcome(StorePurchaseOutcomeState.Failed, productId, LastStatusMessage);
            }

            if (storeAdapter == null || !storeAdapter.IsStoreAvailable)
            {
                LastStatusMessage = "Store billing unavailable on this device.";
                return new StorePurchaseOutcome(StorePurchaseOutcomeState.Failed, productId, LastStatusMessage);
            }

            analytics?.TrackEvent(AnalyticsEventNames.PurchaseStarted, new Dictionary<string, string>
            {
                { "product_id", productId },
                { "store", storeAdapter.StoreName }
            });

            StoreCheckoutReceipt receipt = await storeAdapter.PurchaseAsync(productId);
            switch (receipt.Status)
            {
                case StoreAdapterResultStatus.Cancelled:
                    LastStatusMessage = "Purchase cancelled.";
                    return new StorePurchaseOutcome(StorePurchaseOutcomeState.Cancelled, productId, LastStatusMessage);

                case StoreAdapterResultStatus.Pending:
                    LastStatusMessage = "Purchase pending store settlement. Items will unlock after verification.";
                    return new StorePurchaseOutcome(StorePurchaseOutcomeState.Pending, productId, LastStatusMessage);

                case StoreAdapterResultStatus.Failed:
                case StoreAdapterResultStatus.StoreUnavailable:
                    LastStatusMessage = string.IsNullOrWhiteSpace(receipt.ErrorMessage) ? "Purchase failed." : receipt.ErrorMessage;
                    return new StorePurchaseOutcome(StorePurchaseOutcomeState.Failed, productId, LastStatusMessage);
            }

            if (backendGateway == null)
            {
                LastStatusMessage = "Server purchase verification service unavailable.";
                return new StorePurchaseOutcome(StorePurchaseOutcomeState.VerificationUnavailable, productId, LastStatusMessage);
            }

            ServerPurchaseVerificationResult verification = await backendGateway.VerifyPurchaseAsync(
                receipt.StoreName,
                productId,
                receipt.StoreTransactionId,
                receipt.PurchaseToken,
                receipt.IsSandboxReceipt);

            if (!verification.Verified)
            {
                StorePurchaseOutcomeState failState = verification.VerificationNotConfigured || !verification.NetworkSucceeded
                    ? StorePurchaseOutcomeState.VerificationUnavailable
                    : StorePurchaseOutcomeState.Failed;

                LastStatusMessage = verification.ErrorMessage;
                return new StorePurchaseOutcome(failState, productId, LastStatusMessage);
            }

            if (verification.Duplicate)
            {
                LastStatusMessage = $"Transaction already verified for {productId}.";
                return new StorePurchaseOutcome(StorePurchaseOutcomeState.DuplicateAlreadyGranted, productId, LastStatusMessage);
            }

            bool isSub = productId.StartsWith("tile_explorer_premium_", StringComparison.Ordinal);
            analytics?.TrackEvent(isSub ? AnalyticsEventNames.SubscriptionStarted : AnalyticsEventNames.PurchaseSuccess, new Dictionary<string, string>
            {
                { "product_id", productId },
                { "store", receipt.StoreName }
            });

            LastStatusMessage = $"Verified & unlocked: {productId}";
            return new StorePurchaseOutcome(StorePurchaseOutcomeState.Verified, productId, LastStatusMessage);
        }

        public async Task<StorePurchaseOutcome> RestorePurchasesAsync()
        {
            if (backendGateway == null)
            {
                LastStatusMessage = "Restore purchases requires internet & cloud verification.";
                return new StorePurchaseOutcome(StorePurchaseOutcomeState.VerificationUnavailable, string.Empty, LastStatusMessage);
            }

            int reVerified = 0;
            if (storeAdapter != null && storeAdapter.IsStoreAvailable)
            {
                IReadOnlyList<StoreCheckoutReceipt> owned = await storeAdapter.RestoreTransactionsAsync();
                for (int i = 0; i < owned.Count; i++)
                {
                    StoreCheckoutReceipt rec = owned[i];
                    ServerPurchaseVerificationResult res = await backendGateway.VerifyPurchaseAsync(
                        rec.StoreName,
                        rec.ProductId,
                        rec.StoreTransactionId,
                        rec.PurchaseToken,
                        rec.IsSandboxReceipt);

                    if (res.Verified)
                    {
                        reVerified++;
                    }
                }
            }

            bool refreshed = await backendGateway.RefreshEntitlementsAsync();
            if (!refreshed && reVerified == 0)
            {
                LastStatusMessage = "Unable to restore purchases right now. Sign in or reconnect and retry.";
                return new StorePurchaseOutcome(StorePurchaseOutcomeState.VerificationUnavailable, string.Empty, LastStatusMessage);
            }

            LastStatusMessage = IsRemoveAdsActive
                ? $"Entitlements restored ({(IsPremiumPlusActive ? "Tile Explorer Plus" : "Ad-Free")})."
                : "Restore completed: no active non-consumables or subscriptions found.";

            return new StorePurchaseOutcome(StorePurchaseOutcomeState.Restored, string.Empty, LastStatusMessage);
        }

        public Task<bool> RefreshEntitlementsAsync()
        {
            return backendGateway != null ? backendGateway.RefreshEntitlementsAsync() : Task.FromResult(false);
        }
    }
}
