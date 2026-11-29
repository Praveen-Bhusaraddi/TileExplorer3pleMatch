using UnityEngine;

namespace TileExplorer.Tiles
{
    /// <summary>
    /// Visual and identity definition for a single tile type.
    /// </summary>
    [CreateAssetMenu(fileName = "TileDefinition", menuName = "TileExplorer/Tiles/Tile Definition")]
    public sealed class TileDefinitionSO : ScriptableObject
    {
        [SerializeField, Min(0)]
        private int tileId;

        [SerializeField]
        private string displayName = "Tile";

        [SerializeField]
        private Color accentColor = new Color(0.24f, 0.68f, 0.85f, 1f);

        [SerializeField]
        private Sprite iconSprite;

        public int TileId => tileId;
        public string DisplayName => displayName;
        public Color AccentColor => accentColor;
        public Sprite IconSprite => iconSprite;

        public void ConfigureEditorData(int id, string nameValue, Color color, Sprite sprite)
        {
            tileId = Mathf.Max(0, id);
            displayName = nameValue;
            accentColor = color;
            iconSprite = sprite;
        }
    }
}
