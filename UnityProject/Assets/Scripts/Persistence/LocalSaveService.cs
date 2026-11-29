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
        int PendingOperationCount { get; }
        CloudSessionSnapshot CloudSession { get; }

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
        public int PendingOperationCount => data.pendingOperations.Count;
        public CloudSessionSnapshot CloudSession => data.cloudSession;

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

        public void ResetProgress()
        {
            bool keepAudio = data.audioEnabled;
            bool keepHaptics = data.hapticsEnabled;
            CloudSessionSnapshot keepSession = data.cloudSession;
            string keepName = data.displayName;

            data = new VersionedSaveData
            {
                audioEnabled = keepAudio,
                hapticsEnabled = keepHaptics,
                cloudSession = keepSession ?? new CloudSessionSnapshot(),
                displayName = string.IsNullOrWhiteSpace(keepName) ? "Explorer" : keepName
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
        }
    }
}
