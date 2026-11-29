using System;
using System.Collections.Generic;
using TileExplorer.Audio;
using TileExplorer.Board;
using TileExplorer.Gameplay;
using TileExplorer.Levels;
using TileExplorer.Tiles;
using TileExplorer.UI;
using TileExplorer.Utilities;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TileExplorer.Editor
{
    /// <summary>
    /// Creates Milestone 3 assets and scenes: 30 validated LevelDefinitionSO assets, LevelCatalogSO,
    /// 8 procedural SFX clips + AudioCueCatalogSO, MainMenu.unity, LevelMap.unity, upgraded Gameplay.unity HUD/overlays,
    /// AppConfig ("MainMenu"), and Build Settings.
    /// </summary>
    public static class MilestoneThreeProjectSetup
    {
        public const string LevelsFolderPath = "Assets/Data/Levels";
        public const string LevelCatalogPath = "Assets/Data/Levels/LevelCatalog.asset";
        public const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        public const string LevelMapScenePath = "Assets/Scenes/LevelMap.unity";

        [MenuItem("TileExplorer/Milestone 3/Setup Levels and Presentation")]
        public static void RunFromMenu()
        {
            ExecuteSetup();
        }

        public static void RunFromCli()
        {
            ExecuteSetup();
        }

        public static void ExecuteSetup()
        {
            MilestoneTwoSandboxSetup.ExecuteSetup();

            LevelCatalogSO levelCatalog = CreateAndValidate30Levels();
            AudioCueCatalogSO audioCatalog = MilestoneThreeAudioGenerator.EnsureAudioCatalog();

            CreateMainMenuScene();
            CreateLevelMapScene();
            UpgradeGameplayScene();

            MilestoneTwoSandboxSetup.UpdateAppConfigInitialScene("MainMenu");
            UpdateBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MilestoneThreeProjectSetup] Milestone 3 levels (30 validated), audio, and UI scenes completed cleanly.");
        }

        public static LevelCatalogSO CreateAndValidate30Levels()
        {
            MilestoneTwoSandboxSetup.EnsureFolder(LevelsFolderPath);
            List<CuratedLevelBlueprint> blueprints = CuratedLevelPackBuilder.BuildAll30Levels();
            var levelAssets = new List<LevelDefinitionSO>(blueprints.Count);

            for (int i = 0; i < blueprints.Count; i++)
            {
                CuratedLevelBlueprint bp = blueprints[i];
                var placements = new List<TilePlacement>(bp.Placements.Count);
                for (int p = 0; p < bp.Placements.Count; p++)
                {
                    LevelPlacementData d = bp.Placements[p];
                    placements.Add(new TilePlacement(p + 1, new TileTypeId(d.tileTypeId), d.layer, d.gridX, d.gridY));
                }

                LevelValidationResult validation = LevelValidator.Validate(placements);
                if (!validation.IsValid || !validation.IsSolvable)
                {
                    throw new InvalidOperationException(
                        $"Curated Level {bp.LevelNumber} ({bp.DisplayName}) failed validation: {validation.FailureReason}");
                }

                string assetPath = $"{LevelsFolderPath}/Level_{bp.LevelNumber:D2}.asset";
                LevelDefinitionSO asset = AssetDatabase.LoadAssetAtPath<LevelDefinitionSO>(assetPath);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<LevelDefinitionSO>();
                    AssetDatabase.CreateAsset(asset, assetPath);
                }

                asset.ConfigureEditorData(
                    bp.LevelNumber,
                    bp.LevelId,
                    bp.DisplayName,
                    bp.Stage,
                    bp.ThreeStarMoves,
                    bp.TwoStarMoves,
                    bp.CoinReward,
                    bp.Placements);

                EditorUtility.SetDirty(asset);
                levelAssets.Add(asset);
            }

            LevelCatalogSO catalog = AssetDatabase.LoadAssetAtPath<LevelCatalogSO>(LevelCatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<LevelCatalogSO>();
                AssetDatabase.CreateAsset(catalog, LevelCatalogPath);
            }

            catalog.SetLevels(levelAssets);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            LevelCatalogSO reloaded = AssetDatabase.LoadAssetAtPath<LevelCatalogSO>(LevelCatalogPath);
            if (reloaded == null || reloaded.TotalLevels != CuratedLevelPackBuilder.TotalLevelCount)
            {
                throw new InvalidOperationException("Failed to create/reload LevelCatalog.asset with 30 levels.");
            }

            return reloaded;
        }

        private static void CreateMainMenuScene()
        {
            MilestoneTwoSandboxSetup.EnsureFolder("Assets/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            LevelCatalogSO levelCatalog = AssetDatabase.LoadAssetAtPath<LevelCatalogSO>(LevelCatalogPath);
            AudioCueCatalogSO audioCatalog = AssetDatabase.LoadAssetAtPath<AudioCueCatalogSO>(MilestoneThreeAudioGenerator.AudioCatalogPath);
            TileCatalogSO tileCatalog = AssetDatabase.LoadAssetAtPath<TileCatalogSO>(MilestoneTwoSandboxSetup.TileCatalogPath);
            GameObject tilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MilestoneTwoSandboxSetup.GameplayTilePrefabPath);
            Sprite roundedCard = AssetDatabase.LoadAssetAtPath<Sprite>(MilestoneTwoSandboxSetup.RoundedCardSpritePath);
            TMP_FontAsset font = MilestoneTwoSandboxSetup.FindDefaultTmpFont();

            CreatePortraitMenuCamera(new Vector3(0f, 4.4f, -7.2f), new Vector3(0f, 0.25f, 0f), new Color(0.08f, 0.14f, 0.23f, 1f));
            CreateDirectionalLight();
            AttachSoundServiceObject(audioCatalog);
            CreateEventSystem();

            // 3 Decorative Showcase Tiles centered below the chapter header above the action dock
            var showcaseRoot = new GameObject("ShowcaseTiles");
            var showcaseTransforms = new Transform[3];
            int[] showcaseTypes = { 0, 2, 4 };
            Vector3[] showcasePositions =
            {
                new Vector3(-1.12f, -0.18f, -0.05f),
                new Vector3(0.00f, 0.08f, 0.22f),
                new Vector3(1.12f, -0.18f, -0.05f)
            };
            Vector3[] showcaseRotations =
            {
                new Vector3(-16f, 14f, 8f),
                new Vector3(-22f, 0f, 0f),
                new Vector3(-16f, -14f, -8f)
            };

            if (tilePrefab != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    GameObject tileGo = PrefabUtility.InstantiatePrefab(tilePrefab) as GameObject;
                    if (tileGo == null) continue;
                    tileGo.name = $"ShowcaseTile_{i}";
                    tileGo.transform.SetParent(showcaseRoot.transform, false);
                    tileGo.transform.position = showcasePositions[i];
                    tileGo.transform.rotation = Quaternion.Euler(showcaseRotations[i]);
                    tileGo.transform.localScale = Vector3.one * 0.94f;

                    BoxCollider col = tileGo.GetComponent<BoxCollider>();
                    if (col != null) Object.DestroyImmediate(col);

                    TileView tv = tileGo.GetComponent<TileView>();
                    if (tv != null && tileCatalog != null)
                    {
                        tv.Bind(i + 1, tileCatalog.GetOrDefault(showcaseTypes[i]));
                    }

                    showcaseTransforms[i] = tileGo.transform;
                }
            }

            // UI Canvas
            GameObject canvasGo = CreateSafeAreaCanvas("MainMenuCanvas", out Transform safeRoot);
            MainMenuController menuController = canvasGo.AddComponent<MainMenuController>();

            // Top stats & settings bar
            GameObject topBar = MilestoneTwoSandboxSetup.CreateUiPanel("TopStatsBar", safeRoot,
                new Vector2(0.04f, 0.90f), new Vector2(0.96f, 0.975f), new Color(0.08f, 0.13f, 0.20f, 0.86f), roundedCard);
            TMP_Text starsLabel = MilestoneTwoSandboxSetup.CreateTmpLabel("StarsSummary", topBar.transform,
                new Vector2(0.04f, 0.10f), new Vector2(0.36f, 0.90f), "Stars: 0 / 90", 30f, FontStyles.Bold,
                TextAlignmentOptions.Left, new Color(0.98f, 0.80f, 0.24f, 1f), font);
            TMP_Text coinsLabel = MilestoneTwoSandboxSetup.CreateTmpLabel("CoinsSummary", topBar.transform,
                new Vector2(0.36f, 0.10f), new Vector2(0.68f, 0.90f), "Coins: 100", 32f, FontStyles.Bold,
                TextAlignmentOptions.Center, new Color(0.76f, 0.90f, 1f, 1f), font);
            Button settingsBtn = MilestoneTwoSandboxSetup.CreateUiButton("SettingsButton", topBar.transform,
                new Vector2(0.72f, 0.14f), new Vector2(0.97f, 0.86f), "Settings",
                new Color(0.22f, 0.36f, 0.54f, 1f), roundedCard, font, 28f);

            // Title Hero
            MilestoneTwoSandboxSetup.CreateTmpLabel("TitleText", safeRoot,
                new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.875f), "Tile Explorer", 78f, FontStyles.Bold,
                TextAlignmentOptions.Center, Color.white, font);
            MilestoneTwoSandboxSetup.CreateTmpLabel("SubtitleText", safeRoot,
                new Vector2(0.10f, 0.725f), new Vector2(0.90f, 0.785f), "3ple Match", 38f, FontStyles.Bold,
                TextAlignmentOptions.Center, new Color(0.98f, 0.78f, 0.22f, 1f), font);
            TMP_Text stageLabel = MilestoneTwoSandboxSetup.CreateTmpLabel("StageLabel", safeRoot,
                new Vector2(0.08f, 0.675f), new Vector2(0.92f, 0.725f), "Chapter 1: Meadow Garden", 28f, FontStyles.Normal,
                TextAlignmentOptions.Center, new Color(0.72f, 0.84f, 0.96f, 1f), font);

            // Action Buttons Dock
            Button playBtn = MilestoneTwoSandboxSetup.CreateUiButton("PlayButton", safeRoot,
                new Vector2(0.12f, 0.22f), new Vector2(0.88f, 0.335f), "Play Level 1",
                new Color(0.20f, 0.70f, 0.45f, 1f), roundedCard, font, 46f);
            TMP_Text playBtnLabel = playBtn.GetComponentInChildren<TMP_Text>();

            Button mapBtn = MilestoneTwoSandboxSetup.CreateUiButton("LevelMapButton", safeRoot,
                new Vector2(0.16f, 0.10f), new Vector2(0.84f, 0.195f), "World Map (30 Levels)",
                new Color(0.20f, 0.48f, 0.76f, 1f), roundedCard, font, 34f);

            // Settings Modal Overlay
            SettingsModalView settingsModal = CreateSettingsModal(safeRoot, roundedCard, font);

            var menuSo = new SerializedObject(menuController);
            menuSo.FindProperty("levelCatalog").objectReferenceValue = levelCatalog;
            menuSo.FindProperty("tileCatalog").objectReferenceValue = tileCatalog;
            menuSo.FindProperty("starsSummaryLabel").objectReferenceValue = starsLabel;
            menuSo.FindProperty("coinsSummaryLabel").objectReferenceValue = coinsLabel;
            menuSo.FindProperty("stageSummaryLabel").objectReferenceValue = stageLabel;
            menuSo.FindProperty("playButton").objectReferenceValue = playBtn;
            menuSo.FindProperty("playButtonLabel").objectReferenceValue = playBtnLabel;
            menuSo.FindProperty("levelMapButton").objectReferenceValue = mapBtn;
            menuSo.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
            menuSo.FindProperty("settingsModal").objectReferenceValue = settingsModal;
            SerializedProperty tilesProp = menuSo.FindProperty("showcaseTiles");
            tilesProp.arraySize = showcaseTransforms.Length;
            for (int i = 0; i < showcaseTransforms.Length; i++)
            {
                tilesProp.GetArrayElementAtIndex(i).objectReferenceValue = showcaseTransforms[i];
            }
            menuSo.ApplyModifiedPropertiesWithoutUndo();

            if (menuSo.FindProperty("levelCatalog").objectReferenceValue == null)
            {
                throw new InvalidOperationException("MainMenuController.levelCatalog failed to bind.");
            }

            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        private static SettingsModalView CreateSettingsModal(Transform safeRoot, Sprite roundedCard, TMP_FontAsset font)
        {
            GameObject overlay = CreateBackdropOverlay("SettingsOverlay", safeRoot);
            SettingsModalView modalView = overlay.AddComponent<SettingsModalView>();

            GameObject card = MilestoneTwoSandboxSetup.CreateUiPanel("SettingsCard", overlay.transform,
                new Vector2(0.10f, 0.28f), new Vector2(0.90f, 0.72f), new Color(0.11f, 0.18f, 0.28f, 0.98f), roundedCard);

            MilestoneTwoSandboxSetup.CreateTmpLabel("SettingsTitle", card.transform,
                new Vector2(0.08f, 0.80f), new Vector2(0.92f, 0.94f), "Settings", 48f, FontStyles.Bold,
                TextAlignmentOptions.Center, Color.white, font);

            Button soundBtn = MilestoneTwoSandboxSetup.CreateUiButton("SoundToggleButton", card.transform,
                new Vector2(0.12f, 0.60f), new Vector2(0.88f, 0.74f), "Sound SFX: ON",
                new Color(0.22f, 0.50f, 0.76f, 1f), roundedCard, font, 32f);
            Button hapticsBtn = MilestoneTwoSandboxSetup.CreateUiButton("HapticsToggleButton", card.transform,
                new Vector2(0.12f, 0.42f), new Vector2(0.88f, 0.56f), "Haptics: ON",
                new Color(0.22f, 0.50f, 0.76f, 1f), roundedCard, font, 32f);
            Button resetBtn = MilestoneTwoSandboxSetup.CreateUiButton("ResetProgressButton", card.transform,
                new Vector2(0.12f, 0.24f), new Vector2(0.88f, 0.38f), "Reset Local Progress",
                new Color(0.76f, 0.28f, 0.26f, 1f), roundedCard, font, 28f);
            Button closeBtn = MilestoneTwoSandboxSetup.CreateUiButton("CloseSettingsButton", card.transform,
                new Vector2(0.22f, 0.06f), new Vector2(0.78f, 0.19f), "Close",
                new Color(0.26f, 0.34f, 0.45f, 1f), roundedCard, font, 32f);

            overlay.SetActive(false);

            var modalSo = new SerializedObject(modalView);
            modalSo.FindProperty("modalRoot").objectReferenceValue = overlay;
            modalSo.FindProperty("soundToggleButton").objectReferenceValue = soundBtn;
            modalSo.FindProperty("soundToggleLabel").objectReferenceValue = soundBtn.GetComponentInChildren<TMP_Text>();
            modalSo.FindProperty("hapticsToggleButton").objectReferenceValue = hapticsBtn;
            modalSo.FindProperty("hapticsToggleLabel").objectReferenceValue = hapticsBtn.GetComponentInChildren<TMP_Text>();
            modalSo.FindProperty("resetProgressButton").objectReferenceValue = resetBtn;
            modalSo.FindProperty("resetProgressLabel").objectReferenceValue = resetBtn.GetComponentInChildren<TMP_Text>();
            modalSo.FindProperty("closeButton").objectReferenceValue = closeBtn;
            modalSo.ApplyModifiedPropertiesWithoutUndo();

            return modalView;
        }

        private static void CreateLevelMapScene()
        {
            MilestoneTwoSandboxSetup.EnsureFolder("Assets/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            LevelCatalogSO levelCatalog = AssetDatabase.LoadAssetAtPath<LevelCatalogSO>(LevelCatalogPath);
            AudioCueCatalogSO audioCatalog = AssetDatabase.LoadAssetAtPath<AudioCueCatalogSO>(MilestoneThreeAudioGenerator.AudioCatalogPath);
            Sprite roundedCard = AssetDatabase.LoadAssetAtPath<Sprite>(MilestoneTwoSandboxSetup.RoundedCardSpritePath);
            TMP_FontAsset font = MilestoneTwoSandboxSetup.FindDefaultTmpFont();

            CreatePortraitMenuCamera(new Vector3(0f, 0f, -10f), Vector3.zero, new Color(0.08f, 0.14f, 0.23f, 1f));
            AttachSoundServiceObject(audioCatalog);
            CreateEventSystem();

            GameObject canvasGo = CreateSafeAreaCanvas("LevelMapCanvas", out Transform safeRoot);
            LevelMapController mapController = canvasGo.AddComponent<LevelMapController>();

            // Header bar
            GameObject header = MilestoneTwoSandboxSetup.CreateUiPanel("MapHeader", safeRoot,
                new Vector2(0.03f, 0.905f), new Vector2(0.97f, 0.98f), new Color(0.08f, 0.13f, 0.20f, 0.92f), roundedCard);
            Button backBtn = MilestoneTwoSandboxSetup.CreateUiButton("BackButton", header.transform,
                new Vector2(0.02f, 0.16f), new Vector2(0.24f, 0.84f), "< Home",
                new Color(0.24f, 0.38f, 0.56f, 1f), roundedCard, font, 28f);
            MilestoneTwoSandboxSetup.CreateTmpLabel("MapTitle", header.transform,
                new Vector2(0.25f, 0.14f), new Vector2(0.56f, 0.86f), "World Map", 36f, FontStyles.Bold,
                TextAlignmentOptions.Center, Color.white, font);
            TMP_Text starsLabel = MilestoneTwoSandboxSetup.CreateTmpLabel("StarsLabel", header.transform,
                new Vector2(0.57f, 0.50f), new Vector2(0.97f, 0.90f), "Stars: 0 / 90", 25f, FontStyles.Bold,
                TextAlignmentOptions.Right, new Color(0.98f, 0.80f, 0.24f, 1f), font);
            TMP_Text coinsLabel = MilestoneTwoSandboxSetup.CreateTmpLabel("CoinsLabel", header.transform,
                new Vector2(0.57f, 0.10f), new Vector2(0.97f, 0.50f), "Coins: 100", 24f, FontStyles.Normal,
                TextAlignmentOptions.Right, new Color(0.76f, 0.90f, 1f, 1f), font);

            // ScrollRect container
            GameObject scrollGo = new GameObject("MapScrollView");
            scrollGo.transform.SetParent(safeRoot, false);
            RectTransform scrollRectTransform = scrollGo.AddComponent<RectTransform>();
            scrollRectTransform.anchorMin = new Vector2(0.02f, 0.02f);
            scrollRectTransform.anchorMax = new Vector2(0.98f, 0.89f);
            scrollRectTransform.offsetMin = Vector2.zero;
            scrollRectTransform.offsetMax = Vector2.zero;
            ScrollRect scrollRect = scrollGo.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;

            GameObject viewportGo = new GameObject("Viewport");
            viewportGo.transform.SetParent(scrollGo.transform, false);
            RectTransform vpRect = viewportGo.AddComponent<RectTransform>();
            vpRect.anchorMin = Vector2.zero;
            vpRect.anchorMax = Vector2.one;
            vpRect.offsetMin = Vector2.zero;
            vpRect.offsetMax = Vector2.zero;
            viewportGo.AddComponent<RectMask2D>();
            Image vpImg = viewportGo.AddComponent<Image>();
            vpImg.color = new Color(0f, 0f, 0f, 0.01f);

            GameObject contentGo = new GameObject("Content");
            contentGo.transform.SetParent(viewportGo.transform, false);
            RectTransform contentRect = contentGo.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.offsetMin = Vector2.zero;
            contentRect.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = contentGo.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(16, 16, 16, 28);
            vlg.spacing = 24f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = contentGo.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = vpRect;
            scrollRect.content = contentRect;

            string[] chapterTitles =
            {
                "Chapter 1: Meadow Garden (Levels 1-10)",
                "Chapter 2: Amber Courtyard (Levels 11-20)",
                "Chapter 3: Royal Vault (Levels 21-30)"
            };
            Color[] chapterColors =
            {
                new Color(0.16f, 0.48f, 0.34f, 0.92f),
                new Color(0.54f, 0.38f, 0.14f, 0.92f),
                new Color(0.38f, 0.22f, 0.56f, 0.92f)
            };

            var nodes = new LevelNodeView[CuratedLevelPackBuilder.TotalLevelCount];

            for (int c = 0; c < 3; c++)
            {
                GameObject chapterCard = new GameObject($"Chapter_{c + 1}");
                chapterCard.transform.SetParent(contentGo.transform, false);
                Image cardImg = chapterCard.AddComponent<Image>();
                cardImg.sprite = roundedCard;
                cardImg.type = roundedCard != null ? Image.Type.Sliced : Image.Type.Simple;
                cardImg.color = new Color(0.11f, 0.17f, 0.27f, 0.92f);

                VerticalLayoutGroup cardVlg = chapterCard.AddComponent<VerticalLayoutGroup>();
                cardVlg.padding = new RectOffset(18, 18, 18, 20);
                cardVlg.spacing = 16f;
                cardVlg.childControlWidth = true;
                cardVlg.childControlHeight = true;
                cardVlg.childForceExpandWidth = true;
                cardVlg.childForceExpandHeight = false;

                // Chapter header banner
                GameObject bannerGo = new GameObject("ChapterBanner");
                bannerGo.transform.SetParent(chapterCard.transform, false);
                Image bannerImg = bannerGo.AddComponent<Image>();
                bannerImg.sprite = roundedCard;
                bannerImg.type = roundedCard != null ? Image.Type.Sliced : Image.Type.Simple;
                bannerImg.color = chapterColors[c];
                LayoutElement bannerLe = bannerGo.AddComponent<LayoutElement>();
                bannerLe.minHeight = 68f;
                bannerLe.preferredHeight = 68f;

                MilestoneTwoSandboxSetup.CreateTmpLabel("Title", bannerGo.transform,
                    new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f), chapterTitles[c], 30f, FontStyles.Bold,
                    TextAlignmentOptions.Center, Color.white, font);

                // Grid of 10 levels (5 columns x 2 rows)
                GameObject gridGo = new GameObject("LevelGrid");
                gridGo.transform.SetParent(chapterCard.transform, false);
                GridLayoutGroup grid = gridGo.AddComponent<GridLayoutGroup>();
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 5;
                grid.cellSize = new Vector2(174f, 174f);
                grid.spacing = new Vector2(16f, 16f);
                grid.childAlignment = TextAnchor.UpperCenter;
                LayoutElement gridLe = gridGo.AddComponent<LayoutElement>();
                gridLe.minHeight = 174f * 2f + 16f;
                gridLe.preferredHeight = 174f * 2f + 16f;

                for (int slot = 0; slot < 10; slot++)
                {
                    int levelNum = c * 10 + slot + 1;
                    GameObject nodeGo = new GameObject($"LevelNode_{levelNum:D2}");
                    nodeGo.transform.SetParent(gridGo.transform, false);
                    Image bg = nodeGo.AddComponent<Image>();
                    bg.sprite = roundedCard;
                    bg.type = roundedCard != null ? Image.Type.Sliced : Image.Type.Simple;
                    bg.color = new Color(0.18f, 0.45f, 0.72f, 1f);

                    Button btn = nodeGo.AddComponent<Button>();
                    LevelNodeView nodeView = nodeGo.AddComponent<LevelNodeView>();

                    TMP_Text numTxt = MilestoneTwoSandboxSetup.CreateTmpLabel("NumLabel", nodeGo.transform,
                        new Vector2(0.08f, 0.38f), new Vector2(0.92f, 0.88f), levelNum.ToString(), 44f, FontStyles.Bold,
                        TextAlignmentOptions.Center, Color.white, font);
                    TMP_Text starTxt = MilestoneTwoSandboxSetup.CreateTmpLabel("StarsLabel", nodeGo.transform,
                        new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.36f), "LOCKED", 22f, FontStyles.Bold,
                        TextAlignmentOptions.Center, Color.white, font);

                    var nodeSo = new SerializedObject(nodeView);
                    nodeSo.FindProperty("button").objectReferenceValue = btn;
                    nodeSo.FindProperty("backgroundImage").objectReferenceValue = bg;
                    nodeSo.FindProperty("numberLabel").objectReferenceValue = numTxt;
                    nodeSo.FindProperty("starsLabel").objectReferenceValue = starTxt;
                    nodeSo.ApplyModifiedPropertiesWithoutUndo();

                    nodes[levelNum - 1] = nodeView;
                }
            }

            var mapSo = new SerializedObject(mapController);
            mapSo.FindProperty("levelCatalog").objectReferenceValue = levelCatalog;
            mapSo.FindProperty("backButton").objectReferenceValue = backBtn;
            mapSo.FindProperty("starsSummaryLabel").objectReferenceValue = starsLabel;
            mapSo.FindProperty("coinsSummaryLabel").objectReferenceValue = coinsLabel;
            SerializedProperty nodesProp = mapSo.FindProperty("levelNodes");
            nodesProp.arraySize = nodes.Length;
            for (int i = 0; i < nodes.Length; i++)
            {
                nodesProp.GetArrayElementAtIndex(i).objectReferenceValue = nodes[i];
            }
            mapSo.ApplyModifiedPropertiesWithoutUndo();

            if (mapSo.FindProperty("levelCatalog").objectReferenceValue == null)
            {
                throw new InvalidOperationException("LevelMapController.levelCatalog failed to bind.");
            }

            EditorSceneManager.SaveScene(scene, LevelMapScenePath);
        }

        private static void UpgradeGameplayScene()
        {
            Scene scene = EditorSceneManager.OpenScene(MilestoneTwoSandboxSetup.GameplayScenePath, OpenSceneMode.Single);
            Sprite roundedCard = AssetDatabase.LoadAssetAtPath<Sprite>(MilestoneTwoSandboxSetup.RoundedCardSpritePath);
            TMP_FontAsset font = MilestoneTwoSandboxSetup.FindDefaultTmpFont();
            LevelCatalogSO levelCatalog = AssetDatabase.LoadAssetAtPath<LevelCatalogSO>(LevelCatalogPath);
            AudioCueCatalogSO audioCatalog = AssetDatabase.LoadAssetAtPath<AudioCueCatalogSO>(MilestoneThreeAudioGenerator.AudioCatalogPath);

            // Widen board plinth & camera world width cleanly to fit 5-wide Explorer/Adventurer layouts
            GameObject boardSurface = GameObject.Find("BoardSurface");
            if (boardSurface != null)
            {
                boardSurface.transform.localScale = new Vector3(5.55f, 0.30f, 5.65f);
            }

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                PortraitCameraFitter fitter = mainCam.GetComponent<PortraitCameraFitter>();
                if (fitter != null)
                {
                    var fSo = new SerializedObject(fitter);
                    fSo.FindProperty("targetWorldWidth").floatValue = 6.55f;
                    fSo.FindProperty("referenceDistance").floatValue = 10.6f;
                    fSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // Replace GameplayCanvas cleanly so Milestone 3 HUD + Pause + Outcome overlays are deterministic
            GameObject existingCanvas = GameObject.Find("GameplayCanvas");
            if (existingCanvas != null)
            {
                Object.DestroyImmediate(existingCanvas);
            }

            GameplayHudView hudView = CreateUpgradedGameplayHudCanvas(roundedCard, font);

            GameplaySceneController controller = Object.FindFirstObjectByType<GameplaySceneController>();
            if (controller == null)
            {
                throw new InvalidOperationException("GameplaySceneController not found in Gameplay.unity.");
            }

            TileCatalogSO resolvedTileCatalog = AssetDatabase.LoadAssetAtPath<TileCatalogSO>(MilestoneTwoSandboxSetup.TileCatalogPath);
            GameObject resolvedTilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MilestoneTwoSandboxSetup.GameplayTilePrefabPath);
            LevelCatalogSO resolvedLevelCatalog = levelCatalog != null ? levelCatalog : AssetDatabase.LoadAssetAtPath<LevelCatalogSO>(LevelCatalogPath);
            AudioCueCatalogSO resolvedAudioCatalog = audioCatalog != null ? audioCatalog : AssetDatabase.LoadAssetAtPath<AudioCueCatalogSO>(MilestoneThreeAudioGenerator.AudioCatalogPath);

            var ctrlSo = new SerializedObject(controller);
            ctrlSo.FindProperty("hudView").objectReferenceValue = hudView;
            ctrlSo.FindProperty("tilePrefab").objectReferenceValue = resolvedTilePrefab;
            ctrlSo.FindProperty("tileCatalog").objectReferenceValue = resolvedTileCatalog;
            ctrlSo.FindProperty("levelCatalog").objectReferenceValue = resolvedLevelCatalog;
            ctrlSo.FindProperty("audioCatalog").objectReferenceValue = resolvedAudioCatalog;
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            if (ctrlSo.FindProperty("levelCatalog").objectReferenceValue == null ||
                ctrlSo.FindProperty("audioCatalog").objectReferenceValue == null ||
                ctrlSo.FindProperty("tilePrefab").objectReferenceValue == null ||
                ctrlSo.FindProperty("tileCatalog").objectReferenceValue == null)
            {
                throw new InvalidOperationException("One or more serialized asset references failed to bind on GameplaySceneController.");
            }

            EditorSceneManager.SaveScene(scene, MilestoneTwoSandboxSetup.GameplayScenePath);
        }

        private static GameplayHudView CreateUpgradedGameplayHudCanvas(Sprite roundedCard, TMP_FontAsset font)
        {
            GameObject canvasGo = CreateSafeAreaCanvas("GameplayCanvas", out Transform safeRoot);
            GameplayHudView hudView = canvasGo.AddComponent<GameplayHudView>();

            // Top Header
            GameObject topBar = MilestoneTwoSandboxSetup.CreateUiPanel("TopHeader", safeRoot,
                new Vector2(0.03f, 0.895f), new Vector2(0.97f, 0.98f), new Color(0.08f, 0.13f, 0.20f, 0.90f), roundedCard);

            TMP_Text titleLabel = MilestoneTwoSandboxSetup.CreateTmpLabel("LevelTitle", topBar.transform,
                new Vector2(0.03f, 0.50f), new Vector2(0.60f, 0.93f), "Lv. 1 -- First Steps", 36f, FontStyles.Bold,
                TextAlignmentOptions.Left, Color.white, font);
            TMP_Text progressLabel = MilestoneTwoSandboxSetup.CreateTmpLabel("ProgressLabel", topBar.transform,
                new Vector2(0.03f, 0.08f), new Vector2(0.60f, 0.50f), "Tiles left: 12   |   Moves: 0", 28f, FontStyles.Normal,
                TextAlignmentOptions.Left, new Color(0.76f, 0.86f, 0.96f, 1f), font);

            Button pauseButton = MilestoneTwoSandboxSetup.CreateUiButton("PauseButton", topBar.transform,
                new Vector2(0.62f, 0.16f), new Vector2(0.79f, 0.84f), "Pause",
                new Color(0.24f, 0.36f, 0.52f, 1f), roundedCard, font, 26f);
            Button restartButton = MilestoneTwoSandboxSetup.CreateUiButton("RestartButton", topBar.transform,
                new Vector2(0.805f, 0.16f), new Vector2(0.98f, 0.84f), "Restart",
                new Color(0.22f, 0.44f, 0.68f, 1f), roundedCard, font, 26f);

            // Hammer Banner
            GameObject hammerBanner = MilestoneTwoSandboxSetup.CreateUiPanel("HammerBanner", safeRoot,
                new Vector2(0.06f, 0.815f), new Vector2(0.94f, 0.88f), new Color(0.86f, 0.34f, 0.24f, 0.94f), roundedCard);
            TMP_Text hammerLabel = MilestoneTwoSandboxSetup.CreateTmpLabel("HammerBannerText", hammerBanner.transform,
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f),
                "HAMMER READY: Tap any unlocked tile to smash its trio", 26f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, font);
            hammerBanner.SetActive(false);

            // Bottom Booster Bar
            GameObject boosterBar = MilestoneTwoSandboxSetup.CreateUiPanel("BoosterBar", safeRoot,
                new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.125f), new Color(0.08f, 0.13f, 0.20f, 0.90f), roundedCard);
            Button hintButton = MilestoneTwoSandboxSetup.CreateUiButton("HintButton", boosterBar.transform,
                new Vector2(0.02f, 0.12f), new Vector2(0.245f, 0.88f), "Hint", new Color(0.93f, 0.64f, 0.18f, 1f), roundedCard, font, 34f);
            Button undoButton = MilestoneTwoSandboxSetup.CreateUiButton("UndoButton", boosterBar.transform,
                new Vector2(0.265f, 0.12f), new Vector2(0.49f, 0.88f), "Undo", new Color(0.24f, 0.60f, 0.84f, 1f), roundedCard, font, 34f);
            Button shuffleButton = MilestoneTwoSandboxSetup.CreateUiButton("ShuffleButton", boosterBar.transform,
                new Vector2(0.51f, 0.12f), new Vector2(0.735f, 0.88f), "Shuffle", new Color(0.28f, 0.72f, 0.50f, 1f), roundedCard, font, 32f);
            Button hammerButton = MilestoneTwoSandboxSetup.CreateUiButton("HammerButton", boosterBar.transform,
                new Vector2(0.755f, 0.12f), new Vector2(0.98f, 0.88f), "Hammer", new Color(0.86f, 0.34f, 0.30f, 1f), roundedCard, font, 32f);

            // Pause Overlay
            GameObject pauseOverlay = CreateBackdropOverlay("PauseOverlay", safeRoot);
            GameObject pauseCard = MilestoneTwoSandboxSetup.CreateUiPanel("PauseCard", pauseOverlay.transform,
                new Vector2(0.10f, 0.24f), new Vector2(0.90f, 0.76f), new Color(0.11f, 0.18f, 0.28f, 0.98f), roundedCard);

            MilestoneTwoSandboxSetup.CreateTmpLabel("PauseTitle", pauseCard.transform,
                new Vector2(0.08f, 0.82f), new Vector2(0.92f, 0.94f), "Paused", 48f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, font);
            TMP_Text pauseLevelLabel = MilestoneTwoSandboxSetup.CreateTmpLabel("PauseLevelLabel", pauseCard.transform,
                new Vector2(0.08f, 0.73f), new Vector2(0.92f, 0.82f), "Lv. 1", 28f, FontStyles.Normal,
                TextAlignmentOptions.Center, new Color(0.76f, 0.86f, 0.96f, 1f), font);

            Button resumeButton = MilestoneTwoSandboxSetup.CreateUiButton("ResumeButton", pauseCard.transform,
                new Vector2(0.14f, 0.57f), new Vector2(0.86f, 0.70f), "Resume", new Color(0.20f, 0.70f, 0.45f, 1f), roundedCard, font, 34f);
            Button pauseSoundButton = MilestoneTwoSandboxSetup.CreateUiButton("PauseSoundButton", pauseCard.transform,
                new Vector2(0.14f, 0.42f), new Vector2(0.49f, 0.54f), "Sound SFX: ON", new Color(0.22f, 0.46f, 0.72f, 1f), roundedCard, font, 24f);
            Button pauseHapticsButton = MilestoneTwoSandboxSetup.CreateUiButton("PauseHapticsButton", pauseCard.transform,
                new Vector2(0.51f, 0.42f), new Vector2(0.86f, 0.54f), "Haptics: ON", new Color(0.22f, 0.46f, 0.72f, 1f), roundedCard, font, 24f);
            Button pauseRestartButton = MilestoneTwoSandboxSetup.CreateUiButton("PauseRestartButton", pauseCard.transform,
                new Vector2(0.14f, 0.25f), new Vector2(0.86f, 0.38f), "Restart Level", new Color(0.24f, 0.54f, 0.80f, 1f), roundedCard, font, 32f);
            Button pauseMapButton = MilestoneTwoSandboxSetup.CreateUiButton("PauseMapButton", pauseCard.transform,
                new Vector2(0.14f, 0.08f), new Vector2(0.86f, 0.21f), "World Map", new Color(0.32f, 0.39f, 0.50f, 1f), roundedCard, font, 32f);
            pauseOverlay.SetActive(false);

            // Outcome Overlay (Win / Loss)
            GameObject outcomeOverlay = CreateBackdropOverlay("OutcomeOverlay", safeRoot);
            GameObject modalCard = MilestoneTwoSandboxSetup.CreateUiPanel("OutcomeCard", outcomeOverlay.transform,
                new Vector2(0.08f, 0.26f), new Vector2(0.92f, 0.74f), new Color(0.11f, 0.18f, 0.28f, 0.98f), roundedCard);

            TMP_Text outcomeTitle = MilestoneTwoSandboxSetup.CreateTmpLabel("OutcomeTitle", modalCard.transform,
                new Vector2(0.08f, 0.76f), new Vector2(0.92f, 0.93f), "Level Cleared!", 54f, FontStyles.Bold,
                TextAlignmentOptions.Center, Color.white, font);
            TMP_Text outcomeStars = MilestoneTwoSandboxSetup.CreateTmpLabel("OutcomeStars", modalCard.transform,
                new Vector2(0.10f, 0.61f), new Vector2(0.90f, 0.75f), "3 / 3 STARS", 50f, FontStyles.Bold,
                TextAlignmentOptions.Center, new Color(0.98f, 0.80f, 0.22f, 1f), font);
            TMP_Text outcomeDetail = MilestoneTwoSandboxSetup.CreateTmpLabel("OutcomeDetail", modalCard.transform,
                new Vector2(0.08f, 0.46f), new Vector2(0.92f, 0.60f), "All triples matched.", 30f, FontStyles.Normal,
                TextAlignmentOptions.Center, new Color(0.84f, 0.90f, 0.98f, 1f), font);
            TMP_Text outcomeReward = MilestoneTwoSandboxSetup.CreateTmpLabel("OutcomeReward", modalCard.transform,
                new Vector2(0.14f, 0.35f), new Vector2(0.86f, 0.45f), "+30 Coins", 32f, FontStyles.Bold,
                TextAlignmentOptions.Center, new Color(0.45f, 0.90f, 0.55f, 1f), font);

            Button nextLevelButton = MilestoneTwoSandboxSetup.CreateUiButton("NextLevelButton", modalCard.transform,
                new Vector2(0.14f, 0.20f), new Vector2(0.86f, 0.33f), "Next Level", new Color(0.20f, 0.72f, 0.45f, 1f), roundedCard, font, 36f);
            Button playAgainButton = MilestoneTwoSandboxSetup.CreateUiButton("PlayAgainButton", modalCard.transform,
                new Vector2(0.14f, 0.06f), new Vector2(0.48f, 0.17f), "Replay", new Color(0.22f, 0.48f, 0.76f, 1f), roundedCard, font, 30f);
            Button outcomeMapButton = MilestoneTwoSandboxSetup.CreateUiButton("OutcomeMapButton", modalCard.transform,
                new Vector2(0.52f, 0.06f), new Vector2(0.86f, 0.17f), "World Map", new Color(0.32f, 0.39f, 0.50f, 1f), roundedCard, font, 30f);
            outcomeOverlay.SetActive(false);

            var hudSo = new SerializedObject(hudView);
            hudSo.FindProperty("levelTitleLabel").objectReferenceValue = titleLabel;
            hudSo.FindProperty("progressLabel").objectReferenceValue = progressLabel;
            hudSo.FindProperty("restartButton").objectReferenceValue = restartButton;
            hudSo.FindProperty("pauseButton").objectReferenceValue = pauseButton;
            hudSo.FindProperty("hammerBannerRoot").objectReferenceValue = hammerBanner;
            hudSo.FindProperty("hammerBannerLabel").objectReferenceValue = hammerLabel;
            hudSo.FindProperty("hintButton").objectReferenceValue = hintButton;
            hudSo.FindProperty("undoButton").objectReferenceValue = undoButton;
            hudSo.FindProperty("shuffleButton").objectReferenceValue = shuffleButton;
            hudSo.FindProperty("hammerButton").objectReferenceValue = hammerButton;

            hudSo.FindProperty("pauseOverlayRoot").objectReferenceValue = pauseOverlay;
            hudSo.FindProperty("pauseLevelLabel").objectReferenceValue = pauseLevelLabel;
            hudSo.FindProperty("resumeButton").objectReferenceValue = resumeButton;
            hudSo.FindProperty("pauseRestartButton").objectReferenceValue = pauseRestartButton;
            hudSo.FindProperty("pauseMapButton").objectReferenceValue = pauseMapButton;
            hudSo.FindProperty("pauseSoundToggleButton").objectReferenceValue = pauseSoundButton;
            hudSo.FindProperty("pauseSoundToggleLabel").objectReferenceValue = pauseSoundButton.GetComponentInChildren<TMP_Text>();
            hudSo.FindProperty("pauseHapticsToggleButton").objectReferenceValue = pauseHapticsButton;
            hudSo.FindProperty("pauseHapticsToggleLabel").objectReferenceValue = pauseHapticsButton.GetComponentInChildren<TMP_Text>();

            hudSo.FindProperty("outcomeOverlayRoot").objectReferenceValue = outcomeOverlay;
            hudSo.FindProperty("outcomeTitleLabel").objectReferenceValue = outcomeTitle;
            hudSo.FindProperty("outcomeStarsLabel").objectReferenceValue = outcomeStars;
            hudSo.FindProperty("outcomeDetailLabel").objectReferenceValue = outcomeDetail;
            hudSo.FindProperty("outcomeRewardLabel").objectReferenceValue = outcomeReward;
            hudSo.FindProperty("nextLevelButton").objectReferenceValue = nextLevelButton;
            hudSo.FindProperty("playAgainButton").objectReferenceValue = playAgainButton;
            hudSo.FindProperty("playAgainButtonLabel").objectReferenceValue = playAgainButton.GetComponentInChildren<TMP_Text>();
            hudSo.FindProperty("outcomeMapButton").objectReferenceValue = outcomeMapButton;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            return hudView;
        }

        private static GameObject CreateSafeAreaCanvas(string canvasName, out Transform safeRoot)
        {
            GameObject canvasGo = new GameObject(canvasName);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            GameObject safeGo = new GameObject("SafeAreaRoot");
            safeGo.transform.SetParent(canvasGo.transform, false);
            RectTransform safeRect = safeGo.AddComponent<RectTransform>();
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = Vector2.zero;
            safeRect.offsetMax = Vector2.zero;
            safeGo.AddComponent<SafeAreaFitter>();

            safeRoot = safeGo.transform;
            return canvasGo;
        }

        private static GameObject CreateBackdropOverlay(string name, Transform parent)
        {
            GameObject overlay = new GameObject(name);
            overlay.transform.SetParent(parent, false);
            RectTransform rect = overlay.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image backdrop = overlay.AddComponent<Image>();
            backdrop.color = new Color(0.03f, 0.06f, 0.11f, 0.80f);
            return overlay;
        }

        private static void CreatePortraitMenuCamera(Vector3 position, Vector3 lookAt, Color background)
        {
            GameObject cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            Camera cam = cameraGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            cam.fieldOfView = 40f;
            cameraGo.transform.position = position;
            cameraGo.transform.LookAt(lookAt);
            UniversalAdditionalCameraData camData = cameraGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = false;
            cameraGo.AddComponent<AudioListener>();
        }

        private static void CreateDirectionalLight()
        {
            GameObject lightGo = new GameObject("Directional Light");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.97f, 0.92f, 1f);
            light.intensity = 1.4f;
            lightGo.transform.rotation = Quaternion.Euler(48f, -24f, 0f);
            lightGo.AddComponent<UniversalAdditionalLightData>();
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.50f, 0.58f, 1f);
        }

        private static void AttachSoundServiceObject(AudioCueCatalogSO audioCatalog)
        {
            var go = new GameObject("SoundService");
            SoundService svc = go.AddComponent<SoundService>();
            var so = new SerializedObject(svc);
            so.FindProperty("catalog").objectReferenceValue = audioCatalog;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateEventSystem()
        {
            GameObject eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            InputSystemUIInputModule uiModule = eventSystemGo.AddComponent<InputSystemUIInputModule>();
            uiModule.AssignDefaultActions();
        }

        private static void UpdateBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MilestoneOneProjectSetup.BootstrapScenePath, true),
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(LevelMapScenePath, true),
                new EditorBuildSettingsScene(MilestoneTwoSandboxSetup.GameplayScenePath, true),
                new EditorBuildSettingsScene(MilestoneOneProjectSetup.TileTestScenePath, true)
            };
        }
    }
}
