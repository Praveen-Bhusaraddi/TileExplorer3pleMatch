using System;
using System.Globalization;

namespace TileExplorer.Monetization
{
    public readonly struct InterstitialDecision
    {
        public bool ShouldShow { get; }
        public int UpdatedLevelsSinceInterstitial { get; }
        public string SuppressedReason { get; }

        public InterstitialDecision(bool shouldShow, int updatedLevelsSinceInterstitial, string suppressedReason)
        {
            ShouldShow = shouldShow;
            UpdatedLevelsSinceInterstitial = updatedLevelsSinceInterstitial;
            SuppressedReason = suppressedReason ?? string.Empty;
        }
    }

    /// <summary>
    /// Enforces Section 8.1 ad pacing rules:
    /// no forced ads on Level 1, capped frequency (default every 3 levels),
    /// cooldown after any full-screen ad, and complete suppression of forced ads when ad-free/premium is active.
    /// </summary>
    public static class AdFrequencyPolicy
    {
        public static InterstitialDecision EvaluateAfterLevelCompletion(
            int completedLevelNumber,
            int levelsCompletedSinceInterstitial,
            bool isAdFreeEffective,
            string lastFullScreenAdUtc,
            DateTime utcNow,
            int minLevel = 2,
            int intervalLevels = 3,
            int cooldownSeconds = 60)
        {
            if (isAdFreeEffective)
            {
                return new InterstitialDecision(false, 0, "ad_free_entitled");
            }

            if (completedLevelNumber < Math.Max(2, minLevel))
            {
                return new InterstitialDecision(false, 0, "before_first_interstitial_level");
            }

            int nextCount = Math.Max(0, levelsCompletedSinceInterstitial) + 1;
            int requiredInterval = Math.Max(1, intervalLevels);

            if (nextCount < requiredInterval)
            {
                return new InterstitialDecision(false, nextCount, "interval_not_reached");
            }

            if (TryParseUtc(lastFullScreenAdUtc, out DateTime lastAdUtc) &&
                (utcNow - lastAdUtc).TotalSeconds < Math.Max(0, cooldownSeconds))
            {
                return new InterstitialDecision(false, nextCount, "cooldown_active");
            }

            return new InterstitialDecision(true, 0, string.Empty);
        }

        public static bool TryParseUtc(string raw, out DateTime utcTime)
        {
            if (!string.IsNullOrWhiteSpace(raw) &&
                DateTimeOffset.TryParse(
                    raw,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out DateTimeOffset parsed))
            {
                utcTime = parsed.UtcDateTime;
                return true;
            }

            utcTime = DateTime.MinValue;
            return false;
        }
    }
}
