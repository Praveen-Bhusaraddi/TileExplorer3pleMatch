# Changelog

All notable milestone progress for **Tile Explorer -- 3ple Match** will be documented in this file.

## [0.6.0] - Milestone 6 / Visual Overhaul (Completed)

- Replaced the 8 monochrome silhouette tile sprites with **18 full-color illustrated cartoon object tiles** (`Icon_00_Frog`..`Icon_17_Compass`) mounted on cream porcelain marble beveled 3D tiles (`Tex_MarbleTileFace.png`) with soft board drop shadows (`Tex_TileDropShadow.png`) and covered-layer dimming in `TileView`.
- Expanded `CuratedLevelPackBuilder` to `TileCatalogTypeCount = 18`, rotating per-level palettes across Levels `1–30` while preserving deterministic DFS solvability.
- Added 5 high-resolution illustrated scenic backdrops (`Bg_Home_TravelHero`, `Bg_Chapter1_Meadow`, `Bg_Chapter2_Patagonia`, `Bg_Chapter3_RoyalAlpine`, `Bg_WorldMap_Vista`), 9 destination landmark postcards (`Postcard_01_LavenderFields`..`Postcard_09_RoyalTerrace`), and the `UI_TileExplorerLogo` crest emblem.
- Added `MilestoneSixUiSpriteGenerator` generating glossy 9-slice pills, circular orbs, modal frames, victory/pause ribbons, vector HUD icons (`Hint`, `Undo`, `Restart`, `Shuffle`, `Hammer`, `Gear`, `ShopCart`, `Back`, `Lock`, `Gift`, `Profile`), star-embossed Gold Coin icon, and 5-point Gold/Dim Star icons.
- Upgraded `Gameplay.unity`, `MainMenu.unity`, `LevelMap.unity`, and all overlays (`Pause`, `Outcome`, `Shop`, `DailyRewards`, `Profile`, `Settings`, `TestAdOverlayPresenter`) via `MilestoneSixVisualOverhaulSetup`, adding dynamic chapter backdrop switching (`GameplayBackdropController`), pooled triple-match sparkle bursts (`MatchVfxService`), and collectible postcard slots across 3 chapters (`LevelMapController`, `LevelNodeView`).
- Added `MilestoneSixVisualTests` and `MilestoneSixVisualCapture` for automated visual & asset integrity checks plus `1080x1920` rendered verification.
- Verified with EditMode (38/38 passed), PlayMode (9/9 passed), visual preview inspection across scenes, and Android IL2CPP ARM64 APK build (`Builds/Android/TileExplorer.apk`).

## [0.5.0] - Milestone 5 (Completed)

- Applied live Postgres migration `202611290003_monetization_rpcs.sql` adding daily server caps for `rewarded_ad_coins` and `rewarded_ad_hint`, `server_verify_store_purchase` (global `store_transaction_id` deduplication), `server_update_purchase_status` (refund/revocation entitlement removal), and `server_get_monetization_state` (auto-expiry of timed subscriptions).
- Expanded and re-verified `Supabase/tests/rls_and_security_verification.sql` live (`ALL_RLS_AND_MONETIZATION_CHECKS_PASSED`) with zero Supabase security advisor lints.
- Updated Edge Function `grant-game-reward` and created `verify-purchase` and `entitlements` (refusing unverified live purchases cleanly without store verification credentials unless explicit sandbox test receipts are enabled).
- Implemented `TileExplorer.Monetization`: `AdMobConfigSO` locked to official Google Mobile Ads test IDs, `AdFrequencyPolicy` (no forced ads before Level 2, 3-level cap, post-rewarded cooldown, automatic suppression under `ad_free_lifetime` or active `Tile Explorer Plus`), `AdManager`, `StoreProductCatalogSO` (8 Section 8 SKUs), `StorePurchaseService` + `SandboxStoreClientAdapter`, `DailyRewardsService` (7-day calendar), and `MonetizationCoordinator`.
- Upgraded persistence schema (`VersionedSaveData` v3 with v1/v2 seamless migration), added `EconomyService.TryBuyBoosterRefill`, synced `/functions/v1/entitlements` in `CloudSyncService`, added `SupabaseMonetizationGateway`, and added monetization analytics events (`IAnalyticsService`).
- Added `GameSessionController.TryApplyRewardedContinue` (`Extra Chance` clearing a trio cleanly without corrupting board `% 3` parity), `ShopModalView`, `DailyRewardsModalView`, `TestAdOverlayView`, privacy/consent toggle in `SettingsModalView`, and optional rewarded bonus/continue controls in `Gameplay.unity`.
- Documented Google Mobile Ads / Play Billing / App Store verification integration steps in `Documentation/MONETIZATION.md`.
- Verified with EditMode (34/34 passed), PlayMode (9/9 passed), and Android IL2CPP ARM64 APK build (`Builds/Android/TileExplorer.apk`).

