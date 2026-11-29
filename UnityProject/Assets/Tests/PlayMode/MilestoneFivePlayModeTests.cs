using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using TileExplorer.Analytics;
using TileExplorer.Backend;
using TileExplorer.Board;
using TileExplorer.Boosters;
using TileExplorer.Core;
using TileExplorer.Economy;
using TileExplorer.Gameplay;
using TileExplorer.Levels;
using TileExplorer.Monetization;
using TileExplorer.Persistence;
using TileExplorer.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TileExplorer.Tests.PlayMode
{
    public sealed class MilestoneFivePlayModeTests
    {
        private sealed class MockMonetizationTransport : IHttpTransport
        {
            public int VerifyCalls { get; private set; }
            public int ServerCoins = 100;
            public int ServerHints = 3;
            public bool RemoveAds;
            public bool DailyClaimed;

            public Task<HttpResponseData> SendAsync(HttpRequestData request)
            {
                if (request.Url.EndsWith("/functions/v1/claim-daily-reward"))
                {
                    if (!DailyClaimed)
                    {
                        DailyClaimed = true;
                        ServerCoins += 50;
                    }

                    return Task.FromResult(new HttpResponseData(200, false,
                        $"{{\"claimed\":true,\"already_claimed_today\":false,\"coins_granted\":50,\"coins\":{ServerCoins}}}",
                        string.Empty));
                }

                if (request.Url.EndsWith("/functions/v1/spend-coins"))
                {
                    ServerCoins -= 50;
                    ServerHints += 1;
                    return Task.FromResult(new HttpResponseData(200, false,
                        $"{{\"success\":true,\"duplicate\":false,\"coins\":{ServerCoins}}}",
                        string.Empty));
                }

                if (request.Url.EndsWith("/functions/v1/grant-game-reward"))
                {
                    ServerCoins += 50;
                    return Task.FromResult(new HttpResponseData(200, false,
                        $"{{\"duplicate\":false,\"coins_granted\":50,\"coins\":{ServerCoins}}}",
                        string.Empty));
                }

                if (request.Url.EndsWith("/functions/v1/sync-progress"))
                {
                    return Task.FromResult(new HttpResponseData(200, false,
                        $"{{\"highestUnlockedLevel\":1,\"totalStars\":0,\"coins\":{ServerCoins},\"records\":[]}}",
                        string.Empty));
                }

                if (request.Url.EndsWith("/functions/v1/verify-purchase"))
                {
                    VerifyCalls++;
                    RemoveAds = true;
                    return Task.FromResult(new HttpResponseData(200, false,
                        $"{{\"verified\":true,\"duplicate\":false,\"status\":\"verified\",\"productId\":\"ad_free_lifetime\",\"coins\":{ServerCoins},\"hints\":{ServerHints},\"undos\":3,\"shuffles\":2,\"hammers\":1,\"removeAds\":true,\"removeAdsLifetime\":true,\"premiumPlus\":false,\"premiumValidUntil\":\"\",\"dailyClaimedToday\":{(DailyClaimed ? "true" : "false")},\"nextRewardDay\":{(DailyClaimed ? 2 : 1)}}}",
                        string.Empty));
                }

                if (request.Url.EndsWith("/functions/v1/entitlements"))
                {
                    return Task.FromResult(new HttpResponseData(200, false,
                        $"{{\"coins\":{ServerCoins},\"hints\":{ServerHints},\"undos\":3,\"shuffles\":2,\"hammers\":1,\"removeAds\":{(RemoveAds ? "true" : "false")},\"removeAdsLifetime\":{(RemoveAds ? "true" : "false")},\"premiumPlus\":false,\"premiumValidUntil\":\"\",\"dailyClaimedToday\":{(DailyClaimed ? "true" : "false")},\"nextRewardDay\":{(DailyClaimed ? 2 : 1)}}}",
                        string.Empty));
                }

                return Task.FromResult(new HttpResponseData(200, false, "{}", string.Empty));
            }
        }

        private ILevelProgressService originalProgress;
        private IAnalyticsService originalAnalytics;
        private SupabaseConfigSO testSupabase;
        private EconomyConfigSO testEconomy;
        private AdMobConfigSO testAdMob;
        private StoreProductCatalogSO testCatalog;
        private CloudRuntimeCoordinator configuredCloud;
        private MonetizationCoordinator configuredMonetize;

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

            if (configuredMonetize != null) Object.DestroyImmediate(configuredMonetize.gameObject);
            if (configuredCloud != null) Object.DestroyImmediate(configuredCloud.gameObject);
            if (testSupabase != null) Object.Destroy(testSupabase);
            if (testEconomy != null) Object.Destroy(testEconomy);
            if (testAdMob != null) Object.Destroy(testAdMob);
            if (testCatalog != null) Object.Destroy(testCatalog);
        }

        [UnityTest]
        public IEnumerator MainMenu_ShopDailyRewardsAndTestAdOverlay_EndToEndFlow()
        {
            string saveJson = string.Empty;
            var save = new LocalSaveService(() => saveJson, s => saveJson = s, () => string.Empty);
            save.SetCloudSession(new CloudSessionSnapshot
            {
                userId = "pm-m5-user",
                accessToken = "pm-jwt",
                expiresAtUnixSeconds = 9999999999L
            });

            var analytics = new AnalyticsBufferService();
            var transport = new MockMonetizationTransport();

            testSupabase = ScriptableObject.CreateInstance<SupabaseConfigSO>();
            testSupabase.ConfigureEditorData("https://nhyxxhqylcixbiewwxte.supabase.co", "sb_publishable_pm_m5");
            testEconomy = ScriptableObject.CreateInstance<EconomyConfigSO>();
            testAdMob = ScriptableObject.CreateInstance<AdMobConfigSO>();
            testAdMob.ConfigureDefaultsEditorOnly();
            testCatalog = ScriptableObject.CreateInstance<StoreProductCatalogSO>();
            testCatalog.PopulateDefaultProducts();

            LevelSessionBridge.Progress = save;
            RuntimeServices.Analytics = analytics;

            AsyncOperation load = SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
            Assert.That(load, Is.Not.Null);
            while (!load.isDone) yield return null;
            yield return null;

            CloudRuntimeCoordinator cloud = Object.FindFirstObjectByType<CloudRuntimeCoordinator>();
            MonetizationCoordinator monetize = Object.FindFirstObjectByType<MonetizationCoordinator>();
            TestAdOverlayView adOverlay = Object.FindFirstObjectByType<TestAdOverlayView>(FindObjectsInactive.Include);
            ShopModalView shop = Object.FindFirstObjectByType<ShopModalView>(FindObjectsInactive.Include);
            DailyRewardsModalView daily = Object.FindFirstObjectByType<DailyRewardsModalView>(FindObjectsInactive.Include);

            Assert.That(cloud, Is.Not.Null);
            Assert.That(monetize, Is.Not.Null);
            Assert.That(adOverlay, Is.Not.Null);
            Assert.That(shop, Is.Not.Null);
            Assert.That(daily, Is.Not.Null);

            configuredCloud = cloud;
            configuredMonetize = monetize;
            cloud.ConfigureForTesting(testSupabase, testEconomy, save, transport, analytics);
            monetize.ConfigureForTesting(
                testAdMob, testCatalog, save, cloud.MonetizationGateway, new SandboxStoreClientAdapter(), adOverlay);

            monetize.RefreshBannerForScreen(true);
            Assert.That(monetize.Ads.IsBannerCurrentlyVisible, Is.True);

            // 1. Daily Reward Day 1 (+50 coins) -> 150 coins, second claim same day blocked
            daily.BindCoordinator(monetize);
            daily.Show();
            DailyRewardClaimResult claim1 = monetize.ClaimDailyReward();
            DailyRewardClaimResult claimDup = monetize.ClaimDailyReward();
            Assert.That(claim1.Claimed, Is.True);
            Assert.That(claimDup.Claimed, Is.False);
            Assert.That(save.Coins, Is.EqualTo(150));
            daily.Hide();

            // 2. Open Shop & spend 50 coins on +1 Hint -> 100 coins, 4 hints
            shop.BindCoordinator(monetize);
            shop.Show();
            Assert.That(monetize.TryBuyBoosterWithCoins(BoosterType.Hint, out _), Is.True);
            Assert.That(save.Coins, Is.EqualTo(100));
            Assert.That(save.Hints, Is.EqualTo(4));

            // 3. Test Ad Overlay: close early (no reward) vs complete ad (+50 coins)
            Task<AdShowResult> skippedTask = monetize.ShowRewardedAdAsync(RewardedAdPlacement.ExtraCoins);
            yield return null;
            Assert.That(adOverlay.IsFullScreenAdShowing, Is.True);
            adOverlay.SimulateSkipActiveAdForTests();
            while (!skippedTask.IsCompleted) yield return null;
            Assert.That(skippedTask.Result.RewardEarned, Is.False);
            Assert.That(save.Coins, Is.EqualTo(100));

            Task<AdShowResult> earnedTask = monetize.ShowRewardedAdAsync(RewardedAdPlacement.ExtraCoins);
            yield return null;
            adOverlay.SimulateCompleteActiveAdForTests();
            while (!earnedTask.IsCompleted) yield return null;
            Assert.That(earnedTask.Result.RewardEarned, Is.True);
            Assert.That(save.Coins, Is.EqualTo(150));

            // 4. Server-verified purchase of ad_free_lifetime hides test banner immediately
            Task<StorePurchaseOutcome> buyAdFree = monetize.PurchaseProductAsync(StoreProductCatalogSO.AdFreeLifetimeId);
            while (!buyAdFree.IsCompleted) yield return null;
            Assert.That(buyAdFree.Result.State, Is.EqualTo(StorePurchaseOutcomeState.Verified));
            Assert.That(transport.VerifyCalls, Is.EqualTo(1));
            Assert.That(monetize.Store.IsRemoveAdsActive, Is.True);
            Assert.That(monetize.Ads.IsBannerCurrentlyVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator Gameplay_RewardedContinueResumesFromTrayFullLoss_WithoutCorruptingBoard()
        {
            string saveJson = string.Empty;
            var save = new LocalSaveService(() => saveJson, s => saveJson = s, () => string.Empty);
            LevelSessionBridge.Progress = save;
            LevelSessionBridge.SelectLevelForPlay(1, LevelSessionBridge.ActiveCatalog);

            AsyncOperation load = SceneManager.LoadSceneAsync("Gameplay", LoadSceneMode.Single);
            Assert.That(load, Is.Not.Null);
            while (!load.isDone) yield return null;
            yield return null;

            GameplaySceneController gameplay = Object.FindFirstObjectByType<GameplaySceneController>();
            Assert.That(gameplay, Is.Not.Null);

            // Force tray overflow (2+2+2+1 across 4 tile types on Level 1) without matching any triple
            IReadOnlyList<BoardTileState> all = gameplay.Session.Board.AllTiles;
            var pickedByType = new Dictionary<int, int>();
            int pickedTotal = 0;

            for (int i = 0; i < all.Count && pickedTotal < 7; i++)
            {
                BoardTileState tile = all[i];
                if (!gameplay.Session.IsTileAccessible(tile.InstanceId)) continue;

                int typeVal = tile.TypeId.Value;
                pickedByType.TryGetValue(typeVal, out int countOfType);
                if (countOfType >= 2) continue;

                TileSelectResult res = gameplay.Session.TrySelectTile(tile.InstanceId);
                if (res.Accepted)
                {
                    pickedByType[typeVal] = countOfType + 1;
                    pickedTotal++;
                }
            }

            Assert.That(gameplay.Session.Outcome, Is.EqualTo(MatchOutcome.Lost));
            HammerResult cont = gameplay.Session.TryApplyRewardedContinue();
            Assert.That(cont.Success, Is.True);
            Assert.That(gameplay.Session.Outcome, Is.EqualTo(MatchOutcome.Playing));
            Assert.That(gameplay.Session.Tray.Count, Is.LessThan(7));
        }
    }
}
