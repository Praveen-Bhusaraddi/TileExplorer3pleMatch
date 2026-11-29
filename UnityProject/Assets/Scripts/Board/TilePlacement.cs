namespace TileExplorer.Board
{
    /// <summary>
    /// Immutable board slot placement using integer half-grid coordinates (2 units = 1 full tile).
    /// Supports both aligned stacks and half-tile offset pyramids deterministically.
    /// </summary>
    public readonly struct TilePlacement
    {
        public int InstanceId { get; }
        public TileTypeId TypeId { get; }
        public int Layer { get; }
        public int GridX { get; }
        public int GridY { get; }

        public TilePlacement(int instanceId, TileTypeId typeId, int layer, int gridX, int gridY)
        {
            InstanceId = instanceId;
            TypeId = typeId;
            Layer = layer;
            GridX = gridX;
            GridY = gridY;
        }
    }
}
