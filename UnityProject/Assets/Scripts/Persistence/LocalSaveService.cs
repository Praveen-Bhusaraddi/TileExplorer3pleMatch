using System;
using System.Collections.Generic;
using TileExplorer.Core;
using TileExplorer.Levels;
using UnityEngine;

namespace TileExplorer.Persistence
{
    public interface ILocalSaveService : ILevelProgressService
    {
        VersionedSaveData Snapshot { get; }
        int Hints { get; }
        int Undos { get; }
        int Shuffles { get; }
        int Hammers { get; }
        string DisplayName { get; }
        bool MusicEnabled { get; }
        bool NotificationsEnabled { get; }
        bool ColorFriendlyMode { get; }
        string LanguageCode { get; }
        int PiggyBankCoins { get; }
        int WinStreak { get; }
        bool IsFirstTryBonusActive { get; }
        int ClaimedStarChests { get; }
        int PendingOperationCount { get; }
        CloudSessionSnapshot CloudSession { get; }
        bool RemoveAdsEntitled { get; }
        bool PremiumPlusEntitled { get; }
        string PremiumValidUntilUtc { get; }
        string LastDailyClaimUtcDate { get; }
        int DailyRewardStreakDay { get; }
        int LevelsCompletedSinceInterstitial { get; }
        string LastFullScreenAdUtc { get; }
        bool PrivacyConsentRecorded { get; }

        void SetMusicEnabled(bool enabled);
        void SetNotificationsEnabled(bool enabled);
        void SetColorFriendlyMode(bool enabled);
        void SetLanguageCode(string languageCode);
        bool TryConsumeHint();
        bool TryConsumeUndo();
        bool TryConsumeShuffle();
        bool TryConsumeHammer();
        void DepositPiggyAndAdvanceStreak(int baseCoinReward, bool firstTrySuccess, out int bonusCoinsGranted, out int piggyDeposited);
        void RecordLevelFailure();
        bool TryClaimPiggyBank(out int claimedCoins);
        bool CanClaimStarChest(out int requiredStars);
        bool TryClaimStarChest(out int coinsGranted, out int boostGranted);
        bool CanSpinWheelToday(DateTime utcNow);
        bool TryRecordDailyWheelSpin(DateTime utcNow, int coinsGranted, int hintsGranted, int undosGranted, int shufflesGranted);

        void SetDisplayName(string name);
        void SetCloudSession(CloudSessionSnapshot session);
        void ClearCloudSession();

        bool TrySpendCoinsLocally(int amount, string reason, out string idempotencyKey);
        void EnqueueOperation(PendingSyncOperation operation);
        bool RemovePendingOperation(string operationId);
        void ReconcileFromCloud(
            int cloudHighestUnlocked,
            int cloudCoins,
            bool authoritativeCoinsAvailable,
            IReadOnlyList<LevelRecord> cloudRecords,
            string cloudDisplayName = null);
        void ApplyAuthoritativeCoins(int serverCoins);
        void ApplyInventoryDelta(int coinDelta, int hintsDelta, int undosDelta, int shufflesDelta, int hammersDelta);
        bool IsPremiumActive(DateTime utcNow);
        bool IsAdFreeEffective(DateTime utcNow);
        bool CanClaimDailyReward(DateTime utcNow);
        int GetNextDailyRewardDay();
        bool TryClaimDailyRewardOffline(
            DateTime utcNow,
            int coinsGranted,
            int hintsGranted,
            int shufflesGranted,
            int hammersGranted,
            out int claimedDay,
            out string idempotencyKey);
        bool TryGrantRewardedAdCoinsOffline(int coinsGranted, out string idempotencyKey);
        bool TryGrantRewardedAdHintOffline(out string idempotencyKey);
        void RecordAdPolicyProgress(int levelsCompletedSinceInterstitial, string lastFullScreenAdUtc);
        void SetPrivacyConsentRecorded(bool consentGranted);
        void ApplyAuthoritativeMonetizationState(
            int serverCoins,
            int serverHints,
            int serverUndos,
            int serverShuffles,
            int serverHammers,
            bool applyServerInventory,
            bool removeAdsLifetime,
            bool premiumPlus,
            string premiumValidUntilUtc,
            bool dailyClaimedToday,
            int nextDailyDay,
            DateTime utcNow);
    }

