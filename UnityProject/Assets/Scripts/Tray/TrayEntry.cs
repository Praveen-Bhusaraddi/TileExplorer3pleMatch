using TileExplorer.Board;

namespace TileExplorer.Tray
{
    /// <summary>
    /// Snapshot of a tile currently held inside the bottom tray.
    /// </summary>
    public readonly struct TrayEntry
    {
        public int InstanceId { get; }
        public TileTypeId TypeId { get; }
        public int OriginalLayer { get; }
        public int OriginalGridX { get; }
        public int OriginalGridY { get; }

        public TrayEntry(int instanceId, TileTypeId typeId, int originalLayer, int originalGridX, int originalGridY)
        {
            InstanceId = instanceId;
            TypeId = typeId;
            OriginalLayer = originalLayer;
            OriginalGridX = originalGridX;
            OriginalGridY = originalGridY;
        }

        public static TrayEntry FromBoardTile(BoardTileState tile)
        {
            return new TrayEntry(tile.InstanceId, tile.TypeId, tile.Layer, tile.GridX, tile.GridY);
        }
    }
}
