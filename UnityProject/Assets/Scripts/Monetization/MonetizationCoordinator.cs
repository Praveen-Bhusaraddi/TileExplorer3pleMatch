using System;
using System.Threading.Tasks;
using TileExplorer.Backend;
using TileExplorer.Boosters;
using TileExplorer.Core;
using TileExplorer.Economy;
using TileExplorer.Levels;
using TileExplorer.Persistence;
using UnityEngine;

namespace TileExplorer.Monetization
{
    /// <summary>
    /// Long-lived runtime hub coordinating AdManager, StorePurchaseService, and DailyRewardsService
    /// alongside CloudRuntimeCoordinator cleanly across all scenes.
    /// </summary>
    public sealed class MonetizationCoordinator : MonoBehaviour
    {
        public static MonetizationCoordinator Current { get; private set; }

        [Header("Monetization Assets")]
        [SerializeField] private AdMobConfigSO adMobConfig;
        [SerializeField] private StoreProductCatalogSO storeCatalog;

        private bool initialized;
        private IEconomyService overrideEconomy;

        public AdMobConfigSO AdMobConfig => adMobConfig;
        public StoreProductCatalogSO StoreCatalog => storeCatalog;
        public IAdsService Ads { get; private set; }
        public IStorePurchaseService Store { get; private set; }
        public IDailyRewardsService DailyRewards { get; private set; }

        public event Action StateChanged;

        private void Awake()
        {
            if (Current != null && Current != this)
            {
                Destroy(gameObject);
                return;
            }

            Current = this;
            DontDestroyOnLoad(gameObject);
            EnsureInitialized();
        }

        private void OnDestroy()
        {
            if (CloudRuntimeCoordinator.Current != null)
            {
                CloudRuntimeCoordinator.Current.StateChanged -= HandleCloudStateChanged;
            }

            if (Current == this)
            {
                Current = null;
            }
        }

        public void EnsureInitialized()
        {
            if (initialized)
            {
                return;
            }

            CloudRuntimeCoordinator cloud = CloudRuntimeCoordinator.Current ?? UnityEngine.Object.FindFirstObjectByType<CloudRuntimeCoordinator>();
            ILocalSaveService save = null;
            IMonetizationBackendGateway gateway = null;

            if (cloud != null)
            {
                cloud.EnsureInitialized();
                save = cloud.SaveService;
                gateway = cloud.MonetizationGateway;
                cloud.StateChanged -= HandleCloudStateChanged;
                cloud.StateChanged += HandleCloudStateChanged;
            }
            else if (LevelSessionBridge.HasProgressInstance && LevelSessionBridge.Progress is ILocalSaveService existing)
            {
                save = existing;
            }
            else
            {
                save = new LocalSaveService();
                if (!LevelSessionBridge.HasProgressInstance)
                {
                    LevelSessionBridge.Progress = save;
                }
            }

            if (storeCatalog == null)
            {
                storeCatalog = ScriptableObject.CreateInstance<StoreProductCatalogSO>();
                storeCatalog.PopulateDefaultProducts();
            }

            Ads ??= new AdManager(save, adMobConfig, RuntimeServices.Analytics);
            Store ??= new StorePurchaseService(save, storeCatalog, gateway, new SandboxStoreClientAdapter(), RuntimeServices.Analytics);
            DailyRewards ??= new DailyRewardsService(save);
            initialized = true;
        }

        public void ConfigureForTesting(
            AdMobConfigSO overrideAdConfig,
            StoreProductCatalogSO overrideCatalog,
            ILocalSaveService overrideSave,
            IMonetizationBackendGateway overrideGateway,
            IStoreClientAdapter overrideStoreAdapter,
            IAdPresenter overrideAdPresenter)
        {
            adMobConfig = overrideAdConfig;
            storeCatalog = overrideCatalog;
            Ads = new AdManager(overrideSave, overrideAdConfig, RuntimeServices.Analytics, overrideAdPresenter);
            Store = new StorePurchaseService(overrideSave, overrideCatalog, overrideGateway, overrideStoreAdapter, RuntimeServices.Analytics);
            DailyRewards = new DailyRewardsService(overrideSave);
            overrideEconomy = new EconomyService(overrideSave, CloudRuntimeCoordinator.Current?.EconomyConfig);
            initialized = true;
            NotifyStateChanged();
        }

