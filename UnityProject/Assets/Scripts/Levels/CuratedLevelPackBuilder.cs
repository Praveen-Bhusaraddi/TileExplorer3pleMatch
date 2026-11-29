using System;
using System.Collections.Generic;
using TileExplorer.Board;

namespace TileExplorer.Levels
{
    public readonly struct CuratedLevelBlueprint
    {
        public int LevelNumber { get; }
        public string LevelId { get; }
        public string DisplayName { get; }
        public DifficultyStage Stage { get; }
        public int ThreeStarMoves { get; }
        public int TwoStarMoves { get; }
        public int CoinReward { get; }
        public IReadOnlyList<LevelPlacementData> Placements { get; }

        public CuratedLevelBlueprint(
            int levelNumber,
            string levelId,
            string displayName,
            DifficultyStage stage,
            int threeStarMoves,
            int twoStarMoves,
            int coinReward,
            IReadOnlyList<LevelPlacementData> placements)
        {
            LevelNumber = levelNumber;
            LevelId = levelId;
            DisplayName = displayName;
            Stage = stage;
            ThreeStarMoves = threeStarMoves;
            TwoStarMoves = twoStarMoves;
            CoinReward = coinReward;
            Placements = placements;
        }
    }

    /// <summary>
    /// Deterministically constructs all 30 curated Milestone 3 levels across Beginner (1-10),
    /// Explorer (11-20), and Adventurer (21-30) with reverse-peel solvable tile distributions.
    /// </summary>
    public static class CuratedLevelPackBuilder
    {
        public const int TotalLevelCount = 30;
        public const int TileCatalogTypeCount = 18;

        private readonly struct SlotCoord
        {
            public readonly int Layer;
            public readonly int GridX;
            public readonly int GridY;

            public SlotCoord(int layer, int gridX, int gridY)
            {
                Layer = layer;
                GridX = gridX;
                GridY = gridY;
            }
        }

        private static readonly string[] LevelTitles =
        {
            "First Steps", "Twin Columns", "Sunlit Steps", "Double Deck", "Meadow Cross",
            "Garden Ring", "Twin Hills", "Lantern Court", "Terrace Steps", "Meadow Gate",
            "Amber Arch", "Amber Pyramid", "Bridge Crossing", "Diamond Plaza", "Twin Pagodas",
            "Fountain Court", "Stepped Ziggurat", "Chevron Wing", "Fortress Walls", "Explorer Crown",
            "Vault Entrance", "Obsidian Cross", "Sanctum Pillars", "Double Diamond", "Spiral Rise",
            "Royal Citadel", "Cathedral Nave", "Mirror Labyrinth", "Starburst Spire", "Grand Finale"
        };

        public static List<CuratedLevelBlueprint> BuildAll30Levels()
        {
            var result = new List<CuratedLevelBlueprint>(TotalLevelCount);
            for (int level = 1; level <= TotalLevelCount; level++)
            {
                result.Add(BuildLevel(level));
            }

            return result;
        }

        public static CuratedLevelBlueprint BuildLevel(int levelNumber)
        {
            if (levelNumber < 1 || levelNumber > TotalLevelCount)
            {
                throw new ArgumentOutOfRangeException(nameof(levelNumber), $"Expected 1..{TotalLevelCount}, got {levelNumber}.");
            }

            List<SlotCoord> geometry = BuildGeometryForLevel(levelNumber);
            if (geometry.Count % 3 != 0)
            {
                throw new InvalidOperationException($"Level {levelNumber} geometry count {geometry.Count} is not divisible by 3.");
            }

            int typeCount = ResolveTypeCount(levelNumber, geometry.Count);
            List<LevelPlacementData> assigned = AssignSolvableTileTypes(levelNumber, geometry, typeCount);

            DifficultyStage stage = levelNumber <= 10
                ? DifficultyStage.Beginner
                : (levelNumber <= 20 ? DifficultyStage.Explorer : DifficultyStage.Adventurer);

            int threeStarMoves = geometry.Count;
            int twoStarMoves = geometry.Count + 4;
            int coinReward = stage == DifficultyStage.Beginner
                ? 25 + levelNumber * 2
                : (stage == DifficultyStage.Explorer ? 45 + (levelNumber - 10) * 3 : 75 + (levelNumber - 20) * 5);

            return new CuratedLevelBlueprint(
                levelNumber,
                $"level_{levelNumber:D2}",
                LevelTitles[levelNumber - 1],
                stage,
                threeStarMoves,
                twoStarMoves,
                coinReward,
                assigned);
        }

