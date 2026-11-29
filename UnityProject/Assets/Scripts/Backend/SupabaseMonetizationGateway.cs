using System;
using System.Threading.Tasks;
using TileExplorer.Persistence;
using UnityEngine;

namespace TileExplorer.Backend
{
    public readonly struct ServerPurchaseVerificationResult
    {
        public bool NetworkSucceeded { get; }
        public bool Verified { get; }
        public bool Duplicate { get; }
        public bool VerificationNotConfigured { get; }
        public string Status { get; }
        public string ErrorMessage { get; }
        public int Coins { get; }
        public int Hints { get; }
        public int Undos { get; }
        public int Shuffles { get; }
        public int Hammers { get; }
        public bool RemoveAdsLifetime { get; }
        public bool PremiumPlus { get; }
        public string PremiumValidUntilUtc { get; }

        public ServerPurchaseVerificationResult(
            bool networkSucceeded,
            bool verified,
            bool duplicate,
            bool verificationNotConfigured,
            string status,
            string errorMessage,
            int coins = -1,
            int hints = -1,
            int undos = -1,
            int shuffles = -1,
            int hammers = -1,
            bool removeAdsLifetime = false,
            bool premiumPlus = false,
            string premiumValidUntilUtc = "")
        {
            NetworkSucceeded = networkSucceeded;
            Verified = verified;
            Duplicate = duplicate;
            VerificationNotConfigured = verificationNotConfigured;
            Status = status ?? string.Empty;
            ErrorMessage = errorMessage ?? string.Empty;
            Coins = coins;
            Hints = hints;
            Undos = undos;
            Shuffles = shuffles;
            Hammers = hammers;
            RemoveAdsLifetime = removeAdsLifetime;
            PremiumPlus = premiumPlus;
            PremiumValidUntilUtc = premiumValidUntilUtc ?? string.Empty;
        }
    }

    public interface IMonetizationBackendGateway
    {
        Task<ServerPurchaseVerificationResult> VerifyPurchaseAsync(
            string store,
            string productId,
            string storeTransactionId,
            string purchaseToken,
            bool isSandboxReceipt);

        Task<bool> RefreshEntitlementsAsync();
    }

    [Serializable]
    internal sealed class VerifyPurchaseRequestPayload
    {
        public string store;
        public string productId;
        public string storeTransactionId;
        public string purchaseToken;
        public bool isSandboxReceipt;
    }

    [Serializable]
    internal sealed class VerifyPurchaseResponsePayload
    {
        public bool verified;
        public bool duplicate;
        public string status;
        public string productId;
        public string error;
        public string message;
        public int coins = -1;
        public int hints = -1;
        public int undos = -1;
        public int shuffles = -1;
        public int hammers = -1;
        public bool removeAds;
        public bool removeAdsLifetime;
        public bool premiumPlus;
        public string premiumValidUntil;
        public bool dailyClaimedToday;
        public int nextRewardDay;
    }

    /// <summary>
    /// Calls Supabase server-side monetization endpoints (verify-purchase, entitlements)
    /// ensuring the Unity client never trusts local purchase booleans without server verification.
    /// </summary>
    public sealed class SupabaseMonetizationGateway : IMonetizationBackendGateway
    {
        private readonly SupabaseBackendClient client;
        private readonly ISupabaseAuthService authService;
        private readonly ILocalSaveService localSave;

        public SupabaseMonetizationGateway(
            SupabaseConfigSO config,
            ISupabaseAuthService authService,
            ILocalSaveService localSave,
            IHttpTransport transport = null)
        {
            client = new SupabaseBackendClient(config, transport);
            this.authService = authService;
            this.localSave = localSave;
        }