        public void ConfigureAssetsEditorOnly(AdMobConfigSO adConfig, StoreProductCatalogSO catalog)
        {
            adMobConfig = adConfig;
            storeCatalog = catalog;
        }

        public void SetAdPresenter(IAdPresenter presenter)
        {
            EnsureInitialized();
            Ads?.SetPresenter(presenter);
        }

        public void RefreshBannerForScreen(bool allowedOnScreen)
        {
            EnsureInitialized();
            Ads?.RefreshBannerForScreen(allowedOnScreen);
        }

        public bool TryBuyBoosterWithCoins(BoosterType boosterType, out string statusMessage)
        {
            EnsureInitialized();
            IEconomyService economy = overrideEconomy ?? CloudRuntimeCoordinator.Current?.Economy;
            if (economy == null && LevelSessionBridge.Progress is ILocalSaveService save)
            {
                economy = new EconomyService(save);
            }

            if (economy == null)
            {
                statusMessage = "Economy service unavailable.";
                return false;
            }

            int cost = economy.GetBoosterPrice(boosterType);
            if (!economy.TryBuyBoosterRefill(boosterType, out _))
            {
                statusMessage = $"Need {cost} coins (current: {economy.Coins}).";
                return false;
            }

            statusMessage = $"Purchased +1 {boosterType} for {cost} coins!";
            CloudRuntimeCoordinator.Current?.TriggerBackgroundSync();
            NotifyStateChanged();
            return true;
        }

        public DailyRewardClaimResult ClaimDailyReward()
        {
            EnsureInitialized();
            DailyRewardClaimResult result = DailyRewards.ClaimToday();
            if (result.Claimed)
            {
                CloudRuntimeCoordinator.Current?.TriggerBackgroundSync();
            }

            NotifyStateChanged();
            return result;
        }

        public async Task<AdShowResult> ShowRewardedAdAsync(RewardedAdPlacement placement)
        {
            EnsureInitialized();
            AdShowResult result = await Ads.ShowRewardedAdAsync(placement);
            if (result.RewardEarned)
            {
                CloudRuntimeCoordinator.Current?.TriggerBackgroundSync();
            }

            NotifyStateChanged();
            return result;
        }

        public async Task<AdShowResult> TryShowInterstitialAfterLevelAsync(int completedLevelNumber)
        {
            EnsureInitialized();
            AdShowResult result = await Ads.TryShowInterstitialAfterLevelAsync(completedLevelNumber);
            NotifyStateChanged();
            return result;
        }

        public async Task<StorePurchaseOutcome> PurchaseProductAsync(string productId)
        {
            EnsureInitialized();
            StorePurchaseOutcome outcome = await Store.PurchaseProductAsync(productId);
            Ads?.RefreshBannerForScreen(true);
            NotifyStateChanged();
            return outcome;
        }

        public async Task<StorePurchaseOutcome> RestorePurchasesAsync()
        {
            EnsureInitialized();
            StorePurchaseOutcome outcome = await Store.RestorePurchasesAsync();
            Ads?.RefreshBannerForScreen(true);
            NotifyStateChanged();
            return outcome;
        }

        public void SetPrivacyConsent(bool consentGranted)
        {
            EnsureInitialized();
            Ads?.SetPrivacyConsent(consentGranted);
            NotifyStateChanged();
        }

        private void HandleCloudStateChanged()
        {
            Ads?.RefreshBannerForScreen(true);
            NotifyStateChanged();
        }

        private void NotifyStateChanged()
        {
            StateChanged?.Invoke();
        }
    }
}
