using System;
using System.Collections.Generic;
using TileExplorer.Core;
using UnityEngine;

namespace TileExplorer.Levels
{
    [Serializable]
    public sealed class LevelRecord
    {
        public int levelNumber;
        public int starsEarned;
        public int bestMoves;
    }

    [Serializable]
    public sealed class PlayerProgressSnapshot
    {
        public int schemaVersion = 1;
        public int highestUnlockedLevel = 1;
        public int coins = 100;
        public bool audioEnabled = true;
        public bool hapticsEnabled = true;
        public List<LevelRecord> completedLevels = new List<LevelRecord>();
    }

    /// <summary>
    /// Local-first progression and preference store (abstracted behind ILevelProgressService for Milestone 4 Supabase sync).
    /// </summary>
    public interface ILevelProgressService
    {
        int HighestUnlockedLevel { get; }
        int Coins { get; }
        bool AudioEnabled { get; }
        bool HapticsEnabled { get; }

        int GetStars(int levelNumber);
        int GetBestMoves(int levelNumber);
        int GetTotalStars();
        bool IsLevelUnlocked(int levelNumber);

        void CompleteLevel(int levelNumber, int starsEarned, int moveCount, int coinReward, int maxLevelCount = 30);
        void SetAudioEnabled(bool enabled);
        void SetHapticsEnabled(bool enabled);
        void ResetProgress();
    }

    /// <summary>
    /// Pure C# local progression implementation with pluggable persistence callback (PlayerPrefs or in-memory for tests).
    /// </summary>
    public sealed class LocalLevelProgressService : ILevelProgressService
    {
        public const string DefaultStorageKey = "TileExplorer.LocalProgress.v1";

        private readonly Func<string> loadJson;
        private readonly Action<string> saveJson;
        private PlayerProgressSnapshot snapshot;

        public int HighestUnlockedLevel => snapshot.highestUnlockedLevel;
        public int Coins => snapshot.coins;
        public bool AudioEnabled => snapshot.audioEnabled;
        public bool HapticsEnabled => snapshot.hapticsEnabled;

        public LocalLevelProgressService(Func<string> loadCallback = null, Action<string> saveCallback = null)
        {
            loadJson = loadCallback ?? (() => PlayerPrefs.GetString(DefaultStorageKey, string.Empty));
            saveJson = saveCallback ?? (json =>
            {
                PlayerPrefs.SetString(DefaultStorageKey, json);
                PlayerPrefs.Save();
            });

            LoadOrCreate();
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
            for (int i = 0; i < snapshot.completedLevels.Count; i++)
            {
                sum += Mathf.Clamp(snapshot.completedLevels[i].starsEarned, 0, 3);
            }

            return sum;
        }

        public bool IsLevelUnlocked(int levelNumber)
        {
            return levelNumber >= 1 && levelNumber <= snapshot.highestUnlockedLevel;
        }

        public void CompleteLevel(int levelNumber, int starsEarned, int moveCount, int coinReward, int maxLevelCount = 30)
        {
            int clampedStars = Mathf.Clamp(starsEarned, 1, 3);
            LevelRecord rec = FindRecord(levelNumber);
            bool firstClear = rec == null;
            if (rec == null)
            {
                rec = new LevelRecord
                {
                    levelNumber = levelNumber,
                    starsEarned = clampedStars,
                    bestMoves = Mathf.Max(1, moveCount)
                };
                snapshot.completedLevels.Add(rec);
            }
            else
            {
                if (clampedStars > rec.starsEarned)
                {
                    rec.starsEarned = clampedStars;
                }

                if (moveCount > 0 && (rec.bestMoves <= 0 || moveCount < rec.bestMoves))
                {
                    rec.bestMoves = moveCount;
                }
            }

            if (firstClear)
            {
                snapshot.coins += Mathf.Max(0, coinReward);
            }
            else
            {
                snapshot.coins += Mathf.Max(0, coinReward / 4);
            }

            if (levelNumber >= snapshot.highestUnlockedLevel && snapshot.highestUnlockedLevel < maxLevelCount)
            {
                snapshot.highestUnlockedLevel = Math.Min(maxLevelCount, levelNumber + 1);
            }

            Persist();
        }

        public void SetAudioEnabled(bool enabled)
        {
            snapshot.audioEnabled = enabled;
            RuntimeServices.Audio.SetSoundEnabled(enabled);
            Persist();
        }

        public void SetHapticsEnabled(bool enabled)
        {
            snapshot.hapticsEnabled = enabled;
            RuntimeServices.Haptics.SetHapticsEnabled(enabled);
            Persist();
        }

        public void ResetProgress()
        {
            bool keepAudio = snapshot.audioEnabled;
            bool keepHaptics = snapshot.hapticsEnabled;
            snapshot = new PlayerProgressSnapshot
            {
                audioEnabled = keepAudio,
                hapticsEnabled = keepHaptics
            };
            Persist();
        }

        private LevelRecord FindRecord(int levelNumber)
        {
            for (int i = 0; i < snapshot.completedLevels.Count; i++)
            {
                if (snapshot.completedLevels[i].levelNumber == levelNumber)
                {
                    return snapshot.completedLevels[i];
                }
            }

            return null;
        }

        private void LoadOrCreate()
        {
            string raw = loadJson?.Invoke();
            if (!string.IsNullOrWhiteSpace(raw))
            {
                try
                {
                    PlayerProgressSnapshot loaded = JsonUtility.FromJson<PlayerProgressSnapshot>(raw);
                    if (loaded != null && loaded.highestUnlockedLevel >= 1)
                    {
                        loaded.completedLevels ??= new List<LevelRecord>();
                        snapshot = loaded;
                        return;
                    }
                }
                catch
                {
                    // Corrupted local JSON recovers cleanly to default snapshot.
                }
            }

            snapshot = new PlayerProgressSnapshot();
            Persist();
        }

        private void Persist()
        {
            string json = JsonUtility.ToJson(snapshot);
            saveJson?.Invoke(json);
            LevelSessionBridge.NotifyProgressChanged();
        }
    }
}
