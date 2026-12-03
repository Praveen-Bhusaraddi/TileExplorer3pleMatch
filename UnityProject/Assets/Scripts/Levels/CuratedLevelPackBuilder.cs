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
    /// Deterministically constructs all 100 curated levels across 10 destination chapters
    /// with reverse-peel solvable tile distributions.
    /// </summary>
    public static class CuratedLevelPackBuilder
    {
        public const int TotalLevelCount = 100;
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
            // Chapter 1: Meadow France (1-10)
            "First Steps", "Twin Columns", "Sunlit Steps", "Double Deck", "Meadow Cross",
            "Garden Ring", "Twin Hills", "Lantern Court", "Terrace Steps", "Meadow Gate",
            // Chapter 2: Patagonia Falls (11-20)
            "Amber Arch", "Amber Pyramid", "Bridge Crossing", "Diamond Plaza", "Twin Pagodas",
            "Fountain Court", "Stepped Ziggurat", "Chevron Wing", "Fortress Walls", "Explorer Crown",
            // Chapter 3: Royal Alpine Citadel (21-30)
            "Vault Entrance", "Obsidian Cross", "Sanctum Pillars", "Double Diamond", "Spiral Rise",
            "Royal Citadel", "Cathedral Nave", "Mirror Labyrinth", "Starburst Spire", "Grand Finale",
            // Chapter 4: Nordic Fjord (31-40)
            "Fjord Echo", "Viking Haven", "Glacial Mist", "Midnight Sun", "Geiranger Pass",
            "Lofoten Waters", "Whale Bay", "Aurora Cliff", "Nordic Haven", "Fjord Fortress",
            // Chapter 5: Stockholm Arch (41-50)
            "Gamla Stan", "Royal Palace", "Baltic Breeze", "Archipelago Key", "Cobblestone Walk",
            "Vasa Heritage", "Skansen Ridge", "Stortorget Square", "Stockholm Spire", "Archipelago Crown",
            // Chapter 6: Aurora Pines (51-60)
            "Whispering Pines", "Emerald Veil", "Boreal Forest", "Frozen Stream", "Starlight Trail",
            "Pine Cone Vale", "Northern Lights", "Frost Needle", "Taiga Sanctuary", "Boreal Apex",
            // Chapter 7: Kyoto Torii (61-70)
            "Crimson Gate", "Bamboo Whisper", "Zen Garden", "Tea House Path", "Golden Pavilion",
            "Maple Courtyard", "Silver Shrine", "Kiyomizu Slope", "Lotus Pavilion", "Imperial Garden",
            // Chapter 8: Mount Fuji (71-80)
            "Snowcap Summit", "Fifth Station", "Five Lakes", "Cherry Blossom Ridge", "Cloud Sea",
            "Obsidian Slope", "Crater Rim", "Sunrise Ascent", "Fuji Sanctuary", "Sacred Peak",
            // Chapter 9: Swiss Glacier (81-90)
            "Matterhorn Horn", "Jungfrau Pass", "Aletsch Ice", "Alpine Meadow", "Chalet Terrace",
            "Glacier Express", "Eiger North Wall", "Zermatt Valley", "Crystal Serac", "Glacial Citadel",
            // Chapter 10: Grand Explorer Apex (91-100)
            "Explorer's Horizon", "Compass Rose", "Atlas Sanctum", "Celestial Meridian", "Wanderer's Odyssey",
            "Crown of Continents", "Cartographer's Map", "Chronicle Summit", "Eternal Vista", "Grand Explorer Apex"
        };

        public static List<CuratedLevelBlueprint> BuildAll30Levels()
        {
            return BuildAllLevels();
        }

        public static List<CuratedLevelBlueprint> BuildAllLevels()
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

        public static DifficultyStage GetStageForLevel(int levelNumber)
        {
            if (levelNumber <= 10) return DifficultyStage.Beginner;
            if (levelNumber <= 20) return DifficultyStage.Explorer;
            return DifficultyStage.Adventurer;
        }

        public static bool IsHardLevel(int levelNumber)
        {
            return levelNumber >= 5 && levelNumber % 5 == 0;
        }

        private static int ResolveTypeCount(int levelNumber, int tileCount)
        {
            int maxByTriples = Math.Max(3, tileCount / 3);
            if (levelNumber <= 2) return Math.Min(4, maxByTriples);
            if (levelNumber <= 4) return Math.Min(7, maxByTriples);
            if (levelNumber <= 7) return Math.Min(10, maxByTriples);
            if (levelNumber <= 12) return Math.Min(13, maxByTriples);
            if (levelNumber <= 20) return Math.Min(15, maxByTriples);
            if (levelNumber <= 35) return Math.Min(17, maxByTriples);
            return Math.Min(TileCatalogTypeCount, maxByTriples);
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

                // Bias peeling strongly toward upper layers & high-blocking tiles so lower layers hide critical unlocks.
                int highestLayer = -1;
                for (int i = 0; i < accessibleBuffer.Count; i++)
                {
                    if (accessibleBuffer[i].Layer > highestLayer) highestLayer = accessibleBuffer[i].Layer;
                }

                int pickedIndex;
                double highLayerBias = levelNumber <= 3 ? 0.45 : (levelNumber <= 10 ? 0.72 : 0.84);
                if (rng.NextDouble() < highLayerBias)
                {
                    var topCandidates = new List<int>(accessibleBuffer.Count);
                    for (int i = 0; i < accessibleBuffer.Count; i++)
                    {
                        BoardTileState cand = accessibleBuffer[i];
                        if (cand.Layer >= highestLayer - 1 || accessibility.CountDirectBlockedDescendants(board, cand) >= 2)
                        {
                            topCandidates.Add(i);
                        }
                    }
                    pickedIndex = topCandidates.Count > 0
                        ? topCandidates[rng.Next(topCandidates.Count)]
                        : rng.Next(accessibleBuffer.Count);
                }
                else
                {
                    pickedIndex = rng.Next(accessibleBuffer.Count);
                }

                int id = accessibleBuffer[pickedIndex].InstanceId;
                board.TryRemoveFromBoard(id, out _);
                peelOrder.Add(id);
            }

            // Build shuffled sequence of triple types ensuring full coverage of typeCount across triples.
            var tripleTypes = new List<int>(tripleCount);
            for (int t = 0; t < tripleCount; t++)
            {
                tripleTypes.Add(t % typeCount);
            }
            Shuffle(tripleTypes, rng);

            // Concurrent multi-stack assignment along guaranteed-legal peelOrder:
            // Maintains the induction invariant: if trayLoad == 6 -> must complete a double;
            // if trayLoad == 5 -> never open a new single unless doubles >= 1.
            // Lower completion rate after tutorial forces players to juggle 5-6 distinct types across 4-7 layers.
            int trayCap = levelNumber <= 2 ? 4 : (levelNumber <= 6 ? 5 : 6);
            int targetConcurrent = levelNumber <= 2 ? 2 : (levelNumber <= 6 ? 4 : (levelNumber <= 15 ? 5 : 6));
            if (IsHardLevel(levelNumber))
            {
                trayCap = 6;
                targetConcurrent = Math.Max(targetConcurrent, 6);
            }

            var assignedTypes = new int[total];
            var remainingCopies = new int[tripleCount];
            var inTrayCount = new int[tripleCount];
            for (int t = 0; t < tripleCount; t++) remainingCopies[t] = 3;

            var startedTriples = new List<int>(tripleCount);
            int nextUnstarted = 0;
            int trayLoad = 0;

            for (int p = 0; p < total; p++)
            {
                int doublesCount = 0;
                int singlesCount = 0;
                for (int i = 0; i < startedTriples.Count; i++)
                {
                    int tIdx = startedTriples[i];
                    if (inTrayCount[tIdx] == 2) doublesCount++;
                    else if (inTrayCount[tIdx] == 1) singlesCount++;
                }

                var candidates = new List<int>(8);
                bool mustCompleteDouble = trayLoad >= trayCap && doublesCount > 0;
                bool mustPromoteOrComplete = trayLoad >= trayCap - 1 && doublesCount == 0 && singlesCount > 0;

                if (mustCompleteDouble)
                {
                    for (int i = 0; i < startedTriples.Count; i++)
                    {
                        if (inTrayCount[startedTriples[i]] == 2) candidates.Add(startedTriples[i]);
                    }
                }
                else if (mustPromoteOrComplete)
                {
                    for (int i = 0; i < startedTriples.Count; i++)
                    {
                        if (inTrayCount[startedTriples[i]] == 1) candidates.Add(startedTriples[i]);
                    }
                }
                else
                {
                    bool canOpenNew = nextUnstarted < tripleCount
                        && trayLoad < trayCap
                        && !(trayLoad >= trayCap - 1 && doublesCount == 0);

                    if (canOpenNew && (startedTriples.Count < targetConcurrent || (levelNumber >= 4 && rng.NextDouble() < 0.62)))
                    {
                        candidates.Add(nextUnstarted);
                    }

                    // Delay pair completions on harder levels so the player holds multiple open pairs and must dig deep.
                    double completeChance = levelNumber <= 2 ? 0.85 : (levelNumber <= 6 ? 0.38 : (IsHardLevel(levelNumber) ? 0.12 : 0.20));
                    if (doublesCount > 0 && (rng.NextDouble() < completeChance || nextUnstarted >= tripleCount || trayLoad >= trayCap - 1))
                    {
                        for (int i = 0; i < startedTriples.Count; i++)
                        {
                            if (inTrayCount[startedTriples[i]] == 2) candidates.Add(startedTriples[i]);
                        }
                    }

                    if (singlesCount > 0 && trayLoad < trayCap)
                    {
                        double advanceChance = levelNumber <= 6 ? 0.55 : 0.35;
                        if (rng.NextDouble() < advanceChance || candidates.Count == 0)
                        {
                            for (int i = 0; i < startedTriples.Count; i++)
                            {
                                if (inTrayCount[startedTriples[i]] == 1) candidates.Add(startedTriples[i]);
                            }
                        }
                    }

                    if (candidates.Count == 0 && canOpenNew)
                    {
                        candidates.Add(nextUnstarted);
                    }

                    if (candidates.Count == 0)
                    {
                        for (int i = 0; i < startedTriples.Count; i++) candidates.Add(startedTriples[i]);
                    }
                }

                int chosenTriple = candidates[rng.Next(candidates.Count)];
                if (chosenTriple == nextUnstarted)
                {
                    // Swap tripleTypes[nextUnstarted] with a future unstarted triple whose type is not yet active if possible
                    // so decoy tiles present maximum visual diversity without redundant DFS branches.
                    for (int probe = nextUnstarted + 1; probe < tripleCount; probe++)
                    {
                        if (!HasActiveType(startedTriples, tripleTypes, tripleTypes[nextUnstarted]))
                        {
                            break;
                        }

                        if (!HasActiveType(startedTriples, tripleTypes, tripleTypes[probe]))
                        {
                            (tripleTypes[nextUnstarted], tripleTypes[probe]) = (tripleTypes[probe], tripleTypes[nextUnstarted]);
                            break;
                        }
                    }

                    startedTriples.Add(chosenTriple);
                    nextUnstarted++;
                }

                remainingCopies[chosenTriple]--;
                if (inTrayCount[chosenTriple] == 2)
                {
                    inTrayCount[chosenTriple] = 0;
                    trayLoad -= 2;
                    startedTriples.Remove(chosenTriple);
                }
                else
                {
                    inTrayCount[chosenTriple]++;
                    trayLoad += 1;
                }

                assignedTypes[peelOrder[p]] = tripleTypes[chosenTriple];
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

        private static bool HasActiveType(List<int> activeTriples, List<int> tripleTypes, int targetType)
        {
            for (int i = 0; i < activeTriples.Count; i++)
            {
                if (tripleTypes[activeTriples[i]] == targetType)
                {
                    return true;
                }
            }
            return false;
        }

        private static List<SlotCoord> BuildGeometryForLevel(int level)
        {
            var slots = new List<SlotCoord>(96);
            int[] x5 = { -4, -2, 0, 2, 4 };
            int[] x4 = { -3, -1, 1, 3 };
            int[] x3 = { -2, 0, 2 };
            int[] x2 = { -1, 1 };
            int[] y4 = { -3, -1, 1, 3 };
            int[] y3 = { -2, 0, 2 };
            int[] y2 = { -1, 1 };

            switch (level)
            {
                case 1: // 12: 2-layer gentle tutorial (9 + 3)
                    AddGrid(slots, 0, x3, y3);
                    AddPoints(slots, 1, (-1, 0), (1, 0), (0, 2));
                    break;

                case 2: // 15: 2-layer bridge (12 + 3)
                    AddGrid(slots, 0, x4, y3);
                    AddPoints(slots, 1, (-2, 0), (0, 0), (2, 0));
                    break;

                case 3: // 21: 3-layer classic (12 + 6 + 3)
                    AddGrid(slots, 0, x4, y3);
                    AddGrid(slots, 1, x3, y2);
                    AddPoints(slots, 2, (-2, 0), (0, 0), (2, 0));
                    break;

                case 4: // 27: 3-layer notched court (16 + 9 + 2)
                    AddGrid(slots, 0, x4, y4);
                    AddGrid(slots, 1, x3, y3);
                    AddPoints(slots, 2, (-1, 0), (1, 0));
                    break;

                case 5: // 36 (HARD): 4-layer Meadow Cross + flank stacks
                    AddGrid(slots, 0, x4, y4); // 16
                    AddPoints(slots, 0, (-5, 0), (5, 0)); // +2 = 18
                    AddGrid(slots, 1, x3, y3); // +9 = 27
                    AddGrid(slots, 2, x2, y2); // +4 = 31
                    AddPoints(slots, 2, (-4, 0), (4, 0)); // +2 = 33
                    AddPoints(slots, 3, (-2, 0), (0, 0), (2, 0)); // +3 = 36
                    break;

                case 6: // 39: 4-layer Garden Ring
                    AddGridExcluding(slots, 0, x5, y4, (-4, -3), (4, 3)); // 18
                    AddGrid(slots, 1, x4, y3); // +12 = 30
                    AddGrid(slots, 2, x3, y2); // +6 = 36
                    AddPoints(slots, 3, (-2, 0), (0, 0), (2, 0)); // +3 = 39
                    break;

                case 7: // 42: 4-layer Twin Hills
                    AddGrid(slots, 0, x5, y4); // 20
                    AddGridExcluding(slots, 1, x4, y3, (-3, -2), (3, 2)); // +10 = 30
                    AddGrid(slots, 2, x3, y3); // +9 = 39
                    AddPoints(slots, 3, (-2, 0), (0, 0), (2, 0)); // +3 = 42
                    break;

                case 8: // 45: 4-layer Lantern Court with flank pairs
                    AddGridExcluding(slots, 0, x5, y4, (-4, -3), (4, -3), (-4, 3), (4, 3)); // 16
                    AddPoints(slots, 0, (-6, 0), (6, 0)); // +2 = 18
                    AddGrid(slots, 1, x4, y3); // +12 = 30
                    AddGrid(slots, 2, x3, y3); // +9 = 39
                    AddGrid(slots, 3, x2, y2); // +4 = 43
                    AddPoints(slots, 3, (-3, 0), (3, 0)); // +2 = 45
                    break;

                case 9: // 48: 5-layer Terrace Steps (0..4)
                    AddGrid(slots, 0, x5, y4); // 20
                    AddGrid(slots, 1, x4, y3); // +12 = 32
                    AddGrid(slots, 2, x3, y3); // +9 = 41
                    AddGrid(slots, 3, x2, y2); // +4 = 45
                    AddPoints(slots, 3, (-3, 0), (3, 0)); // +2 = 47
                    AddPoints(slots, 4, (0, 0)); // +1 = 48
                    break;

                case 10: // 51 (HARD): 5-layer Meadow Gate with 4-tier wing pillars
                    AddGrid(slots, 0, x5, y4); // 20
                    AddGrid(slots, 1, x4, y3); // +12 = 32
                    AddPoints(slots, 1, (-5, 0), (5, 0)); // +2 = 34
                    AddGrid(slots, 2, x3, y3); // +9 = 43
                    AddPoints(slots, 2, (-4, 0), (4, 0)); // +2 = 45
                    AddGrid(slots, 3, x2, y2); // +4 = 49
                    AddPoints(slots, 4, (-1, 0), (1, 0)); // +2 = 51
                    break;

                case 11: // 51: 5-layer Amber Arch
                    AddGridExcluding(slots, 0, x5, y4, (0, -3)); // 19
                    AddPoints(slots, 0, (-6, 0), (6, 0)); // +2 = 21
                    AddGrid(slots, 1, x4, y3); // +12 = 33
                    AddGrid(slots, 2, x3, y3); // +9 = 42
                    AddGrid(slots, 3, x2, y2); // +4 = 46
                    AddPoints(slots, 3, (-3, 0), (3, 0)); // +2 = 48
                    AddPoints(slots, 4, (-2, 0), (0, 0), (2, 0)); // +3 = 51
                    break;

                case 12: // 54: 5-layer Amber Pyramid
                    AddGrid(slots, 0, x5, y4); // 20
                    AddPoints(slots, 0, (-6, -1), (6, 1)); // +2 = 22
                    AddGrid(slots, 1, x4, y3); // +12 = 34
                    AddGrid(slots, 2, x3, y3); // +9 = 43
                    AddPoints(slots, 2, (-4, 0), (4, 0)); // +2 = 45
                    AddGrid(slots, 3, x2, y2); // +4 = 49
                    AddPoints(slots, 3, (-3, 0), (3, 0)); // +2 = 51
                    AddPoints(slots, 4, (-2, 0), (0, 0), (2, 0)); // +3 = 54
                    break;

                case 13: // 54: 5-layer Bridge Crossing
                    AddGridExcluding(slots, 0, x5, y4, (-2, 3), (2, 3)); // 18
                    AddPoints(slots, 0, (-6, -1), (-6, 1), (6, -1), (6, 1)); // +4 = 22
                    AddGrid(slots, 1, x4, y3); // +12 = 34
                    AddGrid(slots, 2, x3, y3); // +9 = 43
                    AddGrid(slots, 3, x2, y2); // +4 = 47
                    AddPoints(slots, 3, (-3, 0), (3, 0), (0, 3), (0, -3)); // +4 = 51
                    AddPoints(slots, 4, (-2, 0), (0, 0), (2, 0)); // +3 = 54
                    break;

                case 14: // 57: 5-layer Diamond Plaza
                    AddGridExcluding(slots, 0, x5, y4, (-4, -3), (4, -3), (-4, 3), (4, 3)); // 16
                    AddPoints(slots, 0, (0, -5), (0, 5), (-6, 0), (6, 0)); // +4 = 20
                    AddGrid(slots, 1, x4, y3); // +12 = 32
                    AddPoints(slots, 1, (-5, 0), (5, 0)); // +2 = 34
                    AddGrid(slots, 2, x3, y3); // +9 = 43
                    AddPoints(slots, 2, (-4, 0), (4, 0)); // +2 = 45
                    AddGrid(slots, 3, x2, y2); // +4 = 49
                    AddPoints(slots, 3, (-3, 0), (3, 0), (0, 3), (0, -3)); // +4 = 53
                    AddPoints(slots, 4, (-2, 0), (0, 0), (2, 0), (0, 2)); // +4 = 57
                    break;

                case 15: // 60 (HARD): 5-layer Twin Pagodas with dual 5-stack towers
                    AddGrid(slots, 0, x5, y4); // 20
                    AddPoints(slots, 0, (-6, -2), (-6, 2), (6, -2), (6, 2)); // +4 = 24
                    AddGrid(slots, 1, x4, y3); // +12 = 36
                    AddPoints(slots, 1, (-5, 0), (5, 0)); // +2 = 38
                    AddGrid(slots, 2, x3, y3); // +9 = 47
                    AddPoints(slots, 2, (-4, 0), (4, 0)); // +2 = 49
                    AddGrid(slots, 3, x2, y2); // +4 = 53
                    AddPoints(slots, 3, (-3, 0), (3, 0)); // +2 = 55
                    AddPoints(slots, 4, (-2, 0), (0, 0), (2, 0), (-4, 0), (4, 0)); // +5 = 60
                    break;

                case 16: // 60: 5-layer Twin Bastion Pit (15 distinct types, 5 layers)
                    AddGridExcluding(slots, 0, x5, y4, (0, -1), (0, 1)); // 18
                    AddPoints(slots, 0, (-6, -2), (-6, 2), (6, -2), (6, 2)); // +4 = 22
                    AddGrid(slots, 1, x4, y3); // +12 = 34
                    AddPoints(slots, 1, (-5, -1), (-5, 1), (5, -1), (5, 1)); // +4 = 38
                    AddGrid(slots, 2, x3, y3); // +9 = 47
                    AddPoints(slots, 2, (-4, 0), (4, 0)); // +2 = 49
                    AddGrid(slots, 3, x2, y2); // +4 = 53
                    AddPoints(slots, 3, (-3, -2), (3, -2), (-3, 2), (3, 2)); // +4 = 57
                    AddPoints(slots, 4, (-2, 0), (0, 0), (2, 0)); // +3 = 60
                    break;

                case 17: // 63: 5-layer Stepped Ziggurat
                    AddGrid(slots, 0, x5, y4); // 20
                    AddPoints(slots, 0, (-6, 0), (6, 0), (0, -5), (0, 5)); // +4 = 24
                    AddGrid(slots, 1, x4, y3); // +12 = 36
                    AddPoints(slots, 1, (-5, 0), (5, 0)); // +2 = 38
                    AddGrid(slots, 2, x3, y3); // +9 = 47
                    AddPoints(slots, 2, (-4, -2), (-4, 2), (4, -2), (4, 2)); // +4 = 51
                    AddGrid(slots, 3, x2, y2); // +4 = 55
                    AddPoints(slots, 3, (-3, 0), (3, 0)); // +2 = 57
                    AddGrid(slots, 4, x3, y2); // +6 = 63
                    break;

                case 18: // 63: 5-layer Chevron Wing
                    AddGridExcluding(slots, 0, x5, y4, (0, 3), (0, 1)); // 18
                    AddPoints(slots, 0, (-6, -2), (-6, 2), (6, -2), (6, 2), (0, -5), (0, 5)); // +6 = 24
                    AddGrid(slots, 1, x4, y3); // +12 = 36
                    AddPoints(slots, 1, (-5, 0), (5, 0)); // +2 = 38
                    AddGrid(slots, 2, x3, y3); // +9 = 47
                    AddPoints(slots, 2, (-4, 0), (4, 0)); // +2 = 49
                    AddGrid(slots, 3, x2, y2); // +4 = 53
                    AddPoints(slots, 3, (-3, -2), (3, -2), (-3, 2), (3, 2)); // +4 = 57
                    AddGrid(slots, 4, x3, y2); // +6 = 63
                    break;

                case 19: // 66: 5-layer Fortress Walls
                    AddGrid(slots, 0, x5, y4); // 20
                    AddPoints(slots, 0, (-6, -3), (-6, 3), (6, -3), (6, 3)); // +4 = 24
                    AddGrid(slots, 1, x4, y4); // +16 = 40
                    AddGrid(slots, 2, x3, y3); // +9 = 49
                    AddPoints(slots, 2, (-4, 0), (4, 0)); // +2 = 51
                    AddGrid(slots, 3, x2, y2); // +4 = 55
                    AddPoints(slots, 3, (-3, 0), (3, 0), (0, -3), (0, 3)); // +4 = 59
                    AddGrid(slots, 4, x3, y2); // +6 = 65
                    AddPoints(slots, 4, (0, 2)); //Wait (0,2) overlaps x3,y2=(0,1)? Wait (0,3) is safe vs y2={-1,1}!
                    slots.RemoveAt(slots.Count - 1);
                    AddPoints(slots, 4, (0, 3)); // 66
                    break;

                case 20: // 69 (HARD): 6-layer Explorer Crown (0..5)
                    AddGrid(slots, 0, x5, y4); // 20
                    AddPoints(slots, 0, (-6, -2), (-6, 2), (6, -2), (6, 2)); // +4 = 24
                    AddGrid(slots, 1, x4, y4); // +16 = 40
                    AddGrid(slots, 2, x3, y3); // +9 = 49
                    AddPoints(slots, 2, (-4, 0), (4, 0)); // +2 = 51
                    AddGrid(slots, 3, x4, y2); // +8 = 59
                    AddGrid(slots, 4, x3, y2); // +6 = 65
                    AddGrid(slots, 5, x2, y2); // +4 = 69
                    break;

                default:
                    if (level <= 30)
                    {
                        BuildMidTowerGeometry(slots, level);
                    }
                    else
                    {
                        BuildExtendedGeometry(slots, level);
                    }
                    break;
            }

            if (slots.Count % 3 != 0)
            {
                throw new InvalidOperationException($"Level {level} slot count {slots.Count} is not divisible by 3.");
            }

            return slots;
        }

        private static void BuildMidTowerGeometry(List<SlotCoord> slots, int level)
        {
            // Levels 21..30: 66 to 81 tiles across 5 to 6 layers (0..5) with distinct silhouettes and flank stacks.
            int[] x5 = { -4, -2, 0, 2, 4 };
            int[] x4 = { -3, -1, 1, 3 };
            int[] x3 = { -2, 0, 2 };
            int[] x2 = { -1, 1 };
            int[] y4 = { -3, -1, 1, 3 };
            int[] y3 = { -2, 0, 2 };
            int[] y2 = { -1, 1 };

            int variant = level - 21; // 0..9

            // Layer 0 (24 slots)
            if (variant % 2 == 0)
            {
                AddGrid(slots, 0, x5, y4); // 20
                AddPoints(slots, 0, (-6, -2), (-6, 2), (6, -2), (6, 2)); // +4 = 24
            }
            else
            {
                AddGridExcluding(slots, 0, x5, y4, (0, -3), (0, 3)); // 18
                AddPoints(slots, 0, (-6, -2), (-6, 0), (-6, 2), (6, -2), (6, 0), (6, 2)); // +6 = 24
            }

            // Layer 1 (16 slots -> 40)
            AddGrid(slots, 1, x4, y4);

            // Layer 2 (12 slots -> 52)
            AddGrid(slots, 2, x3, y3); // 9
            AddPoints(slots, 2, (-4, 0), (4, 0), (0, -4)); // +3 = 12 (0,-4 clears y3=-2 by 2)

            // Layer 3 (10 slots -> 62)
            AddGrid(slots, 3, x4, y2); // 8
            AddPoints(slots, 3, (-1, 3), (1, 3)); // +2 = 10

            // Layer 4 (6 slots -> 68)
            AddGrid(slots, 4, x3, y2);

            // Extra escalation for L22..30: +4 on Layer 5 + side blind card stacks in triples
            if (variant == 0)
            {
                // L21: 66 tiles (trim 2 from L4? Wait 68 + 1 peak = 69 -> 6 layers on L21 too!)
                AddPoints(slots, 5, (0, 0)); // 69 tiles, 6 layers!
                return;
            }

            // Add 4 tiles on Layer 5 -> 72 total
            AddGrid(slots, 5, x2, y2); // 68 + 4 = 72 tiles, 6 layers!

            // Add cascading side stacks / crowns per higher level up to 81 tiles
            if (variant >= 2) AddVerticalStack(slots, -6, 0, 1, 3); // L1,L2,L3 -> 75
            if (variant >= 5) AddVerticalStack(slots, 6, 0, 1, 3); // L1,L2,L3 -> 78
            if (variant >= 8) AddPoints(slots, 5, (-3, 0), (3, 0), (0, 3)); // -> 81
        }

        private static void BuildExtendedGeometry(List<SlotCoord> slots, int level)
        {
            // Levels 31..100: 10 distinct architectural archetypes spanning 5-7 layers (72 to 108 tiles)
            // with cross-locked interiors, courtyard wells, and tall multi-layer wing stacks.
            int archetype = (level - 31) % 10;
            int difficultyRank = (level - 31) / 10; // 0..6
            bool isHard = IsHardLevel(level);

            int[] x5 = { -4, -2, 0, 2, 4 };
            int[] x4 = { -3, -1, 1, 3 };
            int[] x3 = { -2, 0, 2 };
            int[] x2 = { -1, 1 };
            int[] y4 = { -3, -1, 1, 3 };
            int[] y3 = { -2, 0, 2 };
            int[] y2 = { -1, 1 };

            // Layer 0 (24 tiles): Distinct outer footprint per archetype
            switch (archetype)
            {
                case 0: // Fjord Spire: notched outer + flank bays
                case 5:
                    AddGridExcluding(slots, 0, x5, y4, (-4, 3), (4, 3)); // 18
                    AddPoints(slots, 0, (-6, -2), (-6, 0), (-6, 2), (6, -2), (6, 0), (6, 2)); // +6 = 24
                    break;
                case 1: // Twin Bridges: hollow north/south gate
                case 6:
                    AddGridExcluding(slots, 0, x5, y4, (0, -3), (0, 3)); // 18
                    AddPoints(slots, 0, (-6, -1), (-6, 1), (6, -1), (6, 1), (-2, -5), (2, -5)); // +6 = 24
                    break;
                case 2: // Diamond Lotus: 4 chamfered corners + north/south diamond tips
                case 7:
                    AddGridExcluding(slots, 0, x5, y4, (-4, -3), (4, -3), (-4, 3), (4, 3)); // 16
                    AddPoints(slots, 0, (-6, -1), (-6, 1), (6, -1), (6, 1), (-2, -5), (2, -5), (-2, 5), (2, 5)); // +8 = 24
                    break;
                case 3: // Inner Sanctuary: central courtyard hole
                case 8:
                    AddGridExcluding(slots, 0, x5, y4, (0, -1), (0, 1)); // 18
                    AddPoints(slots, 0, (-6, -2), (-6, 2), (6, -2), (6, 2), (0, -5), (0, 5)); // +6 = 24
                    break;
                default: // Cross Bastion: corner spurs + side arms
                    AddGridExcluding(slots, 0, x5, y4, (-2, 3), (2, 3)); // 18
                    AddPoints(slots, 0, (-6, -2), (-6, 2), (6, -2), (6, 2), (-4, -5), (4, -5)); // +6 = 24
                    break;
            }

            // Layer 1 (18 tiles -> 42)
            AddGrid(slots, 1, x4, y4); // 16
            AddPoints(slots, 1, (-5, 0), (5, 0)); // +2 = 18

            // Layer 2 (12 tiles -> 54)
            AddGrid(slots, 2, x3, y3); // 9
            AddPoints(slots, 2, (-4, 0), (4, 0), (0, -4)); // +3 = 12

            // Layer 3 (9 tiles -> 63)
            AddGrid(slots, 3, x4, y2); // 8
            AddPoints(slots, 3, (0, 3)); // +1 = 9 (distance from (-1,1),(1,1) along Y is 2 -> no overlap!)

            // Layer 4 (6 tiles -> 69)
            AddGrid(slots, 4, x3, y2); // 6 -> 69 tiles across 5 layers (0..4)

            // Layer 5 crown (+3 -> 72 tiles, 6 full layers!)
            AddPoints(slots, 5, (-2, 0), (0, 0), (2, 0)); // 72 tiles, 6 layers (0..5)!

            // Progressive multi-layer escalation (+3 per tier): keeps symmetry & deep blind stacks
            int tier = difficultyRank + (isHard ? 1 : 0); // 0..7
            if (tier >= 1) // 75: Layer 1 north/south wings
                AddPoints(slots, 1, (-1, -5), (1, -5), (0, 5)); // wait (-1,5) vs (0,5)? Check: (-1,-5),(1,-5) y=-5 clears y4=-3 by 2; (0,5) y=5 clears y4=3 by 2! (+3)

            if (tier >= 2) // 78: Left deep blind wing stack across L2, L3, L4 at (-6, 0)
                AddVerticalStack(slots, -6, 0, 2, 3);

            if (tier >= 3) // 81: Right deep blind wing stack across L2, L3, L4 at (6, 0)
                AddVerticalStack(slots, 6, 0, 2, 3);

            if (tier >= 4) // 84: Layer 6 Summit Peak (7 FULL LAYERS: 0..6!)
                AddPoints(slots, 6, (-1, -1), (1, -1), (0, 1)); // all >= 2 apart! (|-1-1|=2; from (0,1) to (-1,-1) dy=2!)

            if (tier >= 5) // 87: Layer 4 side turrets + north crest
                AddPoints(slots, 4, (-4, 0), (4, 0), (0, 3)); // (-4,0),(4,0) clear x3={-2,0,2} by 2; (0,3) clears y2=1 by 2!

            if (tier >= 6) // 90: Twin upper stacks on Layer 5 sides + crown center
                AddPoints(slots, 5, (-4, 0), (4, 0), (0, 2)); // (0,2) clears (0,0) by 2 and (-2,0)/(2,0) by dy=2!

            if (tier >= 7) // 96..102: Deep 6-layer central flank monoliths on Hard 85+/90+/95+/100
            {
                AddPoints(slots, 2, (-4, 3), (4, 3), (0, 4)); // clear of x3,y3 (max 2) & (-4,0),(4,0),(0,-4) by >=3!
                AddPoints(slots, 3, (-3, -3), (3, -3), (0, -3)); // y=-3 clears y2=-1 by 2; x=-3,0,3 clear each other by 3!
                AddVerticalStack(slots, 0, -5, 4, 3); // Layers 4,5,6 front monolith stack -> 7 layers!
            }
        }

        private static void AddVerticalStack(List<SlotCoord> list, int gridX, int gridY, int startLayer, int count)
        {
            for (int l = 0; l < count; l++)
            {
                list.Add(new SlotCoord(startLayer + l, gridX, gridY));
            }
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
