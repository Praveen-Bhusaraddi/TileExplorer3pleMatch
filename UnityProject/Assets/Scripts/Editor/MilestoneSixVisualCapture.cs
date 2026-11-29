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

            RenderCurrentScene("preview_01_mainmenu.png");

            ShopModalView shop = Object.FindFirstObjectByType<ShopModalView>(FindObjectsInactive.Include);
            if (shop != null)
            {
                shop.Show();
                RenderCurrentScene("preview_04_shop.png");
                shop.Hide();
            }
        }

        private static void CaptureLevelMap()
        {
            EditorSceneManager.OpenScene(MilestoneThreeProjectSetup.LevelMapScenePath, OpenSceneMode.Single);
            LevelMapController map = Object.FindFirstObjectByType<LevelMapController>();
            map?.RefreshMap();

            RenderCurrentScene("preview_02_levelmap.png");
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
            Transform boardOrigin = GameObject.Find("BoardOrigin")?.transform;

            var spawned = new List<GameObject>();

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
                var board = new BoardModel(placements);
                var session = new GameSessionController(board);
                Vector3 origin = boardOrigin != null ? boardOrigin.position : Vector3.zero;

                foreach (BoardTileState state in board.AllTiles)
                {
                    if (!state.IsOnBoard) continue;
                    GameObject go = Object.Instantiate(tilePrefab, boardOrigin);
                    TileView tv = go.GetComponent<TileView>();
                    tv.Bind(state.InstanceId, tileCatalog.GetOrDefault(state.TypeId.Value));
                    tv.SetBoardState(session.IsTileAccessible(state.InstanceId));
                    go.transform.position = BoardCoordinateMapper.ToWorldPosition(state, origin);
                    go.transform.rotation = Quaternion.identity;
                    spawned.Add(go);
                }

                // Populate 3 sample tiles in the tray to verify tray alignment & sizing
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
                        tGo.transform.position = tray.GetSlotWorldPosition(s);
                        tGo.transform.rotation = tray.transform.rotation;
                        tGo.transform.localScale = tray.TrayTileScale;
                        spawned.Add(tGo);
                    }
                }

                hud?.SetHeader($"Level {levelDef.LevelNumber}  •  {levelDef.DisplayName}", board.RemainingCount, 3);
                hud?.UpdateCoins(LevelSessionBridge.Progress.Coins);
            }

            SpawnLevel(1);
            RenderCurrentScene("preview_03_gameplay_ch1.png");

            SpawnLevel(12);
            RenderCurrentScene("preview_05_gameplay_ch2.png");

            if (hud != null)
            {
                hud.ShowOutcome(victory: true, moveCount: 11, starsEarned: 3, coinReward: 25, hasNextLevel: true, canContinueWithAd: false, bonusCoinsAdAvailable: true);
                RenderCurrentScene("preview_06_outcome_win.png");
                hud.HideOutcome();
            }

            foreach (GameObject g in spawned)
            {
                if (g != null) Object.DestroyImmediate(g);
            }
        }

        private static void RenderCurrentScene(string fileName)
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            PortraitCameraFitter fitter = cam.GetComponent<PortraitCameraFitter>();
            if (fitter != null)
            {
                // Apply portrait horizontal FOV math at 1080x1920 before offscreen RT render
                float aspect = 1080f / 1920f;
                var so = new SerializedObject(fitter);
                float worldW = so.FindProperty("targetWorldWidth").floatValue;
                float refDist = so.FindProperty("referenceDistance").floatValue;
                float vFov = 2f * Mathf.Atan((worldW / Mathf.Max(0.25f, aspect)) / (2f * refDist)) * Mathf.Rad2Deg;
                cam.fieldOfView = Mathf.Clamp(vFov, 24f, 68f);
            }

            // Force SafeAreaFitter layout for 1080x1920 portrait & convert Overlay Canvases temporarily so Camera.Render includes UI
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

            const int w = 1080;
            const int h = 1920;
            bool prevAsync = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture prevTarget = cam.targetTexture;

            cam.aspect = (float)w / h;
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();

            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();

            cam.targetTexture = prevTarget;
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
