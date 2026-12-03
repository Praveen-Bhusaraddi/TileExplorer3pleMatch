using System;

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

        /// <summary>
        /// Broadcast whenever player coins, boosters, stars, settings, piggy bank, or preferences update.
        /// Keeps all active UI views across scenes strictly synchronized.
        /// </summary>
        public static event Action ProgressChanged;

        public static ILevelProgressService Progress
        {
            get
            {
                progressService ??= new LocalLevelProgressService();
                return progressService;
            }
            set
            {
                progressService = value ?? new LocalLevelProgressService();
                NotifyProgressChanged();
            }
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

        public static void NotifyProgressChanged()
        {
            ProgressChanged?.Invoke();
        }
    }
}
