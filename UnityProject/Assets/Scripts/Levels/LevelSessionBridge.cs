namespace TileExplorer.Levels
{
    /// <summary>
    /// Lightweight runtime coordination state between MainMenu, LevelMap, and Gameplay scenes.
    /// </summary>
    public static class LevelSessionBridge
    {
        private static ILevelProgressService progressService;

        public static bool HasProgressInstance => progressService != null;
        public static int SelectedLevelNumber { get; set; } = -1;
        public static LevelCatalogSO ActiveCatalog { get; set; }

        public static ILevelProgressService Progress
        {
            get
            {
                progressService ??= new LocalLevelProgressService();
                return progressService;
            }
            set => progressService = value ?? new LocalLevelProgressService();
        }

        public static void SelectLevelForPlay(int levelNumber, LevelCatalogSO catalog = null)
        {
            SelectedLevelNumber = levelNumber;
            if (catalog != null)
            {
                ActiveCatalog = catalog;
            }
        }

        public static void ClearSelection()
        {
            SelectedLevelNumber = -1;
        }
    }
}
