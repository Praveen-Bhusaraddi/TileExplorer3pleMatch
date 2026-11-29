using System;
using System.Collections.Generic;
using NUnit.Framework;
using TileExplorer.Board;
using TileExplorer.Boosters;
using TileExplorer.Gameplay;
using TileExplorer.Matching;
using TileExplorer.Tray;

namespace TileExplorer.Tests.EditMode
{
    public sealed class CoreGameplayEngineTests
    {
        private static readonly TileTypeId TypeA = new TileTypeId(0);
        private static readonly TileTypeId TypeB = new TileTypeId(1);
        private static readonly TileTypeId TypeC = new TileTypeId(2);
        private static readonly TileTypeId TypeD = new TileTypeId(3);
        private static readonly TileTypeId TypeE = new TileTypeId(4);

        [Test]
        public void Accessibility_UpperHalfOffsetBlocksLowerTilesUntilCleared()
        {
            var board = new BoardModel(new[]
            {
                new TilePlacement(1, TypeA, 0, 0, 0),
                new TilePlacement(2, TypeA, 0, 2, 0),
                new TilePlacement(3, TypeA, 0, 4, 0),
                new TilePlacement(4, TypeB, 1, 1, 0) // half-offset overlaps tile 1 and tile 2, not tile 3
            });

            var accessibility = new TileAccessibilityService();
            Assert.That(accessibility.IsTileAccessible(board, 1), Is.False);
            Assert.That(accessibility.IsTileAccessible(board, 2), Is.False);
            Assert.That(accessibility.IsTileAccessible(board, 3), Is.True);
            Assert.That(accessibility.IsTileAccessible(board, 4), Is.True);

            Assert.That(board.TryRemoveFromBoard(4, out _), Is.True);
            Assert.That(accessibility.IsTileAccessible(board, 1), Is.True);
            Assert.That(accessibility.IsTileAccessible(board, 2), Is.True);
        }

        [Test]
        public void TrayModel_EnforcesCapacitySevenAndGroupsIdenticalTypes()
        {
            var tray = new TrayModel();
            Assert.That(TrayModel.Capacity, Is.EqualTo(7));

            tray.Insert(new TrayEntry(1, TypeA, 0, 0, 0));
            tray.Insert(new TrayEntry(2, TypeB, 0, 2, 0));
            int groupedIndex = tray.Insert(new TrayEntry(3, TypeA, 0, 4, 0));

            Assert.That(groupedIndex, Is.EqualTo(1));
            Assert.That(tray.Entries[0].InstanceId, Is.EqualTo(1));
            Assert.That(tray.Entries[1].InstanceId, Is.EqualTo(3));
            Assert.That(tray.Entries[2].InstanceId, Is.EqualTo(2));

            tray.Insert(new TrayEntry(4, TypeC, 0, 6, 0));
            tray.Insert(new TrayEntry(5, TypeD, 0, 8, 0));
            tray.Insert(new TrayEntry(6, TypeE, 0, 10, 0));
            tray.Insert(new TrayEntry(7, TypeB, 0, 12, 0));

            Assert.That(tray.IsFull, Is.True);
            Assert.Throws<InvalidOperationException>(() => tray.Insert(new TrayEntry(8, TypeC, 0, 14, 0)));
        }

        [Test]
        public void MatchResolver_RemovesExactlyThreeMatchingInstancesAndPreservesOthers()
        {
            var tray = new TrayModel();
            tray.Insert(new TrayEntry(10, TypeA, 0, 0, 0));
            tray.Insert(new TrayEntry(11, TypeB, 0, 2, 0));
            tray.Insert(new TrayEntry(12, TypeA, 0, 4, 0));
            tray.Insert(new TrayEntry(13, TypeC, 0, 6, 0));
            tray.Insert(new TrayEntry(14, TypeA, 0, 8, 0));

            var resolver = new MatchResolver();
            MatchResolutionResult result = resolver.ResolveFirstTriple(tray);

            Assert.That(result.HasMatch, Is.True);
            Assert.That(result.MatchedTypeId, Is.EqualTo(TypeA));
            Assert.That(new[] { result.FirstInstanceId, result.SecondInstanceId, result.ThirdInstanceId },
                Is.EquivalentTo(new[] { 10, 12, 14 }));
            Assert.That(tray.Count, Is.EqualTo(2));
            Assert.That(tray.ContainsInstance(11), Is.True);
            Assert.That(tray.ContainsInstance(13), Is.True);
        }

