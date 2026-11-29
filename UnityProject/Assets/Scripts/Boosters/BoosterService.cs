using System;
using System.Collections.Generic;
using TileExplorer.Board;
using TileExplorer.Tray;

namespace TileExplorer.Boosters
{
    public interface IBoosterService
    {
        HintResult EvaluateHint(BoardModel board, TrayModel tray, ITileAccessibilityService accessibility);
        bool CanUndo(BoardModel board, TrayModel tray, Stack<int> undoStack);
        UndoResult TryUndo(BoardModel board, TrayModel tray, Stack<int> undoStack);
        ShuffleResult TryShuffle(BoardModel board, IRandomProvider randomProvider);
        HammerResult TryHammer(
            BoardModel board,
            TrayModel tray,
            ITileAccessibilityService accessibility,
            Stack<int> undoStack,
            int? targetBoardInstanceId = null);
        HammerResult TryClearTrayTrioForContinue(
            BoardModel board,
            TrayModel tray,
            ITileAccessibilityService accessibility,
            Stack<int> undoStack);
    }

    /// <summary>
    /// Implements Hint, Undo, Shuffle, and Hammer rules while preserving board/tray invariants and solvability.
    /// </summary>
    public sealed class BoosterService : IBoosterService
    {
        private readonly List<BoardTileState> accessibleBuffer = new List<BoardTileState>(64);
        private readonly List<BoardTileState> activeBoardBuffer = new List<BoardTileState>(64);
        private readonly List<TileTypeId> shuffleTypesBuffer = new List<TileTypeId>(64);
        private readonly Dictionary<TileTypeId, int> accessibleTypeCounts = new Dictionary<TileTypeId, int>(32);

        public HintResult EvaluateHint(BoardModel board, TrayModel tray, ITileAccessibilityService accessibility)
        {
            if (board == null || tray == null || accessibility == null || tray.IsFull)
            {
                return HintResult.None;
            }

            accessibility.GetAccessibleTiles(board, accessibleBuffer);
            if (accessibleBuffer.Count == 0)
            {
                return HintResult.None;
            }

            accessibleTypeCounts.Clear();
            for (int i = 0; i < accessibleBuffer.Count; i++)
            {
                TileTypeId typeId = accessibleBuffer[i].TypeId;
                accessibleTypeCounts[typeId] = accessibleTypeCounts.TryGetValue(typeId, out int count) ? count + 1 : 1;
            }

            BoardTileState bestTile = null;
            int bestScore = int.MinValue;

            for (int i = 0; i < accessibleBuffer.Count; i++)
            {
                BoardTileState candidate = accessibleBuffer[i];
                int inTray = tray.CountOfType(candidate.TypeId);
                int onBoardAccessible = accessibleTypeCounts[candidate.TypeId];
                int unlockedBeneath = accessibility.CountDirectBlockedDescendants(board, candidate);

                int score = 0;
                if (inTray >= 2)
                {
                    score += 10000;
                }
                else if (inTray == 1)
                {
                    score += 2000;
                }

                if (inTray + onBoardAccessible >= 3)
                {
                    score += 500;
                }

                score += unlockedBeneath * 100;
                score += candidate.Layer * 20;
                score += onBoardAccessible * 10;

                if (bestTile == null
                    || score > bestScore
                    || (score == bestScore && candidate.InstanceId < bestTile.InstanceId))
                {
                    bestScore = score;
                    bestTile = candidate;
                }
            }

            return bestTile != null
                ? new HintResult(true, bestTile.InstanceId, bestTile.TypeId)
                : HintResult.None;
        }

        public bool CanUndo(BoardModel board, TrayModel tray, Stack<int> undoStack)
        {
            if (board == null || tray == null || undoStack == null || undoStack.Count == 0)
            {
                return false;
            }

            int lastInstanceId = undoStack.Peek();
            return tray.ContainsInstance(lastInstanceId)
                && board.TryGetTile(lastInstanceId, out BoardTileState tile)
                && !tile.IsOnBoard;
        }

