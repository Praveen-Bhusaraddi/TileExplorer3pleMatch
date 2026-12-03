using System;
using UnityEngine;

namespace TileExplorer.Monetization
{
    /// <summary>
    /// Client-safe AdMob configuration holding official Google Mobile Ads test IDs by default
    /// and remotely tunable ad frequency caps matching Section 8.1 policy.
    /// Never click live production ads during development.
    /// </summary>
    [CreateAssetMenu(fileName = "AdMobConfig", menuName = "TileExplorer/Monetization/AdMob Config")]
    public sealed class AdMobConfigSO : ScriptableObject
    {
        // Official Google Mobile Ads sample/test IDs
        public const string GoogleAndroidTestAppId = "ca-app-pub-3940256099942544~3347511713";
        public const string GoogleIosTestAppId = "ca-app-pub-3940256099942544~1458002511";
        public const string GoogleTestUnitPrefix = "ca-app-pub-3940256099942544/";

        public const string GoogleAndroidTestBannerId = "ca-app-pub-3940256099942544/6300978111";
        public const string GoogleAndroidTestInterstitialId = "ca-app-pub-3940256099942544/1033173712";
        public const string GoogleAndroidTestRewardedId = "ca-app-pub-3940256099942544/5224354917";

        public const string GoogleIosTestBannerId = "ca-app-pub-3940256099942544/2934735716";
        public const string GoogleIosTestInterstitialId = "ca-app-pub-3940256099942544/4411468910";
        public const string GoogleIosTestRewardedId = "ca-app-pub-3940256099942544/1712485313";

        [Header("Safety & Environment")]
        [SerializeField] private bool useTestAdsOnly = true;

        [Header("Android Test / Configured Ad Units")]
        [SerializeField] private string androidAppId = GoogleAndroidTestAppId;
        [SerializeField] private string androidBannerUnitId = GoogleAndroidTestBannerId;
        [SerializeField] private string androidInterstitialUnitId = GoogleAndroidTestInterstitialId;
        [SerializeField] private string androidRewardedUnitId = GoogleAndroidTestRewardedId;

        [Header("iOS Test / Configured Ad Units")]
        [SerializeField] private string iosAppId = GoogleIosTestAppId;
        [SerializeField] private string iosBannerUnitId = GoogleIosTestBannerId;
        [SerializeField] private string iosInterstitialUnitId = GoogleIosTestInterstitialId;
        [SerializeField] private string iosRewardedUnitId = GoogleIosTestRewardedId;

        [Header("Frequency Policy (Section 8.1)")]
        [SerializeField, Min(1)] private int minimumLevelForInterstitial = 2;
        [SerializeField, Min(1)] private int interstitialIntervalLevels = 3;
        [SerializeField, Min(0)] private int postFullScreenAdCooldownSeconds = 60;
        [SerializeField, Min(1)] private int rewardedCoinsAmount = 50;
        [SerializeField] private bool showHomeShopBanner = true;

        public bool UseTestAdsOnly => useTestAdsOnly;
        public int MinimumLevelForInterstitial => Math.Max(1, minimumLevelForInterstitial);
        public int InterstitialIntervalLevels => Math.Max(1, interstitialIntervalLevels);
        public int PostFullScreenAdCooldownSeconds => Math.Max(0, postFullScreenAdCooldownSeconds);
        public int RewardedCoinsAmount => Math.Max(1, rewardedCoinsAmount);
        public bool ShowHomeShopBanner => showHomeShopBanner;

        public string ActiveBannerUnitId =>
            Application.platform == RuntimePlatform.IPhonePlayer ? iosBannerUnitId : androidBannerUnitId;

        public string ActiveInterstitialUnitId =>
            Application.platform == RuntimePlatform.IPhonePlayer ? iosInterstitialUnitId : androidInterstitialUnitId;

        public string ActiveRewardedUnitId =>
            Application.platform == RuntimePlatform.IPhonePlayer ? iosRewardedUnitId : androidRewardedUnitId;

        public static bool IsOfficialGoogleTestUnit(string unitId)
        {
            return !string.IsNullOrWhiteSpace(unitId) &&
                   unitId.Trim().StartsWith(GoogleTestUnitPrefix, StringComparison.Ordinal);
        }

        public bool AreAllConfiguredUnitsTestIds()
        {
            return IsOfficialGoogleTestUnit(androidBannerUnitId) &&
                   IsOfficialGoogleTestUnit(androidInterstitialUnitId) &&
                   IsOfficialGoogleTestUnit(androidRewardedUnitId) &&
                   IsOfficialGoogleTestUnit(iosBannerUnitId) &&
                   IsOfficialGoogleTestUnit(iosInterstitialUnitId) &&
                   IsOfficialGoogleTestUnit(iosRewardedUnitId);
        }

        public void ConfigureDefaultsEditorOnly()
        {
            useTestAdsOnly = true;
            androidAppId = GoogleAndroidTestAppId;
            androidBannerUnitId = GoogleAndroidTestBannerId;
            androidInterstitialUnitId = GoogleAndroidTestInterstitialId;
            androidRewardedUnitId = GoogleAndroidTestRewardedId;
            iosAppId = GoogleIosTestAppId;
            iosBannerUnitId = GoogleIosTestBannerId;
            iosInterstitialUnitId = GoogleIosTestInterstitialId;
            iosRewardedUnitId = GoogleIosTestRewardedId;
            minimumLevelForInterstitial = 2;
            interstitialIntervalLevels = 3;
            postFullScreenAdCooldownSeconds = 60;
            rewardedCoinsAmount = 50;
            showHomeShopBanner = true;
        }

        public void SetPacingForShippingOrTestingEditorOnly(
            int minLevel,
            int intervalLevels,
            int cooldownSeconds,
            int rewardedCoins = 50,
            bool enableBanners = true)
        {
            minimumLevelForInterstitial = Math.Max(1, minLevel);
            interstitialIntervalLevels = Math.Max(1, intervalLevels);
            postFullScreenAdCooldownSeconds = Math.Max(0, cooldownSeconds);
            rewardedCoinsAmount = Math.Max(1, rewardedCoins);
            showHomeShopBanner = enableBanners;
        }

        private void OnValidate()
        {
            if (useTestAdsOnly && !AreAllConfiguredUnitsTestIds())
            {
                Debug.LogWarning("[AdMobConfigSO] Non-test ad unit detected while UseTestAdsOnly is true. Reverting to Google official test IDs.");
                ConfigureDefaultsEditorOnly();
            }
        }
    }
}
