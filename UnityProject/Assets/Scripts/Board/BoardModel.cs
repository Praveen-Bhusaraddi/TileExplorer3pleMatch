using System;
using System.Collections.Generic;

namespace TileExplorer.Board
{
    /// <summary>
    /// Tracks all tile instances belonging to a board layout and their active board occupancy.
    /// </summary>
    public sealed class BoardModel
    {
        private readonly List<BoardTileState> allTiles = new List<BoardTileState>();
        private readonly Dictionary<int, BoardTileState> tilesById = new Dictionary<int, BoardTileState>();

        public IReadOnlyList<BoardTileState> AllTiles => allTiles;

        public int RemainingCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < allTiles.Count; i++)
                {
                    if (allTiles[i].IsOnBoard)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public BoardModel(IEnumerable<TilePlacement> placements)
        {
            if (placements == null)
            {
                throw new ArgumentNullException(nameof(placements));
            }

            foreach (TilePlacement placement in placements)
            {
                if (!placement.TypeId.IsValid)
                {
                    throw new ArgumentException($"Invalid TileTypeId on instance {placement.InstanceId}.", nameof(placements));
                }

                if (tilesById.ContainsKey(placement.InstanceId))
                {
                    throw new ArgumentException($"Duplicate tile instanceId {placement.InstanceId}.", nameof(placements));
                }

                var tileState = new BoardTileState(
                    placement.InstanceId,
                    placement.TypeId,
                    placement.Layer,
                    placement.GridX,
                    placement.GridY,
                    isOnBoard: true);

                if (HasActiveOverlapAtSameLayer(tileState))
                {
                    throw new ArgumentException(
                        $"Overlapping tiles on same layer {placement.Layer} near ({placement.GridX}, {placement.GridY}).",
                        nameof(placements));
                }

                allTiles.Add(tileState);
                tilesById.Add(placement.InstanceId, tileState);
            }
        }

        public bool TryGetTile(int instanceId, out BoardTileState tile)
        {
            return tilesById.TryGetValue(instanceId, out tile);
        }

        public bool TryRemoveFromBoard(int instanceId, out BoardTileState tile)
        {
            if (!tilesById.TryGetValue(instanceId, out tile) || !tile.IsOnBoard)
            {
                return false;
            }

            tile.SetOnBoard(false);
            return true;
        }

        public bool TryRestoreToBoard(int instanceId, out BoardTileState tile)
        {
            if (!tilesById.TryGetValue(instanceId, out tile) || tile.IsOnBoard)
            {
                return false;
            }

            if (HasActiveOverlapAtSameLayer(tile))
            {
                return false;
            }

            tile.SetOnBoard(true);
            return true;
        }

        public void GetActiveTiles(List<BoardTileState> buffer)
        {
            if (buffer == null)
            {
                throw new ArgumentNullException(nameof(buffer));
            }

            buffer.Clear();
            for (int i = 0; i < allTiles.Count; i++)
            {
                if (allTiles[i].IsOnBoard)
                {
                    buffer.Add(allTiles[i]);
                }
            }
        }

        public void ReassignTileTypes(IReadOnlyList<BoardTileState> targetTiles, IReadOnlyList<TileTypeId> newTypes)
        {
            if (targetTiles == null)
            {
                throw new ArgumentNullException(nameof(targetTiles));
            }

            if (newTypes == null)
            {
                throw new ArgumentNullException(nameof(newTypes));
            }

            if (targetTiles.Count != newTypes.Count)
            {
                throw new ArgumentException("Target tiles count must match newTypes count.");
            }

            for (int i = 0; i < targetTiles.Count; i++)
            {
                targetTiles[i].ReassignType(newTypes[i]);
            }
        }

        private bool HasActiveOverlapAtSameLayer(BoardTileState candidate)
        {
            for (int i = 0; i < allTiles.Count; i++)
            {
                BoardTileState other = allTiles[i];
                if (!other.IsOnBoard || other.InstanceId == candidate.InstanceId)
                {
                    continue;
                }

                if (other.Layer == candidate.Layer && TileAccessibilityService.FootprintsOverlap(other, candidate))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
