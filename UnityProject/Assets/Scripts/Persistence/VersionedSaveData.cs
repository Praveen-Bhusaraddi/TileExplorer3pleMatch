using System;
using System.Collections.Generic;
using TileExplorer.Levels;

namespace TileExplorer.Persistence
{
    public enum SaveOperationType
    {
        LevelComplete = 0,
        SpendCoins = 1,
        DailyReward = 2,
        GrantReward = 3
    }

    [Serializable]
    public sealed class PendingSyncOperation
    {
        public string operationId;
        public SaveOperationType operationType;
        public int levelNumber;
        public int starsEarned;
        public int moveCount;
        public int amount;
        public string reason;
        public string createdUtc;
    }

    [Serializable]
    public sealed class CloudSessionSnapshot
    {
        public string userId;
        public string email;
        public bool isAnonymous;
        public string accessToken;
        public string refreshToken;
        public long expiresAtUnixSeconds;

        public bool HasSession => !string.IsNullOrEmpty(userId) && !string.IsNullOrEmpty(accessToken);
    }

    /// <summary>
    /// Versioned schema (v3) local save storing progress, inventory, settings, session state,
    /// monetization entitlements, daily reward claims, ad policy counters, and offline sync queue safely.
    /// </summary>
    [Serializable]
    public sealed class VersionedSaveData
    {
        public const int CurrentSchemaVersion = 3;

        public int schemaVersion = CurrentSchemaVersion;
        public string displayName = "Explorer";
        public int highestUnlockedLevel = 1;
        public int coins = 100;
        public int hints = 3;
        public int undos = 3;
        public int shuffles = 2;
        public int hammers = 1;
        public bool audioEnabled = true;
        public bool hapticsEnabled = true;
        public bool removeAdsEntitled = false;
        public bool premiumPlusEntitled = false;
        public string premiumValidUntilUtc = string.Empty;
        public string lastDailyClaimUtcDate = string.Empty;
        public int dailyRewardStreakDay = 0;
        public int levelsCompletedSinceInterstitial = 0;
        public string lastFullScreenAdUtc = string.Empty;
        public bool privacyConsentRecorded = false;
        public List<LevelRecord> completedLevels = new List<LevelRecord>();
        public List<PendingSyncOperation> pendingOperations = new List<PendingSyncOperation>();
        public CloudSessionSnapshot cloudSession = new CloudSessionSnapshot();
    }
}
