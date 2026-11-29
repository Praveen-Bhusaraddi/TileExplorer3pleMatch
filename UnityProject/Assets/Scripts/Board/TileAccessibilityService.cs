using System;
using System.Collections.Generic;

namespace TileExplorer.Board
{
    /// <summary>
    /// Determines whether board tiles are unobstructed and selectable.
    /// </summary>
    public interface ITileAccessibilityService
    {
        bool IsTileAccessible(BoardModel board, int instanceId);
        void GetAccessibleTiles(BoardModel board, List<BoardTileState> results);
        int CountDirectBlockedDescendants(BoardModel board, BoardTileState upperTile);
    }

    /// <summary>
    /// Standard top-overlap accessibility: a tile is blocked if any active tile on a higher layer overlaps its 2x2 half-grid footprint.
    /// </summary>
    public sealed class TileAccessibilityService : ITileAccessibilityService
    {
        public const int TileFootprintHalfUnits = 2;

        public static bool FootprintsOverlap(BoardTileState a, BoardTileState b)
        {
            return Math.Abs(a.GridX - b.GridX) < TileFootprintHalfUnits
                && Math.Abs(a.GridY - b.GridY) < TileFootprintHalfUnits;
        }

        public bool IsTileAccessible(BoardModel board, int instanceId)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            if (!board.TryGetTile(instanceId, out BoardTileState target) || !target.IsOnBoard)
            {
                return false;
            }

            return !IsCoveredByUpperTile(board, target);
        }

        public void GetAccessibleTiles(BoardModel board, List<BoardTileState> results)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            if (results == null)
            {
                throw new ArgumentNullException(nameof(results));
            }

            results.Clear();
            IReadOnlyList<BoardTileState> all = board.AllTiles;
            for (int i = 0; i < all.Count; i++)
            {
                BoardTileState candidate = all[i];
                if (candidate.IsOnBoard && !IsCoveredByUpperTile(board, candidate))
                {
                    results.Add(candidate);
                }
            }
        }

        public int CountDirectBlockedDescendants(BoardModel board, BoardTileState upperTile)
        {
            if (board == null || upperTile == null || !upperTile.IsOnBoard)
            {
                return 0;
            }

            int count = 0;
            IReadOnlyList<BoardTileState> all = board.AllTiles;
            for (int i = 0; i < all.Count; i++)
            {
                BoardTileState lower = all[i];
                if (!lower.IsOnBoard || lower.Layer >= upperTile.Layer)
                {
                    continue;
                }

                if (FootprintsOverlap(upperTile, lower))
                {
                    count++;
                }
            }

            return count;
        }

        private static bool IsCoveredByUpperTile(BoardModel board, BoardTileState target)
        {
            IReadOnlyList<BoardTileState> all = board.AllTiles;
            for (int i = 0; i < all.Count; i++)
            {
                BoardTileState other = all[i];
                if (!other.IsOnBoard || other.Layer <= target.Layer)
                {
                    continue;
                }

                if (FootprintsOverlap(target, other))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
