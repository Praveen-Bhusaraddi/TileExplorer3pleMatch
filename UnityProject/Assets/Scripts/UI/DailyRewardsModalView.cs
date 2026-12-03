using System;
using System.Collections;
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
    /// Portrait Daily Fortune Wheel & 7-Day Daily Rewards modal backed offline-first by DailyRewardsService.
    /// </summary>
    public sealed class DailyRewardsModalView : MonoBehaviour
    {
        private static readonly string[] DefaultWedgeLabels =
        {
            "+50\nCoins",
            "+1\nHint",
            "+100\nCoins",
            "+1\nUndo",
            "+150\nCoins",
            "+1\nShuf",
            "+250\nJackpot",
            "+75\nBonus"
        };

        [SerializeField] private GameObject modalRoot;
        [SerializeField] private TMP_Text statusHeaderLabel;
        [SerializeField] private TMP_Text[] daySlotLabels;
        [SerializeField] private Image[] daySlotBackgrounds;
        [SerializeField] private Button claimButton;
        [SerializeField] private TMP_Text claimButtonLabel;
        [SerializeField] private TMP_Text feedbackLabel;
        [SerializeField] private Button closeButton;

        [Header("Fortune Wheel Spinner")]
        [SerializeField] private RectTransform spinnerWheelDisc;
        [SerializeField] private RectTransform pointerNeedle;
        [SerializeField] private TMP_Text[] wedgeLabels = new TMP_Text[8];
        [SerializeField] private Button bonusSpinAdButton;
        [SerializeField] private TMP_Text bonusSpinAdButtonLabel;

        private MonetizationCoordinator injectedMonetization;
        private bool isSpinning;
        private bool awaitingAdSpin;

        public event Action RewardClaimed;

        private MonetizationCoordinator ActiveMonetization =>
            injectedMonetization != null ? injectedMonetization : MonetizationCoordinator.Current;

        private void Awake()
        {
            if (claimButton != null) claimButton.onClick.AddListener(HandleClaimClicked);
            if (bonusSpinAdButton != null) bonusSpinAdButton.onClick.AddListener(HandleBonusSpinAdClicked);
            if (closeButton != null) closeButton.onClick.AddListener(Hide);

            if (modalRoot != null)
            {
                modalRoot.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (claimButton != null) claimButton.onClick.RemoveAllListeners();
            if (bonusSpinAdButton != null) bonusSpinAdButton.onClick.RemoveAllListeners();
            if (closeButton != null) closeButton.onClick.RemoveAllListeners();
        }

        public void BindCoordinator(MonetizationCoordinator coordinator)
        {
            injectedMonetization = coordinator;
            RefreshView();
        }

        public void Show()
        {
            StopAllCoroutines();
            isSpinning = false;
            awaitingAdSpin = false;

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
            StopAllCoroutines();
            isSpinning = false;
            awaitingAdSpin = false;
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
                    ? $"Day {nextDay} Free Spin Ready!"
                    : $"Next Free Spin Tomorrow (Streak Day {Math.Max(1, claimedCount)})";
            }

            if (wedgeLabels != null)
            {
                for (int i = 0; i < wedgeLabels.Length && i < DefaultWedgeLabels.Length; i++)
                {
                    if (wedgeLabels[i] != null)
                    {
                        wedgeLabels[i].text = DefaultWedgeLabels[i];
                    }
                }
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
                claimButton.interactable = canClaim && !isSpinning;
            }

            if (claimButtonLabel != null)
            {
                claimButtonLabel.text = isSpinning
                    ? "Spinning..."
                    : (spinnerWheelDisc != null
                        ? (canClaim ? $"SPIN! (Day {nextDay})" : "Free Spin Claimed")
                        : (canClaim ? $"Claim Day {nextDay}" : "Come Back Tomorrow (UTC)"));
            }

            if (bonusSpinAdButton != null)
            {
                bonusSpinAdButton.interactable = !isSpinning && !awaitingAdSpin;
            }

            if (bonusSpinAdButtonLabel != null)
            {
                bonusSpinAdButtonLabel.text = "Watch Ad: +50 Bonus Spin";
            }
        }

        private void HandleClaimClicked()
        {
            if (isSpinning) return;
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

            if (!result.Claimed)
            {
                SetFeedback(result.Message);
                RefreshView();
                RewardClaimed?.Invoke();
                return;
            }

            int targetWedge = Mathf.Clamp(result.Reward.Day - 1, 0, 7);
            if (spinnerWheelDisc != null && gameObject.activeInHierarchy)
            {
                StartCoroutine(AnimateWheelSpinCoroutine(targetWedge, $"Won {result.Reward.Label}!"));
            }
            else
            {
                RuntimeServices.Audio.PlaySfx(AudioCueId.LevelWin);
                SetFeedback(result.Message);
                RefreshView();
                RewardClaimed?.Invoke();
            }
        }

        private async void HandleBonusSpinAdClicked()
        {
            if (isSpinning || awaitingAdSpin) return;
            MonetizationCoordinator coord = ActiveMonetization;
            if (coord == null)
            {
                SetFeedback("Ad service unavailable.");
                return;
            }

            awaitingAdSpin = true;
            RefreshView();
            try
            {
                RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
                AdShowResult ad = await coord.ShowRewardedAdAsync(RewardedAdPlacement.ExtraCoins);
                if (!ad.RewardEarned)
                {
                    SetFeedback(ad.Message);
                    return;
                }

                if (spinnerWheelDisc != null && gameObject.activeInHierarchy)
                {
                    StartCoroutine(AnimateWheelSpinCoroutine(0, "Bonus Spin Won +50 Coins!"));
                }
                else
                {
                    RuntimeServices.Audio.PlaySfx(AudioCueId.LevelWin);
                    SetFeedback(ad.Message);
                    RewardClaimed?.Invoke();
                }
            }
            finally
            {
                awaitingAdSpin = false;
                RefreshView();
            }
        }

        private IEnumerator AnimateWheelSpinCoroutine(int targetWedgeIndex, string finalMessage)
        {
            isSpinning = true;
            RefreshView();
            SetFeedback("Spinning the Fortune Wheel...");

            float startZ = spinnerWheelDisc != null ? spinnerWheelDisc.localEulerAngles.z : 0f;
            float targetModAngle = targetWedgeIndex * 45f;
            float endZ = startZ + (360f * 4f) + Mathf.DeltaAngle(startZ, targetModAngle);
            if (endZ <= startZ + 720f)
            {
                endZ += 360f;
            }

            const float duration = 2.3f;
            float elapsed = 0f;
            int lastTickSector = Mathf.FloorToInt(startZ / 45f);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 3f);
                float currentZ = Mathf.Lerp(startZ, endZ, ease);

                if (spinnerWheelDisc != null)
                {
                    spinnerWheelDisc.localEulerAngles = new Vector3(0f, 0f, currentZ);
                }

                int sector = Mathf.FloorToInt(currentZ / 45f);
                if (sector != lastTickSector)
                {
                    lastTickSector = sector;
                    RuntimeServices.Audio.PlaySfx(AudioCueId.TileSelect);
                    if (pointerNeedle != null)
                    {
                        pointerNeedle.localEulerAngles = new Vector3(0f, 0f, -14f);
                    }
                }
                else if (pointerNeedle != null)
                {
                    float needleZ = Mathf.LerpAngle(pointerNeedle.localEulerAngles.z, 0f, Time.unscaledDeltaTime * 16f);
                    pointerNeedle.localEulerAngles = new Vector3(0f, 0f, needleZ);
                }

                yield return null;
            }

            if (spinnerWheelDisc != null)
            {
                spinnerWheelDisc.localEulerAngles = new Vector3(0f, 0f, targetModAngle);
            }

            if (pointerNeedle != null)
            {
                pointerNeedle.localEulerAngles = Vector3.zero;
            }

            isSpinning = false;
            RuntimeServices.Audio.PlaySfx(AudioCueId.LevelWin);
            SetFeedback(finalMessage);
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
