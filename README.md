# Tile Explorer -- 3ple Match

A portrait-oriented 3D triple-tile matching mobile puzzle game for Android and iOS, built with Unity 6.3 LTS (URP), C#, Supabase, AdMob, and cross-platform IAP.

## Project Baseline

- **Specification:** [TILE_EXPLORER_MASTER_SPEC.md](./TILE_EXPLORER_MASTER_SPEC.md)
- **Unity Version:** `6000.3.29f1` (Unity 6.3 LTS) with Universal Render Pipeline (URP)
- **Target Platforms:** Android (IL2CPP ARM64, Min API 25) & iOS (IL2CPP ARM64, iOS 15.0+, Xcode build on macOS required later)
- **Orientation:** Portrait only
- **Input & UI:** Unity Input System + uGUI / TextMeshPro + SafeArea fitter
- **Backend:** Supabase (PostgreSQL, Auth, RLS, Edge Functions — Milestone 7+)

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
      Data/                      # Config/AppConfig.asset, TileDefinitions/, Levels/ (Level_01..30 + LevelCatalog.asset)
      Prefabs/Tiles/             # Tile_Prototype.prefab & Tile_Gameplay.prefab
      Scenes/                    # Bootstrap.unity, MainMenu.unity, LevelMap.unity, Gameplay.unity, TileTest.unity
      Scripts/                   # Modular asmdef-separated C# systems (Core, Audio, Board, Tray, Matching, Boosters, Levels, Gameplay, Tiles, UI, Utilities, Editor)
      Settings/                  # URP Mobile & PC assets
      Tests/                     # EditMode & PlayMode automated tests
  Supabase/                      # Database migrations & Edge Functions (Milestone 7+)
  Documentation/                 # Design, schema, monetization, and QA docs (as created)
```

## Verified Milestones

- **Milestone 1 (Foundation):** URP Unity 6.3 LTS setup, portrait/mobile defaults, Git setup, `Bootstrap.unity`, `Tile_Prototype.prefab`, `TileTest.unity`.
- **Milestone 2 (Core Gameplay):** Pure C# `BoardModel`, `TileAccessibilityService`, 7-slot `TrayModel`, `MatchResolver`, `BoosterService` (`Hint`, `Undo`, `Shuffle`, `Hammer`), `InputLockService`, `GameSessionController`, `ComponentPool<TileView>`, `TileCatalogSO`, `TrayView`, `GameplayHudView`, `PortraitCameraFitter`, and playable `Gameplay.unity` sandbox.
- **Milestone 3 (Levels & Presentation):** `TileExplorer.Levels` + `TileExplorer.Audio`, 30 curated DFS-validated levels (`Beginner 1-10`, `Explorer 11-20`, `Adventurer 21-30`), `LocalLevelProgressService`, 8 procedural SFX clips, `MainMenu.unity`, 30-node `LevelMap.unity`, upgraded `Gameplay.unity` with Pause/Settings/Win/Loss overlays, and Android APK (`UnityProject/Builds/Android/TileExplorer.apk`).
- **Automated Tests:** EditMode (20/20 passed, including 30-level DFS solvability & negative deadlock tests) & PlayMode (5/5 passed).
- **Android APK Build:** `UnityProject/Builds/Android/TileExplorer.apk` (IL2CPP ARM64 Development build).
