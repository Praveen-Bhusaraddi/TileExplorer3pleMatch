using System;
using System.Collections.Generic;
using TileExplorer.Board;
using TileExplorer.Boosters;
using TileExplorer.Matching;
using TileExplorer.Tray;

namespace TileExplorer.Gameplay
{
    /// <summary>
    /// Pure C# gameplay coordinator binding Board, Accessibility, Tray, MatchResolver, Boosters,
    /// InputLock, and single-transition Win/Loss state without any scene dependency.
    /// </summary>
    public sealed class GameSessionController
    {
        private readonly BoardModel board;
        private readonly TrayModel tray;
        private readonly ITileAccessibilityService accessibilityService;
        private readonly IMatchResolver matchResolver;
        private readonly IBoosterService boosterService;
        private readonly IRandomProvider randomProvider;
        private readonly InputLockService inputLock;
        private readonly Stack<int> undoStack = new Stack<int>();

        public BoardModel Board => board;
        public TrayModel Tray => tray;
        public ITileAccessibilityService Accessibility => accessibilityService;
        public InputLockService InputLock => inputLock;
        public MatchOutcome Outcome { get; private set; } = MatchOutcome.Playing;
        public bool IsGameOver => Outcome != MatchOutcome.Playing;
        public bool UsedRewardedContinue { get; private set; }
        public bool CanUseRewardedContinue => Outcome == MatchOutcome.Lost && !UsedRewardedContinue && !inputLock.IsLocked && tray.Count > 0;
        public int MoveCount { get; private set; }
        public bool CanUndo => !IsGameOver && !inputLock.IsLocked && boosterService.CanUndo(board, tray, undoStack);

        public event Action<MatchOutcome> OutcomeReached;
        public event Action BoardOrTrayChanged;

        public GameSessionController(
            BoardModel board,
            ITileAccessibilityService accessibilityService = null,
            IMatchResolver matchResolver = null,
            IBoosterService boosterService = null,
            IRandomProvider randomProvider = null,
            InputLockService inputLock = null)
        {
            this.board = board ?? throw new ArgumentNullException(nameof(board));
            tray = new TrayModel();
            this.accessibilityService = accessibilityService ?? new TileAccessibilityService();
            this.matchResolver = matchResolver ?? new MatchResolver();
            this.boosterService = boosterService ?? new BoosterService();
            this.randomProvider = randomProvider ?? new SeededRandomProvider();
            this.inputLock = inputLock ?? new InputLockService();
        }

        public bool IsTileAccessible(int instanceId)
        {
            return !IsGameOver && accessibilityService.IsTileAccessible(board, instanceId);
        }

        public TileSelectResult TrySelectTile(int instanceId)
        {
            if (IsGameOver || inputLock.IsLocked || tray.IsFull)
            {
                return TileSelectResult.Rejected(Outcome);
            }

            if (!accessibilityService.IsTileAccessible(board, instanceId))
            {
                return TileSelectResult.Rejected(Outcome);
            }

            if (!board.TryRemoveFromBoard(instanceId, out BoardTileState removedTile))
            {
                return TileSelectResult.Rejected(Outcome);
            }

            int insertIndex = tray.Insert(TrayEntry.FromBoardTile(removedTile));
            undoStack.Push(removedTile.InstanceId);
            MoveCount++;

            MatchResolutionResult match = matchResolver.ResolveFirstTriple(tray);
            if (match.HasMatch)
            {
                StripMatchedIdsFromUndoStack(match);
            }

            EvaluateOutcome();
            BoardOrTrayChanged?.Invoke();

            return new TileSelectResult(
                true,
                removedTile.InstanceId,
                removedTile.TypeId,
                insertIndex,
                match,
                Outcome);
        }

        public HintResult TryUseHint()
        {
            if (IsGameOver || inputLock.IsLocked)
            {
                return HintResult.None;
            }

            return boosterService.EvaluateHint(board, tray, accessibilityService);
        }

        public UndoResult TryUseUndo()
        {
            if (IsGameOver || inputLock.IsLocked)
            {
                return UndoResult.None;
            }

            UndoResult result = boosterService.TryUndo(board, tray, undoStack);
            if (result.Success)
            {
                BoardOrTrayChanged?.Invoke();
            }

            return result;
        }

        public ShuffleResult TryUseShuffle()
        {
            if (IsGameOver || inputLock.IsLocked)
            {
                return ShuffleResult.None;
            }

            ShuffleResult result = boosterService.TryShuffle(board, randomProvider);
            if (result.Success)
            {
                BoardOrTrayChanged?.Invoke();
            }

            return result;
        }

        public HammerResult TryUseHammer(int? targetBoardInstanceId = null)
        {
            if (IsGameOver || inputLock.IsLocked)
            {
                return HammerResult.Failed;
            }

            HammerResult result = boosterService.TryHammer(
                board,
                tray,
                accessibilityService,
                undoStack,
                targetBoardInstanceId);

            if (result.Success)
            {
                EvaluateOutcome();
                BoardOrTrayChanged?.Invoke();
            }

            return result;
        }

        /// <summary>
        /// Clears one full trio anchored in the overflowed tray once per run when resuming via rewarded Extra Chance.
        /// </summary>
        public HammerResult TryApplyRewardedContinue()
        {
            if (!CanUseRewardedContinue)
            {
                return HammerResult.Failed;
            }

            HammerResult result = boosterService.TryClearTrayTrioForContinue(
                board,
                tray,
                accessibilityService,
                undoStack);

            if (!result.Success)
            {
                return HammerResult.Failed;
            }

            UsedRewardedContinue = true;
            Outcome = MatchOutcome.Playing;
            EvaluateOutcome();
            BoardOrTrayChanged?.Invoke();
            return result;
        }

        private void EvaluateOutcome()
        {
            if (Outcome != MatchOutcome.Playing)
            {
                return;
            }

            if (board.RemainingCount == 0 && tray.Count == 0)
            {
                TransitionOutcome(MatchOutcome.Won);
                return;
            }

            if (tray.IsFull || (board.RemainingCount == 0 && tray.Count > 0))
            {
                TransitionOutcome(MatchOutcome.Lost);
            }
        }

        private void TransitionOutcome(MatchOutcome outcome)
        {
            if (Outcome != MatchOutcome.Playing)
            {
                return;
            }

            Outcome = outcome;
            OutcomeReached?.Invoke(outcome);
        }

        private void StripMatchedIdsFromUndoStack(MatchResolutionResult match)
        {
            if (undoStack.Count == 0)
            {
                return;
            }

            var retained = new List<int>(undoStack.Count);
            while (undoStack.Count > 0)
            {
                int id = undoStack.Pop();
                if (id != match.FirstInstanceId
                    && id != match.SecondInstanceId
                    && id != match.ThirdInstanceId)
                {
                    retained.Add(id);
                }
            }

            for (int i = retained.Count - 1; i >= 0; i--)
            {
                undoStack.Push(retained[i]);
            }
        }
    }
}
