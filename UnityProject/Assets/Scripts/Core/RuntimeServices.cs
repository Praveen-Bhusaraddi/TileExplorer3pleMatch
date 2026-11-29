namespace TileExplorer.Core
{
    /// <summary>
    /// Lightweight runtime service registry shared across Milestone 3 scenes and easily mocked in tests.
    /// </summary>
    public static class RuntimeServices
    {
        private static IAudioService audio = new NullAudioService();
        private static IHapticsService haptics = new NullHapticsService();
        private static IGameStateController stateController = new GameStateController(GameState.Bootstrapping);
        private static IAnalyticsService analytics = new NullAnalyticsService();

        public static IAudioService Audio
        {
            get => audio;
            set => audio = value ?? new NullAudioService();
        }

        public static IHapticsService Haptics
        {
            get => haptics;
            set => haptics = value ?? new NullHapticsService();
        }

        public static IGameStateController StateController
        {
            get => stateController;
            set => stateController = value ?? new GameStateController(GameState.Bootstrapping);
        }

        public static IAnalyticsService Analytics
        {
            get => analytics;
            set => analytics = value ?? new NullAnalyticsService();
        }
    }
}
