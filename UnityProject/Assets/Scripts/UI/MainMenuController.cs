using TileExplorer.Backend;
using TileExplorer.Core;
using TileExplorer.Levels;
using TileExplorer.Monetization;
using TileExplorer.Persistence;
using TileExplorer.Tiles;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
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

        [Header("Milestone 6 Home Widgets & Action Popup (Optional)")]
        [SerializeField] private Button coinsPillButton;
        [SerializeField] private Button piggyBankButton;
        [SerializeField] private TMP_Text piggyCoinsLabel;
        [SerializeField] private Button dailyWheelButton;
        [SerializeField] private GameObject dailyWheelBadge;
        [SerializeField] private Button timedChestButton;
        [SerializeField] private TMP_Text timedChestTimerLabel;
        [SerializeField] private Button pandaAvatarButton;
        [SerializeField] private TMP_Text explorerRankLabel;
        [SerializeField] private Button starProgressPillButton;
        [SerializeField] private TMP_Text starProgressPillLabel;
        [SerializeField] private GameObject firstTryTagRoot;
        [SerializeField] private GameObject homeActionPopupRoot;
        [SerializeField] private TMP_Text homeActionTitleLabel;
        [SerializeField] private TMP_Text homeActionBodyLabel;
        [SerializeField] private Button homeActionPrimaryButton;
        [SerializeField] private TMP_Text homeActionPrimaryLabel;
        [SerializeField] private Button homeActionCloseButton;

        [Header("Decorative Showcase")]
        [SerializeField] private Transform[] showcaseTiles;

        private enum HomePopupMode
        {
            None = 0,
            PiggyBank = 1,
            StarChest = 2
        }

        private HomePopupMode activePopupMode;
        private float lastTimerTick;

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
            if (pandaAvatarButton != null) pandaAvatarButton.onClick.AddListener(HandleProfileClicked);
            if (shopButton != null) shopButton.onClick.AddListener(HandleShopClicked);
            if (coinsPillButton != null) coinsPillButton.onClick.AddListener(HandleShopClicked);
            if (dailyRewardsButton != null) dailyRewardsButton.onClick.AddListener(HandleDailyRewardsClicked);
            if (dailyWheelButton != null) dailyWheelButton.onClick.AddListener(HandleDailyRewardsClicked);
            if (piggyBankButton != null) piggyBankButton.onClick.AddListener(HandlePiggyBankClicked);
            if (timedChestButton != null) timedChestButton.onClick.AddListener(HandleTimedChestClicked);
            if (starProgressPillButton != null) starProgressPillButton.onClick.AddListener(HandleTimedChestClicked);
            if (homeActionPrimaryButton != null) homeActionPrimaryButton.onClick.AddListener(HandleHomePopupPrimaryClicked);
            if (homeActionCloseButton != null) homeActionCloseButton.onClick.AddListener(HideHomePopup);
            if (settingsModal != null) settingsModal.ProgressReset += RefreshSummary;
            if (profileModal != null) profileModal.ProfileUpdated += RefreshSummary;
            if (shopModal != null) shopModal.ShopUpdated += RefreshSummary;
            if (dailyRewardsModal != null) dailyRewardsModal.RewardClaimed += RefreshSummary;

            if (homeActionPopupRoot != null)
            {
                homeActionPopupRoot.SetActive(false);
            }

            ConfigureSingleTapUi();
        }

        private void OnEnable()
        {
            LevelSessionBridge.ProgressChanged += RefreshSummary;
        }

        private void OnDisable()
        {
            LevelSessionBridge.ProgressChanged -= RefreshSummary;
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
            ConfigureSingleTapUi();
            SyncAudioAndHapticsFromProgress();
            BindShowcaseTileColors();
            RefreshSummary();
        }

        private static void ConfigureSingleTapUi()
        {
            if (EventSystem.current != null)
            {
                float dpi = Screen.dpi > 0f ? Screen.dpi : 360f;
                EventSystem.current.pixelDragThreshold = Mathf.Max(32, Mathf.RoundToInt(dpi * 0.11f));
                EventSystem.current.sendNavigationEvents = false;
            }

            Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                Navigation nav = buttons[i].navigation;
                if (nav.mode != Navigation.Mode.None)
                {
                    nav.mode = Navigation.Mode.None;
                    buttons[i].navigation = nav;
                }
            }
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
            if (Time.unscaledTime - lastTimerTick >= 1f)
            {
                lastTimerTick = Time.unscaledTime;
                RefreshChestTimerLabel();
            }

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
            if (pandaAvatarButton != null) pandaAvatarButton.onClick.RemoveAllListeners();
            if (shopButton != null) shopButton.onClick.RemoveAllListeners();
            if (coinsPillButton != null) coinsPillButton.onClick.RemoveAllListeners();
            if (dailyRewardsButton != null) dailyRewardsButton.onClick.RemoveAllListeners();
            if (dailyWheelButton != null) dailyWheelButton.onClick.RemoveAllListeners();
            if (piggyBankButton != null) piggyBankButton.onClick.RemoveAllListeners();
            if (timedChestButton != null) timedChestButton.onClick.RemoveAllListeners();
            if (starProgressPillButton != null) starProgressPillButton.onClick.RemoveAllListeners();
            if (homeActionPrimaryButton != null) homeActionPrimaryButton.onClick.RemoveAllListeners();
            if (homeActionCloseButton != null) homeActionCloseButton.onClick.RemoveAllListeners();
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
                coinsSummaryLabel.text = progress.Coins.ToString();
            }

            if (playButtonLabel != null)
            {
                playButtonLabel.text = $"Level {currentLevel}";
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

            ILocalSaveService localSave = CloudRuntimeCoordinator.Current?.SaveService ?? (progress as ILocalSaveService);
            if (piggyCoinsLabel != null)
            {
                piggyCoinsLabel.text = localSave != null ? localSave.PiggyBankCoins.ToString() : "0";
            }

            if (dailyWheelBadge != null)
            {
                bool dailyReady = localSave != null && localSave.CanClaimDailyReward(System.DateTime.UtcNow);
                dailyWheelBadge.SetActive(dailyReady);
            }

            if (explorerRankLabel != null)
            {
                int rank = 1 + earnedStars / 15;
                explorerRankLabel.text = rank.ToString();
            }

            if (starProgressPillLabel != null)
            {
                int chestGoal = 15;
                localSave?.CanClaimStarChest(out chestGoal);
                starProgressPillLabel.text = $"{earnedStars} / {Mathf.Max(15, chestGoal)}";
            }

            if (firstTryTagRoot != null)
            {
                firstTryTagRoot.SetActive(localSave == null || localSave.IsFirstTryBonusActive);
            }

            RefreshChestTimerLabel();
        }

        private void RefreshChestTimerLabel()
        {
            if (timedChestTimerLabel == null) return;

            ILocalSaveService localSave = CloudRuntimeCoordinator.Current?.SaveService ?? (LevelSessionBridge.Progress as ILocalSaveService);
            if (localSave != null && localSave.CanClaimStarChest(out _))
            {
                timedChestTimerLabel.text = "CLAIM ★";
                return;
            }

            System.DateTime now = System.DateTime.UtcNow;
            System.DateTime nextMidnight = now.Date.AddDays(1);
            System.TimeSpan remaining = nextMidnight - now;
            timedChestTimerLabel.text = $"{(int)remaining.TotalHours:D2}:{remaining.Minutes:D2}:{remaining.Seconds:D2}";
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
            HideHomePopupSilent();
            if (settingsModal != null)
            {
                settingsModal.Show();
            }
        }

        private void HandleProfileClicked()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            HideHomePopupSilent();
            if (profileModal != null)
            {
                profileModal.Show();
            }
        }

        private void HandleShopClicked()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            HideHomePopupSilent();
            if (shopModal != null)
            {
                shopModal.Show();
            }
        }

        private void HandleDailyRewardsClicked()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            HideHomePopupSilent();
            if (dailyRewardsModal != null)
            {
                dailyRewardsModal.Show();
            }
        }

        private void HideHomePopupSilent()
        {
            activePopupMode = HomePopupMode.None;
            if (homeActionPopupRoot != null && homeActionPopupRoot.activeSelf)
            {
                homeActionPopupRoot.SetActive(false);
            }
        }

        private void HandlePiggyBankClicked()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            ILocalSaveService save = CloudRuntimeCoordinator.Current?.SaveService ?? (LevelSessionBridge.Progress as ILocalSaveService);
            int piggy = save != null ? save.PiggyBankCoins : 0;
            bool canBreak = piggy >= 100;

            activePopupMode = HomePopupMode.PiggyBank;
            ShowHomePopup(
                "Piggy Bank",
                $"Saved: {piggy} / 500 Coins\nWin levels to fill your Piggy Bank!",
                canBreak ? $"Collect +{piggy} Coins" : "Need 100+ Coins",
                canBreak);
        }

        private void HandleTimedChestClicked()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            ILocalSaveService save = CloudRuntimeCoordinator.Current?.SaveService ?? (LevelSessionBridge.Progress as ILocalSaveService);
            int stars = LevelSessionBridge.Progress.GetTotalStars();
            int needed = 15;
            bool ready = save != null && save.CanClaimStarChest(out needed);

            activePopupMode = HomePopupMode.StarChest;
            ShowHomePopup(
                "Explorer Star Chest",
                ready
                    ? $"Reward Unlocked! ({stars} / {needed} Stars)\nClaim +100 Coins & +1 All Boosters!"
                    : $"Stars Collected: {stars} / {needed}\nEarn {Mathf.Max(1, needed - stars)} more stars to open!",
                ready ? "Claim Chest" : "Keep Playing",
                ready);
        }

        private void ShowHomePopup(string title, string body, string primaryText, bool primaryInteractable)
        {
            if (homeActionPopupRoot == null) return;
            homeActionPopupRoot.SetActive(true);
            homeActionPopupRoot.transform.SetAsLastSibling();
            if (homeActionTitleLabel != null) homeActionTitleLabel.text = title;
            if (homeActionBodyLabel != null) homeActionBodyLabel.text = body;
            if (homeActionPrimaryLabel != null) homeActionPrimaryLabel.text = primaryText;
            if (homeActionPrimaryButton != null) homeActionPrimaryButton.interactable = primaryInteractable;
        }

        private void HideHomePopup()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            activePopupMode = HomePopupMode.None;
            if (homeActionPopupRoot != null)
            {
                homeActionPopupRoot.SetActive(false);
            }
        }

        private void HandleHomePopupPrimaryClicked()
        {
            ILocalSaveService save = CloudRuntimeCoordinator.Current?.SaveService ?? (LevelSessionBridge.Progress as ILocalSaveService);
            if (save == null)
            {
                HideHomePopup();
                return;
            }

            if (activePopupMode == HomePopupMode.PiggyBank)
            {
                if (save.TryClaimPiggyBank(out int claimed))
                {
                    RuntimeServices.Audio.PlaySfx(AudioCueId.BoosterUse);
                    RefreshSummary();
                    if (homeActionBodyLabel != null) homeActionBodyLabel.text = $"Collected +{claimed} Coins into your balance!";
                    if (homeActionPrimaryLabel != null) homeActionPrimaryLabel.text = "Collected!";
                    if (homeActionPrimaryButton != null) homeActionPrimaryButton.interactable = false;
                }
            }
            else if (activePopupMode == HomePopupMode.StarChest)
            {
                if (save.TryClaimStarChest(out int coins, out int boost))
                {
                    RuntimeServices.Audio.PlaySfx(AudioCueId.LevelWin);
                    RefreshSummary();
                    if (homeActionBodyLabel != null) homeActionBodyLabel.text = $"Claimed +{coins} Coins & +{boost} Undo/Hint/Shuffle!";
                    if (homeActionPrimaryLabel != null) homeActionPrimaryLabel.text = "Claimed!";
                    if (homeActionPrimaryButton != null) homeActionPrimaryButton.interactable = false;
                }
            }
        }
    }
}