    /// <summary>
    /// Versioned local-first persistence service supporting seamless v1->v2 migration,
    /// offline mutation queuing with idempotency keys, and monotonic cloud conflict resolution.
    /// </summary>
    public sealed class LocalSaveService : ILocalSaveService
    {
        public const string DefaultV2StorageKey = "TileExplorer.LocalSave.v2";

        private readonly Func<string> loadV2Json;
        private readonly Func<string> loadLegacyV1Json;
        private readonly Action<string> saveV2Json;
        private VersionedSaveData data;

        public VersionedSaveData Snapshot => data;
        public int HighestUnlockedLevel => data.highestUnlockedLevel;
        public int Coins => data.coins;
        public int Hints => data.hints;
        public int Undos => data.undos;
        public int Shuffles => data.shuffles;
        public int Hammers => data.hammers;
        public string DisplayName => data.displayName;
        public bool AudioEnabled => data.audioEnabled;
        public bool HapticsEnabled => data.hapticsEnabled;
        public bool MusicEnabled => data.musicEnabled;
        public bool NotificationsEnabled => data.notificationsEnabled;
        public bool ColorFriendlyMode => data.colorFriendlyMode;
        public string LanguageCode => string.IsNullOrWhiteSpace(data.languageCode) ? "English" : data.languageCode;
        public int PiggyBankCoins => data.piggyBankCoins;
        public int WinStreak => data.winStreak;
        public bool IsFirstTryBonusActive => data.currentLevelFailures == 0;
        public int ClaimedStarChests => data.claimedStarChests;
        public int PendingOperationCount => data.pendingOperations.Count;
        public CloudSessionSnapshot CloudSession => data.cloudSession;
        public bool RemoveAdsEntitled => data.removeAdsEntitled;
        public bool PremiumPlusEntitled => data.premiumPlusEntitled;
        public string PremiumValidUntilUtc => data.premiumValidUntilUtc;
        public string LastDailyClaimUtcDate => data.lastDailyClaimUtcDate;
        public int DailyRewardStreakDay => data.dailyRewardStreakDay;
        public int LevelsCompletedSinceInterstitial => data.levelsCompletedSinceInterstitial;
        public string LastFullScreenAdUtc => data.lastFullScreenAdUtc;
        public bool PrivacyConsentRecorded => data.privacyConsentRecorded;

        public LocalSaveService(
            Func<string> loadV2Callback = null,
            Action<string> saveV2Callback = null,
            Func<string> loadV1Callback = null)
        {
            loadV2Json = loadV2Callback ?? (() => PlayerPrefs.GetString(DefaultV2StorageKey, string.Empty));
            loadLegacyV1Json = loadV1Callback ?? (() => PlayerPrefs.GetString(LocalLevelProgressService.DefaultStorageKey, string.Empty));
            saveV2Json = saveV2Callback ?? (json =>
            {
                PlayerPrefs.SetString(DefaultV2StorageKey, json);
                PlayerPrefs.Save();
            });

            LoadOrInitialize();
        }

        public int GetStars(int levelNumber)
        {
            LevelRecord rec = FindRecord(levelNumber);
            return rec != null ? rec.starsEarned : 0;
        }

        public int GetBestMoves(int levelNumber)
        {
            LevelRecord rec = FindRecord(levelNumber);
            return rec != null ? rec.bestMoves : 0;
        }

        public int GetTotalStars()
        {
            int sum = 0;
            for (int i = 0; i < data.completedLevels.Count; i++)
            {
                sum += Math.Clamp(data.completedLevels[i].starsEarned, 0, 3);
            }

            return sum;
        }

        public bool IsLevelUnlocked(int levelNumber)
        {
            return levelNumber >= 1 && levelNumber <= data.highestUnlockedLevel;
        }

