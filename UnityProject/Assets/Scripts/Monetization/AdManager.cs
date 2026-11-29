using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using TileExplorer.Core;
using TileExplorer.Persistence;

namespace TileExplorer.Monetization
{
    public enum RewardedAdPlacement
    {
        ExtraCoins = 0,
        ExtraChance = 1,
        RewardedHint = 2
    }

    public readonly struct AdShowResult
    {
        public bool Shown { get; }
        public bool RewardEarned { get; }
        public bool Suppressed { get; }
        public int CoinsGranted { get; }
        public string Message { get; }

        public AdShowResult(bool shown, bool rewardEarned, bool suppressed, int coinsGranted, string message)
        {
            Shown = shown;
            RewardEarned = rewardEarned;
            Suppressed = suppressed;
            CoinsGranted = coinsGranted;
            Message = message ?? string.Empty;
        }
    }

    /// <summary>
    /// Platform/UI presenter boundary implemented by Google Mobile Ads SDK adapter (#if GOOGLE_MOBILE_ADS)
    /// or interactive TestAdOverlayView during pre-SDK verification.
    /// </summary>
    public interface IAdPresenter
    {
        string AdapterName { get; }
        void ShowBanner(string adUnitId);
        void HideBanner();
        Task<bool> ShowInterstitialAsync(string adUnitId);
        Task<bool> ShowRewardedAsync(string adUnitId, string rewardDescription);
    }

    public interface IAdsService
    {
        bool IsBannerCurrentlyVisible { get; }
        bool HasPrivacyConsent { get; }
        bool IsAdFreeEffective(DateTime? utcNowOverride = null);
        void SetPrivacyConsent(bool consentGranted);
        void SetPresenter(IAdPresenter presenter);
        void RefreshBannerForScreen(bool bannerAllowedOnCurrentScreen, DateTime? utcNowOverride = null);
        Task<AdShowResult> ShowRewardedAdAsync(RewardedAdPlacement placement, DateTime? utcNowOverride = null);
        Task<AdShowResult> TryShowInterstitialAfterLevelAsync(int completedLevelNumber, DateTime? utcNowOverride = null);
    }

    /// <summary>
    /// Manages AdMob test/live ad delivery, privacy consent state, frequency capping,
    /// entitlement suppression (Remove Ads / Premium Plus), and rewarded ad grants.
    /// </summary>
    public sealed class AdManager : IAdsService
    {
        private readonly ILocalSaveService saveService;
        private readonly AdMobConfigSO config;
        private readonly IAnalyticsService analytics;
        private IAdPresenter presenter;
        private bool bannerRequestedByScreen;

        public bool IsBannerCurrentlyVisible { get; private set; }
        public bool HasPrivacyConsent => saveService.PrivacyConsentRecorded;

        public AdManager(
            ILocalSaveService saveService,
            AdMobConfigSO config = null,
            IAnalyticsService analytics = null,
            IAdPresenter presenter = null)
        {
            this.saveService = saveService ?? throw new ArgumentNullException(nameof(saveService));
            this.config = config;
            this.analytics = analytics ?? RuntimeServices.Analytics;
            this.presenter = presenter;
        }

        public void SetPresenter(IAdPresenter newPresenter)
        {
            presenter = newPresenter;
            RefreshBannerForScreen(bannerRequestedByScreen);
        }

        public bool IsAdFreeEffective(DateTime? utcNowOverride = null)
        {
            return saveService.IsAdFreeEffective(utcNowOverride ?? DateTime.UtcNow);
        }

        public void SetPrivacyConsent(bool consentGranted)
        {
            saveService.SetPrivacyConsentRecorded(consentGranted);
            RefreshBannerForScreen(bannerRequestedByScreen);
        }

        public void RefreshBannerForScreen(bool bannerAllowedOnCurrentScreen, DateTime? utcNowOverride = null)
        {
            bannerRequestedByScreen = bannerAllowedOnCurrentScreen;
            bool allowBanner = bannerAllowedOnCurrentScreen &&
                               (config == null || config.ShowHomeShopBanner) &&
                               !IsAdFreeEffective(utcNowOverride);

            if (allowBanner)
            {
                string unitId = config != null ? config.ActiveBannerUnitId : AdMobConfigSO.GoogleAndroidTestBannerId;
                presenter?.ShowBanner(unitId);
                IsBannerCurrentlyVisible = presenter != null;
            }
            else
            {
                presenter?.HideBanner();
                IsBannerCurrentlyVisible = false;
            }
        }

