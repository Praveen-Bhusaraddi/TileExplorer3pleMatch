using System;
using TileExplorer.Backend;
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
        private static readonly Color OrbOnColor = new Color(0.18f, 0.74f, 0.38f, 1f);
        private static readonly Color OrbOffColor = new Color(0.34f, 0.36f, 0.44f, 1f);
        private static readonly Color TrackOnColor = new Color(0.20f, 0.76f, 0.40f, 1f);
        private static readonly Color TrackOffColor = new Color(0.48f, 0.48f, 0.56f, 1f);
        private static readonly string[] Languages = { "English", "Español", "Français", "Deutsch", "हिन्दी" };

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

        [Header("Milestone 6 Interactive Controls (Optional)")]
        [SerializeField] private Button musicOrbButton;
        [SerializeField] private Button notificationsOrbButton;
        [SerializeField] private Button profileOrbButton;
        [SerializeField] private Button colorFriendlyButton;
        [SerializeField] private Image colorFriendlyTrackImage;
        [SerializeField] private RectTransform colorFriendlyHandleRect;
        [SerializeField] private Button facebookButton;
        [SerializeField] private Button friendsButton;
        [SerializeField] private Button privacyPolicyButton;
        [SerializeField] private Button termsServiceButton;
        [SerializeField] private ProfileModalView linkedProfileModal;

        [Header("Legal & Support URLs")]
        [SerializeField] private string privacyPolicyUrl = "https://praveen-bhusaraddi.github.io/TileExplorer3pleMatch/privacy-policy.html";
        [SerializeField] private string termsOfServiceUrl = "https://praveen-bhusaraddi.github.io/TileExplorer3pleMatch/terms-of-service.html";
        [SerializeField] private string accountDeletionUrl = "https://praveen-bhusaraddi.github.io/TileExplorer3pleMatch/delete-account.html";

        private bool confirmResetArmed;

        public event Action ProgressReset;

        private void Awake()
        {
            if (soundToggleButton != null) soundToggleButton.onClick.AddListener(HandleSoundToggle);
            if (hapticsToggleButton != null) hapticsToggleButton.onClick.AddListener(HandleHapticsToggle);
            if (musicOrbButton != null) musicOrbButton.onClick.AddListener(HandleMusicToggle);
            if (notificationsOrbButton != null) notificationsOrbButton.onClick.AddListener(HandleNotificationsToggle);
            if (profileOrbButton != null) profileOrbButton.onClick.AddListener(HandleOpenProfileClicked);
            if (colorFriendlyButton != null) colorFriendlyButton.onClick.AddListener(HandleColorFriendlyToggle);
            if (facebookButton != null) facebookButton.onClick.AddListener(HandleJoinSocialClicked);
            if (friendsButton != null) friendsButton.onClick.AddListener(HandleOpenProfileClicked);
            if (resetProgressButton != null) resetProgressButton.onClick.AddListener(HandleResetClicked);
            if (privacyConsentButton != null) privacyConsentButton.onClick.AddListener(HandleLanguageCycleClicked);
            if (privacyPolicyButton != null) privacyPolicyButton.onClick.AddListener(HandlePrivacyPolicyClicked);
            if (termsServiceButton != null) termsServiceButton.onClick.AddListener(HandleTermsClicked);
            if (closeButton != null) closeButton.onClick.AddListener(Hide);
            Hide();
        }

        private void OnEnable()
        {
            LevelSessionBridge.ProgressChanged += RefreshLabels;
        }

        private void OnDisable()
        {
            LevelSessionBridge.ProgressChanged -= RefreshLabels;
        }

        private void OnDestroy()
        {
            if (soundToggleButton != null) soundToggleButton.onClick.RemoveAllListeners();
            if (hapticsToggleButton != null) hapticsToggleButton.onClick.RemoveAllListeners();
            if (musicOrbButton != null) musicOrbButton.onClick.RemoveAllListeners();
            if (notificationsOrbButton != null) notificationsOrbButton.onClick.RemoveAllListeners();
            if (profileOrbButton != null) profileOrbButton.onClick.RemoveAllListeners();
            if (colorFriendlyButton != null) colorFriendlyButton.onClick.RemoveAllListeners();
            if (facebookButton != null) facebookButton.onClick.RemoveAllListeners();
            if (friendsButton != null) friendsButton.onClick.RemoveAllListeners();
            if (resetProgressButton != null) resetProgressButton.onClick.RemoveAllListeners();
            if (privacyConsentButton != null) privacyConsentButton.onClick.RemoveAllListeners();
            if (privacyPolicyButton != null) privacyPolicyButton.onClick.RemoveAllListeners();
            if (termsServiceButton != null) termsServiceButton.onClick.RemoveAllListeners();
            if (closeButton != null) closeButton.onClick.RemoveAllListeners();
        }

        public void Show()
        {
            confirmResetArmed = false;
            RefreshLabels();
            if (modalRoot != null)
            {
                modalRoot.SetActive(true);
                modalRoot.transform.SetAsLastSibling();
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
            ILocalSaveService save = CloudRuntimeCoordinator.Current?.SaveService ?? (progress as ILocalSaveService);

            if (soundToggleLabel != null)
            {
                soundToggleLabel.text = progress.AudioEnabled ? "Sound SFX: ON" : "Sound SFX: OFF";
            }

            if (hapticsToggleLabel != null)
            {
                hapticsToggleLabel.text = progress.HapticsEnabled ? "Haptics: ON" : "Haptics: OFF";
            }

            ApplyOrbTint(soundToggleButton, progress.AudioEnabled);
            ApplyOrbTint(hapticsToggleButton, save != null ? progress.HapticsEnabled : progress.HapticsEnabled);
            ApplyOrbTint(musicOrbButton, save == null || save.MusicEnabled);
            ApplyOrbTint(notificationsOrbButton, save == null || save.NotificationsEnabled);
            ApplyOrbTint(profileOrbButton, true);

            bool colorFriendly = save != null && save.ColorFriendlyMode;
            if (colorFriendlyTrackImage != null)
            {
                colorFriendlyTrackImage.color = colorFriendly ? TrackOnColor : TrackOffColor;
            }
            if (colorFriendlyHandleRect != null)
            {
                colorFriendlyHandleRect.anchorMin = colorFriendly ? new Vector2(0.52f, 0.10f) : new Vector2(0.08f, 0.10f);
                colorFriendlyHandleRect.anchorMax = colorFriendly ? new Vector2(0.92f, 0.90f) : new Vector2(0.48f, 0.90f);
                colorFriendlyHandleRect.offsetMin = Vector2.zero;
                colorFriendlyHandleRect.offsetMax = Vector2.zero;
            }

            if (resetProgressLabel != null)
            {
                resetProgressLabel.text = confirmResetArmed ? "Confirm Reset Progress?" : "Support";
            }

            if (privacyConsentLabel != null)
            {
                string lang = save != null ? save.LanguageCode : "English";
                privacyConsentLabel.text = lang == "English" ? "Language" : $"Language: {lang}";
            }

            if (privacyInfoLabel != null && string.IsNullOrEmpty(privacyInfoLabel.text))
            {
                privacyInfoLabel.text = string.Empty;
            }
        }

        private static void ApplyOrbTint(Button btn, bool active)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            if (img != null) img.color = active ? OrbOnColor : OrbOffColor;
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

        private void HandleMusicToggle()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            ILocalSaveService save = CloudRuntimeCoordinator.Current?.SaveService ?? (LevelSessionBridge.Progress as ILocalSaveService);
            if (save != null)
            {
                save.SetMusicEnabled(!save.MusicEnabled);
            }
            RefreshLabels();
        }

        private void HandleNotificationsToggle()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            ILocalSaveService save = CloudRuntimeCoordinator.Current?.SaveService ?? (LevelSessionBridge.Progress as ILocalSaveService);
            if (save != null)
            {
                save.SetNotificationsEnabled(!save.NotificationsEnabled);
            }
            RefreshLabels();
        }

        private void HandleColorFriendlyToggle()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            RuntimeServices.Haptics.Trigger(HapticStrength.Light);
            ILocalSaveService save = CloudRuntimeCoordinator.Current?.SaveService ?? (LevelSessionBridge.Progress as ILocalSaveService);
            if (save != null)
            {
                save.SetColorFriendlyMode(!save.ColorFriendlyMode);
                SetFeedback(save.ColorFriendlyMode ? "Color-friendly tile codes: ON" : "Color-friendly tile codes: OFF");
            }
            RefreshLabels();
        }

        private void HandleLanguageCycleClicked()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            ILocalSaveService save = CloudRuntimeCoordinator.Current?.SaveService ?? (LevelSessionBridge.Progress as ILocalSaveService);
            if (save != null)
            {
                int idx = Array.IndexOf(Languages, save.LanguageCode);
                string next = Languages[(idx + 1) % Languages.Length];
                save.SetLanguageCode(next);
                SetFeedback($"Language set to {next}");
            }
            RefreshLabels();
        }

        private void HandleOpenProfileClicked()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            Hide();
            if (linkedProfileModal != null)
            {
                linkedProfileModal.Show();
            }
        }

        private void HandleJoinSocialClicked()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            SetFeedback("Community & Cloud Friends synced via Profile.");
        }

        private void HandleResetClicked()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            if (!confirmResetArmed)
            {
                confirmResetArmed = true;
                SetFeedback("Support: v1.84.1  |  Tap button again to Reset Save");
                RefreshLabels();
                return;
            }

            confirmResetArmed = false;
            LevelSessionBridge.Progress.ResetProgress();
            SetFeedback("Local progress reset cleanly.");
            RefreshLabels();
            ProgressReset?.Invoke();
        }

        private void HandlePrivacyPolicyClicked()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            if (TryOpenExternalUrl(privacyPolicyUrl))
            {
                SetFeedback("Opening Privacy Policy...");
                return;
            }

            HandlePrivacyConsentToggle();
        }

        private void HandlePrivacyConsentToggle()
        {
            bool nextState = !(LevelSessionBridge.Progress is ILocalSaveService save && save.PrivacyConsentRecorded);
            if (MonetizationCoordinator.Current != null)
            {
                MonetizationCoordinator.Current.SetPrivacyConsent(nextState);
            }
            else if (LevelSessionBridge.Progress is ILocalSaveService localSave)
            {
                localSave.SetPrivacyConsentRecorded(nextState);
            }

            SetFeedback(nextState
                ? "Privacy Policy: Cloud Sync Consent Granted (See Legal Docs)"
                : "Privacy Policy: Essential Local Save Only");
            RefreshLabels();
        }

        private void HandleTermsClicked()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            if (TryOpenExternalUrl(termsOfServiceUrl))
            {
                SetFeedback("Opening Terms of Service...");
                return;
            }

            SetFeedback("Terms of Service • Virtual items are non-transferable");
        }

        public void OpenAccountDeletionPage()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            if (TryOpenExternalUrl(accountDeletionUrl))
            {
                SetFeedback("Opening Account Deletion page...");
                return;
            }

            HandleOpenProfileClicked();
        }

        private static bool TryOpenExternalUrl(string rawUrl)
        {
            if (string.IsNullOrWhiteSpace(rawUrl))
            {
                return false;
            }

            if (Uri.TryCreate(rawUrl.Trim(), UriKind.Absolute, out Uri uri) &&
                (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) &&
                !uri.Host.Equals("example.com", StringComparison.OrdinalIgnoreCase))
            {
                Application.OpenURL(uri.AbsoluteUri);
                return true;
            }

            return false;
        }

        private void SetFeedback(string message)
        {
            if (privacyInfoLabel != null)
            {
                privacyInfoLabel.text = message ?? string.Empty;
            }
        }
    }
}
