using System.Collections.Generic;

namespace TileExplorer.Core
{
    /// <summary>
    /// Product analytics event names matching Section 10 specification.
    /// </summary>
    public static class AnalyticsEventNames
    {
        public const string GameStart = "game_start";
        public const string TutorialStarted = "tutorial_started";
        public const string TutorialCompleted = "tutorial_completed";
        public const string LevelStart = "level_start";
        public const string LevelComplete = "level_complete";
        public const string LevelFailed = "level_failed";
        public const string BoosterUsed = "booster_used";
        public const string RewardedAdStarted = "rewarded_ad_started";
        public const string RewardedAdCompleted = "rewarded_ad_completed";
        public const string InterstitialShown = "interstitial_shown";
        public const string ShopOpened = "shop_opened";
        public const string PurchaseStarted = "purchase_started";
        public const string PurchaseSuccess = "purchase_success";
        public const string SubscriptionStarted = "subscription_started";
        public const string SubscriptionCancelled = "subscription_cancelled";
    }

    public interface IAnalyticsService
    {
        void TrackEvent(string eventName, IReadOnlyDictionary<string, string> properties = null);
    }

    public sealed class NullAnalyticsService : IAnalyticsService
    {
        public void TrackEvent(string eventName, IReadOnlyDictionary<string, string> properties = null)
        {
        }
    }
}
