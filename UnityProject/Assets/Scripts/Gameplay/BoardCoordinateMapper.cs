using TileExplorer.Board;
using UnityEngine;

namespace TileExplorer.Gameplay
{
    /// <summary>
    /// Converts integer half-grid board coordinates into 3D world-space positions.
    /// </summary>
    public static class BoardCoordinateMapper
    {
        public const float HalfStepX = 0.54f;
        public const float HalfStepZ = 0.64f;
        public const float LayerHeightY = 0.31f;

        public static Vector3 ToWorldPosition(int layer, int gridX, int gridY, Vector3 boardOrigin)
        {
            return boardOrigin + new Vector3(
                gridX * HalfStepX,
                layer * LayerHeightY,
                gridY * HalfStepZ);
        }

        public static Vector3 ToWorldPosition(BoardTileState tile, Vector3 boardOrigin)
        {
            return ToWorldPosition(tile.Layer, tile.GridX, tile.GridY, boardOrigin);
        }
    }
}
