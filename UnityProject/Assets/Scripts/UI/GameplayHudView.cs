using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TileExplorer.UI
{
    /// <summary>
    /// Responsive SafeArea HUD view for Milestone 3 gameplay (header, pause menu, boosters, star/coin outcome overlays).
    /// </summary>
    public sealed class GameplayHudView : MonoBehaviour
    {
        [Header("Top HUD")]
        [SerializeField]
        private TMP_Text levelTitleLabel;

        [SerializeField]
        private TMP_Text progressLabel;

        [SerializeField]
        private Button restartButton;

        [SerializeField]
        private Button pauseButton;

        [Header("Hammer Targeting Banner")]
        [SerializeField]
        private GameObject hammerBannerRoot;

        [SerializeField]
        private TMP_Text hammerBannerLabel;

        [Header("Booster Buttons")]
        [SerializeField]
        private Button hintButton;

        [SerializeField]
        private Button undoButton;

        [SerializeField]
        private Button shuffleButton;

        [SerializeField]
        private Button hammerButton;

        [Header("Pause Overlay")]
        [SerializeField]
        private GameObject pauseOverlayRoot;

        [SerializeField]
        private TMP_Text pauseLevelLabel;

        [SerializeField]
        private Button resumeButton;

        [SerializeField]
        private Button pauseRestartButton;

        [SerializeField]
        private Button pauseMapButton;

        [SerializeField]
        private Button pauseSoundToggleButton;

        [SerializeField]
        private TMP_Text pauseSoundToggleLabel;

        [SerializeField]
        private Button pauseHapticsToggleButton;

        [SerializeField]
        private TMP_Text pauseHapticsToggleLabel;

        [Header("Outcome Overlay")]
        [SerializeField]
        private GameObject outcomeOverlayRoot;

        [SerializeField]
        private TMP_Text outcomeTitleLabel;

        [SerializeField]
        private TMP_Text outcomeStarsLabel;

        [SerializeField]
        private TMP_Text outcomeDetailLabel;

        [SerializeField]
        private TMP_Text outcomeRewardLabel;

        [SerializeField]
        private Button nextLevelButton;

        [SerializeField]
        private Button playAgainButton;

        [SerializeField]
        private TMP_Text playAgainButtonLabel;

        [SerializeField]
        private Button outcomeMapButton;

        [SerializeField]
        private Button rewardedBonusCoinsButton;

        [SerializeField]
        private Button rewardedContinueButton;

        [SerializeField]
        private TMP_Text outcomeAdFeedbackLabel;

        [Header("Milestone 6 Visual Enhancements (Optional)")]
        [SerializeField]
        private TMP_Text coinsLabel;

        [SerializeField]
        private Button backButton;

        [SerializeField]
        private GameObject outcomeStarsRowRoot;

        [SerializeField]
        private Image[] outcomeStarIcons;

        [SerializeField]
        private Sprite goldStarSprite;

        [SerializeField]
        private Sprite dimStarSprite;

        public event Action HintClicked;
        public event Action UndoClicked;
        public event Action ShuffleClicked;
        public event Action HammerClicked;
        public event Action RestartClicked;
        public event Action PauseClicked;
        public event Action ResumeClicked;
        public event Action NextLevelClicked;
        public event Action LevelMapClicked;
        public event Action SoundToggleClicked;
        public event Action HapticsToggleClicked;
        public event Action RewardedBonusCoinsClicked;
        public event Action RewardedContinueClicked;

        private void Awake()
        {
            if (hintButton != null) hintButton.onClick.AddListener(() => HintClicked?.Invoke());
            if (undoButton != null) undoButton.onClick.AddListener(() => UndoClicked?.Invoke());
            if (shuffleButton != null) shuffleButton.onClick.AddListener(() => ShuffleClicked?.Invoke());
            if (hammerButton != null) hammerButton.onClick.AddListener(() => HammerClicked?.Invoke());
            if (restartButton != null) restartButton.onClick.AddListener(() => RestartClicked?.Invoke());
            if (playAgainButton != null) playAgainButton.onClick.AddListener(() => RestartClicked?.Invoke());
            if (pauseButton != null) pauseButton.onClick.AddListener(() => PauseClicked?.Invoke());
            if (backButton != null) backButton.onClick.AddListener(() => LevelMapClicked?.Invoke());
            if (resumeButton != null) resumeButton.onClick.AddListener(() => ResumeClicked?.Invoke());
            if (pauseRestartButton != null) pauseRestartButton.onClick.AddListener(() => RestartClicked?.Invoke());
            if (pauseMapButton != null) pauseMapButton.onClick.AddListener(() => LevelMapClicked?.Invoke());
            if (pauseSoundToggleButton != null) pauseSoundToggleButton.onClick.AddListener(() => SoundToggleClicked?.Invoke());
            if (pauseHapticsToggleButton != null) pauseHapticsToggleButton.onClick.AddListener(() => HapticsToggleClicked?.Invoke());
            if (nextLevelButton != null) nextLevelButton.onClick.AddListener(() => NextLevelClicked?.Invoke());
            if (outcomeMapButton != null) outcomeMapButton.onClick.AddListener(() => LevelMapClicked?.Invoke());
            if (rewardedBonusCoinsButton != null) rewardedBonusCoinsButton.onClick.AddListener(() => RewardedBonusCoinsClicked?.Invoke());
            if (rewardedContinueButton != null) rewardedContinueButton.onClick.AddListener(() => RewardedContinueClicked?.Invoke());

            HideOutcome();
            HidePause();
            SetHammerTargetingMode(false);
        }

        private void OnDestroy()
        {
            if (hintButton != null) hintButton.onClick.RemoveAllListeners();
            if (undoButton != null) undoButton.onClick.RemoveAllListeners();
            if (shuffleButton != null) shuffleButton.onClick.RemoveAllListeners();
            if (hammerButton != null) hammerButton.onClick.RemoveAllListeners();
            if (restartButton != null) restartButton.onClick.RemoveAllListeners();
            if (playAgainButton != null) playAgainButton.onClick.RemoveAllListeners();
            if (pauseButton != null) pauseButton.onClick.RemoveAllListeners();
            if (backButton != null) backButton.onClick.RemoveAllListeners();
            if (resumeButton != null) resumeButton.onClick.RemoveAllListeners();
            if (pauseRestartButton != null) pauseRestartButton.onClick.RemoveAllListeners();
            if (pauseMapButton != null) pauseMapButton.onClick.RemoveAllListeners();
            if (pauseSoundToggleButton != null) pauseSoundToggleButton.onClick.RemoveAllListeners();
            if (pauseHapticsToggleButton != null) pauseHapticsToggleButton.onClick.RemoveAllListeners();
            if (nextLevelButton != null) nextLevelButton.onClick.RemoveAllListeners();
            if (outcomeMapButton != null) outcomeMapButton.onClick.RemoveAllListeners();
            if (rewardedBonusCoinsButton != null) rewardedBonusCoinsButton.onClick.RemoveAllListeners();
            if (rewardedContinueButton != null) rewardedContinueButton.onClick.RemoveAllListeners();
        }

        public void SetHeader(string title, int remainingBoardTiles, int moveCount)
        {
            if (levelTitleLabel != null)
            {
                levelTitleLabel.text = title;
            }

            if (progressLabel != null)
            {
                progressLabel.text = $"Tiles left: {remainingBoardTiles}   |   Moves: {moveCount}";
            }
        }

        public void UpdateCoins(int coins)
        {
            if (coinsLabel != null)
            {
                coinsLabel.text = coins.ToString("N0");
            }
        }

        public void UpdateBoosterInteractability(bool canInteract, bool canUndo, bool canShuffle, bool canHammer)
        {
            if (hintButton != null) hintButton.interactable = canInteract;
            if (undoButton != null) undoButton.interactable = canInteract && canUndo;
            if (shuffleButton != null) shuffleButton.interactable = canInteract && canShuffle;
            if (hammerButton != null) hammerButton.interactable = canInteract && canHammer;
        }

        public void SetHammerTargetingMode(bool active)
        {
            if (hammerBannerRoot != null)
            {
                hammerBannerRoot.SetActive(active);
            }

            if (active && hammerBannerLabel != null)
            {
                hammerBannerLabel.text = "HAMMER READY: Tap any unlocked tile to smash its trio (tap Hammer to cancel)";
            }
        }

        public void ShowPause(string levelTitle, bool soundEnabled, bool hapticsEnabled)
        {
            if (pauseOverlayRoot != null)
            {
                pauseOverlayRoot.SetActive(true);
            }

            if (pauseLevelLabel != null)
            {
                pauseLevelLabel.text = levelTitle;
            }

            RefreshPauseToggles(soundEnabled, hapticsEnabled);
        }

        public void RefreshPauseToggles(bool soundEnabled, bool hapticsEnabled)
        {
            if (pauseSoundToggleLabel != null)
            {
                pauseSoundToggleLabel.text = soundEnabled ? "Sound SFX: ON" : "Sound SFX: OFF";
            }

            if (pauseHapticsToggleLabel != null)
            {
                pauseHapticsToggleLabel.text = hapticsEnabled ? "Haptics: ON" : "Haptics: OFF";
            }
        }

        public void HidePause()
        {
            if (pauseOverlayRoot != null)
            {
                pauseOverlayRoot.SetActive(false);
            }
        }

        public void ShowOutcome(
            bool victory,
            int moveCount,
            int starsEarned = 0,
            int coinReward = 0,
            bool hasNextLevel = false,
            bool canContinueWithAd = false,
            bool bonusCoinsAdAvailable = true)
        {
            SetHammerTargetingMode(false);
            HidePause();

            if (outcomeOverlayRoot != null)
            {
                outcomeOverlayRoot.SetActive(true);
            }

            if (outcomeTitleLabel != null)
            {
                outcomeTitleLabel.text = victory ? "Level Cleared!" : "Tray Full!";
                outcomeTitleLabel.color = victory
                    ? Color.white
                    : new Color(1f, 0.90f, 0.88f, 1f);
            }

            if (outcomeStarsLabel != null)
            {
                outcomeStarsLabel.gameObject.SetActive(victory && starsEarned > 0);
                if (victory && starsEarned > 0)
                {
                    int clamped = Mathf.Clamp(starsEarned, 1, 3);
                    outcomeStarsLabel.text = $"{clamped} / 3 STARS";
                }
            }

            if (outcomeStarsRowRoot != null)
            {
                outcomeStarsRowRoot.SetActive(victory && starsEarned > 0);
            }

            if (outcomeStarIcons != null && outcomeStarIcons.Length > 0)
            {
                int earned = victory ? Mathf.Clamp(starsEarned, 0, outcomeStarIcons.Length) : 0;
                for (int i = 0; i < outcomeStarIcons.Length; i++)
                {
                    Image starImg = outcomeStarIcons[i];
                    if (starImg == null) continue;
                    starImg.sprite = i < earned && goldStarSprite != null ? goldStarSprite : (dimStarSprite != null ? dimStarSprite : starImg.sprite);
                    starImg.color = i < earned ? Color.white : new Color(0.55f, 0.62f, 0.72f, 0.65f);
                }
            }

            if (outcomeDetailLabel != null)
            {
                outcomeDetailLabel.text = victory
                    ? $"All triples matched in {moveCount} moves."
                    : $"All 7 tray slots filled after {moveCount} moves.";
            }

            if (outcomeRewardLabel != null)
            {
                bool showReward = victory && coinReward > 0;
                outcomeRewardLabel.gameObject.SetActive(showReward);
                if (showReward)
                {
                    outcomeRewardLabel.text = $"+{coinReward} Coins";
                }
            }

            if (nextLevelButton != null)
            {
                nextLevelButton.gameObject.SetActive(victory && hasNextLevel);
            }

            if (playAgainButtonLabel != null)
            {
                playAgainButtonLabel.text = victory ? "Replay" : "Retry";
            }

            if (rewardedBonusCoinsButton != null)
            {
                rewardedBonusCoinsButton.gameObject.SetActive(victory && bonusCoinsAdAvailable);
                rewardedBonusCoinsButton.interactable = true;
            }

            if (rewardedContinueButton != null)
            {
                rewardedContinueButton.gameObject.SetActive(!victory && canContinueWithAd);
                rewardedContinueButton.interactable = true;
            }

            if (outcomeAdFeedbackLabel != null)
            {
                outcomeAdFeedbackLabel.text = string.Empty;
            }
        }

        public void SetOutcomeAdFeedback(string message, bool disableBonusButton = false)
        {
            if (outcomeAdFeedbackLabel != null)
            {
                outcomeAdFeedbackLabel.text = message ?? string.Empty;
            }

            if (disableBonusButton && rewardedBonusCoinsButton != null)
            {
                rewardedBonusCoinsButton.interactable = false;
            }
        }

        public void HideOutcome()
        {
            if (outcomeOverlayRoot != null)
            {
                outcomeOverlayRoot.SetActive(false);
            }
        }
    }
}
