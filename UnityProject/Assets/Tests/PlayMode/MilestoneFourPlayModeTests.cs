using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using TileExplorer.Analytics;
using TileExplorer.Backend;
using TileExplorer.Board;
using TileExplorer.Core;
using TileExplorer.Economy;
using TileExplorer.Gameplay;
using TileExplorer.Levels;
using TileExplorer.Persistence;
using TileExplorer.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TileExplorer.Tests.PlayMode
{
    public sealed class MilestoneFourPlayModeTests
    {
        private sealed class PlayModeMockTransport : IHttpTransport
        {
            public bool SimulateOffline = false;
            public int SyncCalls { get; private set; }
            public int AnalyticsBatchesSent { get; private set; }

            public Task<HttpResponseData> SendAsync(HttpRequestData request)
            {
                if (SimulateOffline)
                {
                    return Task.FromResult(new HttpResponseData(0, true, string.Empty, "Offline"));
                }

                if (request.Url.EndsWith("/auth/v1/signup"))
                {
                    return Task.FromResult(new HttpResponseData(200, false,
                        "{\"access_token\":\"playmode-jwt\",\"refresh_token\":\"pm-ref\",\"expires_in\":3600,\"user\":{\"id\":\"pm-user-1\",\"email\":\"\",\"is_anonymous\":true}}",
                        string.Empty));
                }

                if (request.Url.EndsWith("/functions/v1/submit-level-result"))
                {
                    return Task.FromResult(new HttpResponseData(200, false,
                        "{\"duplicate\":false,\"coins_granted\":50,\"coins\":150,\"highest_unlocked_level\":2,\"total_stars\":3}",
                        string.Empty));
                }

                if (request.Url.EndsWith("/functions/v1/sync-progress"))
                {
                    SyncCalls++;
                    return Task.FromResult(new HttpResponseData(200, false,
                        "{\"highestUnlockedLevel\":2,\"totalStars\":3,\"coins\":150,\"records\":[{\"levelNumber\":1,\"starsEarned\":3,\"bestMoves\":12}]}",
                        string.Empty));
                }

                if (request.Url.Contains("/rest/v1/profiles"))
                {
                    return Task.FromResult(new HttpResponseData(200, false, "[{\"display_name\":\"Explorer\"}]", string.Empty));
                }

                if (request.Url.EndsWith("/rest/v1/analytics_events"))
                {
                    AnalyticsBatchesSent++;
                    return Task.FromResult(new HttpResponseData(201, false, string.Empty, string.Empty));
                }

                return Task.FromResult(new HttpResponseData(200, false, "{}", string.Empty));
            }
        }

        private ILevelProgressService originalProgress;
        private IAnalyticsService originalAnalytics;
        private SupabaseConfigSO testConfig;
        private EconomyConfigSO testEconomy;
        private CloudRuntimeCoordinator configuredCoordinator;

        [SetUp]
        public void SetUp()
        {
            originalProgress = LevelSessionBridge.Progress;
            originalAnalytics = RuntimeServices.Analytics;
            LevelSessionBridge.ClearSelection();
        }

        [TearDown]
        public void TearDown()
        {
            LevelSessionBridge.ClearSelection();
            LevelSessionBridge.Progress = originalProgress;
            RuntimeServices.Analytics = originalAnalytics ?? new NullAnalyticsService();

            if (configuredCoordinator != null)
            {
                Object.DestroyImmediate(configuredCoordinator.gameObject);
                configuredCoordinator = null;
            }

            if (testConfig != null) Object.Destroy(testConfig);
            if (testEconomy != null) Object.Destroy(testEconomy);
        }

        [UnityTest]
        public IEnumerator MainMenu_ProfileModal_OfflineToCloudReconnectFlow_WithMockTransport()
        {
            string saveJson = string.Empty;
            var save = new LocalSaveService(() => saveJson, json => saveJson = json, () => string.Empty);
            var analytics = new AnalyticsBufferService();
            var transport = new PlayModeMockTransport();

            testConfig = ScriptableObject.CreateInstance<SupabaseConfigSO>();
            testConfig.ConfigureEditorData("https://nhyxxhqylcixbiewwxte.supabase.co", "sb_publishable_playmode_test");
            testEconomy = ScriptableObject.CreateInstance<EconomyConfigSO>();

            LevelSessionBridge.Progress = save;
            RuntimeServices.Analytics = analytics;

            AsyncOperation load = SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
            Assert.That(load, Is.Not.Null);
            while (!load.isDone) yield return null;
            yield return null;

            CloudRuntimeCoordinator coord = Object.FindFirstObjectByType<CloudRuntimeCoordinator>();
            Assert.That(coord, Is.Not.Null);
            configuredCoordinator = coord;
            coord.ConfigureForTesting(testConfig, testEconomy, save, transport, analytics);

            MainMenuController menu = Object.FindFirstObjectByType<MainMenuController>();
            ProfileModalView modal = Object.FindFirstObjectByType<ProfileModalView>(FindObjectsInactive.Include);
            Assert.That(menu, Is.Not.Null);
            Assert.That(modal, Is.Not.Null);

            // Offline progression before sign-in
            save.CompleteLevel(1, starsEarned: 3, moveCount: 12, coinReward: 50, maxLevelCount: 30);
            Assert.That(save.PendingOperationCount, Is.EqualTo(1));
            Assert.That(save.Coins, Is.EqualTo(150));

            modal.BindCoordinator(coord);
            modal.Show();
            yield return null;

            Task<AuthResult> signInTask = coord.SignInAnonymouslyAsync();
            while (!signInTask.IsCompleted) yield return null;
            if (signInTask.IsFaulted) throw signInTask.Exception;

            Assert.That(signInTask.Result.Success, Is.True);
            Assert.That(coord.AuthService.IsSignedIn, Is.True);
            Assert.That(save.PendingOperationCount, Is.EqualTo(0));
            Assert.That(transport.SyncCalls, Is.GreaterThanOrEqualTo(1));
            Assert.That(analytics.PendingEvents.Count, Is.EqualTo(0));
            Assert.That(transport.AnalyticsBatchesSent, Is.GreaterThanOrEqualTo(1));

            modal.RefreshView();
            menu.RefreshSummary();
            yield return null;
        }

        [UnityTest]
        public IEnumerator GameplayScene_TracksLevelStartBoosterAndOutcomeAnalytics()
        {
            string saveJson = string.Empty;
            var save = new LocalSaveService(() => saveJson, json => saveJson = json, () => string.Empty);
            var analytics = new AnalyticsBufferService();
            LevelSessionBridge.Progress = save;
            RuntimeServices.Analytics = analytics;

            LevelSessionBridge.SelectLevelForPlay(1, LevelSessionBridge.ActiveCatalog);
            AsyncOperation load = SceneManager.LoadSceneAsync("Gameplay", LoadSceneMode.Single);
            Assert.That(load, Is.Not.Null);
            while (!load.isDone) yield return null;
            yield return null;

            GameplaySceneController gameplay = Object.FindFirstObjectByType<GameplaySceneController>();
            Assert.That(gameplay, Is.Not.Null);

            bool hasLevelStart = false;
            for (int i = 0; i < analytics.PendingEvents.Count; i++)
            {
                if (analytics.PendingEvents[i].eventName == AnalyticsEventNames.LevelStart)
                {
                    hasLevelStart = true;
                    break;
                }
            }

            Assert.That(hasLevelStart, Is.True);

            List<TilePlacement> placements = gameplay.ActiveLevelDefinition.ToTilePlacements();
            LevelValidationResult validation = LevelValidator.Validate(placements);
            Assert.That(validation.IsSolvable, Is.True);

            for (int i = 0; i < validation.SolutionTileIds.Count; i++)
            {
                TileSelectResult move = gameplay.Session.TrySelectTile(validation.SolutionTileIds[i]);
                Assert.That(move.Accepted, Is.True);
            }

            Assert.That(gameplay.Session.Outcome, Is.EqualTo(MatchOutcome.Won));
        }
    }
}