        [Test]
        public void Session_CoveredTileIsRejected_AndSeventhSlotMatchPreventsLoss()
        {
            var board = new BoardModel(new[]
            {
                new TilePlacement(1, TypeA, 0, 0, 0),
                new TilePlacement(2, TypeA, 1, 0, 0), // covers tile 1
                new TilePlacement(3, TypeA, 0, 2, 0),
                new TilePlacement(4, TypeB, 0, 4, 0),
                new TilePlacement(5, TypeB, 0, 6, 0),
                new TilePlacement(6, TypeC, 0, 8, 0),
                new TilePlacement(7, TypeD, 0, 10, 0),
                new TilePlacement(8, TypeB, 0, 12, 0),
                new TilePlacement(9, TypeC, 0, 14, 0),
                new TilePlacement(10, TypeC, 0, 16, 0),
                new TilePlacement(11, TypeD, 0, 18, 0),
                new TilePlacement(12, TypeD, 0, 20, 0)
            });

            var session = new GameSessionController(board);

            // Tile 1 is covered by Tile 2 -> must reject
            TileSelectResult blockedAttempt = session.TrySelectTile(1);
            Assert.That(blockedAttempt.Accepted, Is.False);
            Assert.That(session.Tray.Count, Is.EqualTo(0));

            // Fill 6 slots: B, B, C, D, A(2), A(3) -> then 7th slot gets A(1) and resolves triple!
            Assert.That(session.TrySelectTile(4).Accepted, Is.True);
            Assert.That(session.TrySelectTile(5).Accepted, Is.True);
            Assert.That(session.TrySelectTile(6).Accepted, Is.True);
            Assert.That(session.TrySelectTile(7).Accepted, Is.True);
            Assert.That(session.TrySelectTile(2).Accepted, Is.True);
            Assert.That(session.TrySelectTile(3).Accepted, Is.True);
            Assert.That(session.Tray.Count, Is.EqualTo(6));
            Assert.That(session.Outcome, Is.EqualTo(MatchOutcome.Playing));

            // Now tile 1 is uncovered; tapping it as 7th tile must match A,A,A and NOT lose
            TileSelectResult seventhMatch = session.TrySelectTile(1);
            Assert.That(seventhMatch.Accepted, Is.True);
            Assert.That(seventhMatch.MatchResult.HasMatch, Is.True);
            Assert.That(session.Tray.Count, Is.EqualTo(4));
            Assert.That(session.Outcome, Is.EqualTo(MatchOutcome.Playing));
        }

        [Test]
        public void Session_VictoryAndDefeatTriggerExactlyOnce()
        {
            var winBoard = new BoardModel(new[]
            {
                new TilePlacement(1, TypeA, 0, 0, 0),
                new TilePlacement(2, TypeA, 0, 2, 0),
                new TilePlacement(3, TypeA, 0, 4, 0)
            });

            var winSession = new GameSessionController(winBoard);
            int winEvents = 0;
            winSession.OutcomeReached += outcome =>
            {
                if (outcome == MatchOutcome.Won) winEvents++;
            };

            Assert.That(winSession.TrySelectTile(1).OutcomeAfterMove, Is.EqualTo(MatchOutcome.Playing));
            Assert.That(winSession.TrySelectTile(2).OutcomeAfterMove, Is.EqualTo(MatchOutcome.Playing));
            Assert.That(winSession.TrySelectTile(3).OutcomeAfterMove, Is.EqualTo(MatchOutcome.Won));
            Assert.That(winEvents, Is.EqualTo(1));
            Assert.That(winSession.TryUseHint().Success, Is.False);
            Assert.That(winSession.TryUseShuffle().Success, Is.False);

            var loseBoard = new BoardModel(new[]
            {
                new TilePlacement(1, TypeA, 0, 0, 0),
                new TilePlacement(2, TypeA, 0, 2, 0),
                new TilePlacement(3, TypeB, 0, 4, 0),
                new TilePlacement(4, TypeB, 0, 6, 0),
                new TilePlacement(5, TypeC, 0, 8, 0),
                new TilePlacement(6, TypeC, 0, 10, 0),
                new TilePlacement(7, TypeD, 0, 12, 0),
                new TilePlacement(8, TypeD, 0, 14, 0)
            });

            var loseSession = new GameSessionController(loseBoard);
            int loseEvents = 0;
            loseSession.OutcomeReached += outcome =>
            {
                if (outcome == MatchOutcome.Lost) loseEvents++;
            };

            for (int id = 1; id <= 7; id++)
            {
                loseSession.TrySelectTile(id);
            }

            Assert.That(loseSession.Outcome, Is.EqualTo(MatchOutcome.Lost));
            Assert.That(loseEvents, Is.EqualTo(1));
            Assert.That(loseSession.TrySelectTile(8).Accepted, Is.False);
            Assert.That(loseSession.TryUseUndo().Success, Is.False);
        }

