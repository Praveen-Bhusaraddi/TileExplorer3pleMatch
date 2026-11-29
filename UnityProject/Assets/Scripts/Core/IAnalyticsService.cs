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
