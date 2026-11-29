using System;

namespace TileExplorer.Core
{
    /// <summary>
    /// Pure C# state controller ensuring single deterministic state transitions.
    /// </summary>
    public sealed class GameStateController : IGameStateController
    {
        public GameState CurrentState { get; private set; }

        public event Action<GameState, GameState> StateChanged;

        public GameStateController(GameState initialState = GameState.Bootstrapping)
        {
            CurrentState = initialState;
        }

        public bool TryTransitionTo(GameState nextState)
        {
            if (CurrentState == nextState)
            {
                return false;
            }

            GameState previousState = CurrentState;
            CurrentState = nextState;
            StateChanged?.Invoke(previousState, nextState);
            return true;
        }
    }
}