## [0.4.0] - Milestone 4 (Completed)

- Provisioned dedicated Supabase project `TileExplorer` (`nhyxxhqylcixbiewwxte`, region `ap-south-1`) and documented setup & Edge Function CLI deployment in `Supabase/README.md`.
- Applied Postgres migrations (`202611290001_initial_schema.sql`, `202611290002_server_rpcs_and_levels.sql`) establishing 11 RLS-protected tables (`(select auth.uid()) = user_id`), least-privilege client grants, 5 atomic idempotent `service_role`-only RPCs (`server_submit_level_result`, `server_spend_coins`, `server_grant_game_reward`, `server_claim_daily_reward`, `server_sync_progress`), `on_auth_user_created` starter balance trigger, and 30 published `game_levels` rows.
- Verified Postgres security via Supabase Security Advisor (zero lints) and `Supabase/tests/rls_and_security_verification.sql` (`ALL_RLS_AND_ECONOMY_CHECKS_PASSED`).
- Created 5 Deno Edge Functions (`submit-level-result`, `spend-coins`, `grant-game-reward`, `claim-daily-reward`, `sync-progress`) plus shared `_shared/edgeAuth.ts` under `Supabase/functions/` (queued for CLI deployment).
- Implemented versioned local-first persistence (`TileExplorer.Persistence`: `VersionedSaveData` v2, `SaveMigrationService` v1->v2, `LocalSaveService` with queued offline operations and monotonic `ReconcileFromCloud`), `TileExplorer.Economy` (`EconomyConfigSO`, `EconomyService`), and `TileExplorer.Analytics` (`AnalyticsBufferService`, hooked into `GameplaySceneController`).
- Implemented lightweight IL2CPP-safe `TileExplorer.Backend` over `UnityWebRequest` (`SupabaseConfigSO` rejecting secret/service_role keys, `IHttpTransport` / `UnityWebRequestTransport`, `SupabaseBackendClient`, `SupabaseAuthService`, `CloudSyncService`, `CloudRuntimeCoordinator`).
- Added `ProfileModalView` overlay and `ProfileSyncButton` in `MainMenu.unity`, `Assets/Data/Config/SupabaseConfig.asset`, `Assets/Data/Economy/EconomyConfig.asset`, and enabled `PlayerSettings.Android.forceInternetPermission`.
- Verified with EditMode (26/26 passed), PlayMode (7/7 passed), and Android IL2CPP ARM64 APK build (`Builds/Android/TileExplorer.apk`, verified `android.permission.INTERNET` and `libil2cpp.so`).

## [0.3.0] - Milestone 3 (Completed)

