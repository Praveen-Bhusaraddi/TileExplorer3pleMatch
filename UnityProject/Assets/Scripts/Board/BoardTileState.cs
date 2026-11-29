namespace TileExplorer.Board
{
    /// <summary>
    /// Mutable runtime state for a single tile instance placed on the puzzle board.
    /// </summary>
    public sealed class BoardTileState
    {
        public int InstanceId { get; }
        public TileTypeId TypeId { get; private set; }
        public int Layer { get; }
        public int GridX { get; }
        public int GridY { get; }
        public bool IsOnBoard { get; private set; }

        public BoardTileState(int instanceId, TileTypeId typeId, int layer, int gridX, int gridY, bool isOnBoard = true)
        {
            InstanceId = instanceId;
            TypeId = typeId;
            Layer = layer;
            GridX = gridX;
            GridY = gridY;
            IsOnBoard = isOnBoard;
        }

        internal void SetOnBoard(bool onBoard)
        {
            IsOnBoard = onBoard;
        }

        internal void ReassignType(TileTypeId newTypeId)
        {
            TypeId = newTypeId;
        }
    }
}
