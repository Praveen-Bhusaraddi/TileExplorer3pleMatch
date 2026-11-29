using TileExplorer.Backend;
using TileExplorer.Core;
using TileExplorer.Levels;
using TileExplorer.Monetization;
using TileExplorer.Persistence;
using TileExplorer.Tiles;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TileExplorer.UI
{
    /// <summary>
    /// Controls the Home / Main Menu screen: displays progress, opens Gameplay or LevelMap, and opens Settings.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        [Header("Catalogs")]
        [SerializeField] private LevelCatalogSO levelCatalog;
        [SerializeField] private TileCatalogSO tileCatalog;

        [Header("UI References")]
        [SerializeField] private TMP_Text starsSummaryLabel;
        [SerializeField] private TMP_Text coinsSummaryLabel;
        [SerializeField] private TMP_Text stageSummaryLabel;
        [SerializeField] private Button playButton;
        [SerializeField] private TMP_Text playButtonLabel;
        [SerializeField] private Button levelMapButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button profileButton;
        [SerializeField] private TMP_Text profileButtonLabel;
        [SerializeField] private Button shopButton;
        [SerializeField] private Button dailyRewardsButton;
        [SerializeField] private TMP_Text dailyRewardsButtonLabel;
        [SerializeField] private SettingsModalView settingsModal;
        [SerializeField] private ProfileModalView profileModal;
        [SerializeField] private ShopModalView shopModal;
        [SerializeField] private DailyRewardsModalView dailyRewardsModal;

        [Header("Decorative Showcase")]
        [SerializeField] private Transform[] showcaseTiles;

        private void Awake()
        {
            if (levelCatalog != null)
            {
                LevelSessionBridge.ActiveCatalog = levelCatalog;
            }

            if (playButton != null) playButton.onClick.AddListener(HandlePlayClicked);
            if (levelMapButton != null) levelMapButton.onClick.AddListener(HandleLevelMapClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(HandleSettingsClicked);
            if (profileButton != null) profileButton.onClick.AddListener(HandleProfileClicked);
            if (shopButton != null) shopButton.onClick.AddListener(HandleShopClicked);
            if (dailyRewardsButton != null) dailyRewardsButton.onClick.AddListener(HandleDailyRewardsClicked);
            if (settingsModal != null) settingsModal.ProgressReset += RefreshSummary;
            if (profileModal != null) profileModal.ProfileUpdated += RefreshSummary;
            if (shopModal != null) shopModal.ShopUpdated += RefreshSummary;
            if (dailyRewardsModal != null) dailyRewardsModal.RewardClaimed += RefreshSummary;
        }

        private void Start()
        {
            if (CloudRuntimeCoordinator.Current != null)
            {
                CloudRuntimeCoordinator.Current.EnsureInitialized();
                CloudRuntimeCoordinator.Current.StateChanged += RefreshSummary;
            }
            else if (!LevelSessionBridge.HasProgressInstance)
            {
                LevelSessionBridge.Progress = new LocalSaveService();
            }

            if (MonetizationCoordinator.Current != null)
            {
                MonetizationCoordinator.Current.EnsureInitialized();
                MonetizationCoordinator.Current.StateChanged += RefreshSummary;
                if (TestAdOverlayView.Current != null)
                {
                    MonetizationCoordinator.Current.SetAdPresenter(TestAdOverlayView.Current);
                }

                MonetizationCoordinator.Current.RefreshBannerForScreen(true);
            }

            RuntimeServices.StateController.TryTransitionTo(GameState.MainMenu);
            SyncAudioAndHapticsFromProgress();
            BindShowcaseTileColors();
            RefreshSummary();
        }

        private void BindShowcaseTileColors()
        {
            if (showcaseTiles == null || tileCatalog == null)
            {
                return;
            }

            int[] showcaseTypes = { 0, 2, 4 };
            for (int i = 0; i < showcaseTiles.Length; i++)
            {
                Transform t = showcaseTiles[i];
                if (t == null)
                {
                    continue;
                }

                TileView tv = t.GetComponent<TileView>();
                if (tv != null)
                {
                    tv.Bind(i + 1, tileCatalog.GetOrDefault(showcaseTypes[i % showcaseTypes.Length]));
                }
            }
        }

        private void Update()
        {
            if (showcaseTiles == null)
            {
                return;
            }

            for (int i = 0; i < showcaseTiles.Length; i++)
            {
                Transform t = showcaseTiles[i];
                if (t == null)
                {
                    continue;
                }

                float phase = Time.time * 1.4f + i * 0.9f;
                Vector3 euler = t.localEulerAngles;
                euler.y = Mathf.Sin(phase) * 14f;
                t.localEulerAngles = euler;
            }
        }

        private void OnDestroy()
        {
            if (playButton != null) playButton.onClick.RemoveAllListeners();
            if (levelMapButton != null) levelMapButton.onClick.RemoveAllListeners();
            if (settingsButton != null) settingsButton.onClick.RemoveAllListeners();
            if (profileButton != null) profileButton.onClick.RemoveAllListeners();
            if (shopButton != null) shopButton.onClick.RemoveAllListeners();
            if (dailyRewardsButton != null) dailyRewardsButton.onClick.RemoveAllListeners();
            if (settingsModal != null) settingsModal.ProgressReset -= RefreshSummary;
            if (profileModal != null) profileModal.ProfileUpdated -= RefreshSummary;
            if (shopModal != null) shopModal.ShopUpdated -= RefreshSummary;
            if (dailyRewardsModal != null) dailyRewardsModal.RewardClaimed -= RefreshSummary;
            if (CloudRuntimeCoordinator.Current != null)
            {
                CloudRuntimeCoordinator.Current.StateChanged -= RefreshSummary;
            }

            if (MonetizationCoordinator.Current != null)
            {
                MonetizationCoordinator.Current.StateChanged -= RefreshSummary;
            }
        }

        public void RefreshSummary()
        {
            ILevelProgressService progress = LevelSessionBridge.Progress;
            int totalLevels = levelCatalog != null && levelCatalog.TotalLevels > 0
                ? levelCatalog.TotalLevels
                : CuratedLevelPackBuilder.TotalLevelCount;
            int currentLevel = Mathf.Clamp(progress.HighestUnlockedLevel, 1, totalLevels);
            int maxStars = totalLevels * 3;
            int earnedStars = progress.GetTotalStars();

            if (starsSummaryLabel != null)
            {
                starsSummaryLabel.text = $"Stars: {earnedStars} / {maxStars}";
            }

            if (coinsSummaryLabel != null)
            {
                coinsSummaryLabel.text = $"Coins: {progress.Coins}";
            }

            if (playButtonLabel != null)
            {
                playButtonLabel.text = $"Play Level {currentLevel}";
            }

            if (stageSummaryLabel != null)
            {
                string chapter = currentLevel <= 10
                    ? "Chapter 1: Meadow Garden"
                    : (currentLevel <= 20 ? "Chapter 2: Amber Courtyard" : "Chapter 3: Royal Vault");
                stageSummaryLabel.text = chapter;
            }

            if (profileButtonLabel != null)
            {
                if (progress is ILocalSaveService save)
                {
                    int pending = save.PendingOperationCount;
                    string cloudBadge = save.CloudSession != null && save.CloudSession.HasSession
                        ? (pending > 0 ? $"Sync ({pending})" : "Cloud")
                        : (pending > 0 ? $"Local ({pending})" : "Profile");
                    profileButtonLabel.text = $"{save.DisplayName} • {cloudBadge}";
                }
                else
                {
                    profileButtonLabel.text = "Profile & Sync";
                }
            }

            if (dailyRewardsButtonLabel != null)
            {
                if (progress is ILocalSaveService save)
                {
                    bool canClaim = save.CanClaimDailyReward(System.DateTime.UtcNow);
                    int nextDay = save.GetNextDailyRewardDay();
                    dailyRewardsButtonLabel.text = canClaim ? $"Daily (Day {nextDay}!)" : "Daily (Claimed)";
                }
                else
                {
                    dailyRewardsButtonLabel.text = "Daily";
                }
            }
        }

        private static void SyncAudioAndHapticsFromProgress()
        {
            ILevelProgressService progress = LevelSessionBridge.Progress;
            RuntimeServices.Audio.SetSoundEnabled(progress.AudioEnabled);
            RuntimeServices.Haptics.SetHapticsEnabled(progress.HapticsEnabled);
        }

        private void HandlePlayClicked()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            RuntimeServices.Haptics.Trigger(HapticStrength.Light);

            int totalLevels = levelCatalog != null && levelCatalog.TotalLevels > 0
                ? levelCatalog.TotalLevels
                : CuratedLevelPackBuilder.TotalLevelCount;
            int levelToLoad = Mathf.Clamp(LevelSessionBridge.Progress.HighestUnlockedLevel, 1, totalLevels);

            LevelSessionBridge.SelectLevelForPlay(levelToLoad, levelCatalog);
            RuntimeServices.StateController.TryTransitionTo(GameState.Playing);
            SceneManager.LoadScene("Gameplay", LoadSceneMode.Single);
        }

        private void HandleLevelMapClicked()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            RuntimeServices.StateController.TryTransitionTo(GameState.LevelMap);
            SceneManager.LoadScene("LevelMap", LoadSceneMode.Single);
        }

        private void HandleSettingsClicked()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            if (settingsModal != null)
            {
                settingsModal.Show();
            }
        }

        private void HandleProfileClicked()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            if (profileModal != null)
            {
                profileModal.Show();
            }
        }

        private void HandleShopClicked()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            if (shopModal != null)
            {
                shopModal.Show();
            }
        }

        private void HandleDailyRewardsClicked()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            if (dailyRewardsModal != null)
            {
                dailyRewardsModal.Show();
            }
        }
    }
}
