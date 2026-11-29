using System;
using System.Collections.Generic;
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
    /// Portrait 7-Day Daily Rewards modal backed offline-first by DailyRewardsService
    /// and reconciled against Supabase server UTC claims.
    /// </summary>
    public sealed class DailyRewardsModalView : MonoBehaviour
    {
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private TMP_Text statusHeaderLabel;
        [SerializeField] private TMP_Text[] daySlotLabels;
        [SerializeField] private Image[] daySlotBackgrounds;
        [SerializeField] private Button claimButton;
        [SerializeField] private TMP_Text claimButtonLabel;
        [SerializeField] private TMP_Text feedbackLabel;
        [SerializeField] private Button closeButton;

        private MonetizationCoordinator injectedMonetization;

        public event Action RewardClaimed;

        private MonetizationCoordinator ActiveMonetization =>
            injectedMonetization != null ? injectedMonetization : MonetizationCoordinator.Current;

        private void Awake()
        {
            if (claimButton != null) claimButton.onClick.AddListener(HandleClaimClicked);
            if (closeButton != null) closeButton.onClick.AddListener(Hide);

            if (modalRoot != null)
            {
                modalRoot.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (claimButton != null) claimButton.onClick.RemoveAllListeners();
            if (closeButton != null) closeButton.onClick.RemoveAllListeners();
        }

        public void BindCoordinator(MonetizationCoordinator coordinator)
        {
            injectedMonetization = coordinator;
            RefreshView();
        }

        public void Show()
        {
            if (modalRoot != null)
            {
                modalRoot.SetActive(true);
            }

            SetFeedback(string.Empty);
            RefreshView();
        }

        public void Hide()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            if (modalRoot != null)
            {
                modalRoot.SetActive(false);
            }
        }

        public void RefreshView()
        {
            ILocalSaveService save = CloudRuntimeCoordinator.Current?.SaveService ?? (LevelSessionBridge.Progress as ILocalSaveService);
            IDailyRewardsService svc = ActiveMonetization?.DailyRewards ?? (save != null ? new DailyRewardsService(save) : null);
            if (svc == null)
            {
                return;
            }

            bool canClaim = svc.CanClaimToday(DateTime.UtcNow);
            int nextDay = svc.NextRewardDay;
            int claimedCount = save != null ? save.DailyRewardStreakDay : 0;

            if (statusHeaderLabel != null)
            {
                statusHeaderLabel.text = canClaim
                    ? $"Day {nextDay} Ready to Claim!"
                    : $"Today's Reward Claimed (Streak Day {Math.Max(1, claimedCount)})";
            }

            IReadOnlyList<DailyRewardDefinition> schedule = svc.Schedule;
            if (daySlotLabels != null)
            {
                for (int i = 0; i < daySlotLabels.Length && i < schedule.Count; i++)
                {
                    DailyRewardDefinition def = schedule[i];
                    if (daySlotLabels[i] != null)
                    {
                        string prefix = def.Day <= claimedCount ? "[Claimed]" : (def.Day == nextDay && canClaim ? "[TODAY]" : $"Day {def.Day}");
                        daySlotLabels[i].text = $"{prefix}\n{def.Label}";
                    }

                    if (daySlotBackgrounds != null && i < daySlotBackgrounds.Length && daySlotBackgrounds[i] != null)
                    {
                        if (def.Day <= claimedCount)
                        {
                            daySlotBackgrounds[i].color = new Color(0.16f, 0.42f, 0.30f, 1f);
                        }
                        else if (def.Day == nextDay && canClaim)
                        {
                            daySlotBackgrounds[i].color = new Color(0.78f, 0.56f, 0.16f, 1f);
                        }
                        else
                        {
                            daySlotBackgrounds[i].color = new Color(0.16f, 0.24f, 0.36f, 1f);
                        }
                    }
                }
            }

            if (claimButton != null)
            {
                claimButton.interactable = canClaim;
            }

            if (claimButtonLabel != null)
            {
                claimButtonLabel.text = canClaim ? $"Claim Day {nextDay}" : "Come Back Tomorrow (UTC)";
            }
        }

        private void HandleClaimClicked()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            DailyRewardClaimResult result;

            if (ActiveMonetization != null)
            {
                result = ActiveMonetization.ClaimDailyReward();
            }
            else if (LevelSessionBridge.Progress is ILocalSaveService save)
            {
                result = new DailyRewardsService(save).ClaimToday();
            }
            else
            {
                SetFeedback("Daily rewards service unavailable.");
                return;
            }

            if (result.Claimed)
            {
                RuntimeServices.Audio.PlaySfx(AudioCueId.LevelWin);
            }

            SetFeedback(result.Message);
            RefreshView();
            RewardClaimed?.Invoke();
        }

        private void SetFeedback(string message)
        {
            if (feedbackLabel != null)
            {
                feedbackLabel.text = message ?? string.Empty;
            }
        }
    }
}
