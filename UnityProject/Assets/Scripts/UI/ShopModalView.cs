using System;
using System.Collections.Generic;
using TileExplorer.Backend;
using TileExplorer.Boosters;
using TileExplorer.Core;
using TileExplorer.Economy;
using TileExplorer.Levels;
using TileExplorer.Monetization;
using TileExplorer.Persistence;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TileExplorer.UI
{
    [Serializable]
    public struct ShopProductButtonBinding
    {
        public string productId;
        public Button button;
        public TMP_Text buttonLabel;
    }

    /// <summary>
    /// Portrait Shop modal bundling:
    /// - Watch Rewarded Ad (+50 Coins)
    /// - Booster Coin Sinks (+1 Hint/Undo/Shuffle/Hammer)
    /// - Remove Forced Ads Lifetime, Tile Explorer Plus Subscriptions, Coin Packs & Booster Bundle
    /// - Restore Purchases + Server Verification Status disclosure
    /// </summary>
    public sealed class ShopModalView : MonoBehaviour
    {
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private TMP_Text balancesLabel;
        [SerializeField] private TMP_Text entitlementStatusLabel;
        [SerializeField] private TMP_Text storeFeedbackLabel;

        [Header("Free Ad & Booster Coin Sinks")]
        [SerializeField] private Button watchRewardedAdButton;
        [SerializeField] private Button buyHintButton;
        [SerializeField] private Button buyUndoButton;
        [SerializeField] private Button buyShuffleButton;
        [SerializeField] private Button buyHammerButton;

        [Header("Store Catalog Products (IAP / Subscription)")]
        [SerializeField] private ShopProductButtonBinding[] productButtons;
        [SerializeField] private Button restorePurchasesButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button secondaryCloseButton;

        [Header("Milestone 6 Resource Bar & Toast")]
        [SerializeField] private TMP_Text resourceCoinsLabel;
        [SerializeField] private TMP_Text resourceUndosLabel;
        [SerializeField] private TMP_Text resourceHintsLabel;
        [SerializeField] private TMP_Text resourceShufflesLabel;

        private MonetizationCoordinator injectedMonetization;
        private bool isBusy;

        public bool IsOpen => modalRoot != null && modalRoot.activeSelf;

        public event Action ShopUpdated;
        public event Action ShopClosed;

        private MonetizationCoordinator ActiveMonetization =>
            injectedMonetization != null ? injectedMonetization : MonetizationCoordinator.Current;

        private void Awake()
        {
            if (watchRewardedAdButton != null) watchRewardedAdButton.onClick.AddListener(HandleWatchRewardedAdClicked);
            if (buyHintButton != null) buyHintButton.onClick.AddListener(() => HandleBuyBoosterClicked(BoosterType.Hint));
            if (buyUndoButton != null) buyUndoButton.onClick.AddListener(() => HandleBuyBoosterClicked(BoosterType.Undo));
            if (buyShuffleButton != null) buyShuffleButton.onClick.AddListener(() => HandleBuyBoosterClicked(BoosterType.Shuffle));
            if (buyHammerButton != null) buyHammerButton.onClick.AddListener(() => HandleBuyBoosterClicked(BoosterType.Hammer));
            if (restorePurchasesButton != null) restorePurchasesButton.onClick.AddListener(HandleRestoreClicked);
            if (closeButton != null) closeButton.onClick.AddListener(Hide);
            if (secondaryCloseButton != null) secondaryCloseButton.onClick.AddListener(Hide);

            if (productButtons != null)
            {
                for (int i = 0; i < productButtons.Length; i++)
                {
                    string capturedId = productButtons[i].productId;
                    if (productButtons[i].button != null && !string.IsNullOrWhiteSpace(capturedId))
                    {
                        productButtons[i].button.onClick.AddListener(() => HandlePurchaseProductClicked(capturedId));
                    }
                }
            }

            if (modalRoot != null)
            {
                modalRoot.SetActive(false);
            }
        }

        private void OnEnable()
        {
            LevelSessionBridge.ProgressChanged += RefreshView;
        }

        private void OnDisable()
        {
            LevelSessionBridge.ProgressChanged -= RefreshView;
        }

        private void OnDestroy()
        {
            if (watchRewardedAdButton != null) watchRewardedAdButton.onClick.RemoveAllListeners();
            if (buyHintButton != null) buyHintButton.onClick.RemoveAllListeners();
            if (buyUndoButton != null) buyUndoButton.onClick.RemoveAllListeners();
            if (buyShuffleButton != null) buyShuffleButton.onClick.RemoveAllListeners();
            if (buyHammerButton != null) buyHammerButton.onClick.RemoveAllListeners();
            if (restorePurchasesButton != null) restorePurchasesButton.onClick.RemoveAllListeners();
            if (closeButton != null) closeButton.onClick.RemoveAllListeners();
            if (secondaryCloseButton != null) secondaryCloseButton.onClick.RemoveAllListeners();

            if (productButtons != null)
            {
                for (int i = 0; i < productButtons.Length; i++)
                {
                    if (productButtons[i].button != null)
                    {
                        productButtons[i].button.onClick.RemoveAllListeners();
                    }
                }
            }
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
                modalRoot.transform.SetAsLastSibling();
            }

            RuntimeServices.Analytics?.TrackEvent(AnalyticsEventNames.ShopOpened, new Dictionary<string, string>
            {
                { "source", "main_menu" }
            });

            SetFeedback("Test prices shown until store catalog loads. Purchases require server verification.");
            RefreshView();
        }

        public void Hide()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            if (modalRoot != null)
            {
                modalRoot.SetActive(false);
            }

            ShopClosed?.Invoke();
        }

        public void RefreshView()
        {
            ILocalSaveService save = CloudRuntimeCoordinator.Current?.SaveService ?? (LevelSessionBridge.Progress as ILocalSaveService);
            int coins = save != null ? save.Coins : LevelSessionBridge.Progress.Coins;
            int hints = save != null ? save.Hints : 0;
            int undos = save != null ? save.Undos : 0;
            int shuffles = save != null ? save.Shuffles : 0;
            int hammers = save != null ? save.Hammers : 0;

            if (resourceCoinsLabel != null) resourceCoinsLabel.text = coins.ToString("N0");
            if (resourceUndosLabel != null) resourceUndosLabel.text = undos.ToString();
            if (resourceHintsLabel != null) resourceHintsLabel.text = hints.ToString();
            if (resourceShufflesLabel != null) resourceShufflesLabel.text = shuffles.ToString();

            if (balancesLabel != null)
            {
                balancesLabel.text = $"Coins: {coins}  |  Boosters: {hints}H  {undos}U  {shuffles}S  {hammers}M";
            }

            bool adFree = save != null && save.IsAdFreeEffective(DateTime.UtcNow);
            bool plus = save != null && save.IsPremiumActive(DateTime.UtcNow);

            if (entitlementStatusLabel != null)
            {
                if (plus)
                {
                    entitlementStatusLabel.text = "Status: Tile Explorer Plus Active (Forced Ads Removed)";
                }
                else if (adFree)
                {
                    entitlementStatusLabel.text = "Status: Ad-Free Lifetime Active (Rewarded Ads Optional)";
                }
                else
                {
                    entitlementStatusLabel.text = "Status: Standard Account (Upgrade below to remove forced ads)";
                }
            }

            if (productButtons != null)
            {
                StoreProductCatalogSO catalog = ActiveMonetization?.StoreCatalog;
                for (int i = 0; i < productButtons.Length; i++)
                {
                    ShopProductButtonBinding binding = productButtons[i];
                    if (binding.buttonLabel != null && catalog != null && catalog.TryGetProduct(binding.productId, out StoreProductDefinition def))
                    {
                        bool owned = (binding.productId == StoreProductCatalogSO.AdFreeLifetimeId && save != null && save.RemoveAdsEntitled) ||
                                     (def.IsSubscription && plus);
                        binding.buttonLabel.text = owned ? $"{def.title} (Owned)" : $"{def.title} — {def.fallbackDisplayPrice}";
                        if (binding.button != null) binding.button.interactable = !isBusy && !owned;
                    }
                    else if (binding.button != null)
                    {
                        binding.button.interactable = !isBusy;
                    }
                }
            }

            if (watchRewardedAdButton != null) watchRewardedAdButton.interactable = !isBusy;
            if (restorePurchasesButton != null) restorePurchasesButton.interactable = !isBusy;
        }

        private async void HandleWatchRewardedAdClicked()
        {
            if (isBusy) return;
            MonetizationCoordinator monetize = ActiveMonetization;
            if (monetize == null)
            {
                SetFeedback("Monetization service unavailable.");
                return;
            }

            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            isBusy = true;
            SetFeedback("Loading test rewarded ad...");
            RefreshView();

            AdShowResult res = await monetize.ShowRewardedAdAsync(RewardedAdPlacement.ExtraCoins);
            isBusy = false;
            SetFeedback(res.Message);
            RefreshView();
            ShopUpdated?.Invoke();
        }

        private void HandleBuyBoosterClicked(BoosterType boosterType)
        {
            if (isBusy) return;
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);

            MonetizationCoordinator monetize = ActiveMonetization;
            if (monetize != null)
            {
                bool bought = monetize.TryBuyBoosterWithCoins(boosterType, out string msg);
                if (bought) RuntimeServices.Audio.PlaySfx(AudioCueId.BoosterUse);
                SetFeedback(msg);
            }
            else if (LevelSessionBridge.Progress is ILocalSaveService save)
            {
                var economy = new EconomyService(save);
                bool ok = economy.TryBuyBoosterRefill(boosterType, out _);
                SetFeedback(ok ? $"Purchased +1 {boosterType}!" : "Not enough coins.");
            }

            RefreshView();
            ShopUpdated?.Invoke();
        }

        private async void HandlePurchaseProductClicked(string productId)
        {
            if (isBusy) return;
            MonetizationCoordinator monetize = ActiveMonetization;
            if (monetize == null)
            {
                SetFeedback("Store service unavailable.");
                return;
            }

            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            isBusy = true;
            SetFeedback($"Initiating checkout for {productId}...");
            RefreshView();

            StorePurchaseOutcome outcome = await monetize.PurchaseProductAsync(productId);
            isBusy = false;
            SetFeedback(outcome.Message);
            RefreshView();
            ShopUpdated?.Invoke();
        }

        private async void HandleRestoreClicked()
        {
            if (isBusy) return;
            MonetizationCoordinator monetize = ActiveMonetization;
            if (monetize == null)
            {
                SetFeedback("Restore unavailable offline.");
                return;
            }

            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            isBusy = true;
            SetFeedback("Restoring & verifying store entitlements...");
            RefreshView();

            StorePurchaseOutcome outcome = await monetize.RestorePurchasesAsync();
            isBusy = false;
            SetFeedback(outcome.Message);
            RefreshView();
            ShopUpdated?.Invoke();
        }

        private void SetFeedback(string message)
        {
            if (storeFeedbackLabel != null)
            {
                storeFeedbackLabel.text = message ?? string.Empty;
            }
        }
    }
}