        public void CompleteLevel(int levelNumber, int starsEarned, int moveCount, int coinReward, int maxLevelCount = 30)
        {
            int clampedStars = Math.Clamp(starsEarned, 1, 3);
            int safeMoves = Math.Max(1, moveCount);
            LevelRecord rec = FindRecord(levelNumber);
            bool firstClear = rec == null;

            if (rec == null)
            {
                rec = new LevelRecord
                {
                    levelNumber = levelNumber,
                    starsEarned = clampedStars,
                    bestMoves = safeMoves
                };
                data.completedLevels.Add(rec);
            }
            else
            {
                if (clampedStars > rec.starsEarned)
                {
                    rec.starsEarned = clampedStars;
                }

                if (rec.bestMoves <= 0 || safeMoves < rec.bestMoves)
                {
                    rec.bestMoves = safeMoves;
                }
            }

            int optimisticCoins = firstClear ? Math.Max(0, coinReward) : Math.Max(0, coinReward / 4);
            data.coins += optimisticCoins;

            if (levelNumber >= data.highestUnlockedLevel && data.highestUnlockedLevel < maxLevelCount)
            {
                data.highestUnlockedLevel = Math.Min(maxLevelCount, levelNumber + 1);
            }

            data.pendingOperations.Add(new PendingSyncOperation
            {
                operationId = Guid.NewGuid().ToString("N"),
                operationType = SaveOperationType.LevelComplete,
                levelNumber = levelNumber,
                starsEarned = clampedStars,
                moveCount = safeMoves,
                createdUtc = DateTime.UtcNow.ToString("O")
            });

            Persist();
        }

        public void SetAudioEnabled(bool enabled)
        {
            data.audioEnabled = enabled;
            RuntimeServices.Audio.SetSoundEnabled(enabled);
            Persist();
        }

        public void SetHapticsEnabled(bool enabled)
        {
            data.hapticsEnabled = enabled;
            RuntimeServices.Haptics.SetHapticsEnabled(enabled);
            Persist();
        }

        public void SetMusicEnabled(bool enabled)
        {
            data.musicEnabled = enabled;
            Persist();
        }

        public void SetNotificationsEnabled(bool enabled)
        {
            data.notificationsEnabled = enabled;
            Persist();
        }

        public void SetColorFriendlyMode(bool enabled)
        {
            data.colorFriendlyMode = enabled;
            Persist();
        }

        public void SetLanguageCode(string languageCode)
        {
            if (string.IsNullOrWhiteSpace(languageCode)) return;
            data.languageCode = languageCode.Trim();
            Persist();
        }

        public bool TryConsumeHint()
        {
            if (data.hints <= 0) return false;
            data.hints--;
            Persist();
            return true;
        }

        public bool TryConsumeUndo()
        {
            if (data.undos <= 0) return false;
            data.undos--;
            Persist();
            return true;
        }

        public bool TryConsumeShuffle()
        {
            if (data.shuffles <= 0) return false;
            data.shuffles--;
            Persist();
            return true;
        }

        public bool TryConsumeHammer()
        {
            if (data.hammers <= 0) return false;
            data.hammers--;
            Persist();
            return true;
        }

        public void DepositPiggyAndAdvanceStreak(int baseCoinReward, bool firstTrySuccess, out int bonusCoinsGranted, out int piggyDeposited)
        {
            bonusCoinsGranted = 0;
            if (firstTrySuccess && data.currentLevelFailures == 0 && data.winStreak > 0)
            {
                bonusCoinsGranted = Math.Max(0, baseCoinReward);
                data.coins += bonusCoinsGranted;
            }

            if (firstTrySuccess && data.currentLevelFailures == 0)
            {
                data.winStreak++;
            }
            else
            {
                data.winStreak = 1;
            }

            data.currentLevelFailures = 0;

            int depositWanted = Math.Max(10, Math.Max(0, baseCoinReward) / 2);
            int before = data.piggyBankCoins;
            data.piggyBankCoins = Math.Min(500, before + depositWanted);
            piggyDeposited = data.piggyBankCoins - before;
            Persist();
        }

        public void RecordLevelFailure()
        {
            data.winStreak = 0;
            data.currentLevelFailures++;
            Persist();
        }

        public bool TryClaimPiggyBank(out int claimedCoins)
        {
            if (data.piggyBankCoins < 100)
            {
                claimedCoins = 0;
                return false;
            }

            claimedCoins = data.piggyBankCoins;
            data.coins += claimedCoins;
            data.piggyBankCoins = 0;
            Persist();
            return true;
        }

        public bool CanClaimStarChest(out int requiredStars)
        {
            requiredStars = (data.claimedStarChests + 1) * 15;
            return GetTotalStars() >= requiredStars;
        }

