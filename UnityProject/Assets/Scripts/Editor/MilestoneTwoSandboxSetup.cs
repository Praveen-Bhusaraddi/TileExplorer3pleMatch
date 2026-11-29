using System.Collections.Generic;
using System.IO;
using TileExplorer.Core;
using TileExplorer.Gameplay;
using TileExplorer.Tiles;
using TileExplorer.Tray;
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

namespace TileExplorer.Editor
{
    /// <summary>
    /// Creates Milestone 2 assets: 8 tile definitions + icons, TileCatalog, Tile_Gameplay prefab,
    /// Gameplay.unity scene (3D board, 7-slot 3D tray, SafeArea HUD, 4 boosters), and build scenes.
    /// </summary>
    public static class MilestoneTwoSandboxSetup
    {
        public const string TileCatalogPath = "Assets/Data/TileDefinitions/TileCatalog.asset";
        public const string GameplayTilePrefabPath = "Assets/Prefabs/Tiles/Tile_Gameplay.prefab";
        public const string GameplayScenePath = "Assets/Scenes/Gameplay.unity";
        public const string RoundedCardSpritePath = "Assets/Art/Textures/UI/RoundedCard.png";

        private struct TileThemeSpec
        {
            public string Name;
            public Color AccentColor;
        }

        private static readonly TileThemeSpec[] TileSpecs =
        {
            new TileThemeSpec { Name = "Frog", AccentColor = new Color(0.32f, 0.80f, 0.36f, 1f) },
            new TileThemeSpec { Name = "Watermelon", AccentColor = new Color(0.26f, 0.72f, 0.32f, 1f) },
            new TileThemeSpec { Name = "CottonCandy", AccentColor = new Color(0.98f, 0.64f, 0.80f, 1f) },
            new TileThemeSpec { Name = "Hibiscus", AccentColor = new Color(0.98f, 0.56f, 0.52f, 1f) },
            new TileThemeSpec { Name = "Candy", AccentColor = new Color(0.24f, 0.78f, 0.96f, 1f) },
            new TileThemeSpec { Name = "Butterfly", AccentColor = new Color(0.72f, 0.38f, 0.92f, 1f) },
            new TileThemeSpec { Name = "RattleDrum", AccentColor = new Color(0.90f, 0.34f, 0.24f, 1f) },
            new TileThemeSpec { Name = "GoldIngot", AccentColor = new Color(0.98f, 0.78f, 0.18f, 1f) },
            new TileThemeSpec { Name = "WhiteSwan", AccentColor = new Color(0.68f, 0.86f, 0.98f, 1f) },
            new TileThemeSpec { Name = "MorningGlory", AccentColor = new Color(0.76f, 0.38f, 0.90f, 1f) },
            new TileThemeSpec { Name = "SprayBottle", AccentColor = new Color(0.62f, 0.42f, 0.92f, 1f) },
            new TileThemeSpec { Name = "Football", AccentColor = new Color(0.68f, 0.42f, 0.22f, 1f) },
            new TileThemeSpec { Name = "Cupcake", AccentColor = new Color(0.96f, 0.52f, 0.72f, 1f) },
            new TileThemeSpec { Name = "Teapot", AccentColor = new Color(0.24f, 0.76f, 0.78f, 1f) },
            new TileThemeSpec { Name = "GoldBell", AccentColor = new Color(0.96f, 0.72f, 0.20f, 1f) },
            new TileThemeSpec { Name = "Mushroom", AccentColor = new Color(0.92f, 0.28f, 0.26f, 1f) },
            new TileThemeSpec { Name = "HoneyBee", AccentColor = new Color(0.98f, 0.82f, 0.24f, 1f) },
            new TileThemeSpec { Name = "Compass", AccentColor = new Color(0.94f, 0.68f, 0.20f, 1f) }
        };

        [MenuItem("TileExplorer/Milestone 2/Setup Gameplay Sandbox")]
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
            MilestoneOneProjectSetup.ExecuteSetup();

