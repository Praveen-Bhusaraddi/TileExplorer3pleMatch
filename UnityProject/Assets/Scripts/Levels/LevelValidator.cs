using System;
using System.Collections.Generic;
using TileExplorer.Board;
using TileExplorer.Matching;
using TileExplorer.Tray;

namespace TileExplorer.Levels
{
    public readonly struct LevelValidationResult
    {
        public bool IsValid { get; }
        public bool IsSolvable { get; }
        public int ExploredStates { get; }
        public string FailureReason { get; }
        public IReadOnlyList<int> SolutionTileIds { get; }

        public LevelValidationResult(
            bool isValid,
            bool isSolvable,
            int exploredStates,
            string failureReason,
            IReadOnlyList<int> solutionTileIds)
        {
            IsValid = isValid;
            IsSolvable = isSolvable;
            ExploredStates = exploredStates;
            FailureReason = failureReason ?? string.Empty;
            SolutionTileIds = solutionTileIds ?? Array.Empty<int>();
        }
    }

    /// <summary>
    /// Validates level geometry (non-overlapping per-layer half-grid tiles), triple count invariants,
    /// and true forward solvability under BoardModel + TrayModel + MatchResolver rules.
    /// </summary>
    public static class LevelValidator
    {
        public static LevelValidationResult Validate(IReadOnlyList<TilePlacement> placements, int maxVisitedStates = 60000)
        {
            if (placements == null || placements.Count == 0)
            {
                return new LevelValidationResult(false, false, 0, "Level has no placements.", null);
            }

            if (placements.Count % MatchResolver.MatchSize != 0)
            {
                return new LevelValidationResult(false, false, 0,
                    $"Total tile count ({placements.Count}) must be divisible by 3.", null);
            }

            var typeCounts = new Dictionary<int, int>(8);
            var usedInstanceIds = new HashSet<int>();

            for (int i = 0; i < placements.Count; i++)
            {
                TilePlacement a = placements[i];
                if (!usedInstanceIds.Add(a.InstanceId))
                {
                    return new LevelValidationResult(false, false, 0,
                        $"Duplicate InstanceId {a.InstanceId}.", null);
                }

                if (a.Layer < 0)
                {
                    return new LevelValidationResult(false, false, 0,
                        $"Negative layer {a.Layer} on tile {a.InstanceId}.", null);
                }

                if (a.TypeId.Value < 0)
                {
                    return new LevelValidationResult(false, false, 0,
                        $"Invalid TileTypeId {a.TypeId.Value} on tile {a.InstanceId}.", null);
                }

                typeCounts[a.TypeId.Value] = typeCounts.TryGetValue(a.TypeId.Value, out int count) ? count + 1 : 1;

                for (int j = i + 1; j < placements.Count; j++)
                {
                    TilePlacement b = placements[j];
                    if (a.Layer == b.Layer &&
                        Math.Abs(a.GridX - b.GridX) < 2 &&
                        Math.Abs(a.GridY - b.GridY) < 2)
                    {
                        return new LevelValidationResult(false, false, 0,
                            $"Same-layer overlap on layer {a.Layer} between tiles {a.InstanceId} ({a.GridX},{a.GridY}) and {b.InstanceId} ({b.GridX},{b.GridY}).",
                            null);
                    }
                }
            }

            foreach (KeyValuePair<int, int> pair in typeCounts)
            {
                if (pair.Value % MatchResolver.MatchSize != 0)
                {
                    return new LevelValidationResult(false, false, 0,
                        $"TileType {pair.Key} count {pair.Value} is not divisible by 3.", null);
                }
            }

            var board = new BoardModel(placements);
            var tray = new TrayModel();
            var accessibility = new TileAccessibilityService();
            var resolver = new MatchResolver();
            var visited = new HashSet<string>();
            var moveSequence = new List<int>(placements.Count);
            int explored = 0;

            bool solved = TrySolveDfs(board, tray, accessibility, resolver, visited, moveSequence, maxVisitedStates, ref explored);
            if (!solved)
            {
                return new LevelValidationResult(false, false, explored,
                    $"No valid winning sequence found within {explored} explored states.", null);
            }

            return new LevelValidationResult(true, true, explored, string.Empty, moveSequence.ToArray());
        }

