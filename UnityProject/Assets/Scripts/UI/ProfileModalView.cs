using System;
using TileExplorer.Backend;
using TileExplorer.Core;
using TileExplorer.Levels;
using TileExplorer.Persistence;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TileExplorer.UI
{
    /// <summary>
    /// Portrait modal panel managing player profile display name, Guest/Email cloud sign-in,
    /// Guest-to-Email account linking, offline sync status, and manual Cloud Sync.
    /// </summary>
    public sealed class ProfileModalView : MonoBehaviour
    {
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private TMP_Text accountStatusLabel;
        [SerializeField] private TMP_Text syncStatusLabel;
        [SerializeField] private TMP_Text feedbackLabel;
        [SerializeField] private TMP_InputField displayNameInput;
        [SerializeField] private TMP_InputField emailInput;
        [SerializeField] private TMP_InputField passwordInput;
        [SerializeField] private Button saveDisplayNameButton;
        [SerializeField] private Button guestSignInButton;
        [SerializeField] private Button signInButton;
        [SerializeField] private Button signUpButton;
        [SerializeField] private Button linkEmailButton;
        [SerializeField] private Button syncNowButton;
        [SerializeField] private Button signOutButton;
        [SerializeField] private Button deleteAccountButton;
        [SerializeField] private TMP_Text deleteAccountButtonLabel;
        [SerializeField] private Button closeButton;

        private CloudRuntimeCoordinator injectedCoordinator;
        private bool isBusy;
        private bool confirmDeleteArmed;

        public event Action ProfileUpdated;

        private CloudRuntimeCoordinator ActiveCoordinator => injectedCoordinator != null
            ? injectedCoordinator
            : CloudRuntimeCoordinator.Current;

        private void Awake()
        {
            if (saveDisplayNameButton != null) saveDisplayNameButton.onClick.AddListener(HandleSaveDisplayNameClicked);
            if (guestSignInButton != null) guestSignInButton.onClick.AddListener(HandleGuestSignInClicked);
            if (signInButton != null) signInButton.onClick.AddListener(HandleSignInClicked);
            if (signUpButton != null) signUpButton.onClick.AddListener(HandleSignUpClicked);
            if (linkEmailButton != null) linkEmailButton.onClick.AddListener(HandleLinkEmailClicked);
            if (syncNowButton != null) syncNowButton.onClick.AddListener(HandleSyncNowClicked);
            if (signOutButton != null) signOutButton.onClick.AddListener(HandleSignOutClicked);
            if (deleteAccountButton != null) deleteAccountButton.onClick.AddListener(HandleDeleteAccountClicked);
            if (closeButton != null) closeButton.onClick.AddListener(Hide);

            if (modalRoot != null)
            {
                modalRoot.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (saveDisplayNameButton != null) saveDisplayNameButton.onClick.RemoveAllListeners();
            if (guestSignInButton != null) guestSignInButton.onClick.RemoveAllListeners();
            if (signInButton != null) signInButton.onClick.RemoveAllListeners();
            if (signUpButton != null) signUpButton.onClick.RemoveAllListeners();
            if (linkEmailButton != null) linkEmailButton.onClick.RemoveAllListeners();
            if (syncNowButton != null) syncNowButton.onClick.RemoveAllListeners();
            if (signOutButton != null) signOutButton.onClick.RemoveAllListeners();
            if (deleteAccountButton != null) deleteAccountButton.onClick.RemoveAllListeners();
            if (closeButton != null) closeButton.onClick.RemoveAllListeners();
        }

        public void BindCoordinator(CloudRuntimeCoordinator coordinator)
        {
            injectedCoordinator = coordinator;
            RefreshView();
        }

        public void Show()
        {
            confirmDeleteArmed = false;
            if (modalRoot != null)
            {
                modalRoot.SetActive(true);
                modalRoot.transform.SetAsLastSibling();
            }

            SetFeedback(string.Empty);
            RefreshView();
        }

        public void Hide()
        {
            confirmDeleteArmed = false;
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            if (modalRoot != null)
            {
                modalRoot.SetActive(false);
            }
        }

        public void RefreshView()
        {
            CloudRuntimeCoordinator coord = ActiveCoordinator;
            ILocalSaveService save = coord?.SaveService ?? (LevelSessionBridge.Progress as ILocalSaveService);

            string displayName = save != null ? save.DisplayName : "Explorer";
            if (displayNameInput != null && !displayNameInput.isFocused)
            {
                displayNameInput.text = displayName;
            }

            CloudSessionSnapshot session = save?.CloudSession;
            bool signedIn = session != null && session.HasSession;
            bool isGuest = signedIn && session.isAnonymous;
            int pendingCount = save != null ? save.PendingOperationCount : 0;

            if (accountStatusLabel != null)
            {
                if (!signedIn)
                {
                    accountStatusLabel.text = $"Local Explorer: {displayName} (Offline Save)";
                }
                else if (isGuest)
                {
                    string shortId = session.userId.Length > 8 ? session.userId.Substring(0, 8) : session.userId;
                    accountStatusLabel.text = $"Guest Cloud ID: {shortId} | {displayName}";
                }
                else
                {
                    accountStatusLabel.text = $"Signed In: {session.email}";
                }
            }

            if (syncStatusLabel != null)
            {
                string lastMsg = coord?.SyncService != null ? coord.SyncService.LastSyncMessage : "Offline ready";
                syncStatusLabel.text = $"Pending Queue: {pendingCount} | {lastMsg}";
            }

            if (guestSignInButton != null) guestSignInButton.gameObject.SetActive(!signedIn);
            if (signInButton != null) signInButton.gameObject.SetActive(!signedIn);
            if (signUpButton != null) signUpButton.gameObject.SetActive(!signedIn);
            if (linkEmailButton != null) linkEmailButton.gameObject.SetActive(isGuest);
            if (signOutButton != null) signOutButton.gameObject.SetActive(signedIn);
            if (syncNowButton != null)
            {
                syncNowButton.interactable = !isBusy;
                RectTransform syncRect = syncNowButton.GetComponent<RectTransform>();
                if (syncRect != null)
                {
                    syncRect.anchorMin = new Vector2(0.06f, signedIn ? 0.218f : 0.120f);
                    syncRect.anchorMax = new Vector2(signedIn ? 0.485f : 0.94f, signedIn ? 0.296f : 0.205f);
                    syncRect.offsetMin = Vector2.zero;
                    syncRect.offsetMax = Vector2.zero;
                }
            }
            if (signOutButton != null)
            {
                signOutButton.interactable = !isBusy;
                RectTransform outRect = signOutButton.GetComponent<RectTransform>();
                if (outRect != null && signedIn)
                {
                    outRect.anchorMin = new Vector2(0.515f, 0.218f);
                    outRect.anchorMax = new Vector2(0.94f, 0.296f);
                    outRect.offsetMin = Vector2.zero;
                    outRect.offsetMax = Vector2.zero;
                }
            }
            if (deleteAccountButton != null)
            {
                deleteAccountButton.gameObject.SetActive(signedIn);
                deleteAccountButton.interactable = !isBusy;
            }
            if (deleteAccountButtonLabel != null)
            {
                deleteAccountButtonLabel.text = confirmDeleteArmed
                    ? "Tap Again to Permanently Delete"
                    : "Delete Cloud Account & Data";
            }
            if (saveDisplayNameButton != null) saveDisplayNameButton.interactable = !isBusy;
        }

        private async void HandleSaveDisplayNameClicked()
        {
            if (isBusy) return;
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            string requested = displayNameInput != null ? displayNameInput.text : "Explorer";

            CloudRuntimeCoordinator coord = ActiveCoordinator;
            if (coord != null)
            {
                SetBusy(true, "Saving display name...");
                bool synced = await coord.SaveDisplayNameAsync(requested);
                SetBusy(false, synced ? "Profile name updated in cloud." : "Profile name saved locally.");
            }
            else if (LevelSessionBridge.Progress is ILocalSaveService localSave)
            {
                localSave.SetDisplayName(requested);
                SetFeedback("Profile name saved locally.");
            }

            RefreshView();
            ProfileUpdated?.Invoke();
        }

        private async void HandleGuestSignInClicked()
        {
            if (isBusy) return;
            CloudRuntimeCoordinator coord = ActiveCoordinator;
            if (coord == null)
            {
                SetFeedback("Cloud coordinator unavailable in standalone mode.");
                return;
            }

            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            SetBusy(true, "Signing in as Guest...");
            AuthResult result = await coord.SignInAnonymouslyAsync();
            SetBusy(false, result.Success ? "Guest session connected & synced." : result.ErrorMessage);
            RefreshView();
            ProfileUpdated?.Invoke();
        }

        private async void HandleSignInClicked()
        {
            if (isBusy) return;
            CloudRuntimeCoordinator coord = ActiveCoordinator;
            if (coord == null)
            {
                SetFeedback("Cloud coordinator unavailable in standalone mode.");
                return;
            }

            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            SetBusy(true, "Signing in...");
            AuthResult result = await coord.SignInWithEmailAsync(GetEmail(), GetPassword());
            SetBusy(false, result.Success ? "Signed in & progress synced." : result.ErrorMessage);
            RefreshView();
            ProfileUpdated?.Invoke();
        }

        private async void HandleSignUpClicked()
        {
            if (isBusy) return;
            CloudRuntimeCoordinator coord = ActiveCoordinator;
            if (coord == null)
            {
                SetFeedback("Cloud coordinator unavailable in standalone mode.");
                return;
            }

            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            SetBusy(true, "Creating account...");
            AuthResult result = await coord.SignUpWithEmailAsync(GetEmail(), GetPassword());
            if (result.RequiresEmailConfirmation)
            {
                SetBusy(false, result.ErrorMessage);
            }
            else
            {
                SetBusy(false, result.Success ? "Account created & synced." : result.ErrorMessage);
            }

            RefreshView();
            ProfileUpdated?.Invoke();
        }

        private async void HandleLinkEmailClicked()
        {
            if (isBusy) return;
            CloudRuntimeCoordinator coord = ActiveCoordinator;
            if (coord == null)
            {
                SetFeedback("Cloud coordinator unavailable in standalone mode.");
                return;
            }

            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            SetBusy(true, "Linking email to guest account...");
            AuthResult result = await coord.LinkEmailToGuestAsync(GetEmail(), GetPassword());
            SetBusy(false, result.Success ? "Email linked! Progress preserved." : result.ErrorMessage);
            RefreshView();
            ProfileUpdated?.Invoke();
        }

        private async void HandleSyncNowClicked()
        {
            if (isBusy) return;
            CloudRuntimeCoordinator coord = ActiveCoordinator;
            if (coord == null)
            {
                SetFeedback("Saved locally (offline mode).");
                return;
            }

            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            SetBusy(true, "Syncing with cloud...");
            CloudSyncResult sync = await coord.SyncNowAsync();
            SetBusy(false, sync.StatusMessage);
            RefreshView();
            ProfileUpdated?.Invoke();
        }

        private async void HandleSignOutClicked()
        {
            if (isBusy) return;
            confirmDeleteArmed = false;
            CloudRuntimeCoordinator coord = ActiveCoordinator;
            if (coord == null)
            {
                return;
            }

            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            SetBusy(true, "Signing out...");
            await coord.SignOutAsync();
            SetBusy(false, "Signed out. Local progress remains safe.");
            RefreshView();
            ProfileUpdated?.Invoke();
        }

        private async void HandleDeleteAccountClicked()
        {
            if (isBusy) return;
            CloudRuntimeCoordinator coord = ActiveCoordinator;
            if (coord == null)
            {
                SetFeedback("Cloud coordinator unavailable in standalone mode.");
                return;
            }

            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            if (!confirmDeleteArmed)
            {
                confirmDeleteArmed = true;
                SetFeedback("Tap Delete again to permanently erase your cloud account & data.");
                RefreshView();
                return;
            }

            confirmDeleteArmed = false;
            SetBusy(true, "Deleting cloud account & data...");
            AuthResult result = await coord.DeleteAccountAsync();
            SetBusy(false, result.Success
                ? "Cloud account and associated data permanently deleted."
                : result.ErrorMessage);
            RefreshView();
            ProfileUpdated?.Invoke();
        }

        private void SetBusy(bool busy, string message)
        {
            isBusy = busy;
            SetFeedback(message);
        }

        private void SetFeedback(string message)
        {
            if (feedbackLabel != null)
            {
                feedbackLabel.text = message ?? string.Empty;
            }
        }

        private string GetEmail() => emailInput != null ? emailInput.text : string.Empty;
        private string GetPassword() => passwordInput != null ? passwordInput.text : string.Empty;
    }
}