            Sprite roundedCard = MilestoneTwoIconGenerator.EnsureRoundedCardSprite(RoundedCardSpritePath);
            TileCatalogSO catalog = CreateOrUpdateTileCatalog();

            Mesh bodyMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MilestoneOneProjectSetup.TileBodyMeshPath);
            Mesh accentMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MilestoneOneProjectSetup.TileAccentMeshPath);
            Material bodyMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Mat_TileBody.mat");
            Material accentMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Mat_TileAccent.mat");
            Material boardMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Mat_BoardSurface.mat");

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Texture2D marbleTex = MilestoneSixUiSpriteGenerator.EnsureMarbleTileTexture();
            Texture2D shadowTex = MilestoneSixUiSpriteGenerator.EnsureTileDropShadowTexture();

            if (bodyMat != null)
            {
                if (bodyMat.HasProperty("_BaseMap")) bodyMat.SetTexture("_BaseMap", marbleTex);
                else bodyMat.mainTexture = marbleTex;
                if (bodyMat.HasProperty("_BaseColor")) bodyMat.SetColor("_BaseColor", Color.white);
                if (bodyMat.HasProperty("_Smoothness")) bodyMat.SetFloat("_Smoothness", 0.52f);
                EditorUtility.SetDirty(bodyMat);
            }

            if (accentMat != null)
            {
                if (accentMat.HasProperty("_BaseMap")) accentMat.SetTexture("_BaseMap", marbleTex);
                else accentMat.mainTexture = marbleTex;
                if (accentMat.HasProperty("_BaseColor")) accentMat.SetColor("_BaseColor", new Color(0.99f, 0.99f, 0.98f, 1f));
                if (accentMat.HasProperty("_Smoothness")) accentMat.SetFloat("_Smoothness", 0.42f);
                EditorUtility.SetDirty(accentMat);
            }

            Material shadowMat = EnsureTransparentUnlitMaterial("Assets/Art/Materials/Mat_TileDropShadow.mat", shadowTex);
            Material trayBarMat = EnsureMaterial("Assets/Art/Materials/Mat_TrayBar.mat", litShader, new Color(0.08f, 0.22f, 0.34f, 1f), 0.32f);
            Material traySlotMat = EnsureMaterial("Assets/Art/Materials/Mat_TraySlot.mat", litShader, new Color(0.05f, 0.14f, 0.24f, 1f), 0.16f);

            GameObject tilePrefab = CreateOrUpdateGameplayTilePrefab(bodyMesh, accentMesh, bodyMat, accentMat, shadowMat, catalog);
            catalog = AssetDatabase.LoadAssetAtPath<TileCatalogSO>(TileCatalogPath);
            roundedCard = MilestoneTwoIconGenerator.EnsureRoundedCardSprite(RoundedCardSpritePath);
            TMP_FontAsset defaultFont = FindDefaultTmpFont();

            CreateGameplayScene(tilePrefab, catalog, boardMat, trayBarMat, traySlotMat, roundedCard, defaultFont);
            UpdateAppConfigInitialScene("Gameplay");
            UpdateBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MilestoneTwoSandboxSetup] Milestone 2 gameplay sandbox setup completed cleanly.");
        }

        private static TileCatalogSO CreateOrUpdateTileCatalog()
        {
            EnsureFolder("Assets/Art/Textures/Tiles");
            EnsureFolder("Assets/Data/TileDefinitions");

            var defs = new List<TileDefinitionSO>(TileSpecs.Length);
            for (int i = 0; i < TileSpecs.Length; i++)
            {
                string iconPath = $"Assets/Art/Textures/Tiles/Icon_{i:D2}_{TileSpecs[i].Name}.png";
                Sprite iconSprite = LoadExistingOrGenerateTileSprite(iconPath, i);

                string defPath = $"Assets/Data/TileDefinitions/Tile_{i:D2}_{TileSpecs[i].Name}.asset";
                TileDefinitionSO def = AssetDatabase.LoadAssetAtPath<TileDefinitionSO>(defPath);
                if (def == null)
                {
                    def = ScriptableObject.CreateInstance<TileDefinitionSO>();
                    AssetDatabase.CreateAsset(def, defPath);
                }

                def.ConfigureEditorData(i, TileSpecs[i].Name, TileSpecs[i].AccentColor, iconSprite);
                EditorUtility.SetDirty(def);
                defs.Add(def);
            }

            TileCatalogSO catalog = AssetDatabase.LoadAssetAtPath<TileCatalogSO>(TileCatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<TileCatalogSO>();
                AssetDatabase.CreateAsset(catalog, TileCatalogPath);
            }

            catalog.SetDefinitions(defs);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return AssetDatabase.LoadAssetAtPath<TileCatalogSO>(TileCatalogPath);
        }

        private static GameObject CreateOrUpdateGameplayTilePrefab(
            Mesh bodyMesh,
            Mesh accentMesh,
            Material bodyMat,
            Material accentMat,
            Material shadowMat,
            TileCatalogSO catalog)
        {
            EnsureFolder("Assets/Prefabs/Tiles");

            GameObject root = new GameObject("Tile_Gameplay");
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.16f, 0f);
            collider.size = new Vector3(0.96f, 0.34f, 1.16f);

            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(root.transform, false);

            GameObject shadowGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            shadowGo.name = "DropShadow";
            shadowGo.transform.SetParent(visualRoot.transform, false);
            shadowGo.transform.localPosition = new Vector3(0.02f, 0.008f, -0.04f);
            shadowGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadowGo.transform.localScale = new Vector3(1.16f, 1.32f, 1f);
            Object.DestroyImmediate(shadowGo.GetComponent<MeshCollider>());
            MeshRenderer shadowRenderer = shadowGo.GetComponent<MeshRenderer>();
            shadowRenderer.sharedMaterial = shadowMat;
            shadowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            shadowRenderer.receiveShadows = false;

            GameObject bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(visualRoot.transform, false);
            bodyGo.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            bodyGo.AddComponent<MeshFilter>().sharedMesh = bodyMesh;
            MeshRenderer bodyRenderer = bodyGo.AddComponent<MeshRenderer>();
            bodyRenderer.sharedMaterial = bodyMat;
            bodyRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            GameObject accentGo = new GameObject("FaceAccent");
            accentGo.transform.SetParent(visualRoot.transform, false);
            accentGo.transform.localPosition = new Vector3(0f, 0.305f, 0f);
            accentGo.AddComponent<MeshFilter>().sharedMesh = accentMesh;
            MeshRenderer accentRenderer = accentGo.AddComponent<MeshRenderer>();
            accentRenderer.sharedMaterial = accentMat;
            accentRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            GameObject iconGo = new GameObject("FaceIcon");
            iconGo.transform.SetParent(visualRoot.transform, false);
            iconGo.transform.localPosition = new Vector3(0f, 0.342f, 0f);
            iconGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            iconGo.transform.localScale = new Vector3(0.76f, 0.76f, 1f);
            SpriteRenderer iconRenderer = iconGo.AddComponent<SpriteRenderer>();
            TileDefinitionSO defaultDef = catalog.GetOrDefault(0);
            if (defaultDef != null)
            {
                iconRenderer.sprite = defaultDef.IconSprite;
            }

            TileView tileView = root.AddComponent<TileView>();
            var so = new SerializedObject(tileView);
            so.FindProperty("visualRoot").objectReferenceValue = visualRoot.transform;
            so.FindProperty("bodyRenderer").objectReferenceValue = bodyRenderer;
            so.FindProperty("accentRenderer").objectReferenceValue = accentRenderer;
            so.FindProperty("iconRenderer").objectReferenceValue = iconRenderer;
            so.FindProperty("dropShadowRenderer").objectReferenceValue = shadowRenderer;
            so.FindProperty("tapCollider").objectReferenceValue = collider;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, GameplayTilePrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            GameObject reloadedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameplayTilePrefabPath);
            if (reloadedPrefab == null || reloadedPrefab.GetComponent<TileView>() == null)
            {
                throw new System.InvalidOperationException($"Failed to load Tile_Gameplay prefab from {GameplayTilePrefabPath}");
            }

            return reloadedPrefab;
        }

        private static void CreateGameplayScene(
            GameObject tilePrefab,
            TileCatalogSO catalog,
            Material boardMat,
            Material trayBarMat,
            Material traySlotMat,
            Sprite roundedCard,
            TMP_FontAsset font)
        {
            EnsureFolder("Assets/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Portrait camera with adaptive FOV fitter
            GameObject cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            Camera cam = cameraGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.09f, 0.16f, 0.25f, 1f);
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 50f;
            cameraGo.transform.position = new Vector3(0f, 8.8f, -5.2f);
            cameraGo.transform.LookAt(new Vector3(0f, 0f, -0.70f));
            UniversalAdditionalCameraData camData = cameraGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = false;
            cameraGo.AddComponent<AudioListener>();

            PortraitCameraFitter camFitter = cameraGo.AddComponent<PortraitCameraFitter>();
            var fitterSo = new SerializedObject(camFitter);
            fitterSo.FindProperty("targetWorldWidth").floatValue = 6.2f;
            fitterSo.FindProperty("referenceDistance").floatValue = 10.4f;
            fitterSo.ApplyModifiedPropertiesWithoutUndo();

            // Key directional light
            GameObject lightGo = new GameObject("Directional Light");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.97f, 0.92f, 1f);
            light.intensity = 1.45f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(54f, -26f, 0f);
            lightGo.AddComponent<UniversalAdditionalLightData>();

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.50f, 0.58f, 1f);

            // Board Origin & Background Plinth
            GameObject boardOriginGo = new GameObject("BoardOrigin");
            boardOriginGo.transform.position = new Vector3(0f, 0f, 0.35f);

            GameObject boardPlinth = GameObject.CreatePrimitive(PrimitiveType.Cube);
            boardPlinth.name = "BoardSurface";
            boardPlinth.transform.position = new Vector3(0f, -0.16f, 0.35f);
            boardPlinth.transform.localScale = new Vector3(4.8f, 0.30f, 5.4f);
            boardPlinth.GetComponent<MeshRenderer>().sharedMaterial = boardMat;
            Object.DestroyImmediate(boardPlinth.GetComponent<BoxCollider>());

            // 7-Slot 3D Tray Bar
            GameObject trayGo = new GameObject("TrayBar");
            trayGo.transform.position = new Vector3(0f, -0.02f, -3.20f);

            GameObject trayBase = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trayBase.name = "TrayBarBase";
            trayBase.transform.SetParent(trayGo.transform, false);
            trayBase.transform.localPosition = new Vector3(0f, -0.10f, 0f);
            trayBase.transform.localScale = new Vector3(5.35f, 0.22f, 1.05f);
            trayBase.GetComponent<MeshRenderer>().sharedMaterial = trayBarMat;
            Object.DestroyImmediate(trayBase.GetComponent<BoxCollider>());

            TrayView trayView = trayGo.AddComponent<TrayView>();
            Transform[] anchors = new Transform[TrayModel.Capacity];
            for (int i = 0; i < TrayModel.Capacity; i++)
            {
                float x = (i - (TrayModel.Capacity - 1) * 0.5f) * TrayView.SlotSpacingX;
                GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pad.name = $"TraySlotPad_{i:D2}";
                pad.transform.SetParent(trayGo.transform, false);
                pad.transform.localPosition = new Vector3(x, 0.02f, 0f);
                pad.transform.localScale = new Vector3(0.64f, 0.04f, 0.78f);
                pad.GetComponent<MeshRenderer>().sharedMaterial = traySlotMat;
                Object.DestroyImmediate(pad.GetComponent<BoxCollider>());

                var anchorGo = new GameObject($"TraySlot_{i:D2}");
                anchorGo.transform.SetParent(trayGo.transform, false);
                anchorGo.transform.localPosition = new Vector3(x, 0.045f, 0f);
                anchors[i] = anchorGo.transform;
            }

            var traySo = new SerializedObject(trayView);
            SerializedProperty anchorsProp = traySo.FindProperty("slotAnchors");
            anchorsProp.arraySize = TrayModel.Capacity;
            for (int i = 0; i < TrayModel.Capacity; i++)
            {
                anchorsProp.GetArrayElementAtIndex(i).objectReferenceValue = anchors[i];
            }
            traySo.ApplyModifiedPropertiesWithoutUndo();

            // Responsive SafeArea HUD Canvas
            GameplayHudView hudView = CreateGameplayHudCanvas(roundedCard, font);

            TileCatalogSO resolvedCatalog = catalog != null
                ? catalog
                : AssetDatabase.LoadAssetAtPath<TileCatalogSO>(TileCatalogPath);
            GameObject resolvedTilePrefab = tilePrefab != null
                ? tilePrefab
                : AssetDatabase.LoadAssetAtPath<GameObject>(GameplayTilePrefabPath);

            // Scene Controller
            GameObject controllerGo = new GameObject("GameplaySceneController");
            GameplaySceneController controller = controllerGo.AddComponent<GameplaySceneController>();
            var ctrlSo = new SerializedObject(controller);
            ctrlSo.FindProperty("mainCamera").objectReferenceValue = cam;
            ctrlSo.FindProperty("boardOriginTransform").objectReferenceValue = boardOriginGo.transform;
            ctrlSo.FindProperty("trayView").objectReferenceValue = trayView;
            ctrlSo.FindProperty("hudView").objectReferenceValue = hudView;
            ctrlSo.FindProperty("tilePrefab").objectReferenceValue = resolvedTilePrefab;
            ctrlSo.FindProperty("tileCatalog").objectReferenceValue = resolvedCatalog;
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            if (ctrlSo.FindProperty("tilePrefab").objectReferenceValue == null)
            {
                throw new System.InvalidOperationException("GameplaySceneController.tilePrefab failed to bind to Tile_Gameplay.prefab.");
            }

            if (ctrlSo.FindProperty("tileCatalog").objectReferenceValue == null)
            {
                throw new System.InvalidOperationException("GameplaySceneController.tileCatalog failed to bind to TileCatalog.asset.");
            }

            // EventSystem using New Input System
            GameObject eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            InputSystemUIInputModule uiModule = eventSystemGo.AddComponent<InputSystemUIInputModule>();
            uiModule.AssignDefaultActions();

            EditorSceneManager.SaveScene(scene, GameplayScenePath);
        }

        private static GameplayHudView CreateGameplayHudCanvas(Sprite roundedCard, TMP_FontAsset font)
        {
            GameObject canvasGo = new GameObject("GameplayCanvas");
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

            GameplayHudView hudView = canvasGo.AddComponent<GameplayHudView>();

            // Top Header Card
            GameObject topBar = CreateUiPanel("TopHeader", safeGo.transform, new Vector2(0.04f, 0.89f), new Vector2(0.96f, 0.98f),
                new Color(0.08f, 0.13f, 0.20f, 0.88f), roundedCard);

            TMP_Text titleLabel = CreateTmpLabel("LevelTitle", topBar.transform, new Vector2(0.04f, 0.50f), new Vector2(0.72f, 0.94f),
                "Tile Explorer -- Sandbox", 40f, FontStyles.Bold, TextAlignmentOptions.Left, Color.white, font);

            TMP_Text progressLabel = CreateTmpLabel("ProgressLabel", topBar.transform, new Vector2(0.04f, 0.08f), new Vector2(0.72f, 0.50f),
                "Tiles left: 27   |   Moves: 0", 30f, FontStyles.Normal, TextAlignmentOptions.Left, new Color(0.76f, 0.86f, 0.96f, 1f), font);

            Button restartButton = CreateUiButton("RestartButton", topBar.transform, new Vector2(0.75f, 0.16f), new Vector2(0.97f, 0.84f),
                "Restart", new Color(0.22f, 0.44f, 0.68f, 1f), roundedCard, font, 30f);

            // Hammer Banner
            GameObject hammerBanner = CreateUiPanel("HammerBanner", safeGo.transform, new Vector2(0.06f, 0.81f), new Vector2(0.94f, 0.875f),
                new Color(0.86f, 0.34f, 0.24f, 0.94f), roundedCard);
            TMP_Text hammerLabel = CreateTmpLabel("HammerBannerText", hammerBanner.transform, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f),
                "HAMMER READY: Tap any unlocked tile", 27f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, font);
            hammerBanner.SetActive(false);

            // Bottom Booster Bar
            GameObject boosterBar = CreateUiPanel("BoosterBar", safeGo.transform, new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.125f),
                new Color(0.08f, 0.13f, 0.20f, 0.88f), roundedCard);

            Button hintButton = CreateUiButton("HintButton", boosterBar.transform, new Vector2(0.02f, 0.12f), new Vector2(0.245f, 0.88f),
                "Hint", new Color(0.93f, 0.64f, 0.18f, 1f), roundedCard, font, 34f);
            Button undoButton = CreateUiButton("UndoButton", boosterBar.transform, new Vector2(0.265f, 0.12f), new Vector2(0.49f, 0.88f),
                "Undo", new Color(0.24f, 0.60f, 0.84f, 1f), roundedCard, font, 34f);
            Button shuffleButton = CreateUiButton("ShuffleButton", boosterBar.transform, new Vector2(0.51f, 0.12f), new Vector2(0.735f, 0.88f),
                "Shuffle", new Color(0.28f, 0.72f, 0.50f, 1f), roundedCard, font, 32f);
            Button hammerButton = CreateUiButton("HammerButton", boosterBar.transform, new Vector2(0.755f, 0.12f), new Vector2(0.98f, 0.88f),
                "Hammer", new Color(0.86f, 0.34f, 0.30f, 1f), roundedCard, font, 32f);

            // Outcome Modal Overlay
            GameObject overlay = new GameObject("OutcomeOverlay");
            overlay.transform.SetParent(safeGo.transform, false);
            RectTransform overlayRect = overlay.AddComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            Image backdrop = overlay.AddComponent<Image>();
            backdrop.color = new Color(0.04f, 0.07f, 0.12f, 0.76f);

            GameObject modalCard = CreateUiPanel("OutcomeCard", overlay.transform, new Vector2(0.10f, 0.33f), new Vector2(0.90f, 0.67f),
                new Color(0.12f, 0.19f, 0.29f, 0.98f), roundedCard);

            TMP_Text outcomeTitle = CreateTmpLabel("OutcomeTitle", modalCard.transform, new Vector2(0.08f, 0.60f), new Vector2(0.92f, 0.88f),
                "Level Cleared!", 58f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, font);
            TMP_Text outcomeDetail = CreateTmpLabel("OutcomeDetail", modalCard.transform, new Vector2(0.08f, 0.36f), new Vector2(0.92f, 0.58f),
                "All triples matched.", 34f, FontStyles.Normal, TextAlignmentOptions.Center, new Color(0.84f, 0.90f, 0.98f, 1f), font);
            Button playAgainButton = CreateUiButton("PlayAgainButton", modalCard.transform, new Vector2(0.20f, 0.10f), new Vector2(0.80f, 0.30f),
                "Play Again", new Color(0.26f, 0.74f, 0.46f, 1f), roundedCard, font, 38f);

            overlay.SetActive(false);

            var hudSo = new SerializedObject(hudView);
            hudSo.FindProperty("levelTitleLabel").objectReferenceValue = titleLabel;
            hudSo.FindProperty("progressLabel").objectReferenceValue = progressLabel;
            hudSo.FindProperty("restartButton").objectReferenceValue = restartButton;
            hudSo.FindProperty("hammerBannerRoot").objectReferenceValue = hammerBanner;
            hudSo.FindProperty("hammerBannerLabel").objectReferenceValue = hammerLabel;
            hudSo.FindProperty("hintButton").objectReferenceValue = hintButton;
            hudSo.FindProperty("undoButton").objectReferenceValue = undoButton;
            hudSo.FindProperty("shuffleButton").objectReferenceValue = shuffleButton;
            hudSo.FindProperty("hammerButton").objectReferenceValue = hammerButton;
            hudSo.FindProperty("outcomeOverlayRoot").objectReferenceValue = overlay;
            hudSo.FindProperty("outcomeTitleLabel").objectReferenceValue = outcomeTitle;
            hudSo.FindProperty("outcomeDetailLabel").objectReferenceValue = outcomeDetail;
            hudSo.FindProperty("playAgainButton").objectReferenceValue = playAgainButton;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            return hudView;
        }

        internal static GameObject CreateUiPanel(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color color,
            Sprite roundedSprite)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var image = go.AddComponent<Image>();
            image.sprite = roundedSprite;
            image.type = roundedSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
            return go;
        }

        internal static TMP_Text CreateTmpLabel(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            string text,
            float fontSize,
            FontStyles style,
            TextAlignmentOptions alignment,
            Color color,
            TMP_FontAsset font)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var label = go.AddComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.text = text;
            label.fontSize = fontSize;
            label.fontStyle = style;
            label.alignment = alignment;
            label.color = color;
            return label;
        }

        internal static Button CreateUiButton(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            string text,
            Color backgroundColor,
            Sprite roundedSprite,
            TMP_FontAsset font,
            float fontSize)
        {
            GameObject go = CreateUiPanel(name, parent, anchorMin, anchorMax, backgroundColor, roundedSprite);
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.92f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.disabledColor = new Color(0.45f, 0.48f, 0.52f, 0.55f);
            button.colors = colors;

            CreateTmpLabel("Label", go.transform, Vector2.zero, Vector2.one, text, fontSize, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, font);
            return button;
        }

        internal static void UpdateAppConfigInitialScene(string sceneName)
        {
            AppConfig config = AssetDatabase.LoadAssetAtPath<AppConfig>(MilestoneOneProjectSetup.AppConfigPath);
            if (config == null)
            {
                return;
            }

            var so = new SerializedObject(config);
            so.FindProperty("initialSceneName").stringValue = sceneName;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
        }

        private static void UpdateBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MilestoneOneProjectSetup.BootstrapScenePath, true),
                new EditorBuildSettingsScene(GameplayScenePath, true),
                new EditorBuildSettingsScene(MilestoneOneProjectSetup.TileTestScenePath, true)
            };
        }

        private static Sprite LoadExistingOrGenerateTileSprite(string assetPath, int shapeIndex)
        {
            string fullPath = Path.GetFullPath(assetPath);
            if (File.Exists(fullPath))
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = 256f;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.SaveAndReimport();
                }

                Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (existing != null)
                {
                    return existing;
                }
            }

            return MilestoneTwoIconGenerator.EnsureTileIconSprite(assetPath, shapeIndex % 8);
        }

        private static Material EnsureTransparentUnlitMaterial(string path, Texture2D tex)
        {
            EnsureFolder(Path.GetDirectoryName(path));
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(unlitShader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = unlitShader;
            }

            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            else mat.mainTexture = tex;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureMaterial(string path, Shader shader, Color color, float smoothness)
        {
            EnsureFolder(Path.GetDirectoryName(path));
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;

            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        internal static TMP_FontAsset FindDefaultTmpFont()
        {
            string[] guids = AssetDatabase.FindAssets("LiberationSans SDF t:TMP_FontAsset");
            if (guids.Length == 0) guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            foreach (string guid in guids)
            {
                TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (font != null) return font;
            }

            return null;
        }

        internal static void EnsureFolder(string assetFolderPath)
        {
            if (string.IsNullOrEmpty(assetFolderPath)) return;
            string normalized = assetFolderPath.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(normalized)) return;

            string[] parts = normalized.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }
    }
}
