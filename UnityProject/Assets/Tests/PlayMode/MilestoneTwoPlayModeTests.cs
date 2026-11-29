using System.Collections;
using NUnit.Framework;
using TileExplorer.Board;
using TileExplorer.Gameplay;
using TileExplorer.Tiles;
using TileExplorer.Utilities;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TileExplorer.Tests.PlayMode
{
    public sealed class MilestoneTwoPlayModeTests
    {
        [UnityTest]
        public IEnumerator ComponentPool_PrewarmsAndReusesTileViews()
        {
            var prefabGo = new GameObject("PoolTilePrefab");
            prefabGo.SetActive(false);
            TileView prefabView = prefabGo.AddComponent<TileView>();

            var parentGo = new GameObject("PoolContainer");
            var pool = new ComponentPool<TileView>(
                prefabView,
                parentGo.transform,
                prewarmCount: 3,
                onRelease: v => v.ResetForPool());

            Assert.That(pool.AvailableCount, Is.EqualTo(3));

            TileView first = pool.Get();
            Assert.That(first.gameObject.activeSelf, Is.True);
            Assert.That(pool.AvailableCount, Is.EqualTo(2));

            pool.Release(first);
            Assert.That(first.gameObject.activeSelf, Is.False);
            Assert.That(pool.AvailableCount, Is.EqualTo(3));

            TileView reused = pool.Get();
            Assert.That(reused, Is.SameAs(first));

            yield return null;
            Object.Destroy(parentGo);
            Object.Destroy(prefabGo);
        }

        [UnityTest]
        public IEnumerator GameplayScene_InitializesSandboxAndResolvesMovesToVictory()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync("Gameplay", LoadSceneMode.Single);
            Assert.That(loadOp, Is.Not.Null);
            while (!loadOp.isDone)
            {
                yield return null;
            }

            yield return null;

            GameplaySceneController controller = Object.FindFirstObjectByType<GameplaySceneController>();
            Assert.That(controller, Is.Not.Null);
            Assert.That(controller.Session, Is.Not.Null);
            Assert.That(controller.ActiveLevelTileCount, Is.GreaterThan(0));
            Assert.That(controller.Session.Board.RemainingCount, Is.EqualTo(controller.ActiveLevelTileCount));
            Assert.That(Object.FindObjectsByType<TileView>(FindObjectsSortMode.None).Length, Is.EqualTo(controller.ActiveLevelTileCount));
            Assert.That(controller.Session.Tray.Count, Is.EqualTo(0));
            Assert.That(controller.Session.Outcome, Is.EqualTo(MatchOutcome.Playing));

            // Explicitly verify the 27-tile 3-layer sandbox preset also initializes cleanly
            controller.StartSandboxLevel();
            yield return null;
            Assert.That(controller.Session.Board.RemainingCount, Is.EqualTo(27));
            Assert.That(Object.FindObjectsByType<TileView>(FindObjectsSortMode.None).Length, Is.EqualTo(27));

            // Load a minimal 3-tile playable board directly via StartSandboxLevel and complete it
            controller.StartSandboxLevel(new[]
            {
                new TilePlacement(1, new TileTypeId(0), 0, -2, 0),
                new TilePlacement(2, new TileTypeId(0), 0, 0, 0),
                new TilePlacement(3, new TileTypeId(0), 0, 2, 0)
            });

            yield return null;
            Assert.That(controller.Session.Board.RemainingCount, Is.EqualTo(3));
            Assert.That(controller.Session.TryUseHint().Success, Is.True);

            Assert.That(controller.Session.TrySelectTile(1).Accepted, Is.True);
            Assert.That(controller.Session.CanUndo, Is.True);
            Assert.That(controller.Session.TryUseUndo().Success, Is.True);
            Assert.That(controller.Session.Tray.Count, Is.EqualTo(0));

            Assert.That(controller.Session.TrySelectTile(1).Accepted, Is.True);
            Assert.That(controller.Session.TrySelectTile(2).Accepted, Is.True);
            Assert.That(controller.Session.TrySelectTile(3).OutcomeAfterMove, Is.EqualTo(MatchOutcome.Won));
            Assert.That(controller.Session.Outcome, Is.EqualTo(MatchOutcome.Won));
        }
    }
}
