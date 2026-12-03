using System.Collections.Generic;
using System.IO;
using TileExplorer.Board;
using TileExplorer.Gameplay;
using TileExplorer.Levels;
using TileExplorer.Tiles;
using TileExplorer.UI;
using TileExplorer.Utilities;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace TileExplorer.Editor
{
    /// <summary>
    /// Renders 1080x1920 portrait UI + 3D previews for MainMenu, Shop, LevelMap, Gameplay, and Outcome screens.
    /// </summary>
    public static class MilestoneSixVisualCapture
    {
        public const string OutputDir = @"D:\Big Docs\Unity\Temp\captures";

        public static void CaptureAllScreensCli()
        {
            Directory.CreateDirectory(OutputDir);

            var previewSave = new LocalLevelProgressService(() => string.Empty, _ => { });
            previewSave.CompleteLevel(1, 3, 8, 30, 30);
            previewSave.CompleteLevel(2, 2, 11, 30, 30);
            previewSave.CompleteLevel(3, 3, 10, 30, 30);
            previewSave.CompleteLevel(4, 1, 14, 30, 30);
            previewSave.CompleteLevel(5, 3, 9, 30, 30);
            LevelSessionBridge.Progress = previewSave;

            CaptureMainMenuAndShop();
            CaptureLevelMap();
            CaptureGameplayScreens();

            Debug.Log($"[MilestoneSixVisualCapture] Captured previews to {OutputDir}");
        }

        private static void CaptureMainMenuAndShop()
        {
            EditorSceneManager.OpenScene(MilestoneThreeProjectSetup.MainMenuScenePath, OpenSceneMode.Single);
            MainMenuController ctrl = Object.FindFirstObjectByType<MainMenuController>();
            ctrl?.RefreshSummary();

            TestAdOverlayView adOverlay = Object.FindFirstObjectByType<TestAdOverlayView>(FindObjectsInactive.Include);
            adOverlay?.ShowBanner("ca-app-pub-3940256099942544/6300978111");

            RenderCurrentScene("preview_01_mainmenu.png");
            RenderCurrentScene("preview_15_mainmenu_20_9.png", w: 1080, h: 2400);

            DailyRewardsModalView daily = Object.FindFirstObjectByType<DailyRewardsModalView>(FindObjectsInactive.Include);
            if (daily != null)
            {
                daily.Show();
                RenderCurrentScene("preview_14_daily_spinner.png");
                daily.Hide();
            }

            ShopModalView shop = Object.FindFirstObjectByType<ShopModalView>(FindObjectsInactive.Include);
            if (shop != null)
            {
                shop.Show();
                RenderCurrentScene("preview_04_shop.png");
                shop.Hide();
            }

            SettingsModalView settings = Object.FindFirstObjectByType<SettingsModalView>(FindObjectsInactive.Include);
            if (settings != null)
            {
                settings.Show();
                RenderCurrentScene("preview_07_settings.png");
                settings.Hide();
            }

            ProfileModalView profile = Object.FindFirstObjectByType<ProfileModalView>(FindObjectsInactive.Include);
            if (profile != null)
            {
                profile.Show();
                RenderCurrentScene("preview_16_profile.png");
                profile.Hide();
            }

            if (adOverlay != null)
            {
                _ = adOverlay.ShowRewardedAsync("ca-app-pub-3940256099942544/5224354917", "Watch a video for 50 FREE COINS");
                RenderCurrentScene("preview_08_freecoins_ad.png");
                adOverlay.SimulateCompleteActiveAdForTests();

                _ = adOverlay.ShowInterstitialAsync("ca-app-pub-3940256099942544/1033173712");
                RenderCurrentScene("preview_13_interstitial_ad.png");
                adOverlay.SimulateCompleteActiveAdForTests();
                adOverlay.HideBanner();
            }
        }

        private static void CaptureLevelMap()
        {
            EditorSceneManager.OpenScene(MilestoneThreeProjectSetup.LevelMapScenePath, OpenSceneMode.Single);
            LevelMapController map = Object.FindFirstObjectByType<LevelMapController>();
            map?.RefreshMap();
            TestAdOverlayView adOverlay = Object.FindFirstObjectByType<TestAdOverlayView>(FindObjectsInactive.Include);
            adOverlay?.ShowBanner("ca-app-pub-3940256099942544/6300978111");

            RenderCurrentScene("preview_02_levelmap.png");
            adOverlay?.HideBanner();
        }

        private static void CaptureGameplayScreens()
        {
            EditorSceneManager.OpenScene(MilestoneTwoSandboxSetup.GameplayScenePath, OpenSceneMode.Single);
            TileCatalogSO tileCatalog = AssetDatabase.LoadAssetAtPath<TileCatalogSO>(MilestoneTwoSandboxSetup.TileCatalogPath);
            LevelCatalogSO levelCatalog = AssetDatabase.LoadAssetAtPath<LevelCatalogSO>(MilestoneThreeProjectSetup.LevelCatalogPath);
            GameObject tilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MilestoneTwoSandboxSetup.GameplayTilePrefabPath);

            GameplayBackdropController backdrop = Object.FindFirstObjectByType<GameplayBackdropController>();
            GameplayHudView hud = Object.FindFirstObjectByType<GameplayHudView>();
            TrayView tray = Object.FindFirstObjectByType<TrayView>();
            TestAdOverlayView gameplayAd = Object.FindFirstObjectByType<TestAdOverlayView>(FindObjectsInactive.Include);
            gameplayAd?.ShowBanner("ca-app-pub-3940256099942544/6300978111");
            Transform boardOrigin = GameObject.Find("BoardOrigin")?.transform;

            var spawned = new List<GameObject>();
            Vector3 initialOriginPos = boardOrigin != null ? boardOrigin.localPosition : new Vector3(0f, 0f, -0.65f);
            Vector3 initialOriginScale = boardOrigin != null ? boardOrigin.localScale : Vector3.one;
            IReadOnlyList<TilePlacement> activePlacements = null;
            bool activeIsHard = false;

            void SpawnLevel(int levelNumber)
            {
                foreach (GameObject g in spawned)
                {
                    if (g != null) Object.DestroyImmediate(g);
                }
                spawned.Clear();

                backdrop?.ApplyChapterForLevel(levelNumber);
                LevelDefinitionSO levelDef = levelCatalog.GetOrDefault(levelNumber);
                var placements = levelDef.ToTilePlacements();
                activePlacements = placements;
                activeIsHard = CuratedLevelPackBuilder.IsHardLevel(levelDef.LevelNumber);
                var board = new BoardModel(placements);
                var session = new GameSessionController(board);

                if (boardOrigin != null)
                {
                    GameplaySceneController.FitBoardOriginToViewport(
                        boardOrigin,
                        initialOriginPos,
                        placements,
                        Camera.main,
                        activeIsHard);
                }

                foreach (BoardTileState state in board.AllTiles)
                {
                    if (!state.IsOnBoard) continue;
                    GameObject go = Object.Instantiate(tilePrefab, boardOrigin);
                    TileView tv = go.GetComponent<TileView>();
                    tv.Bind(state.InstanceId, tileCatalog.GetOrDefault(state.TypeId.Value));
                    tv.SetBoardState(session.IsTileAccessible(state.InstanceId));
                    go.transform.localPosition = BoardCoordinateMapper.ToWorldPosition(state, Vector3.zero);
                    go.transform.localRotation = Quaternion.identity;
                    spawned.Add(go);
                }

                // Populate 3 sample tiles in the tray synced to UI dock slots
                if (tray != null && tileCatalog != null)
                {
                    tray.ConfigureDefaultAnchorsIfMissing();
                    int[] sampleTypes = { 0, 2, 5 };
                    for (int s = 0; s < 3; s++)
                    {
                        GameObject tGo = Object.Instantiate(tilePrefab);
                        TileView tv = tGo.GetComponent<TileView>();
                        tv.Bind(1000 + s, tileCatalog.GetOrDefault(sampleTypes[s]));
                        tv.SetInTrayState();
                        tray.RegisterTileView(tv);
                        tGo.transform.position = tray.GetSlotWorldPosition(s);
                        tGo.transform.rotation = tray.transform.rotation;
                        tGo.transform.localScale = tray.TrayTileScale;
                        spawned.Add(tGo);
                    }
                }

                hud?.SetHeader($"Level {levelDef.LevelNumber}", board.RemainingCount, 3);
                hud?.SetHardLevelBannerVisible(activeIsHard);
                hud?.UpdateCoins(LevelSessionBridge.Progress.Coins);
            }

            System.Action refitForCaptureAspect = () =>
            {
                if (boardOrigin != null && activePlacements != null)
                {
                    GameplaySceneController.FitBoardOriginToViewport(
                        boardOrigin,
                        initialOriginPos,
                        activePlacements,
                        Camera.main,
                        activeIsHard);
                }
            };

            SpawnLevel(1);
            RenderCurrentScene("preview_03_gameplay_ch1.png", tray, preRenderHook: refitForCaptureAspect);

            SpawnLevel(12);
            RenderCurrentScene("preview_05_gameplay_ch2.png", tray, preRenderHook: refitForCaptureAspect);

            SpawnLevel(16);
            RenderCurrentScene("preview_10_gameplay_l16.png", tray, preRenderHook: refitForCaptureAspect);
            RenderCurrentScene("preview_11_gameplay_l16_20_9.png", tray, 1080, 2400, refitForCaptureAspect);

            SpawnLevel(17);
            RenderCurrentScene("preview_12_gameplay_l17_20_9.png", tray, 1080, 2400, refitForCaptureAspect);

            SpawnLevel(50);
            RenderCurrentScene("preview_09_gameplay_l50_hard.png", tray, preRenderHook: refitForCaptureAspect);

            if (boardOrigin != null)
            {
                boardOrigin.localPosition = initialOriginPos;
                boardOrigin.localScale = initialOriginScale;
            }

            if (hud != null)
            {
                hud.ShowOutcome(victory: true, moveCount: 11, starsEarned: 3, coinReward: 25, hasNextLevel: true, canContinueWithAd: false, bonusCoinsAdAvailable: true);
                RenderCurrentScene("preview_06_outcome_win.png", tray);
                hud.HideOutcome();
            }

            if (tray != null)
            {
                tray.ClearAll(null);
            }

            foreach (GameObject g in spawned)
            {
                if (g != null) Object.DestroyImmediate(g);
            }
        }

        private static void RenderCurrentScene(
            string fileName,
            TrayView trayToAlign = null,
            int w = 1080,
            int h = 1920,
            System.Action preRenderHook = null)
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            bool prevAsync = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture prevTarget = cam.targetTexture;
            float prevAspect = cam.aspect;

            cam.targetTexture = rt;
            cam.aspect = (float)w / h;

            PortraitCameraFitter fitter = cam.GetComponent<PortraitCameraFitter>();
            if (fitter != null)
            {
                // Apply portrait horizontal FOV math for target width/height before offscreen RT render
                float aspect = (float)w / h;
                var so = new SerializedObject(fitter);
                float worldW = so.FindProperty("targetWorldWidth").floatValue;
                float refDist = so.FindProperty("referenceDistance").floatValue;
                float vFov = 2f * Mathf.Atan((worldW / Mathf.Max(0.25f, aspect)) / (2f * refDist)) * Mathf.Rad2Deg;
                cam.fieldOfView = Mathf.Clamp(vFov, 38f, 72f);
            }

            // Convert Overlay Canvases temporarily so Camera.Render includes UI at the exact RT aspect
            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var restored = new List<(Canvas c, RenderMode mode, Camera worldCam, float planeDist)>();

            foreach (Canvas c in canvases)
            {
                if (c.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    restored.Add((c, c.renderMode, c.worldCamera, c.planeDistance));
                    c.renderMode = RenderMode.ScreenSpaceCamera;
                    c.worldCamera = cam;
                    c.planeDistance = 1.2f;
                }
            }

            Canvas.ForceUpdateCanvases();
            preRenderHook?.Invoke();

            if (trayToAlign != null)
            {
                trayToAlign.SyncSlotAnchorsToUi(cam);
                var syncList = new List<TileExplorer.Tray.TrayEntry>();
                int[] sampleTypes = { 0, 2, 5 };
                for (int s = 0; s < 3; s++)
                {
                    syncList.Add(new TileExplorer.Tray.TrayEntry(1000 + s, new TileTypeId(sampleTypes[s]), 0, 0, 0));
                }
                trayToAlign.SyncAllSlotPositions(syncList, 0f);
            }

            cam.Render();
            cam.Render();

            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();

            cam.targetTexture = prevTarget;
            cam.aspect = prevAspect;
            RenderTexture.active = prevActive;
            ShaderUtil.allowAsyncCompilation = prevAsync;
            Object.DestroyImmediate(rt);

            foreach (var entry in restored)
            {
                entry.c.renderMode = entry.mode;
                entry.c.worldCamera = entry.worldCam;
                entry.c.planeDistance = entry.planeDist;
            }

            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            File.WriteAllBytes(Path.Combine(OutputDir, fileName), png);
        }
    }
}
