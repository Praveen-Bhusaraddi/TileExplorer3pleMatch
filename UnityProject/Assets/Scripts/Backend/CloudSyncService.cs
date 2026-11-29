using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TileExplorer.Analytics;
using TileExplorer.Levels;
using TileExplorer.Persistence;
using UnityEngine;

namespace TileExplorer.Backend
{
    public readonly struct CloudSyncResult
    {
        public bool Success { get; }
        public bool RequiresAuth { get; }
        public int FlushedOperations { get; }
        public int SyncedAnalyticsCount { get; }
        public string StatusMessage { get; }

        public CloudSyncResult(
            bool success,
            bool requiresAuth,
            int flushedOperations,
            int syncedAnalyticsCount,
            string statusMessage)
        {
            Success = success;
            RequiresAuth = requiresAuth;
            FlushedOperations = flushedOperations;
            SyncedAnalyticsCount = syncedAnalyticsCount;
            StatusMessage = statusMessage ?? string.Empty;
        }
    }

    public interface ICloudSyncService
    {
        bool IsSyncing { get; }
        string LastSyncMessage { get; }

        Task<CloudSyncResult> SyncAllAsync();
        Task<bool> UpdateDisplayNameAsync(string displayName);
        Task<string> FetchProfileDisplayNameAsync();
    }

    [Serializable]
    internal sealed class EdgeSubmitLevelRequest
    {
        public int levelNumber;
        public int starsEarned;
        public int moveCount;
        public string idempotencyKey;
    }

    [Serializable]
    internal sealed class EdgeSpendCoinsRequest
    {
        public int amount;
        public string reason;
        public string idempotencyKey;
    }

    [Serializable]
    internal sealed class EdgeIdempotentRequest
    {
        public string idempotencyKey;
    }

    [Serializable]
    internal sealed class EdgeGrantRewardRequest
    {
        public string activity;
        public string idempotencyKey;
    }

    [Serializable]
    internal sealed class EdgeEconomyResponse
    {
        public int coins = -1;
        public bool duplicate;
        public bool success = true;
        public string error;
    }

    [Serializable]
    internal sealed class SyncProgressResponse
    {
        public int highestUnlockedLevel;
        public int totalStars;
        public int coins = -1;
        public LevelRecord[] records;
    }

    [Serializable]
    internal sealed class ProfileRowPayload
    {
        public string display_name;
    }

    [Serializable]
    internal sealed class MonetizationStatePayload
    {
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

    [Serializable]
    internal sealed class ProfileRowsWrapper
    {
        public ProfileRowPayload[] items;
    }

    /// <summary>
    /// Synchronizes local-first saves with Supabase Edge Functions and PostgREST monotonically:
    /// flushes queued idempotent economy operations FIFO, reconciles level progress without rollback,
    /// syncs profile display name, and ships buffered analytics batches.
    /// </summary>
    public sealed class CloudSyncService : ICloudSyncService
    {
        private readonly SupabaseBackendClient client;
        private readonly ISupabaseAuthService authService;
        private readonly ILocalSaveService localSave;
        private readonly AnalyticsBufferService analyticsBuffer;
        private Task<CloudSyncResult> activeSyncTask;

        public bool IsSyncing => activeSyncTask != null && !activeSyncTask.IsCompleted;
        public string LastSyncMessage { get; private set; } = "Not synced yet";

        public CloudSyncService(
            SupabaseConfigSO config,
            ISupabaseAuthService authService,
            ILocalSaveService localSaveService,
            AnalyticsBufferService analyticsBufferService = null,
            IHttpTransport transport = null)
        {
            client = new SupabaseBackendClient(config, transport);
            this.authService = authService;
            localSave = localSaveService;
            analyticsBuffer = analyticsBufferService;
        }

        public Task<CloudSyncResult> SyncAllAsync()
        {
            if (activeSyncTask != null && !activeSyncTask.IsCompleted)
            {
                return activeSyncTask;
            }

            activeSyncTask = ExecuteSyncAllAsync();
            return activeSyncTask;
        }