        private static int ResolveTypeCount(int levelNumber, int tileCount)
        {
            int maxByTriples = Math.Max(3, tileCount / 3);
            if (levelNumber <= 2) return Math.Min(4, maxByTriples);
            if (levelNumber <= 5) return Math.Min(6, maxByTriples);
            if (levelNumber <= 10) return Math.Min(8, maxByTriples);
            if (levelNumber <= 20) return Math.Min(11, maxByTriples);
            return Math.Min(14, maxByTriples);
        }

        private static List<LevelPlacementData> AssignSolvableTileTypes(
            int levelNumber,
            List<SlotCoord> geometry,
            int typeCount)
        {
            int total = geometry.Count;
            int tripleCount = total / 3;

            var initialPlacements = new List<TilePlacement>(total);
            for (int i = 0; i < total; i++)
            {
                SlotCoord s = geometry[i];
                initialPlacements.Add(new TilePlacement(i, new TileTypeId(0), s.Layer, s.GridX, s.GridY));
            }

            var board = new BoardModel(initialPlacements);
            var accessibility = new TileAccessibilityService();
            var accessibleBuffer = new List<BoardTileState>(total);
            var peelOrder = new List<int>(total);
            var rng = new Random(202600 + levelNumber * 7919);

            while (board.RemainingCount > 0)
            {
                accessibility.GetAccessibleTiles(board, accessibleBuffer);
                if (accessibleBuffer.Count == 0)
                {
                    throw new InvalidOperationException($"Level {levelNumber} geometry became deadlocked during peel generation.");
                }

                // Prefer sampling higher or varied exposed tiles for engaging multi-layer reveal paths.
                int pickedIndex = rng.Next(accessibleBuffer.Count);
                int id = accessibleBuffer[pickedIndex].InstanceId;
                board.TryRemoveFromBoard(id, out _);
                peelOrder.Add(id);
            }

            // Build shuffled sequence of triple types
            var tripleTypes = new List<int>(tripleCount);
            for (int t = 0; t < tripleCount; t++)
            {
                tripleTypes.Add(t % typeCount);
            }

            Shuffle(tripleTypes, rng);

            var assignedTypes = new int[total];
            int groupIdx = 0;
            int peelIdx = 0;

            // Assign interleaved pairs of triples (pattern A,B,A,B,A,B -> max tray 5 <= 7)
            // for levels >= 3 to make matching feel dynamic while remaining mathematically solvable.
            if (levelNumber >= 3)
            {
                while (groupIdx + 1 < tripleCount)
                {
                    int typeA = tripleTypes[groupIdx++];
                    int typeB = tripleTypes[groupIdx++];
                    if (typeA == typeB && typeCount > 1)
                    {
                        typeB = (typeA + 1) % typeCount;
                    }

                    assignedTypes[peelOrder[peelIdx++]] = typeA;
                    assignedTypes[peelOrder[peelIdx++]] = typeB;
                    assignedTypes[peelOrder[peelIdx++]] = typeA;
                    assignedTypes[peelOrder[peelIdx++]] = typeB;
                    assignedTypes[peelOrder[peelIdx++]] = typeA;
                    assignedTypes[peelOrder[peelIdx++]] = typeB;
                }
            }

            while (groupIdx < tripleCount)
            {
                int typeId = tripleTypes[groupIdx++];
                assignedTypes[peelOrder[peelIdx++]] = typeId;
                assignedTypes[peelOrder[peelIdx++]] = typeId;
                assignedTypes[peelOrder[peelIdx++]] = typeId;
            }

            // Build level-seeded permutation across all 18 illustrated tile types so every level looks fresh
            // while remaining mathematically isomorphic to [0 .. typeCount - 1] for DFS solvability.
            var palettePool = new List<int>(TileCatalogTypeCount);
            for (int c = 0; c < TileCatalogTypeCount; c++)
            {
                palettePool.Add(c);
            }
            Shuffle(palettePool, rng);

            var output = new List<LevelPlacementData>(total);
            for (int i = 0; i < total; i++)
            {
                SlotCoord s = geometry[i];
                int mappedType = palettePool[assignedTypes[i] % TileCatalogTypeCount];
                output.Add(new LevelPlacementData(s.Layer, s.GridX, s.GridY, mappedType));
            }

            return output;
        }

