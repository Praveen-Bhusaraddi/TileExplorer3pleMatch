using System;
using TileExplorer.Core;
using TileExplorer.Levels;
using TileExplorer.Monetization;
using TileExplorer.Persistence;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TileExplorer.UI
{
    /// <summary>
    /// Reusable settings modal managing Audio SFX, Haptics, and local progress reset.
    /// </summary>
    public sealed class SettingsModalView : MonoBehaviour
    {
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private Button soundToggleButton;
        [SerializeField] private TMP_Text soundToggleLabel;
        [SerializeField] private Button hapticsToggleButton;
        [SerializeField] private TMP_Text hapticsToggleLabel;
        [SerializeField] private Button resetProgressButton;
        [SerializeField] private TMP_Text resetProgressLabel;
        [SerializeField] private Button privacyConsentButton;
        [SerializeField] private TMP_Text privacyConsentLabel;
        [SerializeField] private TMP_Text privacyInfoLabel;
        [SerializeField] private Button closeButton;

        private bool confirmResetArmed;

        public event Action ProgressReset;

        private void Awake()
        {
            if (soundToggleButton != null) soundToggleButton.onClick.AddListener(HandleSoundToggle);
            if (hapticsToggleButton != null) hapticsToggleButton.onClick.AddListener(HandleHapticsToggle);
            if (resetProgressButton != null) resetProgressButton.onClick.AddListener(HandleResetClicked);
            if (privacyConsentButton != null) privacyConsentButton.onClick.AddListener(HandlePrivacyConsentToggle);
            if (closeButton != null) closeButton.onClick.AddListener(Hide);
            Hide();
        }

        private void OnDestroy()
        {
            if (soundToggleButton != null) soundToggleButton.onClick.RemoveAllListeners();
            if (hapticsToggleButton != null) hapticsToggleButton.onClick.RemoveAllListeners();
            if (resetProgressButton != null) resetProgressButton.onClick.RemoveAllListeners();
            if (privacyConsentButton != null) privacyConsentButton.onClick.RemoveAllListeners();
            if (closeButton != null) closeButton.onClick.RemoveAllListeners();
        }

        public void Show()
        {
            confirmResetArmed = false;
            RefreshLabels();
            if (modalRoot != null)
            {
                modalRoot.SetActive(true);
            }
        }

        public void Hide()
        {
            confirmResetArmed = false;
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            if (modalRoot != null)
            {
                modalRoot.SetActive(false);
            }
        }

        public void RefreshLabels()
        {
            ILevelProgressService progress = LevelSessionBridge.Progress;
            if (soundToggleLabel != null)
            {
                soundToggleLabel.text = progress.AudioEnabled ? "Sound SFX: ON" : "Sound SFX: OFF";
            }

            if (hapticsToggleLabel != null)
            {
                hapticsToggleLabel.text = progress.HapticsEnabled ? "Haptics: ON" : "Haptics: OFF";
            }

            if (resetProgressLabel != null)
            {
                resetProgressLabel.text = confirmResetArmed ? "Tap Again to Confirm Reset" : "Reset Local Progress";
            }

            if (privacyConsentLabel != null)
            {
                bool granted = LevelSessionBridge.Progress is ILocalSaveService save && save.PrivacyConsentRecorded;
                privacyConsentLabel.text = granted ? "Ad Privacy Consent: Granted" : "Ad Privacy Consent: Review / Off";
            }

            if (privacyInfoLabel != null)
            {
                privacyInfoLabel.text = "Tile Explorer Support & Privacy: Account deletion & receipt records managed in Profile / Store.";
            }
        }

        private void HandleSoundToggle()
        {
            ILevelProgressService progress = LevelSessionBridge.Progress;
            progress.SetAudioEnabled(!progress.AudioEnabled);
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            RefreshLabels();
        }

        private void HandleHapticsToggle()
        {
            ILevelProgressService progress = LevelSessionBridge.Progress;
            progress.SetHapticsEnabled(!progress.HapticsEnabled);
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            RuntimeServices.Haptics.Trigger(HapticStrength.Light);
            RefreshLabels();
        }

        private void HandleResetClicked()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            if (!confirmResetArmed)
            {
                confirmResetArmed = true;
                RefreshLabels();
                return;
            }

            confirmResetArmed = false;
            LevelSessionBridge.Progress.ResetProgress();
            RefreshLabels();
            ProgressReset?.Invoke();
        }

        private void HandlePrivacyConsentToggle()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            bool nextState = !(LevelSessionBridge.Progress is ILocalSaveService save && save.PrivacyConsentRecorded);
            if (MonetizationCoordinator.Current != null)
            {
                MonetizationCoordinator.Current.SetPrivacyConsent(nextState);
            }
            else if (LevelSessionBridge.Progress is ILocalSaveService localSave)
            {
                localSave.SetPrivacyConsentRecorded(nextState);
            }

            RefreshLabels();
        }
    }
}
