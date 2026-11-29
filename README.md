# Tile Explorer -- 3ple Match

A portrait-oriented 3D triple-tile matching mobile puzzle game for Android and iOS, built with Unity 6.3 LTS (URP), C#, Supabase, AdMob, and cross-platform IAP.

## Project Baseline

- **Specification:** [TILE_EXPLORER_MASTER_SPEC.md](./TILE_EXPLORER_MASTER_SPEC.md)
- **Unity Version:** `6000.3.29f1` (Unity 6.3 LTS) with Universal Render Pipeline (URP)
- **Target Platforms:** Android (IL2CPP ARM64, Min API 25) & iOS (IL2CPP ARM64, iOS 15.0+, Xcode build on macOS required later)
- **Orientation:** Portrait only
- **Input & UI:** Unity Input System + uGUI / TextMeshPro + SafeArea fitter
- **Monetization:** Google AdMob test-ad policy & interfaces (`TileExplorer.Monetization`), store catalog (`StoreCatalog.asset`), and server-verified purchase/entitlement RPCs + Edge Functions (`verify-purchase`, `entitlements`)
- **Backend:** Supabase (PostgreSQL, Auth, RLS, Edge Functions — project `TileExplorer` / `nhyxxhqylcixbiewwxte`)

## Repository Structure

```text
TileExplorer/
  TILE_EXPLORER_MASTER_SPEC.md   # Product, technical & milestone specification
  README.md                      # Repository overview and setup notes
  CHANGELOG.md                   # Milestone and release history
  .gitignore                     # Repo-wide ignores (secrets, builds, Unity caches)
  UnityProject/                  # Unity 6.3 LTS URP client project
    Assets/
      Art/                       # Models (BeveledTileBody/Accent), Materials, Tile Icon PNGs, UI Card
      Audio/                     # Music and SFX (.wav cues + AudioCueCatalog.asset)
      Data/                      # Config/ (AppConfig, SupabaseConfig), Economy/, Monetization/ (AdMobConfig, StoreCatalog), TileDefinitions/, Levels/
      Prefabs/Tiles/             # Tile_Prototype.prefab & Tile_Gameplay.prefab
      Scenes/                    # Bootstrap.unity, MainMenu.unity, LevelMap.unity, Gameplay.unity, TileTest.unity
      Scripts/                   # Modular asmdef systems (Core, Audio, Board, Tray, Matching, Boosters, Levels, Persistence, Economy, Analytics, Backend, Monetization, Gameplay, Tiles, UI, Utilities, Editor)
      Settings/                  # URP Mobile & PC assets
      Tests/                     # EditMode & PlayMode automated tests
  Supabase/                      # Migrations, Edge Functions, config.toml, verification SQL, and deploy docs
  Documentation/                 # Design and operational guides (`MONETIZATION.md`)
  Documentation/                 # Design, schema, monetization, and QA docs (as created)
```

## Verified Milestones

