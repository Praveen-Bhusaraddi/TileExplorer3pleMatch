using System;
using System.Collections.Generic;
using TileExplorer.Board;

namespace TileExplorer.Tray
{
    /// <summary>
    /// Manages the strictly bounded seven-slot tile tray with adjacent same-type grouping.
    /// </summary>
    public sealed class TrayModel
    {
        public const int Capacity = 7;

        private readonly List<TrayEntry> entries = new List<TrayEntry>(Capacity);

        public IReadOnlyList<TrayEntry> Entries => entries;
        public int Count => entries.Count;
        public bool IsFull => entries.Count >= Capacity;
        public bool IsEmpty => entries.Count == 0;

        public int Insert(TrayEntry entry)
        {
            if (IsFull)
            {
                throw new InvalidOperationException("Cannot insert into tray when tray is already at capacity (7).");
            }

            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].InstanceId == entry.InstanceId)
                {
                    throw new ArgumentException($"Tile instance {entry.InstanceId} is already in the tray.");
                }
            }

            int insertIndex = entries.Count;
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                if (entries[i].TypeId == entry.TypeId)
                {
                    insertIndex = i + 1;
                    break;
                }
            }

            entries.Insert(insertIndex, entry);
            return insertIndex;
        }

        public bool ContainsInstance(int instanceId)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].InstanceId == instanceId)
                {
                    return true;
                }
            }

            return false;
        }

        public bool RemoveAt(int index, out TrayEntry removed)
        {
            if (index < 0 || index >= entries.Count)
            {
                removed = default;
                return false;
            }

            removed = entries[index];
            entries.RemoveAt(index);
            return true;
        }

        public bool RemoveByInstanceId(int instanceId, out TrayEntry removed)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].InstanceId == instanceId)
                {
                    removed = entries[i];
                    entries.RemoveAt(i);
                    return true;
                }
            }

            removed = default;
            return false;
        }

        public bool RemoveFirstOfType(TileTypeId typeId, out TrayEntry removed)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].TypeId == typeId)
                {
                    removed = entries[i];
                    entries.RemoveAt(i);
                    return true;
                }
            }

            removed = default;
            return false;
        }

        public int CountOfType(TileTypeId typeId)
        {
            int count = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].TypeId == typeId)
                {
                    count++;
                }
            }

            return count;
        }

        public void Clear()
        {
            entries.Clear();
        }
    }
}
