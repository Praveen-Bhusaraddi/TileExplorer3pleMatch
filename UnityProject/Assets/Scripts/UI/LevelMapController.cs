using TileExplorer.Core;
using TileExplorer.Levels;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TileExplorer.UI
{
    /// <summary>
    /// Controls the 30-level World / Level Map screen grouped across 3 difficulty chapters.
    /// </summary>
    public sealed class LevelMapController : MonoBehaviour
    {
        [SerializeField] private LevelCatalogSO levelCatalog;
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text starsSummaryLabel;
        [SerializeField] private TMP_Text coinsSummaryLabel;
        [SerializeField] private LevelNodeView[] levelNodes;

        private void Awake()
        {
            if (levelCatalog != null)
            {
                LevelSessionBridge.ActiveCatalog = levelCatalog;
            }

            if (backButton != null)
            {
                backButton.onClick.AddListener(HandleBackClicked);
            }
        }

        private void Start()
        {
            RuntimeServices.StateController.TryTransitionTo(GameState.LevelMap);
            RefreshMap();
        }

        private void OnDestroy()
        {
            if (backButton != null)
            {
                backButton.onClick.RemoveAllListeners();
            }
        }

        public void RefreshMap()
        {
            ILevelProgressService progress = LevelSessionBridge.Progress;
            int totalLevels = levelCatalog != null && levelCatalog.TotalLevels > 0
                ? levelCatalog.TotalLevels
                : CuratedLevelPackBuilder.TotalLevelCount;

            if (starsSummaryLabel != null)
            {
                starsSummaryLabel.text = $"Stars: {progress.GetTotalStars()} / {totalLevels * 3}";
            }

            if (coinsSummaryLabel != null)
            {
                coinsSummaryLabel.text = $"Coins: {progress.Coins}";
            }

            if (levelNodes == null)
            {
                return;
            }

            for (int i = 0; i < levelNodes.Length; i++)
            {
                LevelNodeView node = levelNodes[i];
                if (node == null)
                {
                    continue;
                }

                int levelNum = i + 1;
                bool unlocked = progress.IsLevelUnlocked(levelNum);
                bool isCurrent = levelNum == progress.HighestUnlockedLevel;
                int stars = progress.GetStars(levelNum);
                node.Bind(levelNum, unlocked, isCurrent, stars, HandleLevelSelected);
            }
        }

        private void HandleLevelSelected(int levelNumber)
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            RuntimeServices.Haptics.Trigger(HapticStrength.Light);

            LevelSessionBridge.SelectLevelForPlay(levelNumber, levelCatalog);
            RuntimeServices.StateController.TryTransitionTo(GameState.Playing);
            SceneManager.LoadScene("Gameplay", LoadSceneMode.Single);
        }

        private void HandleBackClicked()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            RuntimeServices.StateController.TryTransitionTo(GameState.MainMenu);
            SceneManager.LoadScene("MainMenu", LoadSceneMode.Single);
        }
    }
}
