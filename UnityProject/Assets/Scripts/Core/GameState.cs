namespace TileExplorer.Core
{
    /// <summary>
    /// High-level application lifecycle states.
    /// </summary>
    public enum GameState
    {
        Bootstrapping = 0,
        TestSandbox = 1,
        MainMenu = 2,
        LevelMap = 3,
        Playing = 4,
        Paused = 5,
        LevelComplete = 6,
        LevelFailed = 7
    }
}