        public async Task<AdShowResult> ShowRewardedAdAsync(RewardedAdPlacement placement, DateTime? utcNowOverride = null)
        {
            if (presenter == null)
            {
                return new AdShowResult(false, false, false, 0, "Rewarded ad presenter unavailable.");
            }

            string placementName = placement.ToString();
            string unitId = config != null ? config.ActiveRewardedUnitId : AdMobConfigSO.GoogleAndroidTestRewardedId;
            int coinsReward = config != null ? config.RewardedCoinsAmount : 50;

            string rewardPrompt = placement switch
            {
                RewardedAdPlacement.ExtraCoins => $"Watch test rewarded ad to earn +{coinsReward} Coins",
                RewardedAdPlacement.ExtraChance => "Watch test rewarded ad to clear 1 tray trio and continue",
                RewardedAdPlacement.RewardedHint => "Watch test rewarded ad to earn +1 Hint",
                _ => "Watch test rewarded ad for reward"
            };

            analytics?.TrackEvent(AnalyticsEventNames.RewardedAdStarted, new Dictionary<string, string>
            {
                { "placement", placementName },
                { "ad_unit", unitId }
            });

            bool earned = await presenter.ShowRewardedAsync(unitId, rewardPrompt);
            DateTime completedUtc = utcNowOverride ?? DateTime.UtcNow;

            if (!earned)
            {
                return new AdShowResult(true, false, false, 0, "Ad closed early — no reward granted.");
            }

            // Record full-screen ad timestamp so an interstitial never fires immediately after
            saveService.RecordAdPolicyProgress(
                saveService.LevelsCompletedSinceInterstitial,
                completedUtc.ToString("O", CultureInfo.InvariantCulture));

            int grantedCoins = 0;
            if (placement == RewardedAdPlacement.ExtraCoins)
            {
                saveService.TryGrantRewardedAdCoinsOffline(coinsReward, out _);
                grantedCoins = coinsReward;
            }
            else if (placement == RewardedAdPlacement.RewardedHint)
            {
                saveService.TryGrantRewardedAdHintOffline(out _);
            }

            analytics?.TrackEvent(AnalyticsEventNames.RewardedAdCompleted, new Dictionary<string, string>
            {
                { "placement", placementName },
                { "coins_granted", grantedCoins.ToString() }
            });

            string msg = placement switch
            {
                RewardedAdPlacement.ExtraCoins => $"+{grantedCoins} Coins earned!",
                RewardedAdPlacement.ExtraChance => "Extra Chance unlocked!",
                RewardedAdPlacement.RewardedHint => "+1 Hint added to your inventory!",
                _ => "Reward granted!"
            };

            return new AdShowResult(true, true, false, grantedCoins, msg);
        }

        public async Task<AdShowResult> TryShowInterstitialAfterLevelAsync(int completedLevelNumber, DateTime? utcNowOverride = null)
        {
            DateTime now = utcNowOverride ?? DateTime.UtcNow;
            bool adFree = IsAdFreeEffective(now);

            int minLevel = config != null ? config.MinimumLevelForInterstitial : 2;
            int interval = config != null ? config.InterstitialIntervalLevels : 3;
            int cooldown = config != null ? config.PostFullScreenAdCooldownSeconds : 60;

            InterstitialDecision decision = AdFrequencyPolicy.EvaluateAfterLevelCompletion(
                completedLevelNumber,
                saveService.LevelsCompletedSinceInterstitial,
                adFree,
                saveService.LastFullScreenAdUtc,
                now,
                minLevel,
                interval,
                cooldown);

            if (!decision.ShouldShow)
            {
                saveService.RecordAdPolicyProgress(decision.UpdatedLevelsSinceInterstitial, null);
                return new AdShowResult(false, false, true, 0, decision.SuppressedReason);
            }

            if (presenter == null)
            {
                saveService.RecordAdPolicyProgress(decision.UpdatedLevelsSinceInterstitial, null);
                return new AdShowResult(false, false, false, 0, "Interstitial presenter unavailable.");
            }

            string unitId = config != null ? config.ActiveInterstitialUnitId : AdMobConfigSO.GoogleAndroidTestInterstitialId;
            await presenter.ShowInterstitialAsync(unitId);

            saveService.RecordAdPolicyProgress(0, now.ToString("O", CultureInfo.InvariantCulture));
            analytics?.TrackEvent(AnalyticsEventNames.InterstitialShown, new Dictionary<string, string>
            {
                { "level", completedLevelNumber.ToString() },
                { "ad_unit", unitId }
            });

            return new AdShowResult(true, false, false, 0, "Interstitial ad completed.");
        }
    }
}
