using TileExplorer.Core;
using TileExplorer.Levels;
using TileExplorer.Monetization;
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
        [System.Serializable]
        public struct PostcardSlotBinding
        {
            public int requiredUnlockedLevel;
            public Image postcardImage;
            public GameObject lockBadge;
        }

        [SerializeField] private LevelCatalogSO levelCatalog;
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text starsSummaryLabel;
        [SerializeField] private TMP_Text coinsSummaryLabel;
        [SerializeField] private ScrollRect mapScrollRect;
        [SerializeField] private LevelNodeView[] levelNodes;
        [SerializeField] private PostcardSlotBinding[] postcardSlots;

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

        private void OnEnable()
        {
            LevelSessionBridge.ProgressChanged += RefreshMap;
        }

        private void OnDisable()
        {
            LevelSessionBridge.ProgressChanged -= RefreshMap;
        }

        private void Start()
        {
            RuntimeServices.StateController.TryTransitionTo(GameState.LevelMap);
            if (MonetizationCoordinator.Current != null)
            {
                MonetizationCoordinator.Current.RefreshBannerForScreen(true);
            }
            RefreshMap();
            ScrollToCurrentLevel();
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

            RefreshPostcardSlots(progress);
        }

        public void ScrollToCurrentLevel()
        {
            if (mapScrollRect == null) return;
            int totalLevels = levelCatalog != null && levelCatalog.TotalLevels > 0
                ? levelCatalog.TotalLevels
                : CuratedLevelPackBuilder.TotalLevelCount;
            int chapterCount = Mathf.Max(1, (totalLevels + 9) / 10);
            int currentChapter = Mathf.Clamp((LevelSessionBridge.Progress.HighestUnlockedLevel - 1) / 10, 0, chapterCount - 1);
            float normalizedY = chapterCount > 1 ? 1f - (currentChapter / (float)(chapterCount - 1)) : 1f;
            Canvas.ForceUpdateCanvases();
            mapScrollRect.verticalNormalizedPosition = Mathf.Clamp01(normalizedY);
        }

        private void RefreshPostcardSlots(ILevelProgressService progress)
        {
            if (postcardSlots == null)
            {
                return;
            }

            for (int i = 0; i < postcardSlots.Length; i++)
            {
                PostcardSlotBinding slot = postcardSlots[i];
                bool unlocked = progress.HighestUnlockedLevel >= Mathf.Max(1, slot.requiredUnlockedLevel)
                                || progress.IsLevelUnlocked(Mathf.Max(1, slot.requiredUnlockedLevel));

                if (slot.postcardImage != null)
                {
                    slot.postcardImage.color = unlocked
                        ? Color.white
                        : new Color(0.42f, 0.52f, 0.64f, 0.65f);
                }

                if (slot.lockBadge != null)
                {
                    slot.lockBadge.SetActive(!unlocked);
                }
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