        [Test]
        public void InputLock_BlocksActionsWhileNestedLocksAreHeld()
        {
            var board = new BoardModel(new[]
            {
                new TilePlacement(1, TypeA, 0, 0, 0),
                new TilePlacement(2, TypeA, 0, 2, 0),
                new TilePlacement(3, TypeA, 0, 4, 0)
            });
            var session = new GameSessionController(board);

            using (session.InputLock.Acquire())
            {
                using (session.InputLock.Acquire())
                {
                    Assert.That(session.TrySelectTile(1).Accepted, Is.False);
                    Assert.That(session.TryUseHint().Success, Is.False);
                }

                // Still locked at depth 1
                Assert.That(session.InputLock.IsLocked, Is.True);
                Assert.That(session.TrySelectTile(1).Accepted, Is.False);
            }

            Assert.That(session.InputLock.IsLocked, Is.False);
            Assert.That(session.TrySelectTile(1).Accepted, Is.True);
        }

        [Test]
        public void Undo_RestoresTileAndReBlocksCoveredTilesWithoutResurrectingMatchedTriples()
        {
            var board = new BoardModel(new[]
            {
                new TilePlacement(1, TypeB, 0, 0, 0),
                new TilePlacement(2, TypeA, 1, 0, 0), // covers tile 1
                new TilePlacement(3, TypeA, 0, 2, 0),
                new TilePlacement(4, TypeA, 0, 4, 0),
                new TilePlacement(5, TypeB, 0, 6, 0),
                new TilePlacement(6, TypeB, 0, 8, 0)
            });
            var session = new GameSessionController(board);

            // Tap 5 (TypeB) -> tray: [5]
            Assert.That(session.TrySelectTile(5).Accepted, Is.True);
            // Match 2, 3, 4 (TypeA) -> tray still has [5], and tile 1 becomes accessible
            Assert.That(session.TrySelectTile(2).Accepted, Is.True);
            Assert.That(session.TrySelectTile(3).Accepted, Is.True);
            Assert.That(session.TrySelectTile(4).MatchResult.HasMatch, Is.True);
            Assert.That(session.IsTileAccessible(1), Is.True);

            // Undo must skip matched triple (2,3,4) and return tile 5 to board
            Assert.That(session.CanUndo, Is.True);
            UndoResult undo = session.TryUseUndo();
            Assert.That(undo.Success, Is.True);
            Assert.That(undo.RestoredInstanceId, Is.EqualTo(5));
            Assert.That(session.Tray.Count, Is.EqualTo(0));
            Assert.That(board.TryGetTile(5, out BoardTileState tile5) && tile5.IsOnBoard, Is.True);
            Assert.That(session.CanUndo, Is.False);

            // Tap 6 then undo -> restores 6; if we tap 2 (covers 1) and undo 2, 1 must become blocked again
            var stackedBoard = new BoardModel(new[]
            {
                new TilePlacement(10, TypeB, 0, 0, 0),
                new TilePlacement(11, TypeA, 1, 0, 0)
            });
            var stackSession = new GameSessionController(stackedBoard);
            stackSession.TrySelectTile(11);
            Assert.That(stackSession.IsTileAccessible(10), Is.True);
            Assert.That(stackSession.TryUseUndo().Success, Is.True);
            Assert.That(stackSession.IsTileAccessible(10), Is.False);
        }

