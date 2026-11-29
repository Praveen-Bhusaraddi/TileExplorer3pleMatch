using System.Collections.Generic;
using UnityEngine;

namespace TileExplorer.Tiles
{
    /// <summary>
    /// Lookup catalog of all configured tile definitions.
    /// </summary>
    [CreateAssetMenu(fileName = "TileCatalog", menuName = "TileExplorer/Tiles/Tile Catalog")]
    public sealed class TileCatalogSO : ScriptableObject
    {
        [SerializeField]
        private List<TileDefinitionSO> definitions = new List<TileDefinitionSO>();

        private Dictionary<int, TileDefinitionSO> lookupCache;

        public IReadOnlyList<TileDefinitionSO> Definitions => definitions;

        public void SetDefinitions(IEnumerable<TileDefinitionSO> items)
        {
            definitions.Clear();
            if (items != null)
            {
                definitions.AddRange(items);
            }

            lookupCache = null;
        }

        public bool TryGetDefinition(int tileId, out TileDefinitionSO definition)
        {
            EnsureCache();
            return lookupCache.TryGetValue(tileId, out definition);
        }

        public TileDefinitionSO GetOrDefault(int tileId)
        {
            if (TryGetDefinition(tileId, out TileDefinitionSO definition))
            {
                return definition;
            }

            return definitions.Count > 0 ? definitions[0] : null;
        }

        private void OnEnable()
        {
            lookupCache = null;
        }

        private void EnsureCache()
        {
            if (lookupCache != null)
            {
                return;
            }

            lookupCache = new Dictionary<int, TileDefinitionSO>(definitions.Count);
            for (int i = 0; i < definitions.Count; i++)
            {
                TileDefinitionSO def = definitions[i];
                if (def != null && !lookupCache.ContainsKey(def.TileId))
                {
                    lookupCache.Add(def.TileId, def);
                }
            }
        }
    }
}