- Built `TileExplorer.Levels` assembly: `DifficultyStage` (`Beginner 1-10`, `Explorer 11-20`, `Adventurer 21-30`), `LevelDefinitionSO`, `LevelCatalogSO`, `CuratedLevelPackBuilder`, deterministic DFS forward solvability `LevelValidator`, `ILevelProgressService` / `LocalLevelProgressService`, and `LevelSessionBridge`.
- Generated and validated all 30 curated levels (`Assets/Data/Levels/Level_01.asset`..`Level_30.asset` + `LevelCatalog.asset`) ranging from 12-tile flat onboarding boards up to 45-tile 4-layer Adventurer boards.
- Built `TileExplorer.Audio` (`AudioCueCatalogSO`, `SoundService`, `MobileHapticsService`) and procedural WAV SFX generator producing 8 clips in `Assets/Audio/SFX/`.
- Built `MainMenu.unity` (`MainMenuController`, `SettingsModalView`, 3D rotating showcase tiles) and scrollable 3-chapter 30-node `LevelMap.unity` (`LevelMapController`, `LevelNodeView`).
- Upgraded `Gameplay.unity`, `GameplayHudView`, and `GameplaySceneController` with level loading, Pause overlay (Audio/Haptics toggles, Resume, Restart, Map), Win overlay (1-3 Star rating, coin rewards, Next Level, Replay, Map), Loss overlay, and synchronized SFX/haptics.
- Updated `AppConfig.asset` to boot into `MainMenu` and updated Build Settings order (`Bootstrap`, `MainMenu`, `LevelMap`, `Gameplay`, `TileTest`).
- Verified with EditMode (20/20 passed), PlayMode (5/5 passed), live visual captures across all 3 screens, and Android IL2CPP ARM64 APK build (`Builds/Android/TileExplorer.apk`).

## [0.2.0] - Milestone 2 (Completed)

- Built pure C# core puzzle engine separated into modular assembly definitions (`TileExplorer.Board`, `TileExplorer.Tray`, `TileExplorer.Matching`, `TileExplorer.Boosters`, `TileExplorer.Gameplay`, `TileExplorer.UI`).
- Implemented half-grid coordinate `BoardModel` and top-overlap `TileAccessibilityService`.
- Implemented strictly bounded 7-slot `TrayModel` with same-type grouping and exact 3-instance `MatchResolver`.
- Implemented `BoosterService` supporting `Hint`, `Undo`, `Shuffle` (with `IRandomProvider`), and `Hammer` (trio-preserving smash) plus `InputLockService` and single-transition `MatchOutcome` (`Won` / `Lost`).
- Added reusable `ComponentPool<T>` and `PortraitCameraFitter` for adaptive portrait aspect ratios (`9:16`–`9:21` and tablets).
- Generated 8 anti-aliased tile icon sprites, `TileDefinitionSO` / `TileCatalogSO`, `Tile_Gameplay.prefab`, `TrayView`, `GameplayHudView`, and playable 27-tile 3-layer pyramid `Gameplay.unity` sandbox (`AppConfig` updated to boot into `Gameplay`).
- Added deterministic `CoreGameplayEngineTests`, automated DFS `MilestoneTwoSetupAndSolverTests`, and `MilestoneTwoPlayModeTests`.

## [0.1.0] - Milestone 1 (Completed)

- Inspected local Windows development environment, disk space, Android SDK/NDK/JDK, Git, and hardware specs.
- Configured Unity CLI (`1.1.0`) and Unity `6000.3.29f1` (Unity 6.3 LTS) with Android Build Support, OpenJDK 17, Android NDK r27c, and Android SDK on `D:\Big Docs`.
- Initialized Git repository (`main`) with root and Unity `.gitignore` rules.
- Created URP Unity project at `UnityProject/` (`com.tileexplorer.triplematch`), configured portrait-only orientation, mobile URP settings (`Mobile_RPAsset`), Unity Input System, and TextMeshPro resources.
- Implemented `AppConfig`, `AppRuntimeDefaults`, `GameStateController`, `GameBootstrap`, `SafeAreaFitter`, `TileVisualPrototype`, `PrototypeTileTapInput`, and `MilestoneOneMeshGenerator`.
- Verified with EditMode, PlayMode, and Android IL2CPP ARM64 APK build.