        [Test]
        public void Hint_Shuffle_And_Hammer_PreserveCountsAndBoardIntegrity()
        {
            var board = new BoardModel(new[]
            {
                new TilePlacement(1, TypeA, 0, 0, 0),
                new TilePlacement(2, TypeA, 0, 2, 0),
                new TilePlacement(3, TypeA, 0, 4, 0),
                new TilePlacement(4, TypeB, 0, 6, 0),
                new TilePlacement(5, TypeB, 0, 8, 0),
                new TilePlacement(6, TypeB, 0, 10, 0),
                new TilePlacement(7, TypeC, 1, 0, 0), // covers tile 1
                new TilePlacement(8, TypeC, 0, 12, 0),
                new TilePlacement(9, TypeC, 0, 14, 0)
            });

            var session = new GameSessionController(board, randomProvider: new SeededRandomProvider(42));

            // Put two TypeB in tray -> Hint must recommend remaining TypeB (id 6)
            session.TrySelectTile(4);
            session.TrySelectTile(5);
            HintResult hint = session.TryUseHint();
            Assert.That(hint.Success, Is.True);
            Assert.That(hint.SuggestedTypeId, Is.EqualTo(TypeB));
            Assert.That(hint.SuggestedInstanceId, Is.EqualTo(6));

            // Shuffle preserves exact active board tile count (7) and type totals
            ShuffleResult shuffle = session.TryUseShuffle();
            Assert.That(shuffle.Success, Is.True);
            Assert.That(shuffle.ShuffledCount, Is.EqualTo(7));
            Assert.That(board.RemainingCount, Is.EqualTo(7));

            // Covered tile 1 cannot be hammered directly
            Assert.That(session.TryUseHammer(1).Success, Is.False);
        }

        [Test]
        public void Hammer_RemovesTargetAndTwoPartnersFromTrayFirst_OrFromBoard()
        {
            var board = new BoardModel(new[]
            {
                new TilePlacement(1, TypeA, 0, 0, 0),
                new TilePlacement(2, TypeA, 0, 2, 0),
                new TilePlacement(3, TypeA, 0, 4, 0),
                new TilePlacement(4, TypeB, 0, 6, 0),
                new TilePlacement(5, TypeB, 0, 8, 0),
                new TilePlacement(6, TypeB, 0, 10, 0)
            });

            var session = new GameSessionController(board);
            session.TrySelectTile(4);
            session.TrySelectTile(5);
            Assert.That(session.Tray.Count, Is.EqualTo(2));

            // Hammering accessible TypeB (id 6) clears id 6 from board + 2 TypeB partners from tray
            HammerResult trayPartnerHammer = session.TryUseHammer(6);
            Assert.That(trayPartnerHammer.Success, Is.True);
            Assert.That(trayPartnerHammer.ClearedTypeId, Is.EqualTo(TypeB));
            Assert.That(trayPartnerHammer.RemovedFromTrayIds, Is.EquivalentTo(new[] { 4, 5 }));
            Assert.That(trayPartnerHammer.RemovedFromBoardIds, Is.EquivalentTo(new[] { 6 }));
            Assert.That(session.Tray.Count, Is.EqualTo(0));
            Assert.That(session.CanUndo, Is.False);

            // Hammering accessible TypeA (id 1) clears all 3 remaining TypeA tiles from board and wins
            HammerResult boardOnlyHammer = session.TryUseHammer(1);
            Assert.That(boardOnlyHammer.Success, Is.True);
            Assert.That(boardOnlyHammer.RemovedFromBoardIds.Count, Is.EqualTo(3));
            Assert.That(session.Outcome, Is.EqualTo(MatchOutcome.Won));
        }
    }
}
