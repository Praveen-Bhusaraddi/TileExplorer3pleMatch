using System.Collections.Generic;
using NUnit.Framework;
using TileExplorer.Board;
using TileExplorer.Editor;
using TileExplorer.Gameplay;
using TileExplorer.Tiles;
using UnityEditor;
using UnityEngine;

namespace TileExplorer.Tests.EditMode
{
    public sealed class MilestoneTwoSetupAndSolverTests
    {
        [Test]
        public void TileCatalogAndGameplayPrefab_AreConfigured()
        {
            TileCatalogSO catalog = AssetDatabase.LoadAssetAtPath<TileCatalogSO>(MilestoneTwoSandboxSetup.TileCatalogPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Definitions.Count, Is.EqualTo(18));

            for (int i = 0; i < catalog.Definitions.Count; i++)
            {
                TileDefinitionSO def = catalog.Definitions[i];
                Assert.That(def, Is.Not.Null);
                Assert.That(def.TileId, Is.EqualTo(i));
                Assert.That(def.IconSprite, Is.Not.Null);
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MilestoneTwoSandboxSetup.GameplayTilePrefabPath);
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.GetComponent<TileView>(), Is.Not.Null);
            Assert.That(prefab.GetComponent<BoxCollider>(), Is.Not.Null);

            var activeScene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            string previousScenePath = activeScene.path;
            var gameplayScene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                MilestoneTwoSandboxSetup.GameplayScenePath,
                UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
            {
                GameplaySceneController controller = null;
                foreach (GameObject root in gameplayScene.GetRootGameObjects())
                {
                    controller = root.GetComponentInChildren<GameplaySceneController>(true);
                    if (controller != null) break;
                }

                Assert.That(controller, Is.Not.Null);
                var so = new SerializedObject(controller);
                var tilePrefabObj = so.FindProperty("tilePrefab").objectReferenceValue as GameObject;
                Assert.That(tilePrefabObj, Is.Not.Null, "Gameplay.unity must have tilePrefab GameObject wired.");
                Assert.That(tilePrefabObj.GetComponent<TileView>(), Is.Not.Null);
                Assert.That(so.FindProperty("tileCatalog").objectReferenceValue, Is.Not.Null, "Gameplay.unity must have tileCatalog wired.");
            }
            finally
            {
                if (!string.IsNullOrEmpty(previousScenePath) && gameplayScene.IsValid())
                {
                    UnityEditor.SceneManagement.EditorSceneManager.CloseScene(gameplayScene, true);
                }
            }
        }

        [Test]
        public void SandboxLayout_HasValidMultiplesOfThree_AndIsSolvable()
        {
            List<TilePlacement> placements = GameplaySandboxLevelProvider.CreateDefaultSandboxPlacements();
            Assert.That(placements.Count, Is.EqualTo(27));

            var counts = new Dictionary<int, int>();
            for (int i = 0; i < placements.Count; i++)
            {
                int typeVal = placements[i].TypeId.Value;
                counts[typeVal] = counts.TryGetValue(typeVal, out int c) ? c + 1 : 1;
            }

            foreach (KeyValuePair<int, int> pair in counts)
            {
                Assert.That(pair.Value % 3, Is.EqualTo(0), $"TileType {pair.Key} count {pair.Value} is not divisible by 3.");
            }

            var board = new BoardModel(placements);
            var session = new GameSessionController(board);
            var visited = new HashSet<string>();
            var solutionMoves = new List<int>(27);

            bool solved = TrySolveDfs(session, visited, solutionMoves, 0);
            Assert.That(solved, Is.True, "Default Milestone 2 sandbox layout must be solvable.");
            Assert.That(solutionMoves.Count, Is.EqualTo(27));

            for (int i = 0; i < solutionMoves.Count; i++)
            {
                TileSelectResult step = session.TrySelectTile(solutionMoves[i]);
                Assert.That(step.Accepted, Is.True);
            }

            Assert.That(session.Outcome, Is.EqualTo(MatchOutcome.Won));
            Assert.That(session.Board.RemainingCount, Is.EqualTo(0));
            Assert.That(session.Tray.Count, Is.EqualTo(0));
        }

        private static bool TrySolveDfs(
            GameSessionController session,
            HashSet<string> visited,
            List<int> moveSequence,
            int depth)
        {
            if (session.Outcome == MatchOutcome.Won)
            {
                return true;
            }

            if (session.Outcome == MatchOutcome.Lost || depth > 40)
            {
                return false;
            }

            string stateKey = BuildStateKey(session);
            if (!visited.Add(stateKey))
            {
                return false;
            }

            var accessible = new List<BoardTileState>();
            session.Accessibility.GetAccessibleTiles(session.Board, accessible);

            accessible.Sort((a, b) =>
            {
                int scoreA = session.Tray.CountOfType(a.TypeId);
                int scoreB = session.Tray.CountOfType(b.TypeId);
                return scoreB.CompareTo(scoreA);
            });

            for (int i = 0; i < accessible.Count; i++)
            {
                int candidateId = accessible[i].InstanceId;
                GameSessionController branch = CloneSession(session);
                TileSelectResult move = branch.TrySelectTile(candidateId);
                if (!move.Accepted)
                {
                    continue;
                }

                moveSequence.Add(candidateId);
                if (TrySolveDfs(branch, visited, moveSequence, depth + 1))
                {
                    return true;
                }

                moveSequence.RemoveAt(moveSequence.Count - 1);
            }

            return false;
        }

        private static string BuildStateKey(GameSessionController session)
        {
            var chars = new List<int>(session.Board.AllTiles.Count + session.Tray.Count + 2);
            IReadOnlyList<BoardTileState> all = session.Board.AllTiles;
            for (int i = 0; i < all.Count; i++)
            {
                chars.Add(all[i].IsOnBoard ? all[i].TypeId.Value + 1 : 0);
            }

            chars.Add(-1);
            for (int i = 0; i < session.Tray.Entries.Count; i++)
            {
                chars.Add(session.Tray.Entries[i].TypeId.Value);
            }

            return string.Join(",", chars);
        }

        private static GameSessionController CloneSession(GameSessionController source)
        {
            var activePlacements = new List<TilePlacement>(source.Board.RemainingCount);
            IReadOnlyList<BoardTileState> all = source.Board.AllTiles;
            for (int i = 0; i < all.Count; i++)
            {
                BoardTileState t = all[i];
                if (t.IsOnBoard)
                {
                    activePlacements.Add(new TilePlacement(t.InstanceId, t.TypeId, t.Layer, t.GridX, t.GridY));
                }
            }

            var clonedBoard = new BoardModel(activePlacements);
            var clonedSession = new GameSessionController(clonedBoard);
            for (int i = 0; i < source.Tray.Entries.Count; i++)
            {
                clonedSession.Tray.Insert(source.Tray.Entries[i]);
            }

            return clonedSession;
        }
    }
}