        private static bool TrySolveDfs(
            BoardModel board,
            TrayModel tray,
            TileAccessibilityService accessibility,
            MatchResolver resolver,
            HashSet<string> visited,
            List<int> moveSequence,
            int maxVisitedStates,
            ref int explored)
        {
            if (board.RemainingCount == 0 && tray.Count == 0)
            {
                return true;
            }

            if (explored >= maxVisitedStates)
            {
                return false;
            }

            string stateKey = BuildStateKey(board, tray);
            if (!visited.Add(stateKey))
            {
                return false;
            }

            explored++;

            var accessibleBuffer = new List<BoardTileState>(board.RemainingCount);
            accessibility.GetAccessibleTiles(board, accessibleBuffer);
            if (accessibleBuffer.Count == 0)
            {
                return false;
            }

            var candidateIds = new List<int>(accessibleBuffer.Count);
            for (int i = 0; i < accessibleBuffer.Count; i++)
            {
                candidateIds.Add(accessibleBuffer[i].InstanceId);
            }

            // Heuristic ordering: prioritize instant triples (2 already in tray), then pairs (1 in tray),
            // while keeping full backtracking soundness over all legal moves.
            SortCandidatesByTrayAffinity(candidateIds, board, tray);

            for (int i = 0; i < candidateIds.Count; i++)
            {
                int candidateId = candidateIds[i];
                if (!board.TryGetTile(candidateId, out BoardTileState picked) || !picked.IsOnBoard)
                {
                    continue;
                }

                // Clone minimal state cleanly for backtracking
                BoardModel nextBoard = CloneBoard(board);
                TrayModel nextTray = CloneTray(tray);

                if (!nextBoard.TryRemoveFromBoard(candidateId, out BoardTileState removed) || nextTray.IsFull)
                {
                    continue;
                }

                nextTray.Insert(TrayEntry.FromBoardTile(removed));
                resolver.ResolveFirstTriple(nextTray);

                if (nextTray.IsFull && nextBoard.RemainingCount > 0)
                {
                    continue;
                }

                moveSequence.Add(candidateId);
                if (TrySolveDfs(nextBoard, nextTray, accessibility, resolver, visited, moveSequence, maxVisitedStates, ref explored))
                {
                    return true;
                }

                moveSequence.RemoveAt(moveSequence.Count - 1);
            }

            return false;
        }

        private static void SortCandidatesByTrayAffinity(List<int> candidates, BoardModel board, TrayModel tray)
        {
            candidates.Sort((aId, bId) =>
            {
                int aScore = ScoreCandidate(aId, board, tray);
                int bScore = ScoreCandidate(bId, board, tray);
                return bScore.CompareTo(aScore);
            });
        }

        private static int ScoreCandidate(int instanceId, BoardModel board, TrayModel tray)
        {
            if (!board.TryGetTile(instanceId, out BoardTileState state))
            {
                return 0;
            }

            int inTray = tray.CountOfType(state.TypeId);
            if (inTray >= 2)
            {
                return 300 + state.Layer * 10;
            }

            if (inTray == 1)
            {
                return 100 + state.Layer * 10;
            }

            return state.Layer * 10;
        }

        private static string BuildStateKey(BoardModel board, TrayModel tray)
        {
            IReadOnlyList<BoardTileState> all = board.AllTiles;
            var chars = new List<int>(all.Count + tray.Entries.Count + 1);
            for (int i = 0; i < all.Count; i++)
            {
                chars.Add(all[i].IsOnBoard ? all[i].TypeId.Value + 1 : 0);
            }

            chars.Add(-1);
            for (int i = 0; i < tray.Entries.Count; i++)
            {
                chars.Add(tray.Entries[i].TypeId.Value);
            }

            return string.Join(",", chars);
        }

        private static BoardModel CloneBoard(BoardModel source)
        {
            IReadOnlyList<BoardTileState> all = source.AllTiles;
            var active = new List<TilePlacement>(source.RemainingCount);
            for (int i = 0; i < all.Count; i++)
            {
                BoardTileState t = all[i];
                if (t.IsOnBoard)
                {
                    active.Add(new TilePlacement(t.InstanceId, t.TypeId, t.Layer, t.GridX, t.GridY));
                }
            }

            return new BoardModel(active);
        }

        private static TrayModel CloneTray(TrayModel source)
        {
            var cloned = new TrayModel();
            for (int i = 0; i < source.Entries.Count; i++)
            {
                cloned.Insert(source.Entries[i]);
            }

            return cloned;
        }
    }
}
