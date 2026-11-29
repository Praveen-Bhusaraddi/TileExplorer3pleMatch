using System;
using System.Collections.Generic;
using TileExplorer.Board;

namespace TileExplorer.Boosters
{
    public readonly struct HintResult
    {
        public bool Success { get; }
        public int SuggestedInstanceId { get; }
        public TileTypeId SuggestedTypeId { get; }

        public HintResult(bool success, int suggestedInstanceId, TileTypeId suggestedTypeId)
        {
            Success = success;
            SuggestedInstanceId = suggestedInstanceId;
            SuggestedTypeId = suggestedTypeId;
        }

        public static HintResult None => new HintResult(false, -1, TileTypeId.None);
    }

    public readonly struct UndoResult
    {
        public bool Success { get; }
        public int RestoredInstanceId { get; }
        public TileTypeId RestoredTypeId { get; }

        public UndoResult(bool success, int restoredInstanceId, TileTypeId restoredTypeId)
        {
            Success = success;
            RestoredInstanceId = restoredInstanceId;
            RestoredTypeId = restoredTypeId;
        }

        public static UndoResult None => new UndoResult(false, -1, TileTypeId.None);
    }

    public readonly struct ShuffleResult
    {
        public bool Success { get; }
        public int ShuffledCount { get; }

        public ShuffleResult(bool success, int shuffledCount)
        {
            Success = success;
            ShuffledCount = shuffledCount;
        }

        public static ShuffleResult None => new ShuffleResult(false, 0);
    }

    public sealed class HammerResult
    {
        public bool Success { get; }
        public TileTypeId ClearedTypeId { get; }
        public IReadOnlyList<int> RemovedFromBoardIds { get; }
        public IReadOnlyList<int> RemovedFromTrayIds { get; }

        public HammerResult(
            bool success,
            TileTypeId clearedTypeId,
            IReadOnlyList<int> removedFromBoardIds,
            IReadOnlyList<int> removedFromTrayIds)
        {
            Success = success;
            ClearedTypeId = clearedTypeId;
            RemovedFromBoardIds = removedFromBoardIds ?? Array.Empty<int>();
            RemovedFromTrayIds = removedFromTrayIds ?? Array.Empty<int>();
        }

        public static HammerResult Failed { get; } =
            new HammerResult(false, TileTypeId.None, Array.Empty<int>(), Array.Empty<int>());
    }
}
