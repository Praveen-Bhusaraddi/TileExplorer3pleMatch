using System;
using System.Collections.Generic;
using TileExplorer.Levels;
using UnityEngine;

namespace TileExplorer.Persistence
{
    /// <summary>
    /// Handles safe schema migration from v1 Milestone 3 JSON saves to v2 VersionedSaveData.
    /// </summary>
    public static class SaveMigrationService
    {
        public static VersionedSaveData LoadOrMigrate(string rawV2Json, string rawV1Json, out bool migratedFromV1)
        {
            migratedFromV1 = false;

            if (!string.IsNullOrWhiteSpace(rawV2Json))
            {
                try
                {
                    VersionedSaveData parsedV2 = JsonUtility.FromJson<VersionedSaveData>(rawV2Json);
                    if (parsedV2 != null && parsedV2.highestUnlockedLevel >= 1)
                    {
                        Normalize(parsedV2);
                        return parsedV2;
                    }
                }
                catch
                {
                    // Corrupted v2 falls through to v1 or fresh save below.
                }
            }

            if (!string.IsNullOrWhiteSpace(rawV1Json))
            {
                try
                {
                    PlayerProgressSnapshot legacyV1 = JsonUtility.FromJson<PlayerProgressSnapshot>(rawV1Json);
                    if (legacyV1 != null && legacyV1.highestUnlockedLevel >= 1)
                    {
                        var upgraded = new VersionedSaveData
                        {
                            schemaVersion = VersionedSaveData.CurrentSchemaVersion,
                            highestUnlockedLevel = Math.Max(1, legacyV1.highestUnlockedLevel),
                            coins = Math.Max(0, legacyV1.coins),
                            audioEnabled = legacyV1.audioEnabled,
                            hapticsEnabled = legacyV1.hapticsEnabled,
                            completedLevels = legacyV1.completedLevels ?? new List<LevelRecord>()
                        };
                        Normalize(upgraded);
                        migratedFromV1 = true;
                        return upgraded;
                    }
                }
                catch
                {
                    // Corrupted legacy JSON recovers cleanly to default snapshot.
                }
            }

            var fresh = new VersionedSaveData();
            Normalize(fresh);
            return fresh;
        }

        private static void Normalize(VersionedSaveData data)
        {
            data.schemaVersion = VersionedSaveData.CurrentSchemaVersion;
            if (string.IsNullOrWhiteSpace(data.displayName))
            {
                data.displayName = "Explorer";
            }

            data.highestUnlockedLevel = Math.Max(1, data.highestUnlockedLevel);
            data.coins = Math.Max(0, data.coins);
            data.hints = Math.Max(0, data.hints);
            data.undos = Math.Max(0, data.undos);
            data.shuffles = Math.Max(0, data.shuffles);
            data.hammers = Math.Max(0, data.hammers);
            data.dailyRewardStreakDay = Math.Clamp(data.dailyRewardStreakDay, 0, 7);
            data.levelsCompletedSinceInterstitial = Math.Max(0, data.levelsCompletedSinceInterstitial);
            data.piggyBankCoins = Math.Clamp(data.piggyBankCoins, 0, 500);
            data.winStreak = Math.Max(0, data.winStreak);
            data.currentLevelFailures = Math.Max(0, data.currentLevelFailures);
            data.claimedStarChests = Math.Max(0, data.claimedStarChests);
            if (string.IsNullOrWhiteSpace(data.languageCode))
            {
                data.languageCode = "English";
            }
            data.lastWheelSpinUtcDate ??= string.Empty;
            data.premiumValidUntilUtc ??= string.Empty;
            data.lastDailyClaimUtcDate ??= string.Empty;
            data.lastFullScreenAdUtc ??= string.Empty;
            data.completedLevels ??= new List<LevelRecord>();
            data.pendingOperations ??= new List<PendingSyncOperation>();
            data.cloudSession ??= new CloudSessionSnapshot();
        }
    }
}