        public bool TryClaimStarChest(out int coinsGranted, out int boostGranted)
        {
            if (!CanClaimStarChest(out _))
            {
                coinsGranted = 0;
                boostGranted = 0;
                return false;
            }

            data.claimedStarChests++;
            coinsGranted = 100;
            boostGranted = 1;
            data.coins += coinsGranted;
            data.undos += 1;
            data.hints += 1;
            data.shuffles += 1;
            Persist();
            return true;
        }

        public bool CanSpinWheelToday(DateTime utcNow)
        {
            string todayKey = utcNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            return !string.Equals(data.lastWheelSpinUtcDate, todayKey, StringComparison.Ordinal);
        }

        public bool TryRecordDailyWheelSpin(DateTime utcNow, int coinsGranted, int hintsGranted, int undosGranted, int shufflesGranted)
        {
            data.lastWheelSpinUtcDate = utcNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            data.coins += Math.Max(0, coinsGranted);
            data.hints += Math.Max(0, hintsGranted);
            data.undos += Math.Max(0, undosGranted);
            data.shuffles += Math.Max(0, shufflesGranted);
            Persist();
            return true;
        }

        public void ResetProgress()
        {
            bool keepAudio = data.audioEnabled;
            bool keepHaptics = data.hapticsEnabled;
            CloudSessionSnapshot keepSession = data.cloudSession;
            string keepName = data.displayName;
            bool keepRemoveAds = data.removeAdsEntitled;
            bool keepPremium = data.premiumPlusEntitled;
            string keepPremiumUntil = data.premiumValidUntilUtc;
            bool keepConsent = data.privacyConsentRecorded;

            data = new VersionedSaveData
            {
                audioEnabled = keepAudio,
                hapticsEnabled = keepHaptics,
                cloudSession = keepSession ?? new CloudSessionSnapshot(),
                displayName = string.IsNullOrWhiteSpace(keepName) ? "Explorer" : keepName,
                removeAdsEntitled = keepRemoveAds,
                premiumPlusEntitled = keepPremium,
                premiumValidUntilUtc = keepPremiumUntil ?? string.Empty,
                privacyConsentRecorded = keepConsent
            };
            Persist();
        }

        public void SetDisplayName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return;
            }