        public async Task<bool> UpdateDisplayNameAsync(string displayName)
        {
            string normalized = string.IsNullOrWhiteSpace(displayName) ? "Explorer" : displayName.Trim();
            localSave.SetDisplayName(normalized);

            if (!client.IsConfigured || authService == null || !authService.IsSignedIn)
            {
                return false;
            }

            if (!await authService.RefreshSessionIfNeededAsync() || !authService.IsSignedIn)
            {
                return false;
            }

            string body = JsonUtility.ToJson(new ProfileRowPayload { display_name = normalized });
            string path = $"/rest/v1/profiles?user_id=eq.{Uri.EscapeDataString(authService.CurrentSession.userId)}";
            HttpResponseData response = await client.SendAsync(
                "PATCH",
                path,
                body,
                bearerJwt: authService.CurrentSession.accessToken,
                preferHeader: "return=minimal");

            return response.IsSuccess;
        }

        public async Task<string> FetchProfileDisplayNameAsync()
        {
            if (!client.IsConfigured || authService == null || !authService.IsSignedIn)
            {
                return null;
            }

            if (!await authService.RefreshSessionIfNeededAsync() || !authService.IsSignedIn)
            {
                return null;
            }

            string path = $"/rest/v1/profiles?user_id=eq.{Uri.EscapeDataString(authService.CurrentSession.userId)}&select=display_name";
            HttpResponseData response = await client.SendAsync(
                "GET",
                path,
                bearerJwt: authService.CurrentSession.accessToken);

            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Body))
            {
                return null;
            }

            try
            {
                string trimmed = response.Body.Trim();
                if (trimmed.StartsWith("[", StringComparison.Ordinal))
                {
                    ProfileRowsWrapper wrapper = JsonUtility.FromJson<ProfileRowsWrapper>("{\"items\":" + trimmed + "}");
                    if (wrapper?.items != null && wrapper.items.Length > 0)
                    {
                        return wrapper.items[0].display_name;
                    }
                }
            }
            catch
            {
                // Ignore malformed profile JSON cleanly
            }

            return null;
        }

        private async Task<CloudSyncResult> ExecuteSyncAllAsync()
        {
            if (!client.IsConfigured)
            {
                LastSyncMessage = "Offline mode (cloud config missing)";
                return new CloudSyncResult(false, false, 0, 0, LastSyncMessage);
            }

            if (authService == null || !authService.IsSignedIn)
            {
                LastSyncMessage = "Not signed in (saved locally)";
                return new CloudSyncResult(false, true, 0, 0, LastSyncMessage);
            }

            bool sessionValid = await authService.RefreshSessionIfNeededAsync();
            if (!sessionValid || !authService.IsSignedIn)
            {
                LastSyncMessage = "Session unavailable (saved locally)";
                return new CloudSyncResult(false, !authService.IsSignedIn, 0, 0, LastSyncMessage);
            }

            string jwt = authService.CurrentSession.accessToken;
            (int flushedCount, bool queueAborted, bool authFailed, string queueError, int lastKnownServerCoins) =
                await FlushPendingOperationsAsync(jwt);

            if (authFailed)
            {
                LastSyncMessage = "Sign-in expired (saved locally)";
                return new CloudSyncResult(false, true, flushedCount, 0, LastSyncMessage);
            }

            if (queueAborted)
            {
                LastSyncMessage = queueError;
                return new CloudSyncResult(false, false, flushedCount, 0, LastSyncMessage);
            }

            // Reconcile progress monotonically with server
            string syncPayload = SupabaseBackendClient.BuildSyncProgressJson(
                localSave.HighestUnlockedLevel,
                localSave.Snapshot.completedLevels);

            HttpResponseData syncResponse = await client.SendAsync(
                "POST",
                "/functions/v1/sync-progress",
                syncPayload,
                bearerJwt: jwt);

            if (!syncResponse.IsSuccess)
            {
                LastSyncMessage = SupabaseBackendClient.ExtractErrorMessage(syncResponse, "Cloud progress sync failed.");
                bool needsReauth = syncResponse.StatusCode == 401;
                return new CloudSyncResult(false, needsReauth, flushedCount, 0, LastSyncMessage);
            }

            SyncProgressResponse parsedSync = ParseSyncProgress(syncResponse.Body);
            string remoteDisplayName = await FetchProfileDisplayNameAsync();
            string resolvedDisplayName = remoteDisplayName;

            if (!string.IsNullOrWhiteSpace(localSave.DisplayName) &&
                !string.Equals(localSave.DisplayName, "Explorer", StringComparison.Ordinal) &&
                string.Equals(remoteDisplayName, "Explorer", StringComparison.Ordinal))
            {
                await UpdateDisplayNameAsync(localSave.DisplayName);
                resolvedDisplayName = localSave.DisplayName;
            }

            if (parsedSync != null)
            {
                int serverCoins = parsedSync.coins >= 0 ? parsedSync.coins : lastKnownServerCoins;
                localSave.ReconcileFromCloud(
                    parsedSync.highestUnlockedLevel,
                    serverCoins,
                    authoritativeCoinsAvailable: serverCoins >= 0,
                    cloudRecords: parsedSync.records,
                    cloudDisplayName: resolvedDisplayName);
            }
            else if (lastKnownServerCoins >= 0 && localSave.PendingOperationCount == 0)
            {
                localSave.ApplyAuthoritativeCoins(lastKnownServerCoins);
            }

            await RefreshMonetizationStateBestEffortAsync(jwt);

            int syncedAnalytics = await FlushAnalyticsAsync(authService.CurrentSession.userId, jwt);
            LastSyncMessage = $"Synced ({flushedCount} ops, {syncedAnalytics} events)";
            return new CloudSyncResult(true, false, flushedCount, syncedAnalytics, LastSyncMessage);
        }

