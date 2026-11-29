using System;

namespace TileExplorer.Board
{
    /// <summary>
    /// Lightweight value-type identifier for a tile kind (e.g., Berry, Leaf, Sun).
    /// </summary>
    public readonly struct TileTypeId : IEquatable<TileTypeId>
    {
        public static readonly TileTypeId None = new TileTypeId(-1);

        public int Value { get; }

        public bool IsValid => Value >= 0;

        public TileTypeId(int value)
        {
            Value = value;
        }

        public bool Equals(TileTypeId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is TileTypeId other && Equals(other);
        public override int GetHashCode() => Value;
        public override string ToString() => $"TileType({Value})";

        public static bool operator ==(TileTypeId left, TileTypeId right) => left.Equals(right);
        public static bool operator !=(TileTypeId left, TileTypeId right) => !left.Equals(right);
    }
}