- **Milestone 1 (Foundation):** URP Unity 6.3 LTS setup, portrait/mobile defaults, Git setup, `Bootstrap.unity`, `Tile_Prototype.prefab`, `TileTest.unity`.
- **Milestone 2 (Core Gameplay):** Pure C# `BoardModel`, `TileAccessibilityService`, 7-slot `TrayModel`, `MatchResolver`, `BoosterService` (`Hint`, `Undo`, `Shuffle`, `Hammer`), `InputLockService`, `GameSessionController`, `ComponentPool<TileView>`, `TileCatalogSO`, `TrayView`, `GameplayHudView`, `PortraitCameraFitter`, and playable `Gameplay.unity` sandbox.
- **Milestone 3 (Levels & Presentation):** `TileExplorer.Levels` + `TileExplorer.Audio`, 30 curated DFS-validated levels (`Beginner 1-10`, `Explorer 11-20`, `Adventurer 21-30`), `LocalLevelProgressService`, 8 procedural SFX clips, `MainMenu.unity`, 30-node `LevelMap.unity`, upgraded `Gameplay.unity` with Pause/Settings/Win/Loss overlays, and Android APK (`UnityProject/Builds/Android/TileExplorer.apk`).
- **Milestone 4 (Persistence, Auth & Supabase Backend):** Provisioned dedicated Supabase project `nhyxxhqylcixbiewwxte` (`ap-south-1`), applied 2 Postgres migrations (11 RLS-enabled tables, 5 atomic `service_role`-only server RPCs, 30 published `game_levels`), verified live Postgres RLS/economy checks, added 5 Deno Edge Functions in `Supabase/functions/`, implemented `TileExplorer.Persistence` (v1->v2 migration, offline queue, monotonic merge), `TileExplorer.Economy`, `TileExplorer.Analytics`, `TileExplorer.Backend` (`UnityWebRequest` REST/Auth/Edge-Function client, `CloudRuntimeCoordinator`), `ProfileModalView` in `MainMenu.unity`, and enabled `android.permission.INTERNET`.
- **Milestone 5 (Monetization, AdMob Abstractions, Store & Daily Rewards):** Applied Postgres migration `202611290003_monetization_rpcs.sql` (`rewarded_ad_coins`/`rewarded_ad_hint` daily caps, `server_verify_store_purchase`, `server_update_purchase_status`, `server_get_monetization_state`) + verified live DB checks (`ALL_RLS_AND_MONETIZATION_CHECKS_PASSED`), added Edge Functions `verify-purchase` and `entitlements`, implemented `TileExplorer.Monetization` (`AdMobConfigSO` with Google official test unit IDs, `AdFrequencyPolicy`, `AdManager`, `StoreProductCatalogSO`, `StorePurchaseService`, `DailyRewardsService`, `MonetizationCoordinator`), upgraded `VersionedSaveData` (`schemaVersion = 3`), added `ShopModalView`, `DailyRewardsModalView`, `TestAdOverlayView`, privacy/consent UI in `SettingsModalView`, and rewarded Continue / +50 Bonus Coins on `Gameplay.unity` + documented release integration in `Documentation/MONETIZATION.md`.
- **Milestone 6 (Full-App Visual & UI Overhaul):** Upgraded the 8 monochrome silhouette tiles to **18 full-color illustrated cartoon object tiles** (`Icon_00_Frog`..`Icon_17_Compass`) rendered on cream porcelain marble beveled 3D tiles (`Tex_MarbleTileFace.png`) with soft drop shadows (`Tex_TileDropShadow.png`), rotated tile sets across all 30 DFS-solvable curated levels, added dynamic per-chapter illustrated backdrops (`GameplayBackdropController`) behind the 3D board + pooled triple-match sparkle VFX (`MatchVfxService`), restyled the 7-slot Tray dock, top pill header, circular booster orbs (`Hint`, `Undo`, `Shuffle`, `Hammer`), upgraded `LevelMap.unity` with a scenic travel vista and **9 unlockable Destination Postcards** across 3 chapters alongside the 30 interactive `LevelNodeView` nodes, added the `UI_TileExplorerLogo` crest, 3D showcase hero over `Bg_Home_TravelHero` on `MainMenu.unity`, and cohesive glossy 9-slice frames/icons (`MilestoneSixUiSpriteGenerator`, `MilestoneSixVisualOverhaulSetup`, `MilestoneSixVisualCapture`).
- **Automated Tests:** EditMode (38/38 passed) & PlayMode (9/9 passed), plus rolled-back Postgres RLS & monetization SQL (`ALL_RLS_AND_MONETIZATION_CHECKS_PASSED`).
- **Android APK Build:** `UnityProject/Builds/Android/TileExplorer.apk` (IL2CPP ARM64 build with `INTERNET` & `VIBRATE` permissions).
- **Manual Supabase / Store Remaining Steps:** Enable Guest Anonymous Sign-Ins & Manual Linking in Supabase Auth settings, deploy Edge Functions via `supabase functions deploy` (see `Supabase/README.md`), configure Google Play / App Store receipt secrets on Supabase, and import Google Mobile Ads Unity Plugin + Unity IAP prior to store submission (see `Documentation/MONETIZATION.md`).
