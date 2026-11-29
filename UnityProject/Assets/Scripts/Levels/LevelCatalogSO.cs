using System.Collections.Generic;
using UnityEngine;

namespace TileExplorer.Levels
{
    /// <summary>
    /// Ordered catalog of all curated playable levels in the game.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelCatalog", menuName = "TileExplorer/Levels/Level Catalog")]
    public sealed class LevelCatalogSO : ScriptableObject
    {
        [SerializeField]
        private List<LevelDefinitionSO> levels = new List<LevelDefinitionSO>();

        private Dictionary<int, LevelDefinitionSO> byNumber;

        public IReadOnlyList<LevelDefinitionSO> Levels => levels;
        public int TotalLevels => levels.Count;

        public void SetLevels(IEnumerable<LevelDefinitionSO> items)
        {
            levels.Clear();
            if (items != null)
            {
                levels.AddRange(items);
            }

            byNumber = null;
        }

        public bool TryGetLevel(int levelNumber, out LevelDefinitionSO level)
        {
            EnsureLookup();
            return byNumber.TryGetValue(levelNumber, out level);
        }

        public LevelDefinitionSO GetOrDefault(int levelNumber)
        {
            if (TryGetLevel(levelNumber, out LevelDefinitionSO level))
            {
                return level;
            }

            return levels.Count > 0 ? levels[0] : null;
        }

        private void OnEnable()
        {
            byNumber = null;
        }

        private void EnsureLookup()
        {
            if (byNumber != null)
            {
                return;
            }

            byNumber = new Dictionary<int, LevelDefinitionSO>(levels.Count);
            for (int i = 0; i < levels.Count; i++)
            {
                LevelDefinitionSO item = levels[i];
                if (item != null && !byNumber.ContainsKey(item.LevelNumber))
                {
                    byNumber.Add(item.LevelNumber, item);
                }
            }
        }
    }
}
