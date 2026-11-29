using System;
using System.Collections.Generic;
using TileExplorer.Board;
using TileExplorer.Tray;

namespace TileExplorer.Matching
{
    public readonly struct MatchResolutionResult
    {
        public bool HasMatch { get; }
        public TileTypeId MatchedTypeId { get; }
        public int FirstInstanceId { get; }
        public int SecondInstanceId { get; }
        public int ThirdInstanceId { get; }

        public MatchResolutionResult(
            bool hasMatch,
            TileTypeId matchedTypeId,
            int firstInstanceId,
            int secondInstanceId,
            int thirdInstanceId)
        {
            HasMatch = hasMatch;
            MatchedTypeId = matchedTypeId;
            FirstInstanceId = firstInstanceId;
            SecondInstanceId = secondInstanceId;
            ThirdInstanceId = thirdInstanceId;
        }

        public static MatchResolutionResult None =>
            new MatchResolutionResult(false, TileTypeId.None, -1, -1, -1);
    }

    public interface IMatchResolver
    {
        MatchResolutionResult ResolveFirstTriple(TrayModel tray);
    }

    /// <summary>
    /// Detects and removes exactly three matching tile instances from the tray.
    /// </summary>
    public sealed class MatchResolver : IMatchResolver
    {
        public const int MatchSize = 3;

        private readonly Dictionary<TileTypeId, int> counts = new Dictionary<TileTypeId, int>(TrayModel.Capacity);

        public MatchResolutionResult ResolveFirstTriple(TrayModel tray)
        {
            if (tray == null)
            {
                throw new ArgumentNullException(nameof(tray));
            }

            if (tray.Count < MatchSize)
            {
                return MatchResolutionResult.None;
            }

            counts.Clear();
            TileTypeId matchedType = TileTypeId.None;

            IReadOnlyList<TrayEntry> entries = tray.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                TileTypeId typeId = entries[i].TypeId;
                int nextCount = counts.TryGetValue(typeId, out int current) ? current + 1 : 1;
                counts[typeId] = nextCount;
                if (nextCount == MatchSize)
                {
                    matchedType = typeId;
                    break;
                }
            }

            if (!matchedType.IsValid)
            {
                return MatchResolutionResult.None;
            }

            int removedCount = 0;
            int id0 = -1;
            int id1 = -1;
            int id2 = -1;

            for (int i = entries.Count - 1; i >= 0 && removedCount < MatchSize; i--)
            {
                if (entries[i].TypeId != matchedType)
                {
                    continue;
                }

                if (tray.RemoveAt(i, out TrayEntry removed))
                {
                    switch (removedCount)
                    {
                        case 0: id2 = removed.InstanceId; break;
                        case 1: id1 = removed.InstanceId; break;
                        case 2: id0 = removed.InstanceId; break;
                    }

                    removedCount++;
                }
            }

            return new MatchResolutionResult(true, matchedType, id0, id1, id2);
        }
    }
}
