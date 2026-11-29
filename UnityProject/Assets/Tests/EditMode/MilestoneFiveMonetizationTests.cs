using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using TileExplorer.Analytics;
using TileExplorer.Backend;
using TileExplorer.Board;
using TileExplorer.Boosters;
using TileExplorer.Core;
using TileExplorer.Economy;
using TileExplorer.Editor;
using TileExplorer.Gameplay;
using TileExplorer.Levels;
using TileExplorer.Monetization;
using TileExplorer.Persistence;
using TileExplorer.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TileExplorer.Tests.EditMode
{
    public sealed class MilestoneFiveMonetizationTests
    {
        private sealed class FakeAdPresenter : IAdPresenter
        {
            public bool NextRewardResult = true;
            public int BannerShowCount;
            public int BannerHideCount;
            public int InterstitialCount;
            public int RewardedCount;
            public string LastUnitId;

            public string AdapterName => "FakeAdPresenter";

            public void ShowBanner(string adUnitId)
            {
                LastUnitId = adUnitId;
                BannerShowCount++;
            }

            public void HideBanner()
            {
                BannerHideCount++;
            }

            public Task<bool> ShowInterstitialAsync(string adUnitId)
            {
                LastUnitId = adUnitId;
                InterstitialCount++;
                return Task.FromResult(true);
            }

            public Task<bool> ShowRewardedAsync(string adUnitId, string rewardDescription)
            {
                LastUnitId = adUnitId;
                RewardedCount++;
                return Task.FromResult(NextRewardResult);
            }
        }

        private sealed class FakeMonetizationGateway : IMonetizationBackendGateway
        {
            public Func<string, string, string, bool, ServerPurchaseVerificationResult> OnVerify;
            public Func<bool> OnRefresh;

            public Task<ServerPurchaseVerificationResult> VerifyPurchaseAsync(
                string store,
                string productId,
                string storeTransactionId,
                string purchaseToken,
                bool isSandboxReceipt)
            {
                return Task.FromResult(OnVerify != null
                    ? OnVerify(store, productId, storeTransactionId, isSandboxReceipt)
                    : new ServerPurchaseVerificationResult(true, false, false, true, "not_configured", "Missing server secret"));
            }

            public Task<bool> RefreshEntitlementsAsync()
            {
                return Task.FromResult(OnRefresh != null && OnRefresh());
            }
        }

        private sealed class FakeStoreAdapter : IStoreClientAdapter
        {
            public bool IsStoreAvailable => true;
            public string StoreName => "google_play";
            public StoreAdapterResultStatus NextStatus = StoreAdapterResultStatus.Succeeded;
            public string FixedTransactionId = "sandbox_tx_fixed_001";
            public List<StoreCheckoutReceipt> OwnedReceipts = new List<StoreCheckoutReceipt>();

            public Task<StoreCheckoutReceipt> PurchaseAsync(string productId)
            {
                return Task.FromResult(new StoreCheckoutReceipt(
                    NextStatus,
                    StoreName,
                    productId,
                    FixedTransactionId,
                    "tok_" + FixedTransactionId,
                    isSandboxReceipt: true,
                    errorMessage: NextStatus == StoreAdapterResultStatus.Failed ? "Billing error" : string.Empty));
            }

            public Task<IReadOnlyList<StoreCheckoutReceipt>> RestoreTransactionsAsync()
            {
                return Task.FromResult<IReadOnlyList<StoreCheckoutReceipt>>(OwnedReceipts);
            }
        }

        [Test]
        public void AdMobConfigSO_EnforcesOfficialGoogleTestAdUnitIds()
        {
            AdMobConfigSO cfg = ScriptableObject.CreateInstance<AdMobConfigSO>();
            try
            {
                cfg.ConfigureDefaultsEditorOnly();
                Assert.That(cfg.UseTestAdsOnly, Is.True);
                Assert.That(cfg.AreAllConfiguredUnitsTestIds(), Is.True);
                Assert.That(AdMobConfigSO.IsOfficialGoogleTestUnit(cfg.ActiveBannerUnitId), Is.True);
                Assert.That(AdMobConfigSO.IsOfficialGoogleTestUnit(cfg.ActiveInterstitialUnitId), Is.True);
                Assert.That(AdMobConfigSO.IsOfficialGoogleTestUnit(cfg.ActiveRewardedUnitId), Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(cfg);
            }
        }

        [Test]
        public void AdFrequencyPolicy_NeverShowsBeforeLevel2_EnforcesIntervalAndCooldown_AndRespectsAdFree()
        {
            DateTime now = new DateTime(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);

            // Never before Level 2
            InterstitialDecision lvl1 = AdFrequencyPolicy.EvaluateAfterLevelCompletion(1, 5, false, string.Empty, now);
            Assert.That(lvl1.ShouldShow, Is.False);
            Assert.That(lvl1.SuppressedReason, Is.EqualTo("before_first_interstitial_level"));

            // Needs interval of 3 completed eligible levels
            InterstitialDecision lvl2 = AdFrequencyPolicy.EvaluateAfterLevelCompletion(2, 0, false, string.Empty, now);
            InterstitialDecision lvl3 = AdFrequencyPolicy.EvaluateAfterLevelCompletion(3, lvl2.UpdatedLevelsSinceInterstitial, false, string.Empty, now);
            Assert.That(lvl2.ShouldShow, Is.False);
            Assert.That(lvl3.ShouldShow, Is.False);

            // 3rd eligible level triggers interstitial unless in cooldown
            InterstitialDecision lvl4Cooldown = AdFrequencyPolicy.EvaluateAfterLevelCompletion(
                4, lvl3.UpdatedLevelsSinceInterstitial, false, now.AddSeconds(-20).ToString("O"), now);
            Assert.That(lvl4Cooldown.ShouldShow, Is.False);
            Assert.That(lvl4Cooldown.SuppressedReason, Is.EqualTo("cooldown_active"));

            InterstitialDecision lvl4Ready = AdFrequencyPolicy.EvaluateAfterLevelCompletion(
                4, lvl3.UpdatedLevelsSinceInterstitial, false, now.AddSeconds(-90).ToString("O"), now);
            Assert.That(lvl4Ready.ShouldShow, Is.True);
            Assert.That(lvl4Ready.UpdatedLevelsSinceInterstitial, Is.EqualTo(0));

            // Ad-free entitlement always suppresses forced interstitials
            InterstitialDecision adFreeDecision = AdFrequencyPolicy.EvaluateAfterLevelCompletion(
                4, 10, true, string.Empty, now);
            Assert.That(adFreeDecision.ShouldShow, Is.False);
            Assert.That(adFreeDecision.SuppressedReason, Is.EqualTo("ad_free_entitled"));
        }

        [Test]
        public async Task AdManager_RewardedAdDoesNotGrantOnEarlyClose_AndSuppressesImmediateInterstitial()
        {
            string json = string.Empty;
            var save = new LocalSaveService(() => json, s => json = s, () => string.Empty);
            var analytics = new AnalyticsBufferService();
            var presenter = new FakeAdPresenter();
            AdMobConfigSO cfg = ScriptableObject.CreateInstance<AdMobConfigSO>();
            cfg.ConfigureDefaultsEditorOnly();

            try
            {
                var ads = new AdManager(save, cfg, analytics, presenter);
                DateTime now = new DateTime(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);

                // Early dismissal must grant 0 coins and record 0 rewarded_ad_completed events
                presenter.NextRewardResult = false;
                AdShowResult skipped = await ads.ShowRewardedAdAsync(RewardedAdPlacement.ExtraCoins, now);
                Assert.That(skipped.Shown, Is.True);
                Assert.That(skipped.RewardEarned, Is.False);
                Assert.That(save.Coins, Is.EqualTo(100));

                // Completed rewarded ad grants 50 coins and sets cooldown
                presenter.NextRewardResult = true;
                AdShowResult earned = await ads.ShowRewardedAdAsync(RewardedAdPlacement.ExtraCoins, now);
                Assert.That(earned.RewardEarned, Is.True);
                Assert.That(earned.CoinsGranted, Is.EqualTo(50));
                Assert.That(save.Coins, Is.EqualTo(150));

                // Even at 3+ completed levels right after a rewarded ad, cooldown suppresses duplicate full-screen ad
                save.RecordAdPolicyProgress(3, now.ToString("O"));
                AdShowResult interstitial = await ads.TryShowInterstitialAfterLevelAsync(5, now.AddSeconds(15));
                Assert.That(interstitial.Shown, Is.False);
                Assert.That(presenter.InterstitialCount, Is.EqualTo(0));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(cfg);
            }
        }

        [Test]
        public void DailyRewardsService_FollowsSevenDaySchedule_AndBlocksDuplicateUtcDayClaim()
        {
            string json = string.Empty;
            var save = new LocalSaveService(() => json, s => json = s, () => string.Empty);
            var daily = new DailyRewardsService(save);

            DateTime day1 = new DateTime(2026, 11, 29, 9, 0, 0, DateTimeKind.Utc);
            Assert.That(daily.CanClaimToday(day1), Is.True);
            DailyRewardClaimResult claim1 = daily.ClaimToday(day1);
            Assert.That(claim1.Claimed, Is.True);
            Assert.That(claim1.Reward.Day, Is.EqualTo(1));
            Assert.That(save.Coins, Is.EqualTo(150));

            // Duplicate claim on the same UTC date is blocked
            DailyRewardClaimResult dupClaim = daily.ClaimToday(day1.AddHours(3));
            Assert.That(dupClaim.Claimed, Is.False);
            Assert.That(dupClaim.AlreadyClaimedToday, Is.True);
            Assert.That(save.Coins, Is.EqualTo(150));

            // Next UTC day unlocks Day 2 (1 Hint)
            DailyRewardClaimResult claim2 = daily.ClaimToday(day1.AddDays(1));
            Assert.That(claim2.Claimed, Is.True);
            Assert.That(claim2.Reward.Day, Is.EqualTo(2));
            Assert.That(save.Hints, Is.EqualTo(4));
            Assert.That(save.PendingOperationCount, Is.EqualTo(2));
        }

        [Test]
        public void EconomyService_TryBuyBoosterRefill_DeductsCoinsAndIncrementsInventory()
        {
            string json = string.Empty;
            var save = new LocalSaveService(() => json, s => json = s, () => string.Empty);
            var economy = new EconomyService(save);

            Assert.That(economy.Coins, Is.EqualTo(100));
            Assert.That(save.Hints, Is.EqualTo(3));

            Assert.That(economy.TryBuyBoosterRefill(BoosterType.Hint, out string opKey), Is.True);
            Assert.That(string.IsNullOrEmpty(opKey), Is.False);
            Assert.That(economy.Coins, Is.EqualTo(50));
            Assert.That(save.Hints, Is.EqualTo(4));
            Assert.That(economy.TryBuyBoosterRefill(BoosterType.Hammer, out _), Is.False);
        }

        [Test]
        public async Task StorePurchaseService_RequiresServerVerification_Deduplicates_AndHandlesRevokedSubscription()
        {
            string json = string.Empty;
            var save = new LocalSaveService(() => json, s => json = s, () => string.Empty);
            var analytics = new AnalyticsBufferService();
            var adapter = new FakeStoreAdapter();
            var gateway = new FakeMonetizationGateway();
            StoreProductCatalogSO catalog = ScriptableObject.CreateInstance<StoreProductCatalogSO>();
            catalog.PopulateDefaultProducts();

            try
            {
                var store = new StorePurchaseService(save, catalog, gateway, adapter, analytics);
                var ads = new AdManager(save, null, analytics, new FakeAdPresenter());
                ads.RefreshBannerForScreen(true);
                Assert.That(ads.IsBannerCurrentlyVisible, Is.True);

                // 1. Server verification unconfigured (503) MUST NOT unlock items client-side
                StorePurchaseOutcome unconfigured = await store.PurchaseProductAsync(StoreProductCatalogSO.Coins500Id);
                Assert.That(unconfigured.State, Is.EqualTo(StorePurchaseOutcomeState.VerificationUnavailable));
                Assert.That(save.Coins, Is.EqualTo(100));

                // 2. Cancelled checkout unlocks nothing
                adapter.NextStatus = StoreAdapterResultStatus.Cancelled;
                StorePurchaseOutcome cancelled = await store.PurchaseProductAsync(StoreProductCatalogSO.AdFreeLifetimeId);
                Assert.That(cancelled.State, Is.EqualTo(StorePurchaseOutcomeState.Cancelled));
                Assert.That(store.IsRemoveAdsActive, Is.False);

                // 3. Server-verified lifetime ad-free removes forced ads (banners & interstitials) while rewarded ads remain open
                adapter.NextStatus = StoreAdapterResultStatus.Succeeded;
                var seenTx = new HashSet<string>();
                gateway.OnVerify = (st, prod, tx, isSandbox) =>
                {
                    bool dup = !seenTx.Add(tx);
                    if (prod == StoreProductCatalogSO.AdFreeLifetimeId)
                    {
                        save.ApplyAuthoritativeMonetizationState(save.Coins, save.Hints, save.Undos, save.Shuffles, save.Hammers,
                            true, true, false, string.Empty, false, 1, DateTime.UtcNow);
                        return new ServerPurchaseVerificationResult(true, true, dup, false, "verified", "", save.Coins,
                            save.Hints, save.Undos, save.Shuffles, save.Hammers, true, false, string.Empty);
                    }

                    DateTime validUntil = DateTime.UtcNow.AddDays(30);
                    save.ApplyAuthoritativeMonetizationState(300, save.Hints, save.Undos, save.Shuffles, save.Hammers,
                        true, false, true, validUntil.ToString("O"), false, 1, DateTime.UtcNow);
                    return new ServerPurchaseVerificationResult(true, true, dup, false, "verified", "", 300,
                        save.Hints, save.Undos, save.Shuffles, save.Hammers, false, true, validUntil.ToString("O"));
                };

                adapter.FixedTransactionId = "sandbox_adfree_001";
                StorePurchaseOutcome adFreeRes = await store.PurchaseProductAsync(StoreProductCatalogSO.AdFreeLifetimeId);
                Assert.That(adFreeRes.State, Is.EqualTo(StorePurchaseOutcomeState.Verified));
                Assert.That(store.IsRemoveAdsActive, Is.True);
                ads.RefreshBannerForScreen(true);
                Assert.That(ads.IsBannerCurrentlyVisible, Is.False);

                // 4. Replay / duplicate transaction_id must report DuplicateAlreadyGranted
                StorePurchaseOutcome dupRes = await store.PurchaseProductAsync(StoreProductCatalogSO.AdFreeLifetimeId);
                Assert.That(dupRes.State, Is.EqualTo(StorePurchaseOutcomeState.DuplicateAlreadyGranted));

                // 5. Subscription expires / gets revoked on server -> restore drops premium access
                adapter.FixedTransactionId = "sandbox_sub_001";
                StorePurchaseOutcome subRes = await store.PurchaseProductAsync(StoreProductCatalogSO.PremiumMonthlyId);
                Assert.That(subRes.State, Is.EqualTo(StorePurchaseOutcomeState.Verified));
                Assert.That(store.IsPremiumPlusActive, Is.True);

                gateway.OnRefresh = () =>
                {
                    save.ApplyAuthoritativeMonetizationState(save.Coins, save.Hints, save.Undos, save.Shuffles, save.Hammers,
                        true, false, false, DateTime.UtcNow.AddMinutes(-5).ToString("O"), false, 1, DateTime.UtcNow);
                    return true;
                };

                await store.RestorePurchasesAsync();
                Assert.That(store.IsPremiumPlusActive, Is.False);
                Assert.That(store.IsRemoveAdsActive, Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void GameSessionController_TryApplyRewardedContinue_ClearsTrayTrioAndResumesFromLostState()
        {
            var placements = new List<TilePlacement>
            {
                new TilePlacement(1, new TileTypeId(0), 0, 0, 0),
                new TilePlacement(2, new TileTypeId(0), 0, 2, 0),
                new TilePlacement(3, new TileTypeId(0), 0, 4, 0),
                new TilePlacement(4, new TileTypeId(1), 0, 0, 2),
                new TilePlacement(5, new TileTypeId(1), 0, 2, 2),
                new TilePlacement(6, new TileTypeId(1), 0, 4, 2),
                new TilePlacement(7, new TileTypeId(2), 0, 0, 4),
                new TilePlacement(8, new TileTypeId(2), 0, 2, 4),
                new TilePlacement(9, new TileTypeId(2), 0, 4, 4),
                new TilePlacement(10, new TileTypeId(3), 0, 0, 6),
                new TilePlacement(11, new TileTypeId(3), 0, 2, 6),
                new TilePlacement(12, new TileTypeId(3), 0, 4, 6)
            };

            var session = new GameSessionController(new BoardModel(placements));

            // Select 2+2+2+1 = 7 tiles without forming any triple -> MatchOutcome.Lost
            Assert.That(session.TrySelectTile(1).Accepted, Is.True);
            Assert.That(session.TrySelectTile(2).Accepted, Is.True);
            Assert.That(session.TrySelectTile(4).Accepted, Is.True);
            Assert.That(session.TrySelectTile(5).Accepted, Is.True);
            Assert.That(session.TrySelectTile(7).Accepted, Is.True);
            Assert.That(session.TrySelectTile(8).Accepted, Is.True);
            Assert.That(session.TrySelectTile(10).Accepted, Is.True);
            Assert.That(session.Outcome, Is.EqualTo(MatchOutcome.Lost));
            Assert.That(session.CanUseRewardedContinue, Is.True);

            HammerResult cont = session.TryApplyRewardedContinue();
            Assert.That(cont.Success, Is.True);
            Assert.That(session.Outcome, Is.EqualTo(MatchOutcome.Playing));
            Assert.That(session.UsedRewardedContinue, Is.True);
            Assert.That(session.CanUseRewardedContinue, Is.False);
            Assert.That(session.Tray.Count, Is.LessThan(7));
            Assert.That((session.Board.RemainingCount + session.Tray.Count) % 3, Is.EqualTo(0));
        }

        [Test]
        public void MilestoneFiveAssetsAndScenes_HaveSafeConfigsAndMonetizationUi()
        {
            AdMobConfigSO adCfg = AssetDatabase.LoadAssetAtPath<AdMobConfigSO>(MilestoneFiveMonetizationSetup.AdMobConfigAssetPath);
            Assert.That(adCfg, Is.Not.Null);
            Assert.That(adCfg.UseTestAdsOnly, Is.True);
            Assert.That(adCfg.AreAllConfiguredUnitsTestIds(), Is.True);

            StoreProductCatalogSO cat = AssetDatabase.LoadAssetAtPath<StoreProductCatalogSO>(MilestoneFiveMonetizationSetup.StoreCatalogAssetPath);
            Assert.That(cat, Is.Not.Null);
            Assert.That(cat.Products.Count, Is.EqualTo(8));
            Assert.That(cat.TryGetProduct(StoreProductCatalogSO.AdFreeLifetimeId, out _), Is.True);
            Assert.That(cat.TryGetProduct(StoreProductCatalogSO.PremiumYearlyId, out _), Is.True);

            EditorSceneManager.OpenScene(MilestoneOneProjectSetup.BootstrapScenePath, OpenSceneMode.Single);
            Assert.That(UnityEngine.Object.FindFirstObjectByType<MonetizationCoordinator>(), Is.Not.Null);
            Assert.That(UnityEngine.Object.FindFirstObjectByType<TestAdOverlayView>(FindObjectsInactive.Include), Is.Not.Null);

            EditorSceneManager.OpenScene(MilestoneThreeProjectSetup.MainMenuScenePath, OpenSceneMode.Single);
            Assert.That(UnityEngine.Object.FindFirstObjectByType<ShopModalView>(FindObjectsInactive.Include), Is.Not.Null);
            Assert.That(UnityEngine.Object.FindFirstObjectByType<DailyRewardsModalView>(FindObjectsInactive.Include), Is.Not.Null);

            EditorSceneManager.OpenScene(MilestoneOneProjectSetup.BootstrapScenePath, OpenSceneMode.Single);
        }
    }
}
