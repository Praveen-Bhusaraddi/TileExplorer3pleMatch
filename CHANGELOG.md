# Changelog

All notable milestone progress for **Tile Explorer -- 3ple Match** will be documented in this file.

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