            string trimmed = name.Trim();
            data.displayName = trimmed.Length > 40 ? trimmed.Substring(0, 40) : trimmed;
            Persist();
        }

        public void SetCloudSession(CloudSessionSnapshot session)
        {
            data.cloudSession = session ?? new CloudSessionSnapshot();
            Persist();
        }

        public void ClearCloudSession()
        {
            data.cloudSession = new CloudSessionSnapshot();
            Persist();
        }

        public bool TrySpendCoinsLocally(int amount, string reason, out string idempotencyKey)
        {
            if (amount <= 0 || data.coins < amount)
            {
                idempotencyKey = string.Empty;
                return false;
            }

            data.coins -= amount;
            idempotencyKey = Guid.NewGuid().ToString("N");
            data.pendingOperations.Add(new PendingSyncOperation
            {
                operationId = idempotencyKey,
                operationType = SaveOperationType.SpendCoins,
                amount = amount,
                reason = string.IsNullOrWhiteSpace(reason) ? "spend" : reason,
                createdUtc = DateTime.UtcNow.ToString("O")
            });
            Persist();
            return true;
        }

        public void EnqueueOperation(PendingSyncOperation operation)
        {
            if (operation == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(operation.operationId))
            {
                operation.operationId = Guid.NewGuid().ToString("N");
            }

            for (int i = 0; i < data.pendingOperations.Count; i++)
            {
                if (data.pendingOperations[i].operationId == operation.operationId)
                {
                    return;
                }
            }

            data.pendingOperations.Add(operation);
            Persist();
        }

        public bool RemovePendingOperation(string operationId)
        {
            for (int i = 0; i < data.pendingOperations.Count; i++)
            {
                if (data.pendingOperations[i].operationId == operationId)
                {
                    data.pendingOperations.RemoveAt(i);
                    Persist();
                    return true;
                }
            }

            return false;
        }

        public void ReconcileFromCloud(
            int cloudHighestUnlocked,
            int cloudCoins,
            bool authoritativeCoinsAvailable,
            IReadOnlyList<LevelRecord> cloudRecords,
            string cloudDisplayName = null)
        {
            if (cloudHighestUnlocked > data.highestUnlockedLevel)
            {
                data.highestUnlockedLevel = Math.Min(CuratedLevelPackBuilder.TotalLevelCount, cloudHighestUnlocked);
            }

            if (cloudRecords != null)
            {
                for (int i = 0; i < cloudRecords.Count; i++)
                {
                    LevelRecord remote = cloudRecords[i];
                    if (remote == null || remote.levelNumber < 1)
                    {
                        continue;
                    }

                    LevelRecord local = FindRecord(remote.levelNumber);
                    if (local == null)
                    {
                        data.completedLevels.Add(new LevelRecord
                        {
                            levelNumber = remote.levelNumber,
                            starsEarned = Math.Clamp(remote.starsEarned, 1, 3),
                            bestMoves = Math.Max(1, remote.bestMoves)
                        });
                    }
                    else
                    {
                        if (remote.starsEarned > local.starsEarned)
                        {
                            local.starsEarned = Math.Clamp(remote.starsEarned, 1, 3);
                        }

                        if (remote.bestMoves > 0 && (local.bestMoves <= 0 || remote.bestMoves < local.bestMoves))
                        {
                            local.bestMoves = remote.bestMoves;
                        }
                    }
                }
            }

            if (authoritativeCoinsAvailable && cloudCoins >= 0 && data.pendingOperations.Count == 0)
            {
                data.coins = cloudCoins;
            }

            if (!string.IsNullOrWhiteSpace(cloudDisplayName))
            {
                data.displayName = cloudDisplayName.Trim();
            }

            Persist();
        }

        public void ApplyAuthoritativeCoins(int serverCoins)
        {
            if (serverCoins >= 0)
            {
                data.coins = serverCoins;
                Persist();
            }
        }

        public void ApplyInventoryDelta(int coinDelta, int hintsDelta, int undosDelta, int shufflesDelta, int hammersDelta)
        {
            data.coins = Math.Max(0, data.coins + coinDelta);
            data.hints = Math.Max(0, data.hints + hintsDelta);
            data.undos = Math.Max(0, data.undos + undosDelta);
            data.shuffles = Math.Max(0, data.shuffles + shufflesDelta);
            data.hammers = Math.Max(0, data.hammers + hammersDelta);
            Persist();
        }

        public bool IsPremiumActive(DateTime utcNow)
        {
            if (!data.premiumPlusEntitled)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(data.premiumValidUntilUtc))
            {
                return true;
            }

            if (DateTimeOffset.TryParse(
                data.premiumValidUntilUtc,
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal,
                out DateTimeOffset validUntil))
            {
                return validUntil.UtcDateTime > utcNow;
            }

            return false;
        }

        public bool IsAdFreeEffective(DateTime utcNow)
        {
            return data.removeAdsEntitled || IsPremiumActive(utcNow);
        }

        public bool CanClaimDailyReward(DateTime utcNow)
        {
            string todayKey = utcNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            return !string.Equals(data.lastDailyClaimUtcDate, todayKey, StringComparison.Ordinal);
        }

        public int GetNextDailyRewardDay()
        {
            int next = (Math.Max(0, data.dailyRewardStreakDay) % 7) + 1;
            return next;
        }

        public bool TryClaimDailyRewardOffline(
            DateTime utcNow,
            int coinsGranted,
            int hintsGranted,
            int shufflesGranted,
            int hammersGranted,
            out int claimedDay,
            out string idempotencyKey)
        {
            if (!CanClaimDailyReward(utcNow))
            {
                claimedDay = Math.Max(1, data.dailyRewardStreakDay);
                idempotencyKey = string.Empty;
                return false;
            }

            claimedDay = GetNextDailyRewardDay();
            data.dailyRewardStreakDay = claimedDay;
            data.lastDailyClaimUtcDate = utcNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            data.coins = Math.Max(0, data.coins + Math.Max(0, coinsGranted));
            data.hints = Math.Max(0, data.hints + Math.Max(0, hintsGranted));
            data.shuffles = Math.Max(0, data.shuffles + Math.Max(0, shufflesGranted));
            data.hammers = Math.Max(0, data.hammers + Math.Max(0, hammersGranted));

            idempotencyKey = Guid.NewGuid().ToString("N");
            data.pendingOperations.Add(new PendingSyncOperation
            {
                operationId = idempotencyKey,
                operationType = SaveOperationType.DailyReward,
                createdUtc = utcNow.ToString("O")
            });

            Persist();
            return true;
        }

        public bool TryGrantRewardedAdCoinsOffline(int coinsGranted, out string idempotencyKey)
        {
            data.coins = Math.Max(0, data.coins + Math.Max(0, coinsGranted));
            idempotencyKey = Guid.NewGuid().ToString("N");
            data.pendingOperations.Add(new PendingSyncOperation
            {
                operationId = idempotencyKey,
                operationType = SaveOperationType.GrantReward,
                reason = "rewarded_ad_coins",
                amount = Math.Max(0, coinsGranted),
                createdUtc = DateTime.UtcNow.ToString("O")
            });
            Persist();
            return true;
        }

        public bool TryGrantRewardedAdHintOffline(out string idempotencyKey)
        {
            data.hints = Math.Max(0, data.hints + 1);
            idempotencyKey = Guid.NewGuid().ToString("N");
            data.pendingOperations.Add(new PendingSyncOperation
            {
                operationId = idempotencyKey,
                operationType = SaveOperationType.GrantReward,
                reason = "rewarded_ad_hint",
                amount = 1,
                createdUtc = DateTime.UtcNow.ToString("O")
            });
            Persist();
            return true;
        }

        public void RecordAdPolicyProgress(int levelsCompletedSinceInterstitial, string lastFullScreenAdUtc)
        {
            data.levelsCompletedSinceInterstitial = Math.Max(0, levelsCompletedSinceInterstitial);
            if (!string.IsNullOrWhiteSpace(lastFullScreenAdUtc))
            {
                data.lastFullScreenAdUtc = lastFullScreenAdUtc;
            }

            Persist();
        }

        public void SetPrivacyConsentRecorded(bool consentGranted)
        {
            data.privacyConsentRecorded = consentGranted;
            Persist();
        }

        public void ApplyAuthoritativeMonetizationState(
            int serverCoins,
            int serverHints,
            int serverUndos,
            int serverShuffles,
            int serverHammers,
            bool applyServerInventory,
            bool removeAdsLifetime,
            bool premiumPlus,
            string premiumValidUntilUtc,
            bool dailyClaimedToday,
            int nextDailyDay,
            DateTime utcNow)
        {
            if (applyServerInventory && data.pendingOperations.Count == 0)
            {
                if (serverCoins >= 0) data.coins = serverCoins;
                if (serverHints >= 0) data.hints = serverHints;
                if (serverUndos >= 0) data.undos = serverUndos;
                if (serverShuffles >= 0) data.shuffles = serverShuffles;
                if (serverHammers >= 0) data.hammers = serverHammers;
            }

            data.removeAdsEntitled = removeAdsLifetime;
            data.premiumPlusEntitled = premiumPlus;
            data.premiumValidUntilUtc = premiumValidUntilUtc ?? string.Empty;

            if (dailyClaimedToday)
            {
                data.lastDailyClaimUtcDate = utcNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            }

            if (nextDailyDay >= 1 && nextDailyDay <= 7)
            {
                // Keep streak coherent with server's next reward day: previous claimed day is (nextDailyDay - 1) mod 7
                data.dailyRewardStreakDay = dailyClaimedToday || nextDailyDay > 1
                    ? ((nextDailyDay + 5) % 7) + 1
                    : 0;
            }

            Persist();
        }

        private LevelRecord FindRecord(int levelNumber)
        {
            for (int i = 0; i < data.completedLevels.Count; i++)
            {
                if (data.completedLevels[i].levelNumber == levelNumber)
                {
                    return data.completedLevels[i];
                }
            }

            return null;
        }

        private void LoadOrInitialize()
        {
            string rawV2 = loadV2Json?.Invoke();
            string rawV1 = loadLegacyV1Json?.Invoke();
            data = SaveMigrationService.LoadOrMigrate(rawV2, rawV1, out bool migrated);
            if (string.IsNullOrWhiteSpace(rawV2) || migrated)
            {
                Persist();
            }
        }

        private void Persist()
        {
            data.schemaVersion = VersionedSaveData.CurrentSchemaVersion;
            saveV2Json?.Invoke(JsonUtility.ToJson(data));
            LevelSessionBridge.NotifyProgressChanged();
        }
    }
}
