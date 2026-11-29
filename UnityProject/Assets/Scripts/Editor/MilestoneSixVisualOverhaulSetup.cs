using System;
using TileExplorer.Gameplay;
using TileExplorer.Levels;
using TileExplorer.Tiles;
using TileExplorer.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TileExplorer.Editor
{
    /// <summary>
    /// Milestone 6 complete visual overhaul:
    /// imports bespoke 18-tile artwork, 5 scenic vistas, 9 postcards, logo emblem,
    /// generates glossy 9-sliced UI sprites/icons, rebuilds the 18-tile/30-level pack,
    /// and restyles Gameplay, MainMenu, LevelMap, and all modals with cohesive cartoon polish.
    /// </summary>
    public static class MilestoneSixVisualOverhaulSetup
    {
        public const string MatchSparkleMatPath = "Assets/Art/Materials/Mat_MatchSparkle.mat";
        public const string TrayBorderMatPath = "Assets/Art/Materials/Mat_TrayBorder.mat";

        private static readonly string[] BackgroundPaths =
        {
            "Assets/Art/Textures/Backgrounds/Bg_Home_TravelHero.png",
            "Assets/Art/Textures/Backgrounds/Bg_Chapter1_Meadow.png",
            "Assets/Art/Textures/Backgrounds/Bg_Chapter2_Patagonia.png",
            "Assets/Art/Textures/Backgrounds/Bg_Chapter3_RoyalAlpine.png",
            "Assets/Art/Textures/Backgrounds/Bg_WorldMap_Vista.png"
        };

        private static readonly string[] PostcardPaths =
        {
            "Assets/Art/Textures/Postcards/Postcard_01_LavenderFields.png",
            "Assets/Art/Textures/Postcards/Postcard_02_AlpineLakePier.png",
            "Assets/Art/Textures/Postcards/Postcard_03_GardenShore.png",
            "Assets/Art/Textures/Postcards/Postcard_04_WaterfallGorge.png",
            "Assets/Art/Textures/Postcards/Postcard_05_GraniteGlacier.png",
            "Assets/Art/Textures/Postcards/Postcard_06_AutumnCanyon.png",
            "Assets/Art/Textures/Postcards/Postcard_07_GoldenLake.png",
            "Assets/Art/Textures/Postcards/Postcard_08_ChateauRidge.png",
            "Assets/Art/Textures/Postcards/Postcard_09_RoyalTerrace.png"
        };

        private const string LogoSpritePath = "Assets/Art/Textures/UI/UI_TileExplorerLogo.png";

        private struct UiSkinPack
        {
            public Sprite Pill;
            public Sprite Orb;
            public Sprite ModalCard;
            public Sprite Ribbon;
            public Sprite IconCoin;
            public Sprite IconStarGold;
            public Sprite IconStarDim;
            public Sprite IconUndo;
            public Sprite IconRestart;
            public Sprite IconHint;
            public Sprite IconShuffle;
            public Sprite IconHammer;
            public Sprite IconGear;
            public Sprite IconShopCart;
            public Sprite IconBack;
            public Sprite IconLock;
            public Sprite IconGift;
            public Sprite IconProfile;
            public Sprite Logo;
            public TMP_FontAsset Font;
        }

        [MenuItem("TileExplorer/Milestone 6/Apply Complete Art and UI Overhaul")]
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
            // 1. Generate all procedural porcelain textures, shadow textures, VFX sparkles, and 9-slice HUD sprites/icons.
            MilestoneSixUiSpriteGenerator.EnsureMarbleTileTexture();
            MilestoneSixUiSpriteGenerator.EnsureTileDropShadowTexture();
            Texture2D sparkleTex = MilestoneSixUiSpriteGenerator.EnsureSparkleParticleTexture();
            MilestoneSixUiSpriteGenerator.GenerateAllUiSprites();

            // 2. Ensure generated scenic backdrops, postcards, and crest logo are imported cleanly as Sprites.
            ConfigureGeneratedArtImporters();
            Material sparkleMat = EnsureParticleMaterial(sparkleTex);

            // 3. Re-run Milestone 1-5 deterministic project/catalog/scene pipeline (now building 18 tiles + 30 DFS levels).
            MilestoneFiveMonetizationSetup.ExecuteSetup();

            UiSkinPack skin = LoadSkinPack();

            // 4. Visually overhaul every user-facing scene & overlay cleanly.
            UpgradeGameplaySceneVisuals(skin, sparkleMat);
            UpgradeMainMenuSceneVisuals(skin);
            RebuildLevelMapSceneVisuals(skin);
            RestyleBootstrapTestAdVisuals(skin);

            EditorSceneManager.OpenScene(MilestoneOneProjectSetup.BootstrapScenePath, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MilestoneSixVisualOverhaulSetup] Complete 18-tile & full-app visual overhaul applied cleanly.");
        }

        public static void ConfigureGeneratedArtImporters()
        {
            foreach (string path in BackgroundPaths)
            {
                EnsureSpriteImporter(path, maxTextureSize: 2048);
            }

            foreach (string path in PostcardPaths)
            {
                EnsureSpriteImporter(path, maxTextureSize: 512);
            }

            EnsureSpriteImporter(LogoSpritePath, maxTextureSize: 1024);
            AssetDatabase.Refresh();
        }

        private static void EnsureSpriteImporter(string assetPath, int maxTextureSize)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                return;
            }

            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                dirty = true;
            }

            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                dirty = true;
            }

            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                dirty = true;
            }

            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                dirty = true;
            }

            if (importer.maxTextureSize != maxTextureSize)
            {
                importer.maxTextureSize = maxTextureSize;
                dirty = true;
            }

            if (dirty)
            {
                importer.SaveAndReimport();
            }
        }

        private static Material EnsureParticleMaterial(Texture2D sparkleTex)
        {
            MilestoneTwoSandboxSetup.EnsureFolder("Assets/Art");
            MilestoneTwoSandboxSetup.EnsureFolder("Assets/Art/Materials");

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(MatchSparkleMatPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                                ?? Shader.Find("Particles/Standard Unlit")
                                ?? Shader.Find("Sprites/Default");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, MatchSparkleMatPath);
            }

            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 1f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (sparkleTex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", sparkleTex);
                mat.mainTexture = sparkleTex;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static UiSkinPack LoadSkinPack()
        {
            return new UiSkinPack
            {
                Pill = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiTexFolder}/UI_PillButton.png"),
                Orb = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiTexFolder}/UI_CircleOrb.png"),
                ModalCard = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiTexFolder}/UI_ModalCardFrame.png"),
                Ribbon = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiTexFolder}/UI_RibbonBanner.png"),
                IconCoin = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Icon_Coin.png"),
                IconStarGold = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Icon_StarGold.png"),
                IconStarDim = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Icon_StarDim.png"),
                IconUndo = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Icon_Undo.png"),
                IconRestart = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Icon_Restart.png"),
                IconHint = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Icon_Hint.png"),
                IconShuffle = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Icon_Shuffle.png"),
                IconHammer = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Icon_Hammer.png"),
                IconGear = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Icon_Gear.png"),
                IconShopCart = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Icon_ShopCart.png"),
                IconBack = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Icon_Back.png"),
                IconLock = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Icon_Lock.png"),
                IconGift = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Icon_Gift.png"),
                IconProfile = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Icon_Profile.png"),
                Logo = LoadSprite(LogoSpritePath),
                Font = MilestoneTwoSandboxSetup.FindDefaultTmpFont()
            };
        }

        private static Sprite LoadSprite(string path)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // =========================================================================
        // 1. GAMEPLAY SCENE OVERHAUL
        // =========================================================================

        private static void UpgradeGameplaySceneVisuals(UiSkinPack skin, Material sparkleMat)
        {
            Scene scene = EditorSceneManager.OpenScene(MilestoneTwoSandboxSetup.GameplayScenePath, OpenSceneMode.Single);

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = new Color(0.18f, 0.56f, 0.86f, 1f);
                mainCam.farClipPlane = 50f;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.68f, 0.78f, 1f);

            Light sun = Object.FindFirstObjectByType<Light>();
            if (sun != null)
            {
                sun.color = new Color(1f, 0.98f, 0.94f, 1f);
                sun.intensity = 1.25f;
            }

            // Remove opaque slab behind 3D tiles so marble tiles & soft shadows float over scenic vistas
            GameObject boardSurface = GameObject.Find("BoardSurface");
            if (boardSurface != null)
            {
                Object.DestroyImmediate(boardSurface);
            }

            // Scenic chapter background canvas behind all 3D geometry
            GameplayBackdropController backdropController = EnsureScenicBackgroundCanvas(
                "GameplayBackgroundCanvas",
                mainCam,
                planeDistance: 30f,
                LoadSprite(BackgroundPaths[1]),
                new[]
                {
                    LoadSprite(BackgroundPaths[1]),
                    LoadSprite(BackgroundPaths[2]),
                    LoadSprite(BackgroundPaths[3])
                });

            // Style 3D 7-slot Tray Dock with translucent slate + metallic silver trim
            StyleGameplayTrayBar();

            // Pooled particle match sparkle burst controller
            MatchVfxService vfxService = EnsureMatchVfxService(sparkleMat);

            // Upgrade GameplayCanvas HUD, Boosters & Modals
            GameplayHudView hudView = Object.FindFirstObjectByType<GameplayHudView>();
            if (hudView == null)
            {
                throw new InvalidOperationException("GameplayHudView missing in Gameplay.unity.");
            }

            Transform safeRoot = hudView.transform.Find("SafeAreaRoot");
            if (safeRoot == null)
            {
                throw new InvalidOperationException("SafeAreaRoot missing under GameplayCanvas.");
            }

            UpgradeGameplayTopHeader(safeRoot, hudView, skin);
            UpgradeGameplayBoosterOrbs(safeRoot, skin);
            UpgradeGameplayOverlays(safeRoot, hudView, skin);

            GameplaySceneController sceneCtrl = Object.FindFirstObjectByType<GameplaySceneController>();
            if (sceneCtrl != null)
            {
                var so = new SerializedObject(sceneCtrl);
                so.FindProperty("backdropController").objectReferenceValue = backdropController;
                so.FindProperty("matchVfxService").objectReferenceValue = vfxService;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            RestyleTestAdOverlayInScene(skin);
            EditorSceneManager.SaveScene(scene, MilestoneTwoSandboxSetup.GameplayScenePath);
        }

        private static GameplayBackdropController EnsureScenicBackgroundCanvas(
            string canvasName,
            Camera cam,
            float planeDistance,
            Sprite defaultSprite,
            Sprite[] chapterSprites)
        {
            GameObject existing = GameObject.Find(canvasName);
            if (existing != null)
            {
                Object.DestroyImmediate(existing);
            }

            var canvasGo = new GameObject(canvasName);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = planeDistance;
            canvas.sortingOrder = -100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var bgGo = new GameObject("ScenicBackdropImage");
            bgGo.transform.SetParent(canvasGo.transform, false);
            var rect = bgGo.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image img = bgGo.AddComponent<Image>();
            img.sprite = defaultSprite;
            img.color = Color.white;
            img.raycastTarget = false;

            var fitter = bgGo.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 1080f / 1920f;

            GameplayBackdropController ctrl = canvasGo.AddComponent<GameplayBackdropController>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("backdropImage").objectReferenceValue = img;
            if (chapterSprites != null && chapterSprites.Length > 0)
            {
                SerializedProperty arr = so.FindProperty("chapterBackdrops");
                arr.arraySize = chapterSprites.Length;
                for (int i = 0; i < chapterSprites.Length; i++)
                {
                    arr.GetArrayElementAtIndex(i).objectReferenceValue = chapterSprites[i];
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            return ctrl;
        }

        private static void StyleGameplayTrayBar()
        {
            GameObject trayGo = GameObject.Find("TrayBar");
            if (trayGo == null) return;

            Transform trayBaseTf = trayGo.transform.Find("TrayBarBase");
            if (trayBaseTf != null)
            {
                trayBaseTf.localPosition = new Vector3(0f, -0.07f, 0f);
                trayBaseTf.localScale = new Vector3(5.32f, 0.16f, 1.02f);
                MeshRenderer baseRenderer = trayBaseTf.GetComponent<MeshRenderer>();
                if (baseRenderer != null)
                {
                    baseRenderer.receiveShadows = false;
                    baseRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (baseRenderer.sharedMaterial != null)
                    {
                        Material m = baseRenderer.sharedMaterial;
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.06f, 0.22f, 0.34f, 1f));
                        if (m.HasProperty("_Color")) m.SetColor("_Color", new Color(0.06f, 0.22f, 0.34f, 1f));
                        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.55f);
                    }
                }
            }

            // Outer sky-silver metallic bezel framing the 7 tray slots
            Transform oldBorder = trayGo.transform.Find("TrayBorderBezel");
            if (oldBorder != null) Object.DestroyImmediate(oldBorder.gameObject);

            Material borderMat = EnsureSolidUrpMaterial(
                TrayBorderMatPath,
                new Color(0.76f, 0.90f, 0.98f, 1f),
                smoothness: 0.65f);

            GameObject borderGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            borderGo.name = "TrayBorderBezel";
            borderGo.transform.SetParent(trayGo.transform, false);
            borderGo.transform.localPosition = new Vector3(0f, -0.105f, 0f);
            borderGo.transform.localScale = new Vector3(5.52f, 0.13f, 1.20f);
            MeshRenderer borderRend = borderGo.GetComponent<MeshRenderer>();
            borderRend.sharedMaterial = borderMat;
            borderRend.receiveShadows = false;
            borderRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Object.DestroyImmediate(borderGo.GetComponent<BoxCollider>());

            for (int i = 0; i < 7; i++)
            {
                Transform padTf = trayGo.transform.Find($"TraySlotPad_{i:D2}");
                if (padTf == null) continue;
                padTf.localPosition = new Vector3(padTf.localPosition.x, 0.015f, 0f);
                padTf.localScale = new Vector3(0.65f, 0.03f, 0.80f);
                MeshRenderer padRend = padTf.GetComponent<MeshRenderer>();
                if (padRend != null)
                {
                    padRend.receiveShadows = false;
                    padRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (padRend.sharedMaterial != null)
                    {
                        Material pm = padRend.sharedMaterial;
                        if (pm.HasProperty("_BaseColor")) pm.SetColor("_BaseColor", new Color(0.04f, 0.14f, 0.24f, 1f));
                        if (pm.HasProperty("_Color")) pm.SetColor("_Color", new Color(0.04f, 0.14f, 0.24f, 1f));
                        if (pm.HasProperty("_Smoothness")) pm.SetFloat("_Smoothness", 0.35f);
                    }
                }
            }
        }

        private static MatchVfxService EnsureMatchVfxService(Material sparkleMat)
        {
            MatchVfxService vfx = Object.FindFirstObjectByType<MatchVfxService>();
            if (vfx == null)
            {
                var go = new GameObject("[MatchVfxService]");
                vfx = go.AddComponent<MatchVfxService>();
            }

            var so = new SerializedObject(vfx);
            so.FindProperty("particleMaterial").objectReferenceValue = sparkleMat;
            so.FindProperty("particlesPerBurst").intValue = 22;
            so.ApplyModifiedPropertiesWithoutUndo();
            return vfx;
        }

        private static void UpgradeGameplayTopHeader(Transform safeRoot, GameplayHudView hudView, UiSkinPack skin)
        {
            Transform topBar = safeRoot.Find("TopHeader");
            if (topBar == null) return;

            RepositionRect(topBar, new Vector2(0.025f, 0.905f), new Vector2(0.975f, 0.982f));
            Image topBg = topBar.GetComponent<Image>();
            if (topBg != null)
            {
                topBg.color = new Color(0f, 0f, 0f, 0f);
                topBg.raycastTarget = false;
            }

            // 1. Left Circular Back Button (LevelMap)
            Transform oldBack = topBar.Find("BackMapButton");
            if (oldBack != null) Object.DestroyImmediate(oldBack.gameObject);
            Button backBtn = CreateCircularIconOrbButton(
                "BackMapButton", topBar,
                anchorMin: new Vector2(0.005f, 0.10f), anchorMax: new Vector2(0.115f, 0.90f),
                orbSprite: skin.Orb, iconSprite: skin.IconBack,
                orbColor: new Color(0.16f, 0.50f, 0.84f, 0.98f));

            // 2. Left Circular Settings/Pause Button
            Transform pauseTf = topBar.Find("PauseButton");
            if (pauseTf != null)
            {
                ConvertExistingButtonToIconOrb(
                    pauseTf,
                    new Vector2(0.125f, 0.10f), new Vector2(0.235f, 0.90f),
                    skin.Orb, skin.IconGear, new Color(0.16f, 0.50f, 0.84f, 0.98f));
            }

            // 3. Center Level Title + Progress Subtitle with high-contrast shadow
            Transform titleTf = topBar.Find("LevelTitle");
            if (titleTf != null)
            {
                RepositionRect(titleTf, new Vector2(0.242f, 0.42f), new Vector2(0.678f, 0.96f));
                TMP_Text t = titleTf.GetComponent<TMP_Text>();
                if (t != null)
                {
                    t.alignment = TextAlignmentOptions.Center;
                    t.enableAutoSizing = true;
                    t.fontSizeMin = 20f;
                    t.fontSizeMax = 32f;
                    t.fontSize = 32f;
                    t.fontStyle = FontStyles.Bold;
                    t.color = Color.white;
                    t.textWrappingMode = TextWrappingModes.NoWrap;
                    t.overflowMode = TextOverflowModes.Ellipsis;
                    AddCrispTextShadow(t.gameObject);
                }
            }

            Transform progTf = topBar.Find("ProgressLabel");
            if (progTf != null)
            {
                RepositionRect(progTf, new Vector2(0.245f, 0.04f), new Vector2(0.675f, 0.44f));
                TMP_Text p = progTf.GetComponent<TMP_Text>();
                if (p != null)
                {
                    p.alignment = TextAlignmentOptions.Center;
                    p.fontSize = 23f;
                    p.fontStyle = FontStyles.Bold;
                    p.color = new Color(0.95f, 0.98f, 1f, 0.98f);
                    p.textWrappingMode = TextWrappingModes.NoWrap;
                    AddCrispTextShadow(p.gameObject);
                }
            }

            // 4. Right Coin Balance Pill
            Transform oldCoinPill = topBar.Find("CoinPill");
            if (oldCoinPill != null) Object.DestroyImmediate(oldCoinPill.gameObject);
            GameObject coinPill = MilestoneTwoSandboxSetup.CreateUiPanel(
                "CoinPill", topBar,
                new Vector2(0.685f, 0.14f), new Vector2(0.880f, 0.86f),
                new Color(0.06f, 0.18f, 0.30f, 0.90f), skin.Pill);
            CreateFixedIcon("CoinIcon", coinPill.transform, new Vector2(0.06f, 0.14f), new Vector2(0.36f, 0.86f), skin.IconCoin, Color.white);
            TMP_Text coinsLabel = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "CoinsLabel", coinPill.transform,
                new Vector2(0.38f, 0.08f), new Vector2(0.94f, 0.92f),
                "100", 26f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
            AddCrispTextShadow(coinsLabel.gameObject);

            // 5. Top-Right Circular Restart Orb
            Transform restartTf = topBar.Find("RestartButton");
            if (restartTf != null)
            {
                ConvertExistingButtonToIconOrb(
                    restartTf,
                    new Vector2(0.890f, 0.10f), new Vector2(0.995f, 0.90f),
                    skin.Orb, skin.IconRestart, new Color(0.18f, 0.58f, 0.78f, 0.98f));
            }

            var hudSo = new SerializedObject(hudView);
            hudSo.FindProperty("backButton").objectReferenceValue = backBtn;
            hudSo.FindProperty("coinsLabel").objectReferenceValue = coinsLabel;
            hudSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void UpgradeGameplayBoosterOrbs(Transform safeRoot, UiSkinPack skin)
        {
            Transform boosterBar = safeRoot.Find("BoosterBar");
            if (boosterBar == null) return;

            RepositionRect(boosterBar, new Vector2(0.04f, 0.018f), new Vector2(0.96f, 0.155f));
            Image barBg = boosterBar.GetComponent<Image>();
            if (barBg != null)
            {
                barBg.color = new Color(0f, 0f, 0f, 0f);
                barBg.raycastTarget = false;
            }

            (string btnName, string badgeName, string labelText, Color color, Sprite icon, Vector2 aMin, Vector2 aMax)[] specs =
            {
                ("HintButton", "HintBadge", "Hint", new Color(0.96f, 0.66f, 0.16f, 1f), skin.IconHint, new Vector2(0.03f, 0.16f), new Vector2(0.24f, 0.96f)),
                ("UndoButton", "UndoBadge", "Undo", new Color(0.18f, 0.60f, 0.90f, 1f), skin.IconUndo, new Vector2(0.275f, 0.16f), new Vector2(0.485f, 0.96f)),
                ("ShuffleButton", "ShuffleBadge", "Shuffle", new Color(0.20f, 0.74f, 0.48f, 1f), skin.IconShuffle, new Vector2(0.515f, 0.16f), new Vector2(0.725f, 0.96f)),
                ("HammerButton", "HammerBadge", "Hammer", new Color(0.88f, 0.34f, 0.30f, 1f), skin.IconHammer, new Vector2(0.76f, 0.16f), new Vector2(0.97f, 0.96f))
            };

            foreach (var spec in specs)
            {
                Transform btnTf = boosterBar.Find(spec.btnName);
                if (btnTf == null) continue;

                ConvertExistingButtonToIconOrb(btnTf, spec.aMin, spec.aMax, skin.Orb, spec.icon, spec.color);

                // Clean pill label anchored cleanly under each orb
                Transform oldBadge = boosterBar.Find(spec.badgeName);
                if (oldBadge != null) Object.DestroyImmediate(oldBadge.gameObject);

                float midX = (spec.aMin.x + spec.aMax.x) * 0.5f;
                GameObject badgePill = MilestoneTwoSandboxSetup.CreateUiPanel(
                    spec.badgeName, boosterBar,
                    new Vector2(midX - 0.105f, 0.00f), new Vector2(midX + 0.105f, 0.27f),
                    new Color(0.06f, 0.16f, 0.28f, 0.94f), skin.Pill);
                badgePill.GetComponent<Image>().raycastTarget = false;

                TMP_Text badgeTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                    "BadgeText", badgePill.transform,
                    new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f),
                    spec.labelText, 22f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
                badgeTxt.raycastTarget = false;
                AddCrispTextShadow(badgeTxt.gameObject);
            }
        }

        private static void UpgradeGameplayOverlays(Transform safeRoot, GameplayHudView hudView, UiSkinPack skin)
        {
            Transform hammerBanner = safeRoot.Find("HammerBanner");
            if (hammerBanner != null)
            {
                RepositionRect(hammerBanner, new Vector2(0.06f, 0.82f), new Vector2(0.94f, 0.885f));
                ApplyImageSkin(hammerBanner.GetComponent<Image>(), skin.Pill, new Color(0.86f, 0.26f, 0.24f, 0.96f));
                AddCrispTextShadow(hammerBanner.Find("HammerBannerText")?.gameObject);
            }

            // Pause Modal Card
            Transform pauseOverlay = safeRoot.Find("PauseOverlay");
            if (pauseOverlay != null)
            {
                Transform pauseCard = pauseOverlay.Find("PauseCard");
                if (pauseCard != null)
                {
                    ApplyImageSkin(pauseCard.GetComponent<Image>(), skin.ModalCard, new Color(0.10f, 0.22f, 0.36f, 0.98f));
                    AddTopRibbonToCard(pauseCard, "PauseRibbon", skin.Ribbon, new Color(0.20f, 0.58f, 0.90f, 1f),
                        "Paused", skin.Font, 44f, new Vector2(0.16f, 0.86f), new Vector2(0.84f, 1.03f));
                    HideElement(pauseCard.Find("PauseTitle"));
                    StyleButton(pauseCard.Find("ResumeButton"), skin.Pill, new Color(0.18f, 0.76f, 0.42f, 1f));
                    StyleButton(pauseCard.Find("PauseSoundButton"), skin.Pill, new Color(0.20f, 0.52f, 0.84f, 1f));
                    StyleButton(pauseCard.Find("PauseHapticsButton"), skin.Pill, new Color(0.20f, 0.52f, 0.84f, 1f));
                    StyleButton(pauseCard.Find("PauseRestartButton"), skin.Pill, new Color(0.24f, 0.60f, 0.86f, 1f));
                    StyleButton(pauseCard.Find("PauseMapButton"), skin.Pill, new Color(0.32f, 0.44f, 0.58f, 1f));
                }
            }

            // Outcome Modal Card with 3 actual Star Badges + Ribbon Banner
            Transform outcomeOverlay = safeRoot.Find("OutcomeOverlay");
            if (outcomeOverlay != null)
            {
                Transform card = outcomeOverlay.Find("OutcomeCard");
                if (card != null)
                {
                    RepositionRect(card, new Vector2(0.06f, 0.17f), new Vector2(0.94f, 0.82f));
                    ApplyImageSkin(card.GetComponent<Image>(), skin.ModalCard, new Color(0.10f, 0.22f, 0.36f, 0.98f));

                    // Ribbon header sitting across top edge
                    Transform oldRib = card.Find("OutcomeRibbon");
                    if (oldRib != null) Object.DestroyImmediate(oldRib.gameObject);
                    GameObject ribbon = MilestoneTwoSandboxSetup.CreateUiPanel(
                        "OutcomeRibbon", card,
                        new Vector2(0.10f, 0.86f), new Vector2(0.90f, 1.02f),
                        new Color(0.14f, 0.44f, 0.82f, 1f), skin.Ribbon);
                    ribbon.GetComponent<Image>().raycastTarget = false;

                    RepositionRect(card.Find("OutcomeTitle"), new Vector2(0.14f, 0.87f), new Vector2(0.86f, 1.01f));
                    card.Find("OutcomeTitle")?.SetAsLastSibling();
                    AddCrispTextShadow(card.Find("OutcomeTitle")?.gameObject);

                    // 3 Gold/Dim Star Icons Row
                    Transform oldRow = card.Find("OutcomeStarsRow");
                    if (oldRow != null) Object.DestroyImmediate(oldRow.gameObject);
                    var starsRow = new GameObject("OutcomeStarsRow");
                    starsRow.transform.SetParent(card, false);
                    var srRect = starsRow.AddComponent<RectTransform>();
                    srRect.anchorMin = new Vector2(0.16f, 0.70f);
                    srRect.anchorMax = new Vector2(0.84f, 0.85f);
                    srRect.offsetMin = Vector2.zero;
                    srRect.offsetMax = Vector2.zero;

                    var starImgs = new Image[3];
                    for (int s = 0; s < 3; s++)
                    {
                        float cx = 0.20f + s * 0.30f;
                        float scale = s == 1 ? 0.17f : 0.14f;
                        float lift = s == 1 ? 0.08f : 0.0f;
                        Image sImg = CreateFixedIcon(
                            $"Star_{s}", starsRow.transform,
                            new Vector2(cx - scale, 0.06f + lift), new Vector2(cx + scale, 0.90f + lift),
                            skin.IconStarGold, Color.white);
                        starImgs[s] = sImg;
                    }

                    RepositionRect(card.Find("OutcomeStars"), new Vector2(0.12f, 0.64f), new Vector2(0.88f, 0.70f));
                    TMP_Text starsTxt = card.Find("OutcomeStars")?.GetComponent<TMP_Text>();
                    if (starsTxt != null) starsTxt.fontSize = 26f;

                    RepositionRect(card.Find("OutcomeDetail"), new Vector2(0.08f, 0.54f), new Vector2(0.92f, 0.635f));
                    RepositionRect(card.Find("OutcomeReward"), new Vector2(0.12f, 0.45f), new Vector2(0.88f, 0.535f));

                    StyleButton(card.Find("NextLevelButton"), skin.Pill, new Color(0.16f, 0.78f, 0.42f, 1f));
                    StyleButton(card.Find("RewardedContinueButton"), skin.Pill, new Color(0.18f, 0.72f, 0.46f, 1f));
                    StyleButton(card.Find("RewardedBonusCoinsButton"), skin.Pill, new Color(0.92f, 0.60f, 0.14f, 1f));
                    StyleButton(card.Find("PlayAgainButton"), skin.Pill, new Color(0.20f, 0.54f, 0.86f, 1f));
                    StyleButton(card.Find("OutcomeMapButton"), skin.Pill, new Color(0.30f, 0.42f, 0.56f, 1f));

                    var hudSo = new SerializedObject(hudView);
                    hudSo.FindProperty("outcomeStarsRowRoot").objectReferenceValue = starsRow;
                    SerializedProperty sp = hudSo.FindProperty("outcomeStarIcons");
                    sp.arraySize = 3;
                    for (int s = 0; s < 3; s++)
                    {
                        sp.GetArrayElementAtIndex(s).objectReferenceValue = starImgs[s];
                    }
                    hudSo.FindProperty("goldStarSprite").objectReferenceValue = skin.IconStarGold;
                    hudSo.FindProperty("dimStarSprite").objectReferenceValue = skin.IconStarDim;
                    hudSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        // =========================================================================
        // 2. MAIN MENU VISUAL OVERHAUL
        // =========================================================================

        private static void UpgradeMainMenuSceneVisuals(UiSkinPack skin)
        {
            Scene scene = EditorSceneManager.OpenScene(MilestoneThreeProjectSetup.MainMenuScenePath, OpenSceneMode.Single);

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = new Color(0.16f, 0.52f, 0.84f, 1f);
                mainCam.farClipPlane = 50f;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.68f, 0.78f, 1f);

            // Scenic home travel lake backdrop behind the 3 rotating porcelain showcase tiles
            EnsureScenicBackgroundCanvas(
                "MainMenuBackgroundCanvas",
                mainCam,
                planeDistance: 14f,
                LoadSprite(BackgroundPaths[0]),
                chapterSprites: null);

            MainMenuController menuCtrl = Object.FindFirstObjectByType<MainMenuController>();
            if (menuCtrl == null)
            {
                throw new InvalidOperationException("MainMenuController missing in MainMenu.unity.");
            }

            // Use bright showcase tiles (Frog, CottonCandy, Butterfly) framed cleanly in the center gap
            TileCatalogSO catalog = AssetDatabase.LoadAssetAtPath<TileCatalogSO>(MilestoneTwoSandboxSetup.TileCatalogPath);
            int[] heroTypes = { 0, 2, 5 };
            for (int i = 0; i < 3; i++)
            {
                GameObject tileGo = GameObject.Find($"ShowcaseTile_{i}");
                if (tileGo == null) continue;
                tileGo.transform.position = new Vector3((i - 1) * 1.12f, i == 1 ? 0.12f : -0.10f, i == 1 ? 0.25f : -0.05f);
                tileGo.transform.localScale = Vector3.one * 0.86f;
                Transform dropShadow = tileGo.transform.Find("VisualRoot/DropShadow");
                if (dropShadow != null) dropShadow.gameObject.SetActive(false);
                TileView tv = tileGo.GetComponent<TileView>();
                if (tv != null && catalog != null)
                {
                    tv.Bind(i + 1, catalog.GetOrDefault(heroTypes[i]));
                }
            }

            Transform safeRoot = menuCtrl.transform.Find("SafeAreaRoot");
            if (safeRoot == null)
            {
                throw new InvalidOperationException("SafeAreaRoot missing under MainMenuCanvas.");
            }

            // Top stats bar -> sleek translucent pills + gold star/coin icons + gear orb
            Transform topBar = safeRoot.Find("TopStatsBar");
            if (topBar != null)
            {
                RepositionRect(topBar, new Vector2(0.03f, 0.91f), new Vector2(0.97f, 0.98f));
                Image bg = topBar.GetComponent<Image>();
                if (bg != null)
                {
                    bg.color = new Color(0f, 0f, 0f, 0f);
                    bg.raycastTarget = false;
                }

                Transform oldStarPill = topBar.Find("StarsPillBg");
                if (oldStarPill != null) Object.DestroyImmediate(oldStarPill.gameObject);
                GameObject starsPill = MilestoneTwoSandboxSetup.CreateUiPanel(
                    "StarsPillBg", topBar,
                    new Vector2(0.00f, 0.12f), new Vector2(0.41f, 0.88f),
                    new Color(0.06f, 0.18f, 0.30f, 0.88f), skin.Pill);
                starsPill.GetComponent<Image>().raycastTarget = false;
                CreateFixedIcon("StarIcon", starsPill.transform, new Vector2(0.05f, 0.14f), new Vector2(0.22f, 0.86f), skin.IconStarGold, Color.white);

                Transform starsSummary = topBar.Find("StarsSummary");
                if (starsSummary != null)
                {
                    starsSummary.SetParent(starsPill.transform, false);
                    RepositionRect(starsSummary, new Vector2(0.24f, 0.06f), new Vector2(0.96f, 0.94f));
                    TMP_Text st = starsSummary.GetComponent<TMP_Text>();
                    if (st != null)
                    {
                        st.alignment = TextAlignmentOptions.Center;
                        st.fontSize = 24f;
                        st.color = new Color(1f, 0.92f, 0.56f, 1f);
                        AddCrispTextShadow(st.gameObject);
                    }
                }

                Transform oldCoinPill = topBar.Find("CoinsPillBg");
                if (oldCoinPill != null) Object.DestroyImmediate(oldCoinPill.gameObject);
                GameObject coinsPill = MilestoneTwoSandboxSetup.CreateUiPanel(
                    "CoinsPillBg", topBar,
                    new Vector2(0.43f, 0.12f), new Vector2(0.84f, 0.88f),
                    new Color(0.06f, 0.18f, 0.30f, 0.88f), skin.Pill);
                coinsPill.GetComponent<Image>().raycastTarget = false;
                CreateFixedIcon("CoinIcon", coinsPill.transform, new Vector2(0.05f, 0.14f), new Vector2(0.22f, 0.86f), skin.IconCoin, Color.white);

                Transform coinsSummary = topBar.Find("CoinsSummary");
                if (coinsSummary != null)
                {
                    coinsSummary.SetParent(coinsPill.transform, false);
                    RepositionRect(coinsSummary, new Vector2(0.24f, 0.06f), new Vector2(0.96f, 0.94f));
                    TMP_Text ct = coinsSummary.GetComponent<TMP_Text>();
                    if (ct != null)
                    {
                        ct.alignment = TextAlignmentOptions.Center;
                        ct.fontSize = 24f;
                        ct.color = Color.white;
                        AddCrispTextShadow(ct.gameObject);
                    }
                }

                Transform settingsTf = topBar.Find("SettingsButton");
                if (settingsTf != null)
                {
                    ConvertExistingButtonToIconOrb(
                        settingsTf,
                        new Vector2(0.865f, 0.08f), new Vector2(0.99f, 0.92f),
                        skin.Orb, skin.IconGear, new Color(0.16f, 0.50f, 0.84f, 0.98f));
                }
            }

            // Replace plain text header with stylized Tile Explorer Crest Emblem + Chapter pill
            HideElement(safeRoot.Find("TitleText"));
            HideElement(safeRoot.Find("SubtitleText"));
            Transform oldCrest = safeRoot.Find("TileExplorerLogo");
            if (oldCrest != null) Object.DestroyImmediate(oldCrest.gameObject);
            if (skin.Logo != null)
            {
                Image crestImg = CreateFixedIcon(
                    "TileExplorerLogo", safeRoot,
                    new Vector2(0.12f, 0.695f), new Vector2(0.88f, 0.90f),
                    skin.Logo, Color.white);
                crestImg.transform.SetAsFirstSibling();
            }

            Transform oldStagePill = safeRoot.Find("StagePillBg");
            if (oldStagePill != null) Object.DestroyImmediate(oldStagePill.gameObject);
            Transform stageTf = safeRoot.Find("StageLabel");
            if (stageTf != null)
            {
                GameObject stagePill = MilestoneTwoSandboxSetup.CreateUiPanel(
                    "StagePillBg", safeRoot,
                    new Vector2(0.18f, 0.640f), new Vector2(0.82f, 0.690f),
                    new Color(0.08f, 0.22f, 0.36f, 0.86f), skin.Pill);
                stagePill.GetComponent<Image>().raycastTarget = false;
                stagePill.transform.SetSiblingIndex(2);
                stageTf.SetParent(stagePill.transform, false);
                RepositionRect(stageTf, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));
                TMP_Text stLbl = stageTf.GetComponent<TMP_Text>();
                if (stLbl != null)
                {
                    stLbl.fontSize = 24f;
                    stLbl.fontStyle = FontStyles.Bold;
                    stLbl.color = new Color(0.96f, 0.98f, 1f, 1f);
                    AddCrispTextShadow(stLbl.gameObject);
                }
            }

            // Action Dock Buttons
            Transform playTf = safeRoot.Find("PlayButton");
            if (playTf != null)
            {
                StyleButton(playTf, skin.Pill, new Color(0.16f, 0.78f, 0.42f, 1f), addShadow: true);
                AddCrispTextShadow(playTf.GetComponentInChildren<TMP_Text>()?.gameObject);
            }

            Transform mapTf = safeRoot.Find("LevelMapButton");
            if (mapTf != null)
            {
                StyleButton(mapTf, skin.Pill, new Color(0.16f, 0.54f, 0.88f, 1f), addShadow: true);
                AddCrispTextShadow(mapTf.GetComponentInChildren<TMP_Text>()?.gameObject);
            }

            StyleIconActionButton(safeRoot.Find("ShopButton"), skin.Pill, skin.IconShopCart, new Color(0.90f, 0.54f, 0.14f, 1f));
            StyleIconActionButton(safeRoot.Find("DailyRewardsButton"), skin.Pill, skin.IconGift, new Color(0.16f, 0.68f, 0.58f, 1f));
            StyleIconActionButton(safeRoot.Find("ProfileSyncButton"), skin.Pill, skin.IconProfile, new Color(0.14f, 0.32f, 0.50f, 0.95f));

            // Restyle all Modals on MainMenu
            RestyleMenuModals(safeRoot, skin);
            RestyleTestAdOverlayInScene(skin);

            EditorSceneManager.SaveScene(scene, MilestoneThreeProjectSetup.MainMenuScenePath);
        }

        private static void RestyleMenuModals(Transform safeRoot, UiSkinPack skin)
        {
            Color cardTint = new Color(0.10f, 0.22f, 0.36f, 0.98f);

            // Settings Modal
            Transform settingsOverlay = safeRoot.Find("SettingsOverlay");
            Transform settingsCard = settingsOverlay != null ? settingsOverlay.Find("SettingsCard") : null;
            if (settingsCard != null)
            {
                ApplyImageSkin(settingsCard.GetComponent<Image>(), skin.ModalCard, cardTint);
                StyleButton(settingsCard.Find("SoundToggleButton"), skin.Pill, new Color(0.18f, 0.54f, 0.86f, 1f));
                StyleButton(settingsCard.Find("HapticsToggleButton"), skin.Pill, new Color(0.18f, 0.54f, 0.86f, 1f));
                StyleButton(settingsCard.Find("ResetProgressButton"), skin.Pill, new Color(0.84f, 0.30f, 0.28f, 1f));
                StyleButton(settingsCard.Find("PrivacyConsentButton"), skin.Pill, new Color(0.24f, 0.44f, 0.68f, 1f));
                StyleButton(settingsCard.Find("CloseSettingsButton"), skin.Pill, new Color(0.30f, 0.42f, 0.56f, 1f));
            }

            // Profile Modal
            Transform profileOverlay = safeRoot.Find("ProfileOverlay");
            Transform profileCard = profileOverlay != null ? profileOverlay.Find("ProfileCard") : null;
            if (profileCard != null)
            {
                ApplyImageSkin(profileCard.GetComponent<Image>(), skin.ModalCard, cardTint);
                StyleButton(profileCard.Find("SaveNameButton"), skin.Pill, new Color(0.18f, 0.68f, 0.44f, 1f));
                StyleButton(profileCard.Find("GuestSignInButton"), skin.Pill, new Color(0.20f, 0.52f, 0.86f, 1f));
                StyleButton(profileCard.Find("LinkEmailButton"), skin.Pill, new Color(0.86f, 0.56f, 0.16f, 1f));
                StyleButton(profileCard.Find("SignInButton"), skin.Pill, new Color(0.18f, 0.68f, 0.44f, 1f));
                StyleButton(profileCard.Find("SignUpButton"), skin.Pill, new Color(0.22f, 0.48f, 0.82f, 1f));
                StyleButton(profileCard.Find("SyncNowButton"), skin.Pill, new Color(0.18f, 0.56f, 0.74f, 1f));
                StyleButton(profileCard.Find("SignOutButton"), skin.Pill, new Color(0.76f, 0.28f, 0.28f, 1f));
                StyleButton(profileCard.Find("CloseProfileButton"), skin.Pill, new Color(0.30f, 0.42f, 0.56f, 1f));
            }

            // Shop Modal
            Transform shopOverlay = safeRoot.Find("ShopOverlay");
            Transform shopCard = shopOverlay != null ? shopOverlay.Find("ShopCard") : null;
            if (shopCard != null)
            {
                ApplyImageSkin(shopCard.GetComponent<Image>(), skin.ModalCard, cardTint);
                StyleButton(shopCard.Find("WatchRewardedAdButton"), skin.Pill, new Color(0.16f, 0.74f, 0.44f, 1f));
                StyleButton(shopCard.Find("BuyHintButton"), skin.Pill, new Color(0.92f, 0.60f, 0.16f, 1f));
                StyleButton(shopCard.Find("BuyUndoButton"), skin.Pill, new Color(0.20f, 0.56f, 0.86f, 1f));
                StyleButton(shopCard.Find("BuyShuffleButton"), skin.Pill, new Color(0.20f, 0.70f, 0.48f, 1f));
                StyleButton(shopCard.Find("BuyHammerButton"), skin.Pill, new Color(0.84f, 0.32f, 0.30f, 1f));
                StyleButton(shopCard.Find("BuyAdFreeButton"), skin.Pill, new Color(0.56f, 0.34f, 0.78f, 1f));
                StyleButton(shopCard.Find("BuyPlusMonthlyButton"), skin.Pill, new Color(0.18f, 0.48f, 0.82f, 1f));
                StyleButton(shopCard.Find("BuyPlusYearlyButton"), skin.Pill, new Color(0.16f, 0.60f, 0.72f, 1f));
                StyleButton(shopCard.Find("BuyCoins500Button"), skin.Pill, new Color(0.18f, 0.40f, 0.66f, 1f));
                StyleButton(shopCard.Find("BuyCoins1500Button"), skin.Pill, new Color(0.18f, 0.40f, 0.66f, 1f));
                StyleButton(shopCard.Find("BuyCoins4000Button"), skin.Pill, new Color(0.18f, 0.40f, 0.66f, 1f));
                StyleButton(shopCard.Find("BuyCoins10000Button"), skin.Pill, new Color(0.18f, 0.40f, 0.66f, 1f));
                StyleButton(shopCard.Find("BuyBoosterPackButton"), skin.Pill, new Color(0.86f, 0.50f, 0.16f, 1f));
                StyleButton(shopCard.Find("RestorePurchasesButton"), skin.Pill, new Color(0.22f, 0.46f, 0.68f, 1f));
                StyleButton(shopCard.Find("CloseShopButton"), skin.Pill, new Color(0.30f, 0.42f, 0.56f, 1f));
            }

            // Daily Rewards Modal
            Transform dailyOverlay = safeRoot.Find("DailyRewardsOverlay");
            Transform dailyCard = dailyOverlay != null ? dailyOverlay.Find("DailyRewardsCard") : null;
            if (dailyCard != null)
            {
                ApplyImageSkin(dailyCard.GetComponent<Image>(), skin.ModalCard, cardTint);
                for (int d = 1; d <= 7; d++)
                {
                    Transform slot = dailyCard.Find($"DaySlot_{d}");
                    if (slot != null)
                    {
                        ApplyImageSkin(slot.GetComponent<Image>(), skin.ModalCard, new Color(0.16f, 0.30f, 0.46f, 1f));
                    }
                }

                StyleButton(dailyCard.Find("ClaimDailyButton"), skin.Pill, new Color(0.18f, 0.74f, 0.42f, 1f));
                StyleButton(dailyCard.Find("CloseDailyButton"), skin.Pill, new Color(0.30f, 0.42f, 0.56f, 1f));
            }
        }

        // =========================================================================
        // 3. WORLD MAP (POSTCARDS + 30 LEVELS) VISUAL OVERHAUL
        // =========================================================================

        private static void RebuildLevelMapSceneVisuals(UiSkinPack skin)
        {
            Scene scene = EditorSceneManager.OpenScene(MilestoneThreeProjectSetup.LevelMapScenePath, OpenSceneMode.Single);

            LevelMapController mapCtrl = Object.FindFirstObjectByType<LevelMapController>();
            if (mapCtrl == null)
            {
                throw new InvalidOperationException("LevelMapController missing in LevelMap.unity.");
            }

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = new Color(0.12f, 0.42f, 0.78f, 1f);
            }

            Canvas mapCanvas = mapCtrl.GetComponent<Canvas>();
            if (mapCanvas != null)
            {
                // Full-screen alpine vista image behind SafeAreaRoot
                Transform oldBg = mapCanvas.transform.Find("WorldMapBackdrop");
                if (oldBg != null) Object.DestroyImmediate(oldBg.gameObject);

                var bgGo = new GameObject("WorldMapBackdrop");
                bgGo.transform.SetParent(mapCanvas.transform, false);
                bgGo.transform.SetAsFirstSibling();
                var bgRect = bgGo.AddComponent<RectTransform>();
                bgRect.anchorMin = Vector2.zero;
                bgRect.anchorMax = Vector2.one;
                bgRect.offsetMin = Vector2.zero;
                bgRect.offsetMax = Vector2.zero;
                Image bgImg = bgGo.AddComponent<Image>();
                bgImg.sprite = LoadSprite(BackgroundPaths[4]);
                bgImg.color = Color.white;
                bgImg.raycastTarget = false;
                var fitter = bgGo.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = 1080f / 1920f;
            }

            Transform safeRoot = mapCtrl.transform.Find("SafeAreaRoot");
            if (safeRoot == null)
            {
                throw new InvalidOperationException("SafeAreaRoot missing under LevelMapCanvas.");
            }

            // Top Header with circular Back orb, center Crest Emblem, and right Star/Coin pills
            Transform header = safeRoot.Find("MapHeader");
            if (header != null)
            {
                RepositionRect(header, new Vector2(0.025f, 0.875f), new Vector2(0.975f, 0.985f));
                Image hdrBg = header.GetComponent<Image>();
                if (hdrBg != null)
                {
                    hdrBg.color = new Color(0f, 0f, 0f, 0f);
                    hdrBg.raycastTarget = false;
                }

                Transform backTf = header.Find("BackButton");
                if (backTf != null)
                {
                    ConvertExistingButtonToIconOrb(
                        backTf,
                        new Vector2(0.01f, 0.24f), new Vector2(0.135f, 0.88f),
                        skin.Orb, skin.IconBack, new Color(0.16f, 0.50f, 0.84f, 0.98f));
                }

                HideElement(header.Find("MapTitle"));
                Transform oldCrest = header.Find("MapLogo");
                if (oldCrest != null) Object.DestroyImmediate(oldCrest.gameObject);
                if (skin.Logo != null)
                {
                    CreateFixedIcon("MapLogo", header, new Vector2(0.24f, 0.04f), new Vector2(0.72f, 0.98f), skin.Logo, Color.white);
                }

                Transform oldSummary = header.Find("MapStatsPill");
                if (oldSummary != null) Object.DestroyImmediate(oldSummary.gameObject);
                GameObject statsPill = MilestoneTwoSandboxSetup.CreateUiPanel(
                    "MapStatsPill", header,
                    new Vector2(0.73f, 0.14f), new Vector2(0.995f, 0.88f),
                    new Color(0.06f, 0.18f, 0.30f, 0.90f), skin.Pill);
                statsPill.GetComponent<Image>().raycastTarget = false;
                CreateFixedIcon("StarIcon", statsPill.transform, new Vector2(0.05f, 0.54f), new Vector2(0.22f, 0.90f), skin.IconStarGold, Color.white);
                CreateFixedIcon("CoinIcon", statsPill.transform, new Vector2(0.05f, 0.10f), new Vector2(0.22f, 0.46f), skin.IconCoin, Color.white);

                Transform starsTf = header.Find("StarsLabel");
                if (starsTf != null)
                {
                    starsTf.SetParent(statsPill.transform, false);
                    RepositionRect(starsTf, new Vector2(0.24f, 0.50f), new Vector2(0.95f, 0.94f));
                    TMP_Text st = starsTf.GetComponent<TMP_Text>();
                    if (st != null)
                    {
                        st.fontSize = 20f;
                        st.alignment = TextAlignmentOptions.Right;
                        st.color = new Color(1f, 0.92f, 0.56f, 1f);
                        AddCrispTextShadow(st.gameObject);
                    }
                }

                Transform coinsTf = header.Find("CoinsLabel");
                if (coinsTf != null)
                {
                    coinsTf.SetParent(statsPill.transform, false);
                    RepositionRect(coinsTf, new Vector2(0.24f, 0.06f), new Vector2(0.95f, 0.50f));
                    TMP_Text ct = coinsTf.GetComponent<TMP_Text>();
                    if (ct != null)
                    {
                        ct.fontSize = 20f;
                        ct.alignment = TextAlignmentOptions.Right;
                        ct.color = Color.white;
                        AddCrispTextShadow(ct.gameObject);
                    }
                }
            }

            // Rebuild Content cards cleanly with Destination Postcards + Styled LevelNodeViews
            Transform scrollTf = safeRoot.Find("MapScrollView");
            RepositionRect(scrollTf, new Vector2(0.02f, 0.015f), new Vector2(0.98f, 0.868f));
            Transform contentTf = scrollTf != null ? scrollTf.Find("Viewport/Content") : null;
            if (contentTf == null)
            {
                throw new InvalidOperationException("MapScrollView/Viewport/Content missing in LevelMap.unity.");
            }

            for (int i = contentTf.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(contentTf.GetChild(i).gameObject);
            }

            string[] countryTitles = { "Meadow France", "Patagonia Falls", "Royal Alpine Citadel" };
            string[] levelRanges = { "Level 1 - 10", "Level 11 - 20", "Level 21 - 30" };
            int[] postcardUnlockThresholds = { 1, 4, 8, 11, 14, 18, 21, 24, 28 };

            var nodes = new LevelNodeView[CuratedLevelPackBuilder.TotalLevelCount];
            var postcardBindings = new LevelMapController.PostcardSlotBinding[9];

            for (int c = 0; c < 3; c++)
            {
                GameObject chapterCard = new GameObject($"Chapter_{c + 1}");
                chapterCard.transform.SetParent(contentTf, false);
                Image cardImg = chapterCard.AddComponent<Image>();
                cardImg.sprite = skin.ModalCard;
                cardImg.type = skin.ModalCard != null ? Image.Type.Sliced : Image.Type.Simple;
                cardImg.color = new Color(0.12f, 0.46f, 0.78f, 0.88f);

                VerticalLayoutGroup cardVlg = chapterCard.AddComponent<VerticalLayoutGroup>();
                cardVlg.padding = new RectOffset(22, 22, 22, 24);
                cardVlg.spacing = 16f;
                cardVlg.childControlWidth = true;
                cardVlg.childControlHeight = true;
                cardVlg.childForceExpandWidth = true;
                cardVlg.childForceExpandHeight = false;

                // Chapter Title & Warm Cream Pill Range
                GameObject titleBox = new GameObject("HeaderGroup");
                titleBox.transform.SetParent(chapterCard.transform, false);
                LayoutElement titleLe = titleBox.AddComponent<LayoutElement>();
                titleLe.minHeight = 94f;
                titleLe.preferredHeight = 94f;

                TMP_Text countryLbl = MilestoneTwoSandboxSetup.CreateTmpLabel(
                    "CountryTitle", titleBox.transform,
                    new Vector2(0.05f, 0.44f), new Vector2(0.95f, 0.98f),
                    countryTitles[c], 38f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
                AddCrispTextShadow(countryLbl.gameObject);

                GameObject rangePill = MilestoneTwoSandboxSetup.CreateUiPanel(
                    "LevelRangePill", titleBox.transform,
                    new Vector2(0.32f, 0.00f), new Vector2(0.68f, 0.42f),
                    new Color(0.99f, 0.95f, 0.88f, 0.98f), skin.Pill);
                MilestoneTwoSandboxSetup.CreateTmpLabel(
                    "RangeText", rangePill.transform,
                    new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f),
                    levelRanges[c], 22f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(0.18f, 0.24f, 0.34f, 1f), skin.Font);

                // Row of 3 Destination Postcards
                GameObject postcardsRow = new GameObject("PostcardsRow");
                postcardsRow.transform.SetParent(chapterCard.transform, false);
                HorizontalLayoutGroup hlg = postcardsRow.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = 16f;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = true;
                hlg.childForceExpandHeight = true;
                LayoutElement rowLe = postcardsRow.AddComponent<LayoutElement>();
                rowLe.minHeight = 250f;
                rowLe.preferredHeight = 250f;

                for (int p = 0; p < 3; p++)
                {
                    int pcIndex = c * 3 + p;
                    GameObject pcFrame = new GameObject($"PostcardFrame_{pcIndex + 1:D2}");
                    pcFrame.transform.SetParent(postcardsRow.transform, false);
                    Image frameImg = pcFrame.AddComponent<Image>();
                    frameImg.sprite = skin.ModalCard;
                    frameImg.type = skin.ModalCard != null ? Image.Type.Sliced : Image.Type.Simple;
                    frameImg.color = Color.white;

                    GameObject artGo = new GameObject("Artwork");
                    artGo.transform.SetParent(pcFrame.transform, false);
                    var artRect = artGo.AddComponent<RectTransform>();
                    artRect.anchorMin = new Vector2(0.04f, 0.035f);
                    artRect.anchorMax = new Vector2(0.96f, 0.965f);
                    artRect.offsetMin = Vector2.zero;
                    artRect.offsetMax = Vector2.zero;
                    Image artImg = artGo.AddComponent<Image>();
                    artImg.sprite = LoadSprite(PostcardPaths[pcIndex]);
                    artImg.preserveAspect = false;
                    artImg.color = Color.white;

                    GameObject lockBadge = new GameObject("LockBadge");
                    lockBadge.transform.SetParent(pcFrame.transform, false);
                    var lbRect = lockBadge.AddComponent<RectTransform>();
                    lbRect.anchorMin = new Vector2(0.32f, 0.34f);
                    lbRect.anchorMax = new Vector2(0.68f, 0.66f);
                    lbRect.offsetMin = Vector2.zero;
                    lbRect.offsetMax = Vector2.zero;
                    Image lockImg = lockBadge.AddComponent<Image>();
                    lockImg.sprite = skin.IconLock;
                    lockImg.preserveAspect = true;
                    lockImg.color = new Color(1f, 1f, 1f, 0.95f);

                    postcardBindings[pcIndex] = new LevelMapController.PostcardSlotBinding
                    {
                        requiredUnlockedLevel = postcardUnlockThresholds[pcIndex],
                        postcardImage = artImg,
                        lockBadge = lockBadge
                    };
                }

                // 5x2 Grid of 10 Level Nodes
                GameObject gridGo = new GameObject("LevelGrid");
                gridGo.transform.SetParent(chapterCard.transform, false);
                GridLayoutGroup grid = gridGo.AddComponent<GridLayoutGroup>();
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 5;
                grid.cellSize = new Vector2(168f, 168f);
                grid.spacing = new Vector2(16f, 16f);
                grid.childAlignment = TextAnchor.UpperCenter;
                LayoutElement gridLe = gridGo.AddComponent<LayoutElement>();
                gridLe.minHeight = 168f * 2f + 16f;
                gridLe.preferredHeight = 168f * 2f + 16f;

                for (int slot = 0; slot < 10; slot++)
                {
                    int levelNum = c * 10 + slot + 1;
                    GameObject nodeGo = new GameObject($"LevelNode_{levelNum:D2}");
                    nodeGo.transform.SetParent(gridGo.transform, false);
                    Image bg = nodeGo.AddComponent<Image>();
                    bg.sprite = skin.ModalCard;
                    bg.type = skin.ModalCard != null ? Image.Type.Sliced : Image.Type.Simple;
                    bg.color = new Color(0.20f, 0.56f, 0.90f, 1f);

                    Button btn = nodeGo.AddComponent<Button>();
                    LevelNodeView nodeView = nodeGo.AddComponent<LevelNodeView>();

                    TMP_Text numTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                        "NumLabel", nodeGo.transform,
                        new Vector2(0.08f, 0.36f), new Vector2(0.92f, 0.90f),
                        levelNum.ToString(), 44f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
                    AddCrispTextShadow(numTxt.gameObject);

                    TMP_Text starTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                        "StarsLabel", nodeGo.transform,
                        new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.34f),
                        "LOCKED", 20f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);

                    // Centered lock badge (visible when locked)
                    Image nodeLockImg = CreateFixedIcon(
                        "NodeLockIcon", nodeGo.transform,
                        new Vector2(0.32f, 0.08f), new Vector2(0.68f, 0.36f),
                        skin.IconLock, new Color(0.90f, 0.95f, 1f, 0.92f));

                    // Row of 3 tiny star badges at bottom
                    var nodeStars = new Image[3];
                    for (int s = 0; s < 3; s++)
                    {
                        float cx = 0.24f + s * 0.26f;
                        nodeStars[s] = CreateFixedIcon(
                            $"Star_{s}", nodeGo.transform,
                            new Vector2(cx - 0.11f, 0.08f), new Vector2(cx + 0.11f, 0.32f),
                            skin.IconStarGold, Color.white);
                    }

                    var nodeSo = new SerializedObject(nodeView);
                    nodeSo.FindProperty("button").objectReferenceValue = btn;
                    nodeSo.FindProperty("backgroundImage").objectReferenceValue = bg;
                    nodeSo.FindProperty("numberLabel").objectReferenceValue = numTxt;
                    nodeSo.FindProperty("starsLabel").objectReferenceValue = starTxt;
                    nodeSo.FindProperty("lockIconImage").objectReferenceValue = nodeLockImg;
                    nodeSo.FindProperty("goldStarSprite").objectReferenceValue = skin.IconStarGold;
                    nodeSo.FindProperty("dimStarSprite").objectReferenceValue = skin.IconStarDim;
                    SerializedProperty nodeStarsProp = nodeSo.FindProperty("starIcons");
                    nodeStarsProp.arraySize = 3;
                    for (int s = 0; s < 3; s++)
                    {
                        nodeStarsProp.GetArrayElementAtIndex(s).objectReferenceValue = nodeStars[s];
                    }
                    nodeSo.ApplyModifiedPropertiesWithoutUndo();

                    nodes[levelNum - 1] = nodeView;
                }
            }

            LevelCatalogSO levelCatalog = AssetDatabase.LoadAssetAtPath<LevelCatalogSO>(MilestoneThreeProjectSetup.LevelCatalogPath);
            var mapSo = new SerializedObject(mapCtrl);
            mapSo.FindProperty("levelCatalog").objectReferenceValue = levelCatalog;
            SerializedProperty nodesProp = mapSo.FindProperty("levelNodes");
            nodesProp.arraySize = nodes.Length;
            for (int i = 0; i < nodes.Length; i++)
            {
                nodesProp.GetArrayElementAtIndex(i).objectReferenceValue = nodes[i];
            }

            SerializedProperty pcProp = mapSo.FindProperty("postcardSlots");
            pcProp.arraySize = postcardBindings.Length;
            for (int i = 0; i < postcardBindings.Length; i++)
            {
                SerializedProperty elem = pcProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("requiredUnlockedLevel").intValue = postcardBindings[i].requiredUnlockedLevel;
                elem.FindPropertyRelative("postcardImage").objectReferenceValue = postcardBindings[i].postcardImage;
                elem.FindPropertyRelative("lockBadge").objectReferenceValue = postcardBindings[i].lockBadge;
            }
            mapSo.ApplyModifiedPropertiesWithoutUndo();

            RestyleTestAdOverlayInScene(skin);
            EditorSceneManager.SaveScene(scene, MilestoneThreeProjectSetup.LevelMapScenePath);
        }

        private static void RestyleBootstrapTestAdVisuals(UiSkinPack skin)
        {
            Scene scene = EditorSceneManager.OpenScene(MilestoneOneProjectSetup.BootstrapScenePath, OpenSceneMode.Single);
            RestyleTestAdOverlayInScene(skin);
            EditorSceneManager.SaveScene(scene, MilestoneOneProjectSetup.BootstrapScenePath);
        }

        private static void RestyleTestAdOverlayInScene(UiSkinPack skin)
        {
            TestAdOverlayView adView = Object.FindFirstObjectByType<TestAdOverlayView>(FindObjectsInactive.Include);
            if (adView == null) return;

            Transform banner = adView.transform.Find("TestBannerRoot");
            if (banner != null)
            {
                ApplyImageSkin(banner.GetComponent<Image>(), skin.Pill, new Color(0.06f, 0.18f, 0.30f, 0.94f));
            }

            Transform card = adView.transform.Find("FullScreenTestAdModal/AdCard");
            if (card != null)
            {
                ApplyImageSkin(card.GetComponent<Image>(), skin.ModalCard, new Color(0.10f, 0.22f, 0.36f, 0.99f));
                StyleButton(card.Find("CompleteAdButton"), skin.Pill, new Color(0.16f, 0.76f, 0.42f, 1f));
                StyleButton(card.Find("SkipAdButton"), skin.Pill, new Color(0.76f, 0.28f, 0.30f, 1f));
            }
        }

        // =========================================================================
        // UI STYLING HELPERS
        // =========================================================================

        private static Button CreateCircularIconOrbButton(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Sprite orbSprite,
            Sprite iconSprite,
            Color orbColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var img = go.AddComponent<Image>();
            img.sprite = orbSprite;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.color = orbColor;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            if (iconSprite != null)
            {
                CreateFixedIcon("OrbIcon", go.transform, new Vector2(0.22f, 0.22f), new Vector2(0.78f, 0.78f), iconSprite, Color.white);
            }

            return btn;
        }

        private static void ConvertExistingButtonToIconOrb(
            Transform btnTf,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Sprite orbSprite,
            Sprite iconSprite,
            Color orbColor)
        {
            RepositionRect(btnTf, anchorMin, anchorMax);

            Image img = btnTf.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = orbSprite;
                img.type = Image.Type.Simple;
                img.preserveAspect = true;
                img.color = orbColor;
            }

            // Hide any plain fallback label inside the orb while leaving TMP child safely intact
            for (int i = 0; i < btnTf.childCount; i++)
            {
                Transform ch = btnTf.GetChild(i);
                if (ch.name == "OrbIcon")
                {
                    Object.DestroyImmediate(ch.gameObject);
                    i--;
                }
                else if (ch.GetComponent<TMP_Text>() != null)
                {
                    ch.gameObject.SetActive(false);
                }
            }

            if (iconSprite != null)
            {
                CreateFixedIcon("OrbIcon", btnTf, new Vector2(0.22f, 0.22f), new Vector2(0.78f, 0.78f), iconSprite, Color.white);
            }
        }

        private static void StyleIconActionButton(Transform btnTf, Sprite pillSprite, Sprite iconSprite, Color pillColor)
        {
            if (btnTf == null) return;
            StyleButton(btnTf, pillSprite, pillColor, addShadow: true);
            Transform oldIcon = btnTf.Find("ActionIcon");
            if (oldIcon != null) Object.DestroyImmediate(oldIcon.gameObject);

            if (iconSprite != null)
            {
                CreateFixedIcon("ActionIcon", btnTf, new Vector2(0.05f, 0.16f), new Vector2(0.20f, 0.84f), iconSprite, Color.white);
            }

            TMP_Text lbl = btnTf.GetComponentInChildren<TMP_Text>();
            if (lbl != null)
            {
                RepositionRect(lbl.transform, new Vector2(0.20f, 0.06f), new Vector2(0.95f, 0.94f));
                AddCrispTextShadow(lbl.gameObject);
            }
        }

        private static void StyleButton(Transform btnTf, Sprite pillSprite, Color color, bool addShadow = false)
        {
            if (btnTf == null) return;
            Image img = btnTf.GetComponent<Image>();
            ApplyImageSkin(img, pillSprite, color);
            if (addShadow)
            {
                AddCrispTextShadow(btnTf.GetComponentInChildren<TMP_Text>()?.gameObject);
            }
        }

        private static void ApplyImageSkin(Image img, Sprite sprite, Color color)
        {
            if (img == null) return;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            }
            img.color = color;
        }

        private static Image CreateFixedIcon(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Sprite sprite,
            Color tint)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.color = tint;
            img.raycastTarget = false;
            return img;
        }

        private static void AddTopRibbonToCard(
            Transform card,
            string ribbonName,
            Sprite ribbonSprite,
            Color ribbonColor,
            string title,
            TMP_FontAsset font,
            float fontSize,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            Transform old = card.Find(ribbonName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            GameObject ribbon = MilestoneTwoSandboxSetup.CreateUiPanel(ribbonName, card, anchorMin, anchorMax, ribbonColor, ribbonSprite);
            ribbon.GetComponent<Image>().raycastTarget = false;
            TMP_Text lbl = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "RibbonLabel", ribbon.transform,
                new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f),
                title, fontSize, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, font);
            lbl.raycastTarget = false;
            AddCrispTextShadow(lbl.gameObject);
        }

        private static void AddCrispTextShadow(GameObject go)
        {
            if (go == null || go.GetComponent<Shadow>() != null) return;
            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.02f, 0.06f, 0.14f, 0.85f);
            shadow.effectDistance = new Vector2(2f, -3f);
        }

        private static void HideElement(Transform tf)
        {
            if (tf != null) tf.gameObject.SetActive(false);
        }

        private static void RepositionRect(Transform target, Vector2 anchorMin, Vector2 anchorMax)
        {
            if (target == null) return;
            RectTransform rect = target.GetComponent<RectTransform>();
            if (rect == null) return;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Material EnsureSolidUrpMaterial(string assetPath, Color color, float smoothness)
        {
            MilestoneTwoSandboxSetup.EnsureFolder("Assets/Art");
            MilestoneTwoSandboxSetup.EnsureFolder("Assets/Art/Materials");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
