using System;
using System.Collections.Generic;
using TileExplorer.Board;
using UnityEngine;

namespace TileExplorer.Levels
{
    [Serializable]
    public struct LevelPlacementData
    {
        public int layer;
        public int gridX;
        public int gridY;
        public int tileTypeId;

        public LevelPlacementData(int layer, int gridX, int gridY, int tileTypeId)
        {
            this.layer = layer;
            this.gridX = gridX;
            this.gridY = gridY;
            this.tileTypeId = tileTypeId;
        }
    }

    /// <summary>
    /// Authored curated level layout, star thresholds, reward metadata, and tile placements.
    /// </summary>
    [CreateAssetMenu(fileName = "Level_01", menuName = "TileExplorer/Levels/Level Definition")]
    public sealed class LevelDefinitionSO : ScriptableObject
    {
        [SerializeField, Min(1)]
        private int levelNumber = 1;

        [SerializeField]
        private string levelId = "level_01";

        [SerializeField]
        private string displayName = "Level 1";

        [SerializeField]
        private DifficultyStage stage = DifficultyStage.Beginner;

        [SerializeField, Min(1)]
        private int targetMovesForThreeStars = 12;

        [SerializeField, Min(1)]
        private int targetMovesForTwoStars = 15;

        [SerializeField, Min(0)]
        private int coinReward = 25;

        [SerializeField]
        private List<LevelPlacementData> placements = new List<LevelPlacementData>();

        public int LevelNumber => levelNumber;
        public string LevelId => levelId;
        public string DisplayName => displayName;
        public DifficultyStage Stage => stage;
        public int TargetMovesForThreeStars => targetMovesForThreeStars;
        public int TargetMovesForTwoStars => targetMovesForTwoStars;
        public int CoinReward => coinReward;
        public IReadOnlyList<LevelPlacementData> Placements => placements;

        public void ConfigureEditorData(
            int number,
            string id,
            string title,
            DifficultyStage difficulty,
            int threeStarMoves,
            int twoStarMoves,
            int coins,
            IEnumerable<LevelPlacementData> tilePlacements)
        {
            levelNumber = Mathf.Max(1, number);
            levelId = string.IsNullOrWhiteSpace(id) ? $"level_{levelNumber:D2}" : id;
            displayName = string.IsNullOrWhiteSpace(title) ? $"Level {levelNumber}" : title;
            stage = difficulty;
            targetMovesForThreeStars = Mathf.Max(1, threeStarMoves);
            targetMovesForTwoStars = Mathf.Max(targetMovesForThreeStars, twoStarMoves);
            coinReward = Mathf.Max(0, coins);

            placements.Clear();
            if (tilePlacements != null)
            {
                placements.AddRange(tilePlacements);
            }
        }

        public List<TilePlacement> ToTilePlacements()
        {
            var result = new List<TilePlacement>(placements.Count);
            for (int i = 0; i < placements.Count; i++)
            {
                LevelPlacementData p = placements[i];
                result.Add(new TilePlacement(i + 1, new TileTypeId(p.tileTypeId), p.layer, p.gridX, p.gridY));
            }

            return result;
        }

        public int ComputeStars(int moveCount)
        {
            if (moveCount <= targetMovesForThreeStars)
            {
                return 3;
            }

            return moveCount <= targetMovesForTwoStars ? 2 : 1;
        }
    }
}