        public async Task<ServerPurchaseVerificationResult> VerifyPurchaseAsync(
            string store,
            string productId,
            string storeTransactionId,
            string purchaseToken,
            bool isSandboxReceipt)
        {
            if (!client.IsConfigured)
            {
                return new ServerPurchaseVerificationResult(
                    false, false, false, false, "offline",
                    "Cloud config missing. Purchase verification requires internet connection.");
            }

            if (authService == null || !authService.IsSignedIn || !await authService.RefreshSessionIfNeededAsync())
            {
                return new ServerPurchaseVerificationResult(
                    false, false, false, false, "unauthenticated",
                    "Sign in (Guest or Email) in Profile before verifying store purchases.");
            }

            string payload = JsonUtility.ToJson(new VerifyPurchaseRequestPayload
            {
                store = store,
                productId = productId,
                storeTransactionId = storeTransactionId,
                purchaseToken = purchaseToken,
                isSandboxReceipt = isSandboxReceipt
            });

            HttpResponseData response = await client.SendAsync(
                "POST",
                "/functions/v1/verify-purchase",
                payload,
                bearerJwt: authService.CurrentSession.accessToken);

            VerifyPurchaseResponsePayload parsed = TryParseVerifyResponse(response.Body);
            bool notConfigured = response.StatusCode == 503 ||
                                 response.StatusCode == 501 ||
                                 string.Equals(parsed?.error, "store_verification_not_configured", StringComparison.Ordinal);

            if (!response.IsSuccess || parsed == null)
            {
                string errorMsg = !string.IsNullOrWhiteSpace(parsed?.message)
                    ? parsed.message
                    : SupabaseBackendClient.ExtractErrorMessage(response, "Server receipt verification failed.");

                return new ServerPurchaseVerificationResult(
                    !response.IsNetworkError,
                    false,
                    false,
                    notConfigured,
                    parsed?.status ?? "failed",
                    errorMsg);
            }

            if (parsed.verified && localSave != null)
            {
                localSave.ApplyAuthoritativeMonetizationState(
                    parsed.coins,
                    parsed.hints,
                    parsed.undos,
                    parsed.shuffles,
                    parsed.hammers,
                    applyServerInventory: localSave.PendingOperationCount == 0,
                    removeAdsLifetime: parsed.removeAdsLifetime,
                    premiumPlus: parsed.premiumPlus,
                    premiumValidUntilUtc: parsed.premiumValidUntil,
                    dailyClaimedToday: parsed.dailyClaimedToday,
                    nextDailyDay: parsed.nextRewardDay,
                    utcNow: DateTime.UtcNow);
            }

            return new ServerPurchaseVerificationResult(
                true,
                parsed.verified,
                parsed.duplicate,
                false,
                parsed.status,
                parsed.verified ? string.Empty : (parsed.message ?? parsed.error ?? "Verification declined."),
                parsed.coins,
                parsed.hints,
                parsed.undos,
                parsed.shuffles,
                parsed.hammers,
                parsed.removeAdsLifetime,
                parsed.premiumPlus,
                parsed.premiumValidUntil);
        }

        public async Task<bool> RefreshEntitlementsAsync()
        {
            if (!client.IsConfigured || authService == null || !authService.IsSignedIn)
            {
                return false;
            }

            if (!await authService.RefreshSessionIfNeededAsync() || !authService.IsSignedIn)
            {
                return false;
            }

            HttpResponseData response = await client.SendAsync(
                "POST",
                "/functions/v1/entitlements",
                "{}",
                bearerJwt: authService.CurrentSession.accessToken);

            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Body))
            {
                return false;
            }

            VerifyPurchaseResponsePayload parsed = TryParseVerifyResponse(response.Body);
            if (parsed == null || localSave == null)
            {
                return false;
            }

            localSave.ApplyAuthoritativeMonetizationState(
                parsed.coins,
                parsed.hints,
                parsed.undos,
                parsed.shuffles,
                parsed.hammers,
                applyServerInventory: localSave.PendingOperationCount == 0,
                removeAdsLifetime: parsed.removeAdsLifetime,
                premiumPlus: parsed.premiumPlus,
                premiumValidUntilUtc: parsed.premiumValidUntil,
                dailyClaimedToday: parsed.dailyClaimedToday,
                nextDailyDay: parsed.nextRewardDay,
                utcNow: DateTime.UtcNow);

            return true;
        }

        private static VerifyPurchaseResponsePayload TryParseVerifyResponse(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                return null;
            }

            try
            {
                return JsonUtility.FromJson<VerifyPurchaseResponsePayload>(body);
            }
            catch
            {
                return null;
            }
        }
    }
}