        public UndoResult TryUndo(BoardModel board, TrayModel tray, Stack<int> undoStack)
        {
            if (!CanUndo(board, tray, undoStack))
            {
                return UndoResult.None;
            }

            int instanceId = undoStack.Peek();
            if (!tray.RemoveByInstanceId(instanceId, out TrayEntry removed))
            {
                return UndoResult.None;
            }

            if (!board.TryRestoreToBoard(instanceId, out _))
            {
                // Roll back tray removal if restoration failed
                tray.Insert(removed);
                return UndoResult.None;
            }

            undoStack.Pop();
            return new UndoResult(true, removed.InstanceId, removed.TypeId);
        }

        public ShuffleResult TryShuffle(BoardModel board, IRandomProvider randomProvider)
        {
            if (board == null || randomProvider == null)
            {
                return ShuffleResult.None;
            }

            board.GetActiveTiles(activeBoardBuffer);
            if (activeBoardBuffer.Count < 2)
            {
                return ShuffleResult.None;
            }

            shuffleTypesBuffer.Clear();
            bool hasDistinctTypes = false;
            TileTypeId firstType = activeBoardBuffer[0].TypeId;

            for (int i = 0; i < activeBoardBuffer.Count; i++)
            {
                TileTypeId typeId = activeBoardBuffer[i].TypeId;
                shuffleTypesBuffer.Add(typeId);
                if (typeId != firstType)
                {
                    hasDistinctTypes = true;
                }
            }

            for (int i = shuffleTypesBuffer.Count - 1; i > 0; i--)
            {
                int swapIndex = randomProvider.NextInt(0, i + 1);
                TileTypeId temp = shuffleTypesBuffer[i];
                shuffleTypesBuffer[i] = shuffleTypesBuffer[swapIndex];
                shuffleTypesBuffer[swapIndex] = temp;
            }

            if (hasDistinctTypes && IsIdenticalSequence(activeBoardBuffer, shuffleTypesBuffer))
            {
                for (int i = 1; i < shuffleTypesBuffer.Count; i++)
                {
                    if (shuffleTypesBuffer[i] != shuffleTypesBuffer[0])
                    {
                        TileTypeId temp = shuffleTypesBuffer[0];
                        shuffleTypesBuffer[0] = shuffleTypesBuffer[i];
                        shuffleTypesBuffer[i] = temp;
                        break;
                    }
                }
            }

            board.ReassignTileTypes(activeBoardBuffer, shuffleTypesBuffer);
            return new ShuffleResult(true, activeBoardBuffer.Count);
        }

        /// <summary>
        /// Clears an accessible target board tile together with up to 2 matching partner tiles
        /// (prioritizing tray partners first, then board partners) so tile-type counts remain multiples of 3.
        /// </summary>
        public HammerResult TryHammer(
            BoardModel board,
            TrayModel tray,
            ITileAccessibilityService accessibility,
            Stack<int> undoStack,
            int? targetBoardInstanceId = null)
        {
            if (board == null || tray == null || accessibility == null)
            {
                return HammerResult.Failed;
            }

            BoardTileState targetTile = ResolveHammerTarget(board, tray, accessibility, targetBoardInstanceId);
            if (targetTile == null)
            {
                return HammerResult.Failed;
            }

            TileTypeId targetType = targetTile.TypeId;
            var removedFromBoard = new List<int>(3);
            var removedFromTray = new List<int>(2);

            if (!board.TryRemoveFromBoard(targetTile.InstanceId, out _))
            {
                return HammerResult.Failed;
            }

            removedFromBoard.Add(targetTile.InstanceId);

            RemovePartnersToCompleteTrio(
                board,
                tray,
                accessibility,
                targetType,
                partnersNeeded: 2,
                removedFromBoard,
                removedFromTray);

            RemoveIdsFromUndoStack(undoStack, removedFromTray);
            return new HammerResult(true, targetType, removedFromBoard, removedFromTray);
        }

