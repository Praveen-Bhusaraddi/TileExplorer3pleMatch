using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using TileExplorer.Analytics;
using TileExplorer.Backend;
using TileExplorer.Boosters;
using TileExplorer.Core;
using TileExplorer.Economy;
using TileExplorer.Editor;
using TileExplorer.Levels;
using TileExplorer.Persistence;
using TileExplorer.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TileExplorer.Tests.EditMode
{
    public sealed class MilestoneFourBackendAndPersistenceTests
    {
        private sealed class RecordedRequest
        {
            public string Method;
            public string Url;
            public string Body;
            public Dictionary<string, string> Headers;
        }

        private sealed class MockHttpTransport : IHttpTransport
        {
            public readonly List<RecordedRequest> Requests = new List<RecordedRequest>();
            public Func<HttpRequestData, HttpResponseData> Responder;

            public Task<HttpResponseData> SendAsync(HttpRequestData request)
            {
                Requests.Add(new RecordedRequest
                {
                    Method = request.Method,
                    Url = request.Url,
                    Body = request.JsonBody,
                    Headers = new Dictionary<string, string>(request.Headers)
                });

                HttpResponseData response = Responder != null
                    ? Responder(request)
                    : new HttpResponseData(200, false, "{}", string.Empty);

                return Task.FromResult(response);
            }
        }

        [Test]
        public void SaveMigrationService_MigratesV1ProgressToV2WithoutDataLoss()
        {
            var legacyV1 = new PlayerProgressSnapshot
            {
                highestUnlockedLevel = 8,
                coins = 420,
                audioEnabled = false,
                hapticsEnabled = true,
                completedLevels = new List<LevelRecord>
                {
                    new LevelRecord { levelNumber = 1, starsEarned = 3, bestMoves = 12 },
                    new LevelRecord { levelNumber = 7, starsEarned = 2, bestMoves = 28 }
                }
            };

            string legacyJson = JsonUtility.ToJson(legacyV1);
            VersionedSaveData migrated = SaveMigrationService.LoadOrMigrate(string.Empty, legacyJson, out bool didMigrate);

            Assert.That(didMigrate, Is.True);
            Assert.That(migrated.schemaVersion, Is.EqualTo(VersionedSaveData.CurrentSchemaVersion));
            Assert.That(migrated.highestUnlockedLevel, Is.EqualTo(8));
            Assert.That(migrated.coins, Is.EqualTo(420));
            Assert.That(migrated.audioEnabled, Is.False);
            Assert.That(migrated.hapticsEnabled, Is.True);
            Assert.That(migrated.completedLevels.Count, Is.EqualTo(2));
            Assert.That(migrated.completedLevels[0].starsEarned, Is.EqualTo(3));
        }

        [Test]
        public void LocalSaveService_QueuesOfflineOperations_AndCloudMergeDoesNotRollBackNewerProgress()
        {
            string v2Json = string.Empty;
            var save = new LocalSaveService(() => v2Json, json => v2Json = json, () => string.Empty);

            // Player progresses offline to Level 4
            save.CompleteLevel(1, starsEarned: 3, moveCount: 12, coinReward: 50, maxLevelCount: 30);
            save.CompleteLevel(2, starsEarned: 2, moveCount: 18, coinReward: 30, maxLevelCount: 30);
            save.CompleteLevel(3, starsEarned: 3, moveCount: 15, coinReward: 50, maxLevelCount: 30);

            Assert.That(save.HighestUnlockedLevel, Is.EqualTo(4));
            Assert.That(save.Coins, Is.EqualTo(230));
            Assert.That(save.PendingOperationCount, Is.EqualTo(3));

            // Older cloud snapshot attempts to report level 2 and lower stars on level 1:
            // merge must NEVER roll back local Level 4 or downgrade 3 stars -> 1 star.
            var olderCloudRecords = new List<LevelRecord>
            {
                new LevelRecord { levelNumber = 1, starsEarned = 1, bestMoves = 25 },
                new LevelRecord { levelNumber = 5, starsEarned = 2, bestMoves = 22 }
            };

            save.ReconcileFromCloud(
                cloudHighestUnlocked: 6,
                cloudCoins: 99,
                authoritativeCoinsAvailable: true,
                cloudRecords: olderCloudRecords,
                cloudDisplayName: "CloudExplorer");

            Assert.That(save.HighestUnlockedLevel, Is.EqualTo(6));
            Assert.That(save.GetStars(1), Is.EqualTo(3));
            Assert.That(save.GetBestMoves(1), Is.EqualTo(12));
            Assert.That(save.GetStars(5), Is.EqualTo(2));
            // Pending offline ops exist, so local coin preview must NOT be wiped by cloudCoins=99 before flush
            Assert.That(save.Coins, Is.EqualTo(230));
            Assert.That(save.DisplayName, Is.EqualTo("CloudExplorer"));
        }

        [Test]
        public void EconomyService_EnforcesBalanceAndRecordsIdempotentSpend()
        {
            string v2Json = string.Empty;
            var save = new LocalSaveService(() => v2Json, json => v2Json = json, () => string.Empty);
            EconomyConfigSO config = ScriptableObject.CreateInstance<EconomyConfigSO>();
            try
            {
                var economy = new EconomyService(save, config);
                Assert.That(economy.Coins, Is.EqualTo(100));
                Assert.That(economy.GetBoosterPrice(BoosterType.Hint), Is.EqualTo(50));
                Assert.That(economy.GetBoosterPrice(BoosterType.Hammer), Is.EqualTo(125));

                Assert.That(economy.TrySpendForBooster(BoosterType.Hammer, out _), Is.False);
                Assert.That(economy.TrySpendForBooster(BoosterType.Hint, out string hintKey), Is.True);
                Assert.That(string.IsNullOrEmpty(hintKey), Is.False);
                Assert.That(economy.Coins, Is.EqualTo(50));
                Assert.That(save.PendingOperationCount, Is.EqualTo(1));
                Assert.That(save.Snapshot.pendingOperations[0].operationId, Is.EqualTo(hintKey));
                Assert.That(save.Snapshot.pendingOperations[0].operationType, Is.EqualTo(SaveOperationType.SpendCoins));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void SupabaseConfigSO_RejectsSecretAndServiceRoleKeys()
        {
            SupabaseConfigSO cfg = ScriptableObject.CreateInstance<SupabaseConfigSO>();
            try
            {
                Assert.That(SupabaseConfigSO.IsKeyClientSafe("sb_publishable_abc123"), Is.True);
                Assert.That(SupabaseConfigSO.IsKeyClientSafe("sb_secret_xyz999"), Is.False);
                Assert.That(SupabaseConfigSO.IsKeyClientSafe("eyJ.service_role.sig"), Is.False);

                Assert.Throws<InvalidOperationException>(() =>
                    cfg.ConfigureEditorData("https://example.supabase.co", "sb_secret_forbidden"));

                cfg.ConfigureEditorData("https://nhyxxhqylcixbiewwxte.supabase.co/", "sb_publishable_test_key");
                Assert.That(cfg.IsConfigured, Is.True);
                Assert.That(cfg.ProjectUrl, Is.EqualTo("https://nhyxxhqylcixbiewwxte.supabase.co"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(cfg);
            }
        }

        [Test]
        public async Task SupabaseAuthAndCloudSync_HandleHeadersIdempotencyAndConflictReconciliation_WithMockTransport()
        {
            string v2Json = string.Empty;
            var save = new LocalSaveService(() => v2Json, json => v2Json = json, () => string.Empty);
            var analytics = new AnalyticsBufferService();
            var transport = new MockHttpTransport();
            SupabaseConfigSO cfg = ScriptableObject.CreateInstance<SupabaseConfigSO>();
            cfg.ConfigureEditorData("https://nhyxxhqylcixbiewwxte.supabase.co", "sb_publishable_test_only");

            try
            {
                var auth = new SupabaseAuthService(cfg, save, transport);
                var sync = new CloudSyncService(cfg, auth, save, analytics, transport);

                // 1. Offline mutations + analytics queued before network/sign-in
                save.CompleteLevel(1, 3, 12, 50, 30);
                save.TrySpendCoinsLocally(50, "booster_hint", out _);
                analytics.TrackEvent(AnalyticsEventNames.LevelStart, new Dictionary<string, string> { { "level", "1" } });

                // 2. Guest sign-in sends ONLY apikey (no publishable Authorization header)
                transport.Responder = req =>
                {
                    if (req.Url.EndsWith("/auth/v1/signup"))
                    {
                        return new HttpResponseData(200, false,
                            "{\"access_token\":\"jwt-guest-1\",\"refresh_token\":\"ref-1\",\"expires_in\":3600,\"user\":{\"id\":\"user-123\",\"email\":\"\",\"is_anonymous\":true}}",
                            string.Empty);
                    }

                    if (req.Url.EndsWith("/auth/v1/user"))
                    {
                        return new HttpResponseData(200, false,
                            "{\"id\":\"user-123\",\"email\":\"player@example.com\",\"is_anonymous\":false}",
                            string.Empty);
                    }

                    return new HttpResponseData(503, true, string.Empty, "Simulated offline failure");
                };

                AuthResult guestResult = await auth.SignInAnonymouslyAsync();
                Assert.That(guestResult.Success, Is.True);
                Assert.That(auth.IsSignedIn, Is.True);
                Assert.That(save.CloudSession.isAnonymous, Is.True);
                Assert.That(transport.Requests[0].Headers["apikey"], Is.EqualTo("sb_publishable_test_only"));
                Assert.That(transport.Requests[0].Headers.ContainsKey("Authorization"), Is.False);

                // 3. Failed sync keeps queued operations and analytics untouched
                CloudSyncResult offlineSync = await sync.SyncAllAsync();
                Assert.That(offlineSync.Success, Is.False);
                Assert.That(save.PendingOperationCount, Is.EqualTo(2));
                Assert.That(analytics.PendingEvents.Count, Is.EqualTo(1));

                // 4. Guest links email -> sends Bearer user JWT
                AuthResult linkResult = await auth.LinkEmailToGuestAsync("player@example.com", "secret123");
                Assert.That(linkResult.Success, Is.True);
                Assert.That(save.CloudSession.isAnonymous, Is.False);
                Assert.That(save.CloudSession.email, Is.EqualTo("player@example.com"));
                RecordedRequest linkReq = transport.Requests[transport.Requests.Count - 1];
                Assert.That(linkReq.Headers["Authorization"], Is.EqualTo("Bearer jwt-guest-1"));

                // 5. Reconnect succeeds: flushes LevelComplete, handles 409 on invalid spend, reconciles progress & analytics
                int opCallCount = 0;
                transport.Responder = req =>
                {
                    if (req.Url.EndsWith("/functions/v1/submit-level-result"))
                    {
                        opCallCount++;
                        return new HttpResponseData(200, false, "{\"duplicate\":false,\"coins_granted\":50,\"coins\":150,\"highest_unlocked_level\":2,\"total_stars\":3}", string.Empty);
                    }

                    if (req.Url.EndsWith("/functions/v1/spend-coins"))
                    {
                        opCallCount++;
                        return new HttpResponseData(409, false, "{\"success\":false,\"error\":\"insufficient_coins\",\"coins\":150}", string.Empty);
                    }

                    if (req.Url.EndsWith("/functions/v1/sync-progress"))
                    {
                        return new HttpResponseData(200, false,
                            "{\"highestUnlockedLevel\":3,\"totalStars\":5,\"coins\":150,\"records\":[{\"levelNumber\":1,\"starsEarned\":3,\"bestMoves\":12},{\"levelNumber\":2,\"starsEarned\":2,\"bestMoves\":20}]}",
                            string.Empty);
                    }

                    if (req.Url.Contains("/rest/v1/profiles"))
                    {
                        return new HttpResponseData(200, false, "[{\"display_name\":\"MasterExplorer\"}]", string.Empty);
                    }

                    if (req.Url.EndsWith("/rest/v1/analytics_events"))
                    {
                        return new HttpResponseData(201, false, string.Empty, string.Empty);
                    }

                    return new HttpResponseData(404, false, "{}", string.Empty);
                };

                CloudSyncResult reconnectSync = await sync.SyncAllAsync();
                Assert.That(reconnectSync.Success, Is.True);
                Assert.That(opCallCount, Is.EqualTo(2));
                Assert.That(save.PendingOperationCount, Is.EqualTo(0));
                Assert.That(save.HighestUnlockedLevel, Is.EqualTo(3));
                Assert.That(save.Coins, Is.EqualTo(150));
                Assert.That(save.GetStars(2), Is.EqualTo(2));
                Assert.That(save.DisplayName, Is.EqualTo("MasterExplorer"));
                Assert.That(analytics.PendingEvents.Count, Is.EqualTo(0));
                Assert.That(reconnectSync.SyncedAnalyticsCount, Is.EqualTo(1));

                // 6. Account deletion calls Edge Function with Bearer JWT and clears session + local progress
                transport.Responder = req =>
                {
                    if (req.Url.EndsWith("/functions/v1/delete-account"))
                    {
                        return new HttpResponseData(200, false, "{\"deleted\":true,\"userId\":\"user-123\"}", string.Empty);
                    }

                    return new HttpResponseData(404, false, "{}", string.Empty);
                };

                AuthResult deleteResult = await auth.DeleteAccountAsync();
                Assert.That(deleteResult.Success, Is.True);
                Assert.That(auth.IsSignedIn, Is.False);
                Assert.That(save.CloudSession.HasSession, Is.False);
                Assert.That(save.HighestUnlockedLevel, Is.EqualTo(1));
                Assert.That(save.DisplayName, Is.EqualTo("Explorer"));
                RecordedRequest deleteReq = transport.Requests[transport.Requests.Count - 1];
                Assert.That(deleteReq.Headers["Authorization"], Is.EqualTo("Bearer jwt-guest-1"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(cfg);
            }
        }

        [Test]
        public void MilestoneFourAssetsAndScenes_HaveSafeSupabaseConfigAndProfileUi()
        {
            SupabaseConfigSO cfg = AssetDatabase.LoadAssetAtPath<SupabaseConfigSO>(MilestoneFourBackendSetup.SupabaseConfigAssetPath);
            Assert.That(cfg, Is.Not.Null);
            Assert.That(cfg.IsConfigured, Is.True);
            Assert.That(cfg.ProjectUrl, Is.EqualTo(MilestoneFourBackendSetup.DefaultSupabaseUrl));
            Assert.That(cfg.PublishableKey.StartsWith("sb_publishable_", StringComparison.Ordinal), Is.True);
            Assert.That(PlayerSettings.Android.forceInternetPermission, Is.True);

            EconomyConfigSO econ = AssetDatabase.LoadAssetAtPath<EconomyConfigSO>(MilestoneFourBackendSetup.EconomyConfigAssetPath);
            Assert.That(econ, Is.Not.Null);

            var bootScene = EditorSceneManager.OpenScene(MilestoneOneProjectSetup.BootstrapScenePath, OpenSceneMode.Single);
            Assert.That(bootScene.IsValid(), Is.True);
            CloudRuntimeCoordinator bootCoordinator = UnityEngine.Object.FindFirstObjectByType<CloudRuntimeCoordinator>();
            Assert.That(bootCoordinator, Is.Not.Null);
            Assert.That(bootCoordinator.SupabaseConfig, Is.EqualTo(cfg));

            var menuScene = EditorSceneManager.OpenScene(MilestoneThreeProjectSetup.MainMenuScenePath, OpenSceneMode.Single);
            Assert.That(menuScene.IsValid(), Is.True);
            MainMenuController menu = UnityEngine.Object.FindFirstObjectByType<MainMenuController>();
            ProfileModalView modal = UnityEngine.Object.FindFirstObjectByType<ProfileModalView>(FindObjectsInactive.Include);
            Assert.That(menu, Is.Not.Null);
            Assert.That(modal, Is.Not.Null);

            EditorSceneManager.OpenScene(MilestoneOneProjectSetup.BootstrapScenePath, OpenSceneMode.Single);
        }
    }
}