        private static List<SlotCoord> BuildGeometryForLevel(int level)
        {
            var slots = new List<SlotCoord>(48);
            int[] x4 = { -3, -1, 1, 3 };
            int[] y4 = { -3, -1, 1, 3 };
            int[] x5 = { -4, -2, 0, 2, 4 };
            int[] y3Even = { -2, 0, 2 };
            int[] x3Even = { -2, 0, 2 };
            int[] x2 = { -1, 1 };
            int[] y2 = { -1, 1 };

            switch (level)
            {
                case 1: // 12: 4x3 flat
                    AddGrid(slots, 0, x4, y3Even);
                    break;
                case 2: // 12: split twin columns
                    AddGrid(slots, 0, new[] { -4, -2, 2, 4 }, y3Even);
                    break;
                case 3: // 15: 4x3 + 3 center tier
                    AddGrid(slots, 0, x4, y3Even);
                    AddPoints(slots, 1, (-2, 0), (0, 0), (2, 0));
                    break;
                case 4: // 15: 4x3 + triangle crown
                    AddGrid(slots, 0, x4, y3Even);
                    AddPoints(slots, 1, (-2, -1), (2, -1), (0, 2));
                    break;
                case 5: // 18: notched 4x4 (14) + 2x2 (4)
                    AddGridExcluding(slots, 0, x4, y4, (-3, 3), (3, -3));
                    AddGrid(slots, 1, x2, y2);
                    break;
                case 6: // 18: 4x4 ring (12) + 3x2 core (6)
                    AddGridExcluding(slots, 0, x4, y4, (-1, -1), (1, -1), (-1, 1), (1, 1));
                    AddGrid(slots, 1, x3Even, new[] { -1, 1 });
                    break;
                case 7: // 21: 4x4 (16) + 5 X-crown (5)
                    AddGrid(slots, 0, x4, y4);
                    AddPoints(slots, 1, (-2, -2), (2, -2), (0, 0), (-2, 2), (2, 2));
                    break;
                case 8: // 21: 4x3 (12) + 3x3 (9)
                    AddGrid(slots, 0, x4, y3Even);
                    AddGrid(slots, 1, x3Even, y3Even);
                    break;
                case 9: // 24: 4x4 (16) + 3x2 (6) + top pair (2)
                    AddGrid(slots, 0, x4, y4);
                    AddGrid(slots, 1, x3Even, new[] { -1, 1 });
                    AddPoints(slots, 2, (-1, 0), (1, 0));
                    break;
                case 10: // 24: 4x4 (16) + 7 hollow crown + 1 peak
                    AddGrid(slots, 0, x4, y4);
                    AddGridExcluding(slots, 1, x3Even, y3Even, (-2, 0), (2, 0));
                    AddPoints(slots, 2, (0, 0));
                    break;
                case 11: // 24: U-arch (14 + 10)
                    AddGrid(slots, 0, x5, new[] { 3 });
                    AddPoints(slots, 0, (-4, 1), (0, 1), (4, 1), (-4, -1), (4, -1), (-4, -3), (-2, -3), (2, -3), (4, -3));
                    AddGrid(slots, 1, x4, new[] { 2 });
                    AddPoints(slots, 1, (-3, 0), (3, 0), (0, 0), (-3, -2), (3, -2), (0, -2));
                    break;
                case 12: // 27: 4x4 + 3x3 + 2 peak
                    AddGrid(slots, 0, x4, y4);
                    AddGrid(slots, 1, x3Even, y3Even);
                    AddPoints(slots, 2, (-1, 0), (1, 0));
                    break;
                case 13: // 27: 5x3 bridge (15) + 4x2 (8) + 4 crest (4)
                    AddGrid(slots, 0, x5, y3Even);
                    AddGrid(slots, 1, x4, new[] { -1, 1 });
                    AddPoints(slots, 2, (-2, 0), (0, 0), (2, 0), (0, 2));
                    break;
                case 14: // 30: 5x3 (15) + 4x2 (8) + 3x2 (6) + peak (1)
                    AddGrid(slots, 0, x5, y3Even);
                    AddGrid(slots, 1, x4, new[] { -1, 1 });
                    AddGrid(slots, 2, x3Even, new[] { -2, 0 });
                    AddPoints(slots, 3, (0, -1));
                    break;
                case 15: // 30: Twin Pagodas (18 + 7 + 4 + 1)
                    AddGrid(slots, 0, new[] { -4, -2, 2, 4 }, y4);
                    AddPoints(slots, 0, (0, -1), (0, 1));
                    AddPoints(slots, 1, (-3, -2), (-3, 0), (-3, 2), (3, -2), (3, 0), (3, 2), (0, 0));
                    AddPoints(slots, 2, (-3, -1), (-3, 1), (3, -1), (3, 1));
                    AddPoints(slots, 3, (0, 0));
                    break;
                case 16: // 30: Fountain Court (16 + 12 + 2)
                    AddGridExcluding(slots, 0, x5, y4, (-2, -1), (2, -1), (-2, 1), (2, 1));
                    AddGrid(slots, 1, x4, y3Even);
                    AddPoints(slots, 2, (-1, 0), (1, 0));
                    break;
                case 17: // 33: Stepped Ziggurat (20 + 10 + 3)
                    AddGrid(slots, 0, x5, y4);
                    AddGrid(slots, 1, x4, new[] { -2, 2 });
                    AddPoints(slots, 1, (-3, 0), (3, 0));
                    AddPoints(slots, 2, (-2, 0), (0, 0), (2, 0));
                    break;
                case 18: // 33: Chevron Wing (18 + 12 + 3)
                    AddGridExcluding(slots, 0, x5, y4, (0, 3), (0, 1));
                    AddGrid(slots, 1, x4, y3Even);
                    AddPoints(slots, 2, (-2, -1), (2, -1), (0, 1));
                    break;
                case 19: // 36: Fortress Walls (20 + 12 + 4)
                    AddGrid(slots, 0, x5, y4);
                    AddGrid(slots, 1, x4, y3Even);
                    AddGrid(slots, 2, x2, y2);
                    break;
                case 20: // 36: Explorer Crown (20 + 10 + 4 + 2)
                    AddGrid(slots, 0, x5, y4);
                    AddGridExcluding(slots, 1, x4, y3Even, (-1, -2), (1, -2));
                    AddPoints(slots, 2, (-2, 0), (0, 0), (2, 0), (0, 2));
                    AddPoints(slots, 3, (-1, 1), (1, 1));
                    break;
                case 21: // 36: Vault Entrance (20 + 12 + 3 + 1)
                    AddGrid(slots, 0, x5, y4);
                    AddGrid(slots, 1, x4, y3Even);
                    AddPoints(slots, 2, (-2, 0), (0, 0), (2, 0));
                    AddPoints(slots, 3, (0, 0));
                    break;
                case 22: // 36: Obsidian Cross (20 + 9 + 4 + 3)
                    AddGrid(slots, 0, x5, y4);
                    AddGrid(slots, 1, x3Even, y3Even);
                    AddGrid(slots, 2, x2, y2);
                    AddPoints(slots, 3, (-2, 0), (0, 0), (2, 0));
                    break;
                case 23: // 39: Sanctum Pillars (20 + 12 + 6 + 1)
                    AddGrid(slots, 0, x5, y4);
                    AddGrid(slots, 1, x4, y3Even);
                    AddGrid(slots, 2, x3Even, new[] { -1, 1 });
                    AddPoints(slots, 3, (0, 0));
                    break;
                case 24: // 39: Double Diamond (20 + 12 + 5 + 2)
                    AddGrid(slots, 0, x5, y4);
                    AddGrid(slots, 1, x4, y3Even);
                    AddPoints(slots, 2, (-2, 0), (2, 0), (0, 2), (0, -2), (0, 0));
                    AddPoints(slots, 3, (-1, 0), (1, 0));
                    break;
                case 25: // 39: Spiral Rise (20 + 12 + 4 + 3)
                    AddGrid(slots, 0, x5, y4);
                    AddGrid(slots, 1, x4, y3Even);
                    AddPoints(slots, 2, (-2, -1), (2, -1), (0, 1), (-2, 1));
                    AddPoints(slots, 3, (-1, 0), (1, 0), (0, 2));
                    break;
                case 26: // 42: Royal Citadel (20 + 12 + 7 + 3)
                    AddGrid(slots, 0, x5, y4);
                    AddGrid(slots, 1, x4, y3Even);
                    AddGridExcluding(slots, 2, x3Even, y3Even, (0, 2), (0, -2));
                    AddPoints(slots, 3, (-1, 0), (1, 0), (0, 2));
                    break;
                case 27: // 42: Cathedral Nave (20 + 12 + 6 + 4)
                    AddGrid(slots, 0, x5, y4);
                    AddGrid(slots, 1, x4, y3Even);
                    AddGrid(slots, 2, x3Even, new[] { -1, 1 });
                    AddGrid(slots, 3, x2, y2);
                    break;
                case 28: // 42: Mirror Labyrinth (20 + 12 + 7 + 3)
                    AddGrid(slots, 0, x5, y4);
                    AddGrid(slots, 1, x4, y3Even);
                    AddGridExcluding(slots, 2, x3Even, y3Even, (-2, -2), (2, 2));
                    AddPoints(slots, 3, (-1, 0), (1, 0), (0, -2));
                    break;
                case 29: // 45: Starburst Spire (20 + 12 + 9 + 4)
                    AddGrid(slots, 0, x5, y4);
                    AddGrid(slots, 1, x4, y3Even);
                    AddGrid(slots, 2, x3Even, y3Even);
                    AddGrid(slots, 3, x2, y2);
                    break;
                case 30: // 45: Grand Finale (20 + 12 + 9 + 4)
                    AddGrid(slots, 0, x5, y4);
                    AddGrid(slots, 1, x4, y3Even);
                    AddGrid(slots, 2, x3Even, y3Even);
                    AddPoints(slots, 3, (-2, 0), (0, 0), (2, 0), (0, 2));
                    break;
            }

            return slots;
        }

