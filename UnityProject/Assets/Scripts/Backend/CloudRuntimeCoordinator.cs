using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TileExplorer.Analytics;
using TileExplorer.Core;
using TileExplorer.Economy;
using TileExplorer.Levels;
using TileExplorer.Persistence;
using UnityEngine;

namespace TileExplorer.Backend
{
    /// <summary>
    /// Long-lived runtime coordinator binding LocalSaveService, EconomyService, AnalyticsBufferService,
    /// SupabaseAuthService, and CloudSyncService across all game scenes.
    /// Guarantees offline-first playability even before sign-in or when cloud is unreachable.
    /// </summary>
    public sealed class CloudRuntimeCoordinator : MonoBehaviour
    {
        public static CloudRuntimeCoordinator Current { get; private set; }

        [Header("Configuration Assets")]
        [SerializeField] private SupabaseConfigSO supabaseConfig;
        [SerializeField] private EconomyConfigSO economyConfig;

        private IHttpTransport customTransport;
        private bool initialized;
        private bool gameStartTracked;

        public SupabaseConfigSO SupabaseConfig => supabaseConfig;
        public EconomyConfigSO EconomyConfig => economyConfig;
        public ILocalSaveService SaveService { get; private set; }
        public IEconomyService Economy { get; private set; }
        public AnalyticsBufferService AnalyticsBuffer { get; private set; }
        public ISupabaseAuthService AuthService { get; private set; }
        public ICloudSyncService SyncService { get; private set; }
        public IMonetizationBackendGateway MonetizationGateway { get; private set; }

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
            if (Current == this)
            {
                Current = null;
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (!pauseStatus && initialized)
            {
                TriggerBackgroundSync();
            }
        }

        public void EnsureInitialized()
        {
            if (initialized)
            {
                return;
            }

            if (SaveService == null)
            {
                if (LevelSessionBridge.HasProgressInstance && LevelSessionBridge.Progress is ILocalSaveService existingSave)
                {
                    SaveService = existingSave;
                }
                else
                {
                    SaveService = new LocalSaveService();
                    // Preserve any explicit non-ILocalSaveService test double injected before scene load
                    if (!LevelSessionBridge.HasProgressInstance)
                    {
                        LevelSessionBridge.Progress = SaveService;
                    }
                }
            }

            AnalyticsBuffer ??= new AnalyticsBufferService();
            if (RuntimeServices.Analytics == null || RuntimeServices.Analytics is NullAnalyticsService)
            {
                RuntimeServices.Analytics = AnalyticsBuffer;
            }

            Economy ??= new EconomyService(SaveService, economyConfig);
            AuthService ??= new SupabaseAuthService(supabaseConfig, SaveService, customTransport);
            SyncService ??= new CloudSyncService(supabaseConfig, AuthService, SaveService, AnalyticsBuffer, customTransport);
            MonetizationGateway ??= new SupabaseMonetizationGateway(supabaseConfig, AuthService, SaveService, customTransport);

            initialized = true;

            if (!gameStartTracked)
            {
                gameStartTracked = true;
                RuntimeServices.Analytics.TrackEvent(AnalyticsEventNames.GameStart, new Dictionary<string, string>
                {
                    { "platform", Application.platform.ToString() },
                    { "highest_unlocked", SaveService.HighestUnlockedLevel.ToString() }
                });
            }
        }

        public void ConfigureForTesting(
            SupabaseConfigSO overrideConfig,
            EconomyConfigSO overrideEconomy,
            ILocalSaveService overrideSave,
            IHttpTransport overrideTransport,
            AnalyticsBufferService overrideAnalytics = null)
        {
            supabaseConfig = overrideConfig;
            economyConfig = overrideEconomy;
            SaveService = overrideSave;
            customTransport = overrideTransport;
            AnalyticsBuffer = overrideAnalytics ?? new AnalyticsBufferService();
            Economy = null;
            AuthService = null;
            SyncService = null;
            MonetizationGateway = null;
            initialized = false;

            if (overrideSave != null)
            {
                LevelSessionBridge.Progress = overrideSave;
            }

            RuntimeServices.Analytics = AnalyticsBuffer;
            EnsureInitialized();
        }

        public void ConfigureAssetsEditorOnly(SupabaseConfigSO supabase, EconomyConfigSO economy)
        {
            supabaseConfig = supabase;
            economyConfig = economy;
        }

        public async void TriggerBackgroundSync()
        {
            EnsureInitialized();
            if (SyncService == null || AuthService == null || !AuthService.IsSignedIn)
            {
                return;
            }

            try
            {
                await SyncService.SyncAllAsync();
                NotifyStateChanged();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CloudRuntimeCoordinator] Background sync skipped: {ex.Message}");
            }
        }

        public async Task<CloudSyncResult> SyncNowAsync()
        {
            EnsureInitialized();
            CloudSyncResult result = await SyncService.SyncAllAsync();
            NotifyStateChanged();
            return result;
        }

        public async Task<AuthResult> SignInAnonymouslyAsync()
        {
            EnsureInitialized();
            AuthResult auth = await AuthService.SignInAnonymouslyAsync();
            if (auth.Success)
            {
                await SyncService.SyncAllAsync();
            }

            NotifyStateChanged();
            return auth;
        }

        public async Task<AuthResult> SignUpWithEmailAsync(string email, string password)
        {
            EnsureInitialized();
            AuthResult auth = await AuthService.SignUpWithEmailAsync(email, password);
            if (auth.Success && !auth.RequiresEmailConfirmation)
            {
                await SyncService.SyncAllAsync();
            }

            NotifyStateChanged();
            return auth;
        }

        public async Task<AuthResult> SignInWithEmailAsync(string email, string password)
        {
            EnsureInitialized();
            AuthResult auth = await AuthService.SignInWithEmailAsync(email, password);
            if (auth.Success)
            {
                await SyncService.SyncAllAsync();
            }

            NotifyStateChanged();
            return auth;
        }

        public async Task<AuthResult> LinkEmailToGuestAsync(string email, string password)
        {
            EnsureInitialized();
            AuthResult auth = await AuthService.LinkEmailToGuestAsync(email, password);
            if (auth.Success)
            {
                await SyncService.SyncAllAsync();
            }

            NotifyStateChanged();
            return auth;
        }

        public async Task<bool> SaveDisplayNameAsync(string newDisplayName)
        {
            EnsureInitialized();
            bool remoteUpdated = await SyncService.UpdateDisplayNameAsync(newDisplayName);
            NotifyStateChanged();
            return remoteUpdated;
        }

        public async Task<AuthResult> DeleteAccountAsync()
        {
            EnsureInitialized();
            AuthResult result = await AuthService.DeleteAccountAsync();
            NotifyStateChanged();
            return result;
        }

        public async Task SignOutAsync()
        {
            EnsureInitialized();
            await AuthService.SignOutAsync();
            NotifyStateChanged();
        }

        private void NotifyStateChanged()
        {
            StateChanged?.Invoke();
        }
    }
}
