using System;

namespace TileExplorer.Core
{
    /// <summary>
    /// Abstraction for high-level application state transitions.
    /// </summary>
    public interface IGameStateController
    {
        GameState CurrentState { get; }
        event Action<GameState, GameState> StateChanged;
        bool TryTransitionTo(GameState nextState);
    }
}