        public HammerResult TryClearTrayTrioForContinue(
            BoardModel board,
            TrayModel tray,
            ITileAccessibilityService accessibility,
            Stack<int> undoStack)
        {
            if (board == null || tray == null || accessibility == null || tray.Count == 0)
            {
                return HammerResult.Failed;
            }

            TileTypeId targetType = tray.Entries[0].TypeId;
            var removedFromBoard = new List<int>(3);
            var removedFromTray = new List<int>(3);

            RemovePartnersToCompleteTrio(
                board,
                tray,
                accessibility,
                targetType,
                partnersNeeded: 3,
                removedFromBoard,
                removedFromTray);

            if (removedFromTray.Count == 0)
            {
                return HammerResult.Failed;
            }

            RemoveIdsFromUndoStack(undoStack, removedFromTray);
            return new HammerResult(true, targetType, removedFromBoard, removedFromTray);
        }

        private void RemovePartnersToCompleteTrio(
            BoardModel board,
            TrayModel tray,
            ITileAccessibilityService accessibility,
            TileTypeId targetType,
            int partnersNeeded,
            List<int> removedFromBoard,
            List<int> removedFromTray)
        {
            while (partnersNeeded > 0 && tray.RemoveFirstOfType(targetType, out TrayEntry trayPartner))
            {
                removedFromTray.Add(trayPartner.InstanceId);
                partnersNeeded--;
            }

            if (partnersNeeded > 0)
            {
                accessibility.GetAccessibleTiles(board, accessibleBuffer);
                for (int i = 0; i < accessibleBuffer.Count && partnersNeeded > 0; i++)
                {
                    BoardTileState candidate = accessibleBuffer[i];
                    if (candidate.TypeId == targetType && board.TryRemoveFromBoard(candidate.InstanceId, out _))
                    {
                        removedFromBoard.Add(candidate.InstanceId);
                        partnersNeeded--;
                    }
                }
            }

            if (partnersNeeded > 0)
            {
                board.GetActiveTiles(activeBoardBuffer);
                for (int i = 0; i < activeBoardBuffer.Count && partnersNeeded > 0; i++)
                {
                    BoardTileState candidate = activeBoardBuffer[i];
                    if (candidate.TypeId == targetType && board.TryRemoveFromBoard(candidate.InstanceId, out _))
                    {
                        removedFromBoard.Add(candidate.InstanceId);
                        partnersNeeded--;
                    }
                }
            }
        }

        private BoardTileState ResolveHammerTarget(
            BoardModel board,
            TrayModel tray,
            ITileAccessibilityService accessibility,
            int? targetBoardInstanceId)
        {
            if (targetBoardInstanceId.HasValue)
            {
                if (accessibility.IsTileAccessible(board, targetBoardInstanceId.Value)
                    && board.TryGetTile(targetBoardInstanceId.Value, out BoardTileState specific))
                {
                    return specific;
                }

                return null;
            }

            HintResult best = EvaluateHint(board, tray, accessibility);
            if (best.Success && board.TryGetTile(best.SuggestedInstanceId, out BoardTileState hinted))
            {
                return hinted;
            }

            accessibility.GetAccessibleTiles(board, accessibleBuffer);
            return accessibleBuffer.Count > 0 ? accessibleBuffer[0] : null;
        }

        private static bool IsIdenticalSequence(List<BoardTileState> current, List<TileTypeId> shuffled)
        {
            for (int i = 0; i < current.Count; i++)
            {
                if (current[i].TypeId != shuffled[i])
                {
                    return false;
                }
            }

            return true;
        }

        private static void RemoveIdsFromUndoStack(Stack<int> undoStack, List<int> idsToRemove)
        {
            if (undoStack == null || undoStack.Count == 0 || idsToRemove == null || idsToRemove.Count == 0)
            {
                return;
            }

            var retained = new List<int>(undoStack.Count);
            while (undoStack.Count > 0)
            {
                int id = undoStack.Pop();
                if (!idsToRemove.Contains(id))
                {
                    retained.Add(id);
                }
            }

            for (int i = retained.Count - 1; i >= 0; i--)
            {
                undoStack.Push(retained[i]);
            }
        }
    }
}
