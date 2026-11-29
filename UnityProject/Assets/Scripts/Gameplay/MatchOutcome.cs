using TileExplorer.Board;
using TileExplorer.Matching;

namespace TileExplorer.Gameplay
{
    public enum MatchOutcome
    {
        Playing = 0,
        Won = 1,
        Lost = 2
    }

    public readonly struct TileSelectResult
    {
        public bool Accepted { get; }
        public int SelectedInstanceId { get; }
        public TileTypeId SelectedTypeId { get; }
        public int TrayInsertIndex { get; }
        public MatchResolutionResult MatchResult { get; }
        public MatchOutcome OutcomeAfterMove { get; }

        public TileSelectResult(
            bool accepted,
            int selectedInstanceId,
            TileTypeId selectedTypeId,
            int trayInsertIndex,
            MatchResolutionResult matchResult,
            MatchOutcome outcomeAfterMove)
        {
            Accepted = accepted;
            SelectedInstanceId = selectedInstanceId;
            SelectedTypeId = selectedTypeId;
            TrayInsertIndex = trayInsertIndex;
            MatchResult = matchResult;
            OutcomeAfterMove = outcomeAfterMove;
        }

        public static TileSelectResult Rejected(MatchOutcome currentOutcome) =>
            new TileSelectResult(false, -1, TileTypeId.None, -1, MatchResolutionResult.None, currentOutcome);
    }
}
