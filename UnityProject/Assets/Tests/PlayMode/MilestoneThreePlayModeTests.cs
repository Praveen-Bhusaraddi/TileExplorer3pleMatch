using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TileExplorer.Board;
using TileExplorer.Core;
using TileExplorer.Gameplay;
using TileExplorer.Levels;
using TileExplorer.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TileExplorer.Tests.PlayMode
{
    public sealed class MilestoneThreePlayModeTests
    {
        private ILevelProgressService originalProgress;

        [SetUp]
        public void SetUp()
        {
            originalProgress = LevelSessionBridge.Progress;
            string store = string.Empty;
            LevelSessionBridge.Progress = new LocalLevelProgressService(() => store, json => store = json);
            LevelSessionBridge.ClearSelection();
        }

        [TearDown]
        public void TearDown()
        {
            LevelSessionBridge.ClearSelection();
            LevelSessionBridge.Progress = originalProgress;
            RuntimeServices.Audio = new NullAudioService();
            RuntimeServices.Haptics = new NullHapticsService();
        }

        [UnityTest]
        public IEnumerator MainMenu_LevelMap_And_GameplayLevel1_CompleteLoop()
        {
            // 1. MainMenu loads and displays Level 1 progress
            AsyncOperation menuLoad = SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
            Assert.That(menuLoad, Is.Not.Null);
            while (!menuLoad.isDone) yield return null;
            yield return null;

            MainMenuController menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(menu, Is.Not.Null);
            Assert.That(RuntimeServices.StateController.CurrentState, Is.EqualTo(GameState.MainMenu));

            // 2. LevelMap loads all 30 nodes
            AsyncOperation mapLoad = SceneManager.LoadSceneAsync("LevelMap", LoadSceneMode.Single);
            Assert.That(mapLoad, Is.Not.Null);
            while (!mapLoad.isDone) yield return null;
            yield return null;

            LevelMapController map = Object.FindFirstObjectByType<LevelMapController>();
            Assert.That(map, Is.Not.Null);
            Assert.That(Object.FindObjectsByType<LevelNodeView>(FindObjectsSortMode.None).Length, Is.EqualTo(CuratedLevelPackBuilder.TotalLevelCount));

            // 3. Load Gameplay on Level 1 and solve cleanly using LevelValidator solution
            LevelSessionBridge.SelectLevelForPlay(1, LevelSessionBridge.ActiveCatalog);
            AsyncOperation gpLoad = SceneManager.LoadSceneAsync("Gameplay", LoadSceneMode.Single);
            Assert.That(gpLoad, Is.Not.Null);
            while (!gpLoad.isDone) yield return null;
            yield return null;

            GameplaySceneController gameplay = Object.FindFirstObjectByType<GameplaySceneController>();
            Assert.That(gameplay, Is.Not.Null);
            Assert.That(gameplay.ActiveLevelNumber, Is.EqualTo(1));
            Assert.That(gameplay.ActiveLevelDefinition, Is.Not.Null);
            Assert.That(gameplay.Session.Board.RemainingCount, Is.EqualTo(12));

            List<TilePlacement> placements = gameplay.ActiveLevelDefinition.ToTilePlacements();
            LevelValidationResult validation = LevelValidator.Validate(placements);
            Assert.That(validation.IsSolvable, Is.True);

            for (int i = 0; i < validation.SolutionTileIds.Count; i++)
            {
                TileSelectResult move = gameplay.Session.TrySelectTile(validation.SolutionTileIds[i]);
                Assert.That(move.Accepted, Is.True);
            }

            Assert.That(gameplay.Session.Outcome, Is.EqualTo(MatchOutcome.Won));
            int stars = gameplay.ActiveLevelDefinition.ComputeStars(gameplay.Session.MoveCount);
            LevelSessionBridge.Progress.CompleteLevel(
                gameplay.ActiveLevelDefinition.LevelNumber,
                stars,
                gameplay.Session.MoveCount,
                gameplay.ActiveLevelDefinition.CoinReward,
                30);

            Assert.That(LevelSessionBridge.Progress.GetStars(1), Is.EqualTo(3));
            Assert.That(LevelSessionBridge.Progress.IsLevelUnlocked(2), Is.True);
        }
    }
}