        private async Task RefreshMonetizationStateBestEffortAsync(string jwt)
        {
            HttpResponseData response = await client.SendAsync(
                "POST",
                "/functions/v1/entitlements",
                "{}",
                bearerJwt: jwt);

            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Body))
            {
                return;
            }

            try
            {
                MonetizationStatePayload state = JsonUtility.FromJson<MonetizationStatePayload>(response.Body);
                if (state != null)
                {
                    localSave.ApplyAuthoritativeMonetizationState(
                        state.coins,
                        state.hints,
                        state.undos,
                        state.shuffles,
                        state.hammers,
                        applyServerInventory: localSave.PendingOperationCount == 0,
                        removeAdsLifetime: state.removeAdsLifetime,
                        premiumPlus: state.premiumPlus,
                        premiumValidUntilUtc: state.premiumValidUntil,
                        dailyClaimedToday: state.dailyClaimedToday,
                        nextDailyDay: state.nextRewardDay,
                        utcNow: DateTime.UtcNow);
                }
            }
            catch
            {
                // Non-fatal if server monetization schema/function is not yet deployed
            }
        }

        private async Task<(int flushed, bool aborted, bool authFailed, string error, int serverCoins)> FlushPendingOperationsAsync(string jwt)
        {
            var snapshotQueue = new List<PendingSyncOperation>(localSave.Snapshot.pendingOperations);
            int flushed = 0;
            int latestServerCoins = -1;

            for (int i = 0; i < snapshotQueue.Count; i++)
            {
                PendingSyncOperation op = snapshotQueue[i];
                if (op == null || string.IsNullOrWhiteSpace(op.operationId))
                {
                    continue;
                }

                (string fnPath, string body) = BuildEdgeCallForOperation(op);
                if (fnPath == null)
                {
                    localSave.RemovePendingOperation(op.operationId);
                    continue;
                }

                HttpResponseData response = await client.SendAsync("POST", fnPath, body, bearerJwt: jwt);
                if (response.StatusCode == 401)
                {
                    return (flushed, true, true, "Session unauthorized.", latestServerCoins);
                }

                if (response.IsNetworkError || response.StatusCode >= 500 || response.StatusCode == 429)
                {
                    return (
                        flushed,
                        true,
                        false,
                        SupabaseBackendClient.ExtractErrorMessage(response, "Cloud temporarily unreachable (queued locally)."),
                        latestServerCoins);
                }

                EdgeEconomyResponse parsed = ParseEconomyResponse(response.Body);
                if (parsed != null && parsed.coins >= 0)
                {
                    latestServerCoins = parsed.coins;
                }

                if (response.IsSuccess)
                {
                    localSave.RemovePendingOperation(op.operationId);
                    flushed++;
                    continue;
                }

                // Non-retryable domain rejection (e.g. 409 insufficient_coins or 400 invalid argument):
                // drop invalid queued op so later operations and server balance reconciliation can proceed.
                if (response.StatusCode == 409 || response.StatusCode == 400)
                {
                    localSave.RemovePendingOperation(op.operationId);
                    continue;
                }

                return (
                    flushed,
                    true,
                    false,
                    SupabaseBackendClient.ExtractErrorMessage(response, "Cloud sync rejected operation."),
                    latestServerCoins);
            }

            return (flushed, false, false, string.Empty, latestServerCoins);
        }

        private async Task<int> FlushAnalyticsAsync(string userId, string jwt)
        {
            if (analyticsBuffer == null || analyticsBuffer.PendingEvents.Count == 0)
            {
                return 0;
            }

            int totalSent = 0;
            while (analyticsBuffer.PendingEvents.Count > 0)
            {
                List<QueuedAnalyticsEvent> batch = analyticsBuffer.DrainBatch(25);
                if (batch.Count == 0)
                {
                    break;
                }

                string payload = SupabaseBackendClient.BuildAnalyticsBatchJson(userId, batch);
                HttpResponseData response = await client.SendAsync(
                    "POST",
                    "/rest/v1/analytics_events",
                    payload,
                    bearerJwt: jwt,
                    preferHeader: "return=minimal");

                if (!response.IsSuccess)
                {
                    analyticsBuffer.RequeueFront(batch);
                    break;
                }

                totalSent += batch.Count;
            }

            return totalSent;
        }

        private static (string path, string jsonBody) BuildEdgeCallForOperation(PendingSyncOperation op)
        {
            switch (op.operationType)
            {
                case SaveOperationType.LevelComplete:
                    return (
                        "/functions/v1/submit-level-result",
                        JsonUtility.ToJson(new EdgeSubmitLevelRequest
                        {
                            levelNumber = op.levelNumber,
                            starsEarned = Math.Clamp(op.starsEarned, 1, 3),
                            moveCount = Math.Max(1, op.moveCount),
                            idempotencyKey = op.operationId
                        }));

                case SaveOperationType.SpendCoins:
                    return (
                        "/functions/v1/spend-coins",
                        JsonUtility.ToJson(new EdgeSpendCoinsRequest
                        {
                            amount = Math.Max(1, op.amount),
                            reason = string.IsNullOrWhiteSpace(op.reason) ? "booster_or_item" : op.reason,
                            idempotencyKey = op.operationId
                        }));

                case SaveOperationType.DailyReward:
                    return (
                        "/functions/v1/claim-daily-reward",
                        JsonUtility.ToJson(new EdgeIdempotentRequest
                        {
                            idempotencyKey = op.operationId
                        }));

                case SaveOperationType.GrantReward:
                    return (
                        "/functions/v1/grant-game-reward",
                        JsonUtility.ToJson(new EdgeGrantRewardRequest
                        {
                            activity = string.IsNullOrWhiteSpace(op.reason) ? "first_daily_victory" : op.reason,
                            idempotencyKey = op.operationId
                        }));

                default:
                    return (null, null);
            }
        }

        private static EdgeEconomyResponse ParseEconomyResponse(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                return null;
            }

            try
            {
                return JsonUtility.FromJson<EdgeEconomyResponse>(body);
            }
            catch
            {
                return null;
            }
        }

        private static SyncProgressResponse ParseSyncProgress(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                return null;
            }

            try
            {
                return JsonUtility.FromJson<SyncProgressResponse>(body);
            }
            catch
            {
                return null;
            }
        }
    }
}