        private static void AddGrid(List<SlotCoord> list, int layer, int[] xs, int[] ys)
        {
            for (int yi = ys.Length - 1; yi >= 0; yi--)
            {
                for (int xi = 0; xi < xs.Length; xi++)
                {
                    list.Add(new SlotCoord(layer, xs[xi], ys[yi]));
                }
            }
        }

        private static void AddGridExcluding(
            List<SlotCoord> list,
            int layer,
            int[] xs,
            int[] ys,
            params (int x, int y)[] excluded)
        {
            for (int yi = ys.Length - 1; yi >= 0; yi--)
            {
                for (int xi = 0; xi < xs.Length; xi++)
                {
                    int x = xs[xi];
                    int y = ys[yi];
                    bool skip = false;
                    for (int e = 0; e < excluded.Length; e++)
                    {
                        if (excluded[e].x == x && excluded[e].y == y)
                        {
                            skip = true;
                            break;
                        }
                    }

                    if (!skip)
                    {
                        list.Add(new SlotCoord(layer, x, y));
                    }
                }
            }
        }

        private static void AddPoints(List<SlotCoord> list, int layer, params (int x, int y)[] coords)
        {
            for (int i = 0; i < coords.Length; i++)
            {
                list.Add(new SlotCoord(layer, coords[i].x, coords[i].y));
            }
        }

        private static void Shuffle<T>(IList<T> items, Random rng)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (items[i], items[j]) = (items[j], items[i]);
            }
        }
    }
}
