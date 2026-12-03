using System;
using System.Collections.Generic;
using NUnit.Framework;
using TileExplorer.Audio;
using TileExplorer.Board;
using TileExplorer.Core;
using TileExplorer.Editor;
using TileExplorer.Gameplay;
using TileExplorer.Levels;
using TileExplorer.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TileExplorer.Tests.EditMode
{
    public sealed class MilestoneThreeLevelAndAudioTests
    {
        [Test]
        public void LevelCatalog_HasAllCuratedLevels_AllValidAndSolvable()
        {
            LevelCatalogSO catalog = AssetDatabase.LoadAssetAtPath<LevelCatalogSO>(MilestoneThreeProjectSetup.LevelCatalogPath);
            Assert.That(catalog, Is.Not.Null, "LevelCatalog.asset must exist.");
            Assert.That(catalog.TotalLevels, Is.EqualTo(CuratedLevelPackBuilder.TotalLevelCount));

            var seenNumbers = new HashSet<int>();
            for (int i = 0; i < catalog.Levels.Count; i++)
            {
                LevelDefinitionSO level = catalog.Levels[i];
                Assert.That(level, Is.Not.Null);
                Assert.That(level.LevelNumber, Is.EqualTo(i + 1));
                Assert.That(seenNumbers.Add(level.LevelNumber), Is.True);

                DifficultyStage expectedStage = level.LevelNumber <= 10
                    ? DifficultyStage.Beginner
                    : (level.LevelNumber <= 20 ? DifficultyStage.Explorer : DifficultyStage.Adventurer);
                Assert.That(level.Stage, Is.EqualTo(expectedStage));

                List<TilePlacement> placements = level.ToTilePlacements();
                LevelValidationResult result = LevelValidator.Validate(placements);
                Assert.That(result.IsValid, Is.True, $"Level {level.LevelNumber} ({level.DisplayName}) invalid: {result.FailureReason}");
                Assert.That(result.IsSolvable, Is.True, $"Level {level.LevelNumber} ({level.DisplayName}) unsolvable: {result.FailureReason}");
                Assert.That(result.SolutionTileIds.Count, Is.EqualTo(placements.Count));
            }
        }

        [Test]
        public void LevelValidator_RejectsOverlapInvalidCountsAndBottleneckDeadlock()
        {
            // 1. Same-layer half-grid overlap
            var overlapping = new[]
            {
                new TilePlacement(1, new TileTypeId(0), 0, 0, 0),
                new TilePlacement(2, new TileTypeId(0), 0, 1, 0),
                new TilePlacement(3, new TileTypeId(0), 0, 4, 0)
            };
            LevelValidationResult overlapResult = LevelValidator.Validate(overlapping);
            Assert.That(overlapResult.IsValid, Is.False);

            // 2. Tile count not divisible by 3
            var badCount = new[]
            {
                new TilePlacement(1, new TileTypeId(0), 0, -2, 0),
                new TilePlacement(2, new TileTypeId(0), 0, 2, 0)
            };
            LevelValidationResult badCountResult = LevelValidator.Validate(badCount);
            Assert.That(badCountResult.IsValid, Is.False);

            // 3. Valid geometry + multiples of 3, yet unsolvable 8-type bottleneck above 16 locked tiles
            var deadlock = new List<TilePlacement>(24);
            int id = 1;
            int[] px = { -1, 1, -1, 1 };
            int[] py = { -1, -1, 1, 1 };
            int typeIndex = 0;
            for (int layer = 0; layer < 4; layer++)
            {
                for (int p = 0; p < 4; p++)
                {
                    deadlock.Add(new TilePlacement(id++, new TileTypeId(typeIndex % 8), layer, px[p], py[p]));
                    typeIndex++;
                }
            }

            for (int t = 0; t < 8; t++)
            {
                deadlock.Add(new TilePlacement(id++, new TileTypeId(t), 4 + t, 0, 0));
            }

            LevelValidationResult deadlockResult = LevelValidator.Validate(deadlock);
            Assert.That(deadlockResult.IsSolvable, Is.False);
            Assert.That(deadlockResult.IsValid, Is.False);
        }

        [Test]
        public void LocalLevelProgressService_TracksUnlocksStarsCoinsAndReset()
        {
            string backingStore = string.Empty;
            var service = new LocalLevelProgressService(() => backingStore, json => backingStore = json);

            Assert.That(service.HighestUnlockedLevel, Is.EqualTo(1));
            Assert.That(service.IsLevelUnlocked(1), Is.True);
            Assert.That(service.IsLevelUnlocked(2), Is.False);
            Assert.That(service.GetTotalStars(), Is.EqualTo(0));
            int startingCoins = service.Coins;

            service.CompleteLevel(1, starsEarned: 2, moveCount: 15, coinReward: 27, maxLevelCount: 30);
            Assert.That(service.GetStars(1), Is.EqualTo(2));
            Assert.That(service.GetBestMoves(1), Is.EqualTo(15));
            Assert.That(service.Coins, Is.EqualTo(startingCoins + 27));
            Assert.That(service.HighestUnlockedLevel, Is.EqualTo(2));
            Assert.That(service.IsLevelUnlocked(2), Is.True);

            // Replaying with fewer stars keeps higher star record; better stars upgrades it
            service.CompleteLevel(1, starsEarned: 1, moveCount: 20, coinReward: 27, maxLevelCount: 30);
            Assert.That(service.GetStars(1), Is.EqualTo(2));

            service.CompleteLevel(1, starsEarned: 3, moveCount: 12, coinReward: 27, maxLevelCount: 30);
            Assert.That(service.GetStars(1), Is.EqualTo(3));
            Assert.That(service.GetBestMoves(1), Is.EqualTo(12));

            // Reload from JSON store
            var reloaded = new LocalLevelProgressService(() => backingStore, json => backingStore = json);
            Assert.That(reloaded.GetStars(1), Is.EqualTo(3));
            Assert.That(reloaded.HighestUnlockedLevel, Is.EqualTo(2));

            reloaded.SetAudioEnabled(false);
            reloaded.SetHapticsEnabled(false);
            Assert.That(reloaded.AudioEnabled, Is.False);
            Assert.That(reloaded.HapticsEnabled, Is.False);

            reloaded.ResetProgress();
            Assert.That(reloaded.HighestUnlockedLevel, Is.EqualTo(1));
            Assert.That(reloaded.GetStars(1), Is.EqualTo(0));
        }

        [Test]
        public void AudioCatalogAndMilestoneThreeScenes_AreProperlyWired()
        {
            AudioCueCatalogSO audioCatalog = AssetDatabase.LoadAssetAtPath<AudioCueCatalogSO>(MilestoneThreeAudioGenerator.AudioCatalogPath);
            Assert.That(audioCatalog, Is.Not.Null);
            foreach (AudioCueId cue in Enum.GetValues(typeof(AudioCueId)))
            {
                Assert.That(audioCatalog.TryGetCue(cue, out AudioClip clip, out _), Is.True, $"Missing audio cue {cue}.");
                Assert.That(clip, Is.Not.Null, $"AudioClip null for cue {cue}.");
            }

            string prevPath = EditorSceneManager.GetActiveScene().path;

            // MainMenu
            var menuScene = EditorSceneManager.OpenScene(MilestoneThreeProjectSetup.MainMenuScenePath, OpenSceneMode.Additive);
            try
            {
                MainMenuController menu = null;
                foreach (GameObject root in menuScene.GetRootGameObjects())
                {
                    menu = root.GetComponentInChildren<MainMenuController>(true);
                    if (menu != null) break;
                }

                Assert.That(menu, Is.Not.Null);
                var so = new SerializedObject(menu);
                Assert.That(so.FindProperty("levelCatalog").objectReferenceValue, Is.Not.Null);
            }
            finally
            {
                if (!string.IsNullOrEmpty(prevPath) && menuScene.IsValid())
                {
                    EditorSceneManager.CloseScene(menuScene, true);
                }
            }

            // LevelMap
            var mapScene = EditorSceneManager.OpenScene(MilestoneThreeProjectSetup.LevelMapScenePath, OpenSceneMode.Additive);
            try
            {
                LevelMapController map = null;
                foreach (GameObject root in mapScene.GetRootGameObjects())
                {
                    map = root.GetComponentInChildren<LevelMapController>(true);
                    if (map != null) break;
                }

                Assert.That(map, Is.Not.Null);
                var so = new SerializedObject(map);
                Assert.That(so.FindProperty("levelCatalog").objectReferenceValue, Is.Not.Null);
                Assert.That(so.FindProperty("levelNodes").arraySize, Is.EqualTo(CuratedLevelPackBuilder.TotalLevelCount));
            }
            finally
            {
                if (!string.IsNullOrEmpty(prevPath) && mapScene.IsValid())
                {
                    EditorSceneManager.CloseScene(mapScene, true);
                }
            }

            // Gameplay
            var gpScene = EditorSceneManager.OpenScene(MilestoneTwoSandboxSetup.GameplayScenePath, OpenSceneMode.Additive);
            try
            {
                GameplaySceneController gp = null;
                foreach (GameObject root in gpScene.GetRootGameObjects())
                {
                    gp = root.GetComponentInChildren<GameplaySceneController>(true);
                    if (gp != null) break;
                }

                Assert.That(gp, Is.Not.Null);
                var so = new SerializedObject(gp);
                Assert.That(so.FindProperty("levelCatalog").objectReferenceValue, Is.Not.Null);
                Assert.That(so.FindProperty("audioCatalog").objectReferenceValue, Is.Not.Null);
            }
            finally
            {
                if (!string.IsNullOrEmpty(prevPath) && gpScene.IsValid())
                {
                    EditorSceneManager.CloseScene(gpScene, true);
                }
            }
        }
    }
}
