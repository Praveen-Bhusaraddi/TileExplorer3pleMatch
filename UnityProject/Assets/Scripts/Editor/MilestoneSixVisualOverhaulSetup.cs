using System;
using TileExplorer.Gameplay;
using TileExplorer.Levels;
using TileExplorer.Monetization;
using TileExplorer.Tiles;
using TileExplorer.Tray;
using TileExplorer.UI;
using TileExplorer.Utilities;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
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
            "Assets/Art/Textures/Postcards/Postcard_09_RoyalTerrace.png",
            "Assets/Art/Textures/Postcards/Postcard_10_NordicFjord.png",
            "Assets/Art/Textures/Postcards/Postcard_11_StockholmArch.png",
            "Assets/Art/Textures/Postcards/Postcard_12_AuroraPine.png",
            "Assets/Art/Textures/Postcards/Postcard_13_KyotoTorii.png",
            "Assets/Art/Textures/Postcards/Postcard_14_MountFuji.png",
            "Assets/Art/Textures/Postcards/Postcard_15_SwissGlacier.png"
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

            // Studio 9-slice and modal skins
            public Sprite CreamCard;
            public Sprite CreamInnerBox;
            public Sprite BlueWaveHeader;
            public Sprite Button3D;
            public Sprite RedCloseOrb;
            public Sprite FrostOrbRing;
            public Sprite FrostTrayFrame;
            public Sprite FrostTraySlotFrame;
            public Sprite PurpleBundleCard;
            public Sprite ShopAwningHeader;
            public Sprite StarburstBadge;
            public Sprite HardLevelBanner;
            public Sprite SwitchTrack;

            // Extra Vector Icons
            public Sprite IconMapGlobe;
            public Sprite IconSpeaker;
            public Sprite IconMusicNote;
            public Sprite IconVibrate;
            public Sprite IconBell;
            public Sprite IconPlayTriangle;

            // Sliced Art
            public Sprite ArtCoinStack;
            public Sprite ArtGiftBundleBlue;
            public Sprite ArtGiftBundleGreen;
            public Sprite ArtGiftBundleRed;
            public Sprite ArtNoAds;
            public Sprite ArtPandaAvatar;
            public Sprite ArtPiggyBank;
            public Sprite ArtDailySpinner;
            public Sprite ArtTreasureChest;

            // Spinner Wheel UI
            public Sprite SpinnerWheelDisc;
            public Sprite SpinnerPointer;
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

            var storeCatalog = AssetDatabase.LoadAssetAtPath<StoreProductCatalogSO>("Assets/Data/Monetization/StoreCatalog.asset");
            if (storeCatalog != null)
            {
                storeCatalog.PopulateDefaultProducts();
                EditorUtility.SetDirty(storeCatalog);
            }

            var adMobCfg = AssetDatabase.LoadAssetAtPath<AdMobConfigSO>(MilestoneFiveMonetizationSetup.AdMobConfigAssetPath);
            if (adMobCfg != null)
            {
                adMobCfg.ConfigureDefaultsEditorOnly();
                adMobCfg.SetPacingForShippingOrTestingEditorOnly(
                    minLevel: 1,
                    intervalLevels: 1,
                    cooldownSeconds: 0,
                    rewardedCoins: 50,
                    enableBanners: true);
                EditorUtility.SetDirty(adMobCfg);
            }

            UiSkinPack skin = LoadSkinPack();
            EnsureSymbolFallbackFont(skin.Font);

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

            string[] artIcons =
            {
                "Assets/Art/Textures/UI/Icons/UI_Art_CoinStack.png",
                "Assets/Art/Textures/UI/Icons/UI_Art_GiftBundleBlue.png",
                "Assets/Art/Textures/UI/Icons/UI_Art_GiftBundleGreen.png",
                "Assets/Art/Textures/UI/Icons/UI_Art_GiftBundleRed.png",
                "Assets/Art/Textures/UI/Icons/UI_Art_NoAds.png",
                "Assets/Art/Textures/UI/Icons/UI_Art_PandaAvatar.png",
                "Assets/Art/Textures/UI/Icons/UI_Art_PiggyBank.png",
                "Assets/Art/Textures/UI/Icons/UI_Art_DailySpinner.png",
                "Assets/Art/Textures/UI/Icons/UI_Art_TreasureChest.png"
            };

            foreach (string iconPath in artIcons)
            {
                EnsureSpriteImporter(iconPath, maxTextureSize: 512);
            }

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
                Font = MilestoneTwoSandboxSetup.FindDefaultTmpFont(),

                CreamCard = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiTexFolder}/UI_CreamCardFrame.png"),
                CreamInnerBox = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiTexFolder}/UI_CreamInnerBox.png"),
                BlueWaveHeader = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiTexFolder}/UI_BlueWaveHeader.png"),
                Button3D = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiTexFolder}/UI_Button3D.png"),
                RedCloseOrb = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiTexFolder}/UI_RedCloseOrb.png"),
                FrostOrbRing = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiTexFolder}/UI_FrostOrbRing.png"),
                FrostTrayFrame = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiTexFolder}/UI_FrostTrayFrame.png"),
                FrostTraySlotFrame = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiTexFolder}/UI_FrostTraySlotFrame.png"),
                PurpleBundleCard = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiTexFolder}/UI_PurpleBundleCard.png"),
                ShopAwningHeader = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiTexFolder}/UI_ShopAwningHeader.png"),
                StarburstBadge = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiTexFolder}/UI_StarburstBadge.png"),
                HardLevelBanner = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiTexFolder}/UI_HardLevelBanner.png"),
                SwitchTrack = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiTexFolder}/UI_SwitchTrack.png"),

                IconMapGlobe = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Icon_MapGlobe.png"),
                IconSpeaker = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Icon_Speaker.png"),
                IconMusicNote = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Icon_MusicNote.png"),
                IconVibrate = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Icon_Vibrate.png"),
                IconBell = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Icon_Bell.png"),
                IconPlayTriangle = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Icon_PlayTriangle.png"),

                ArtCoinStack = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Art_CoinStack.png"),
                ArtGiftBundleBlue = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Art_GiftBundleBlue.png"),
                ArtGiftBundleGreen = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Art_GiftBundleGreen.png"),
                ArtGiftBundleRed = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Art_GiftBundleRed.png"),
                ArtNoAds = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Art_NoAds.png"),
                ArtPandaAvatar = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Art_PandaAvatar.png"),
                ArtPiggyBank = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Art_PiggyBank.png"),
                ArtDailySpinner = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Art_DailySpinner.png"),
                ArtTreasureChest = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiIconsFolder}/UI_Art_TreasureChest.png"),
                SpinnerWheelDisc = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiTexFolder}/UI_SpinnerWheelDisc.png"),
                SpinnerPointer = LoadSprite($"{MilestoneSixUiSpriteGenerator.UiTexFolder}/UI_SpinnerPointer.png")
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

            GameObject boardOrigin = GameObject.Find("BoardOrigin");
            if (boardOrigin != null)
            {
                boardOrigin.transform.position = new Vector3(0f, 0f, -0.65f);
            }

            // Style 3D 7-slot Tray Dock at the top below header (matching play.jpg)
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
            UpgradeGameplayBoosterOrbs(safeRoot, hudView, skin);
            UpgradeGameplayOverlays(safeRoot, hudView, skin);
            ShopModalView gameplayShop = EnsureGameplayShopModal(safeRoot, skin);

            GameplaySceneController sceneCtrl = Object.FindFirstObjectByType<GameplaySceneController>();
            if (sceneCtrl != null)
            {
                var so = new SerializedObject(sceneCtrl);
                so.FindProperty("backdropController").objectReferenceValue = backdropController;
                so.FindProperty("matchVfxService").objectReferenceValue = vfxService;
                so.FindProperty("gameplayShopModal").objectReferenceValue = gameplayShop;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            MilestoneFiveMonetizationSetup.EnsureTestAdOverlayObject();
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

            // In play.jpg, the 7-slot Tray Dock sits at the top of the board directly under the top header
            trayGo.transform.position = new Vector3(0f, 0.05f, 4.05f);
            trayGo.transform.localScale = Vector3.one;

            TrayView trayView = trayGo.GetComponent<TrayView>();
            if (trayView != null)
            {
                var traySo = new SerializedObject(trayView);
                traySo.FindProperty("trayTileScale").vector3Value = new Vector3(0.76f, 0.76f, 0.76f);
                traySo.ApplyModifiedPropertiesWithoutUndo();
            }

            Transform trayBaseTf = trayGo.transform.Find("TrayBarBase");
            if (trayBaseTf != null)
            {
                MeshRenderer baseRenderer = trayBaseTf.GetComponent<MeshRenderer>();
                if (baseRenderer != null) baseRenderer.enabled = false;
            }

            Transform oldBorder = trayGo.transform.Find("TrayBorderBezel");
            if (oldBorder != null) Object.DestroyImmediate(oldBorder.gameObject);

            for (int i = 0; i < 7; i++)
            {
                Transform anchorTf = trayGo.transform.Find($"TraySlot_{i:D2}");
                if (anchorTf != null)
                {
                    anchorTf.localPosition = new Vector3((i - 3) * 0.955f, 0.06f, 0f);
                }

                Transform padTf = trayGo.transform.Find($"TraySlotPad_{i:D2}");
                if (padTf == null) continue;
                padTf.localPosition = new Vector3((i - 3) * 0.955f, 0.015f, 0f);
                padTf.localScale = new Vector3(0.76f, 0.02f, 0.86f);
                MeshRenderer padRend = padTf.GetComponent<MeshRenderer>();
                if (padRend != null) padRend.enabled = false;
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

            RepositionRect(topBar, new Vector2(0.025f, 0.905f), new Vector2(0.975f, 0.985f));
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
                RepositionRect(titleTf, new Vector2(0.242f, 0.42f), new Vector2(0.650f, 0.96f));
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
                RepositionRect(progTf, new Vector2(0.245f, 0.04f), new Vector2(0.650f, 0.42f));
                TMP_Text p = progTf.GetComponent<TMP_Text>();
                if (p != null)
                {
                    p.alignment = TextAlignmentOptions.Center;
                    p.fontSize = 22f;
                    p.fontStyle = FontStyles.Bold;
                    p.color = new Color(0.95f, 0.98f, 1f, 0.98f);
                    p.textWrappingMode = TextWrappingModes.NoWrap;
                    AddCrispTextShadow(p.gameObject);
                }
            }

            // 4. Right Coin Balance Pill (clickable to open Shop)
            Transform oldCoinPill = topBar.Find("CoinPill");
            if (oldCoinPill != null) Object.DestroyImmediate(oldCoinPill.gameObject);
            GameObject coinPill = MilestoneTwoSandboxSetup.CreateUiPanel(
                "CoinPill", topBar,
                new Vector2(0.660f, 0.14f), new Vector2(0.855f, 0.86f),
                new Color(0.06f, 0.18f, 0.30f, 0.90f), skin.Pill);
            Button coinPillBtn = coinPill.AddComponent<Button>();
            coinPillBtn.targetGraphic = coinPill.GetComponent<Image>();
            CreateFixedIcon("CoinIcon", coinPill.transform, new Vector2(0.06f, 0.14f), new Vector2(0.36f, 0.86f), skin.IconCoin, Color.white);
            TMP_Text coinsLabel = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "CoinsLabel", coinPill.transform,
                new Vector2(0.38f, 0.08f), new Vector2(0.94f, 0.92f),
                "100", 26f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
            coinsLabel.raycastTarget = false;
            AddCrispTextShadow(coinsLabel.gameObject);

            // 5. Top-Right Circular Shop Cart Orb with Sale Badge (matching play.jpg)
            Transform restartTf = topBar.Find("RestartButton");
            Button shopCartBtn = null;
            if (restartTf != null)
            {
                ConvertExistingButtonToIconOrb(
                    restartTf,
                    new Vector2(0.875f, 0.10f), new Vector2(0.995f, 0.90f),
                    skin.Orb, skin.IconShopCart, new Color(0.18f, 0.52f, 0.86f, 0.98f));
                shopCartBtn = restartTf.GetComponent<Button>();

                Transform oldSale = restartTf.Find("SaleBadge");
                if (oldSale != null) Object.DestroyImmediate(oldSale.gameObject);
                GameObject salePill = MilestoneTwoSandboxSetup.CreateUiPanel(
                    "SaleBadge", restartTf,
                    new Vector2(0.52f, 0.62f), new Vector2(1.18f, 1.05f),
                    new Color(0.98f, 0.44f, 0.10f, 1f), skin.Pill);
                salePill.GetComponent<Image>().raycastTarget = false;
                TMP_Text saleTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                    "SaleText", salePill.transform,
                    new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f),
                    "Sale", 18f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
                saleTxt.raycastTarget = false;
                AddCrispTextShadow(saleTxt.gameObject);
            }

            // 6. Frosted 2D Tray Dock behind 3D Tray Tiles (notch-safe, anchored identically to 3D TrayView)
            Transform oldFrostDock = safeRoot.Find("FrostTrayDock");
            if (oldFrostDock != null) Object.DestroyImmediate(oldFrostDock.gameObject);
            GameObject oldDockCanvas = GameObject.Find("GameplayTrayDockCanvas");
            if (oldDockCanvas != null) Object.DestroyImmediate(oldDockCanvas);

            var dockCanvasGo = new GameObject("GameplayTrayDockCanvas");
            Canvas dockCanvas = dockCanvasGo.AddComponent<Canvas>();
            dockCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            dockCanvas.worldCamera = Camera.main;
            dockCanvas.planeDistance = 22f;
            dockCanvas.sortingOrder = -50;
            var dockScaler = dockCanvasGo.AddComponent<CanvasScaler>();
            dockScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            dockScaler.referenceResolution = new Vector2(1080f, 1920f);
            dockScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            dockScaler.matchWidthOrHeight = 0.5f;

            var safeDockGo = new GameObject("SafeDockArea", typeof(RectTransform));
            safeDockGo.transform.SetParent(dockCanvasGo.transform, false);
            var safeDockRect = safeDockGo.GetComponent<RectTransform>();
            safeDockRect.anchorMin = Vector2.zero;
            safeDockRect.anchorMax = Vector2.one;
            safeDockRect.offsetMin = Vector2.zero;
            safeDockRect.offsetMax = Vector2.zero;
            safeDockGo.AddComponent<SafeAreaFitter>();

            Sprite trayFrameSprite = skin.FrostTrayFrame != null ? skin.FrostTrayFrame : skin.ModalCard;
            GameObject frostDock = MilestoneTwoSandboxSetup.CreateUiPanel(
                "FrostTrayDock", safeDockGo.transform,
                new Vector2(0.035f, 0.788f), new Vector2(0.965f, 0.878f),
                Color.white, trayFrameSprite);
            frostDock.GetComponent<Image>().raycastTarget = false;

            Sprite slotFrameSprite = skin.FrostTraySlotFrame != null ? skin.FrostTraySlotFrame : skin.Pill;
            var slotRects = new RectTransform[TrayModel.Capacity];
            for (int s = 0; s < TrayModel.Capacity; s++)
            {
                float slotWidth = 0.126f;
                float slotGap = 0.015f;
                float sMinX = 0.018f + s * (slotWidth + slotGap);
                float sMaxX = sMinX + slotWidth;
                GameObject slotP = MilestoneTwoSandboxSetup.CreateUiPanel(
                    $"SlotPill_{s}", frostDock.transform,
                    new Vector2(sMinX, 0.10f), new Vector2(sMaxX, 0.90f),
                    Color.white, slotFrameSprite);
                slotP.GetComponent<Image>().raycastTarget = false;
                slotRects[s] = slotP.GetComponent<RectTransform>();
            }

            TrayView dockTrayView = GameObject.Find("TrayBar")?.GetComponent<TrayView>();
            if (dockTrayView != null)
            {
                var dockTraySo = new SerializedObject(dockTrayView);
                dockTraySo.FindProperty("uiDockCanvas").objectReferenceValue = dockCanvas;
                SerializedProperty uiSlotsProp = dockTraySo.FindProperty("uiSlotRects");
                uiSlotsProp.arraySize = TrayModel.Capacity;
                for (int s = 0; s < TrayModel.Capacity; s++)
                {
                    uiSlotsProp.GetArrayElementAtIndex(s).objectReferenceValue = slotRects[s];
                }
                dockTraySo.ApplyModifiedPropertiesWithoutUndo();
            }

            var hudSo = new SerializedObject(hudView);
            hudSo.FindProperty("backButton").objectReferenceValue = backBtn;
            hudSo.FindProperty("coinsLabel").objectReferenceValue = coinsLabel;
            hudSo.FindProperty("coinsPillButton").objectReferenceValue = coinPillBtn;
            hudSo.FindProperty("shopButton").objectReferenceValue = shopCartBtn;
            hudSo.FindProperty("restartButton").objectReferenceValue = null;
            hudSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void UpgradeGameplayBoosterOrbs(Transform safeRoot, GameplayHudView hudView, UiSkinPack skin)
        {
            Transform boosterBar = safeRoot.Find("BoosterBar");
            if (boosterBar == null) return;

            RepositionRect(boosterBar, new Vector2(0.06f, 0.064f), new Vector2(0.94f, 0.168f));
            Image barBg = boosterBar.GetComponent<Image>();
            if (barBg != null)
            {
                barBg.color = new Color(0f, 0f, 0f, 0f);
                barBg.raycastTarget = false;
            }

            // In play.jpg, 3 circular booster buttons with dynamic inventory / coin cost badges:
            Color darkFrostedOrb = new Color(0.22f, 0.25f, 0.32f, 0.88f);
            (string btnName, string badgeName, string hudPropName, string labelText, Color orbColor, Sprite icon, Vector2 aMin, Vector2 aMax)[] specs =
            {
                ("UndoButton", "UndoBadge", "undoBadge", "3", darkFrostedOrb, skin.IconUndo, new Vector2(0.08f, 0.16f), new Vector2(0.32f, 0.96f)),
                ("HintButton", "HintBadge", "hintBadge", "3", darkFrostedOrb, skin.IconHint, new Vector2(0.38f, 0.16f), new Vector2(0.62f, 0.96f)),
                ("ShuffleButton", "ShuffleBadge", "shuffleBadge", "2", darkFrostedOrb, skin.IconShuffle, new Vector2(0.68f, 0.16f), new Vector2(0.92f, 0.96f))
            };

            var hudSo = new SerializedObject(hudView);

            foreach (var spec in specs)
            {
                Transform btnTf = boosterBar.Find(spec.btnName);
                if (btnTf == null) continue;

                ConvertExistingButtonToIconOrb(btnTf, spec.aMin, spec.aMax, skin.Orb, spec.icon, spec.orbColor);

                // Clean price/count pill anchored directly under each circular orb
                Transform oldBadge = boosterBar.Find(spec.badgeName);
                if (oldBadge != null) Object.DestroyImmediate(oldBadge.gameObject);

                float midX = (spec.aMin.x + spec.aMax.x) * 0.5f;
                GameObject badgePill = MilestoneTwoSandboxSetup.CreateUiPanel(
                    spec.badgeName, boosterBar,
                    new Vector2(midX - 0.11f, 0.00f), new Vector2(midX + 0.11f, 0.28f),
                    new Color(0.95f, 0.22f, 0.35f, 1f), skin.Pill);
                Image badgeImg = badgePill.GetComponent<Image>();
                badgeImg.raycastTarget = false;

                TMP_Text bTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                    "BadgeText", badgePill.transform,
                    new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.96f),
                    spec.labelText, 22f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
                bTxt.raycastTarget = false;
                AddCrispTextShadow(bTxt.gameObject);

                Image coinIco = CreateFixedIcon("BadgeCoinIcon", badgePill.transform, new Vector2(0.64f, 0.14f), new Vector2(0.92f, 0.86f), skin.IconCoin, Color.white);
                coinIco.gameObject.SetActive(false);

                SerializedProperty bp = hudSo.FindProperty(spec.hudPropName);
                if (bp != null)
                {
                    bp.FindPropertyRelative("valueLabel").objectReferenceValue = bTxt;
                    bp.FindPropertyRelative("coinIcon").objectReferenceValue = coinIco.gameObject;
                    bp.FindPropertyRelative("background").objectReferenceValue = badgeImg;
                }
            }

            hudSo.ApplyModifiedPropertiesWithoutUndo();

            // Hide Hammer button if present on this 3-booster layout
            Transform hammerTf = boosterBar.Find("HammerButton");
            if (hammerTf != null) hammerTf.gameObject.SetActive(false);
            Transform hammerBg = boosterBar.Find("HammerBadge");
            if (hammerBg != null) hammerBg.gameObject.SetActive(false);
        }

        private static void UpgradeGameplayOverlays(Transform safeRoot, GameplayHudView hudView, UiSkinPack skin)
        {
            // Hard Level rolled scroll banner cleanly below Tray (matching play.jpg)
            Transform oldHardBanner = safeRoot.Find("HardLevelBanner");
            if (oldHardBanner != null) Object.DestroyImmediate(oldHardBanner.gameObject);
            GameObject hardBannerGo = MilestoneTwoSandboxSetup.CreateUiPanel(
                "HardLevelBanner", safeRoot,
                new Vector2(0.08f, 0.715f), new Vector2(0.92f, 0.785f),
                Color.white, skin.HardLevelBanner != null ? skin.HardLevelBanner : skin.Ribbon);
            hardBannerGo.GetComponent<Image>().raycastTarget = false;
            TMP_Text hardTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "HardBannerText", hardBannerGo.transform,
                new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f),
                "<color=#FFD500><b>70%</b></color> <b>players feel this</b>\n<b>level is hard</b>", 24f, FontStyles.Bold, TextAlignmentOptions.Center,
                new Color(1f, 0.98f, 0.92f, 1f), skin.Font);
            hardTxt.raycastTarget = false;
            hardTxt.lineSpacing = 10f;
            AddCrispTextShadow(hardTxt.gameObject);

            // Toast status banner above BoosterBar
            Transform oldToast = safeRoot.Find("GameplayToastLabel");
            if (oldToast != null) Object.DestroyImmediate(oldToast.gameObject);
            TMP_Text toastTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "GameplayToastLabel", safeRoot,
                new Vector2(0.08f, 0.155f), new Vector2(0.92f, 0.205f),
                string.Empty, 22f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(1f, 0.94f, 0.56f, 1f), skin.Font);
            toastTxt.raycastTarget = false;
            AddCrispTextShadow(toastTxt.gameObject);
            toastTxt.gameObject.SetActive(false);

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

                    Transform oldCoinCont = card.Find("CoinContinueButton");
                    if (oldCoinCont != null) Object.DestroyImmediate(oldCoinCont.gameObject);
                    Button coinContBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                        "CoinContinueButton", card,
                        new Vector2(0.12f, 0.34f), new Vector2(0.88f, 0.43f),
                        "Continue (100 Coins)", new Color(0.92f, 0.60f, 0.14f, 1f), skin.Pill, skin.Font, 24f);
                    AddCrispTextShadow(coinContBtn.GetComponentInChildren<TMP_Text>()?.gameObject);

                    var hudSo = new SerializedObject(hudView);
                    hudSo.FindProperty("hardLevelBannerRoot").objectReferenceValue = hardBannerGo;
                    hudSo.FindProperty("statusToastLabel").objectReferenceValue = toastTxt;
                    hudSo.FindProperty("coinContinueButton").objectReferenceValue = coinContBtn;
                    hudSo.FindProperty("coinContinueLabel").objectReferenceValue = coinContBtn.GetComponentInChildren<TMP_Text>();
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

            // Ensure HardLevelBanner never covers PauseOverlay or OutcomeOverlay
            hardBannerGo.transform.SetSiblingIndex(1);
            if (pauseOverlay != null) pauseOverlay.SetAsLastSibling();
            if (outcomeOverlay != null) outcomeOverlay.SetAsLastSibling();
        }

        private static ShopModalView EnsureGameplayShopModal(Transform safeRoot, UiSkinPack skin)
        {
            Transform oldShop = safeRoot.Find("GameplayShopOverlay");
            if (oldShop != null) Object.DestroyImmediate(oldShop.gameObject);

            GameObject overlay = MilestoneTwoSandboxSetup.CreateUiPanel(
                "GameplayShopOverlay", safeRoot,
                Vector2.zero, Vector2.one,
                new Color(0.03f, 0.06f, 0.11f, 0.86f), null);
            ShopModalView shopView = overlay.AddComponent<ShopModalView>();

            Sprite creamCard = skin.CreamCard != null ? skin.CreamCard : skin.ModalCard;
            Sprite blueHdr = skin.BlueWaveHeader != null ? skin.BlueWaveHeader : skin.Ribbon;
            Sprite btn3d = skin.Button3D != null ? skin.Button3D : skin.Pill;

            GameObject card = MilestoneTwoSandboxSetup.CreateUiPanel(
                "ShopCard", overlay.transform,
                new Vector2(0.06f, 0.14f), new Vector2(0.94f, 0.86f),
                Color.white, creamCard);

            GameObject hdr = MilestoneTwoSandboxSetup.CreateUiPanel(
                "ShopHeader", card.transform,
                new Vector2(0.10f, 0.89f), new Vector2(0.90f, 1.015f),
                Color.white, blueHdr);
            hdr.GetComponent<Image>().raycastTarget = false;
            TMP_Text hTxt = MilestoneTwoSandboxSetup.CreateTmpLabel("Title", hdr.transform, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f), "Booster Shop", 34f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
            AddCrispTextShadow(hTxt.gameObject);

            Button closeBtn = CreateCircularIconOrbButton(
                "CloseButton", card.transform,
                new Vector2(0.865f, 0.89f), new Vector2(0.995f, 1.005f),
                skin.RedCloseOrb != null ? skin.RedCloseOrb : skin.Orb, null, Color.white);
            closeBtn.transform.SetAsLastSibling();

            // Live resource bar
            GameObject resBar = new GameObject("ShopResourceBar", typeof(RectTransform));
            resBar.transform.SetParent(card.transform, false);
            RepositionRect(resBar.transform, new Vector2(0.04f, 0.77f), new Vector2(0.96f, 0.85f));
            TMP_Text resCoins = CreateShopResPill(resBar.transform, "Coins", skin.IconCoin, "100", 0.01f, 0.24f, skin);
            TMP_Text resUndos = CreateShopResPill(resBar.transform, "Undo", skin.IconUndo, "3", 0.26f, 0.49f, skin);
            TMP_Text resHints = CreateShopResPill(resBar.transform, "Hint", skin.IconHint, "3", 0.51f, 0.74f, skin);
            TMP_Text resShufs = CreateShopResPill(resBar.transform, "Shuf", skin.IconShuffle, "2", 0.76f, 0.99f, skin);

            // Free Coins Ad button
            Button freeAdBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "WatchAdBtn", card.transform,
                new Vector2(0.08f, 0.61f), new Vector2(0.92f, 0.73f),
                "Watch Video: +50 FREE Coins", new Color(0.20f, 0.78f, 0.36f, 1f), btn3d, skin.Font, 26f);
            AddCrispTextShadow(freeAdBtn.GetComponentInChildren<TMP_Text>()?.gameObject);

            // Booster Coin Refills
            Button buyUndoBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "BuyUndoBtn", card.transform, new Vector2(0.08f, 0.45f), new Vector2(0.92f, 0.57f),
                "+1 Undo  •  75 Coins", new Color(0.18f, 0.56f, 0.90f, 1f), btn3d, skin.Font, 25f);
            AddCrispTextShadow(buyUndoBtn.GetComponentInChildren<TMP_Text>()?.gameObject);

            Button buyHintBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "BuyHintBtn", card.transform, new Vector2(0.08f, 0.31f), new Vector2(0.92f, 0.43f),
                "+1 Hint Wand  •  50 Coins", new Color(0.96f, 0.64f, 0.14f, 1f), btn3d, skin.Font, 25f);
            AddCrispTextShadow(buyHintBtn.GetComponentInChildren<TMP_Text>()?.gameObject);

            Button buyShuffleBtn = MilestoneTwoSandboxSetup.CreateUiButton(
                "BuyShuffleBtn", card.transform, new Vector2(0.08f, 0.17f), new Vector2(0.92f, 0.29f),
                "+1 Shuffle  •  100 Coins", new Color(0.56f, 0.34f, 0.86f, 1f), btn3d, skin.Font, 25f);
            AddCrispTextShadow(buyShuffleBtn.GetComponentInChildren<TMP_Text>()?.gameObject);

            TMP_Text fbTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "FeedbackLabel", card.transform,
                new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.14f),
                string.Empty, 20f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(0.22f, 0.28f, 0.38f, 1f), skin.Font);

            overlay.SetActive(false);

            var so = new SerializedObject(shopView);
            so.FindProperty("modalRoot").objectReferenceValue = overlay;
            so.FindProperty("storeFeedbackLabel").objectReferenceValue = fbTxt;
            so.FindProperty("watchRewardedAdButton").objectReferenceValue = freeAdBtn;
            so.FindProperty("buyUndoButton").objectReferenceValue = buyUndoBtn;
            so.FindProperty("buyHintButton").objectReferenceValue = buyHintBtn;
            so.FindProperty("buyShuffleButton").objectReferenceValue = buyShuffleBtn;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;
            so.FindProperty("resourceCoinsLabel").objectReferenceValue = resCoins;
            so.FindProperty("resourceUndosLabel").objectReferenceValue = resUndos;
            so.FindProperty("resourceHintsLabel").objectReferenceValue = resHints;
            so.FindProperty("resourceShufflesLabel").objectReferenceValue = resShufs;
            so.ApplyModifiedPropertiesWithoutUndo();

            return shopView;
        }

        private static TMP_Text CreateShopResPill(Transform parent, string name, Sprite icon, string initVal, float minX, float maxX, UiSkinPack skin)
        {
            GameObject rPill = MilestoneTwoSandboxSetup.CreateUiPanel(
                $"Res_{name}", parent,
                new Vector2(minX, 0.05f), new Vector2(maxX, 0.95f),
                new Color(0.08f, 0.24f, 0.44f, 0.95f), skin.Pill);
            CreateFixedIcon("Icon", rPill.transform, new Vector2(0.06f, 0.12f), new Vector2(0.38f, 0.88f), icon, Color.white);
            TMP_Text txt = MilestoneTwoSandboxSetup.CreateTmpLabel("Val", rPill.transform, new Vector2(0.40f, 0.04f), new Vector2(0.94f, 0.96f), initVal, 20f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
            AddCrispTextShadow(txt.gameObject);
            return txt;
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

            // Keep the scenic mountain & lake vista open cleanly matching home.jpg
            for (int i = 0; i < 3; i++)
            {
                GameObject tileGo = GameObject.Find($"ShowcaseTile_{i}");
                if (tileGo != null)
                {
                    tileGo.SetActive(false);
                }
            }

            Transform safeRoot = menuCtrl.transform.Find("SafeAreaRoot");
            if (safeRoot == null)
            {
                throw new InvalidOperationException("SafeAreaRoot missing under MainMenuCanvas.");
            }

            // Top stats bar -> evenly spaced 1:1 orbs, balanced coin pill, Sale badge kept inside screen
            Button coinsPillBtn = null;
            Transform topBar = safeRoot.Find("TopStatsBar");
            if (topBar != null)
            {
                RepositionRect(topBar, new Vector2(0.03f, 0.912f), new Vector2(0.97f, 0.984f));
                Image bg = topBar.GetComponent<Image>();
                if (bg != null)
                {
                    bg.color = new Color(0f, 0f, 0f, 0f);
                    bg.raycastTarget = false;
                }

                // Left 1: Settings Gear Orb
                Transform settingsTf = topBar.Find("SettingsButton");
                if (settingsTf != null)
                {
                    ConvertExistingButtonToIconOrb(
                        settingsTf,
                        new Vector2(0.005f, 0.08f), new Vector2(0.123f, 0.92f),
                        skin.Orb, skin.IconGear, new Color(0.16f, 0.50f, 0.84f, 0.98f));
                }

                // Left 2: World Map Globe Orb
                Transform oldMapOrb = topBar.Find("TopMapOrbButton");
                if (oldMapOrb != null) Object.DestroyImmediate(oldMapOrb.gameObject);
                Button mapOrbBtn = CreateCircularIconOrbButton(
                    "TopMapOrbButton", topBar,
                    new Vector2(0.143f, 0.08f), new Vector2(0.261f, 0.92f),
                    skin.Orb, skin.IconMapGlobe, new Color(0.16f, 0.50f, 0.84f, 0.98f));

                // Wire map button click to load LevelMap scene
                if (mapOrbBtn != null)
                {
                    SerializedObject menuSo = new SerializedObject(menuCtrl);
                    menuSo.FindProperty("levelMapButton").objectReferenceValue = mapOrbBtn;
                    menuSo.ApplyModifiedPropertiesWithoutUndo();
                }

                // Center-Right: Clickable Coin Balance Pill (opens Shop)
                Transform oldCoinPill = topBar.Find("CoinsPillBg");
                if (oldCoinPill != null) Object.DestroyImmediate(oldCoinPill.gameObject);
                GameObject coinsPill = MilestoneTwoSandboxSetup.CreateUiPanel(
                    "CoinsPillBg", topBar,
                    new Vector2(0.500f, 0.14f), new Vector2(0.835f, 0.86f),
                    new Color(0.06f, 0.18f, 0.30f, 0.90f), skin.Pill);
                Image coinsPillImg = coinsPill.GetComponent<Image>();
                coinsPillImg.raycastTarget = true;
                coinsPillBtn = coinsPill.GetComponent<Button>() ?? coinsPill.AddComponent<Button>();
                coinsPillBtn.targetGraphic = coinsPillImg;
                CreateFixedIcon("CoinIcon", coinsPill.transform, new Vector2(0.06f, 0.14f), new Vector2(0.25f, 0.86f), skin.IconCoin, Color.white);

                Transform coinsSummary = topBar.Find("CoinsSummary");
                if (coinsSummary != null)
                {
                    coinsSummary.SetParent(coinsPill.transform, false);
                    RepositionRect(coinsSummary, new Vector2(0.26f, 0.06f), new Vector2(0.95f, 0.94f));
                    TMP_Text ct = coinsSummary.GetComponent<TMP_Text>();
                    if (ct != null)
                    {
                        ct.alignment = TextAlignmentOptions.Center;
                        ct.fontSize = 24f;
                        ct.color = Color.white;
                        ct.raycastTarget = false;
                        AddCrispTextShadow(ct.gameObject);
                    }
                }

                // Far Right: Shop Cart Orb with Sale Badge inset inside safe area
                Transform oldShopOrb = topBar.Find("TopShopOrbButton");
                if (oldShopOrb != null) Object.DestroyImmediate(oldShopOrb.gameObject);
                Button shopOrbBtn = CreateCircularIconOrbButton(
                    "TopShopOrbButton", topBar,
                    new Vector2(0.857f, 0.08f), new Vector2(0.975f, 0.92f),
                    skin.Orb, skin.IconShopCart, new Color(0.18f, 0.52f, 0.86f, 0.98f));

                Transform oldSale = shopOrbBtn.transform.Find("SaleBadge");
                if (oldSale != null) Object.DestroyImmediate(oldSale.gameObject);
                GameObject salePill = MilestoneTwoSandboxSetup.CreateUiPanel(
                    "SaleBadge", shopOrbBtn.transform,
                    new Vector2(0.36f, 0.64f), new Vector2(1.04f, 1.04f),
                    new Color(0.98f, 0.44f, 0.10f, 1f), skin.Pill);
                salePill.GetComponent<Image>().raycastTarget = false;
                TMP_Text saleTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                    "SaleText", salePill.transform,
                    new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f),
                    "Sale", 16f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
                saleTxt.raycastTarget = false;
                AddCrispTextShadow(saleTxt.gameObject);

                if (shopOrbBtn != null)
                {
                    SerializedObject menuSo = new SerializedObject(menuCtrl);
                    menuSo.FindProperty("shopButton").objectReferenceValue = shopOrbBtn;
                    menuSo.ApplyModifiedPropertiesWithoutUndo();
                }

                // Hide redundant stars summary pill from top bar
                HideElement(topBar.Find("StarsPillBg"));
                HideElement(topBar.Find("StarsSummary"));
            }

            // Replace plain text header with stylized Tile Explorer Crest Emblem + Bird
            HideElement(safeRoot.Find("TitleText"));
            HideElement(safeRoot.Find("SubtitleText"));
            Transform oldCrest = safeRoot.Find("TileExplorerLogo");
            if (oldCrest != null) Object.DestroyImmediate(oldCrest.gameObject);
            if (skin.Logo != null)
            {
                Image crestImg = CreateFixedIcon(
                    "TileExplorerLogo", safeRoot,
                    new Vector2(0.21f, 0.695f), new Vector2(0.79f, 0.888f),
                    skin.Logo, Color.white);
                crestImg.transform.SetAsFirstSibling();
            }

            // Left Side Widget: Interactive Piggy Bank with Coin Badge (symmetrical with DailyWheelWidget)
            Transform oldPiggy = safeRoot.Find("PiggyBankWidget");
            if (oldPiggy != null) Object.DestroyImmediate(oldPiggy.gameObject);
            GameObject piggyWidget = new GameObject("PiggyBankWidget", typeof(RectTransform), typeof(Image), typeof(Button));
            piggyWidget.transform.SetParent(safeRoot, false);
            RepositionRect(piggyWidget.transform, new Vector2(0.030f, 0.705f), new Vector2(0.200f, 0.855f));
            Image piggyHit = piggyWidget.GetComponent<Image>();
            piggyHit.color = new Color(1f, 1f, 1f, 0.004f);
            piggyHit.raycastTarget = true;
            Button piggyBtn = piggyWidget.GetComponent<Button>();
            piggyBtn.targetGraphic = piggyHit;
            if (skin.ArtPiggyBank != null)
            {
                Image piggyArt = CreateFixedIcon("PiggyArt", piggyWidget.transform, new Vector2(0.06f, 0.29f), new Vector2(0.94f, 0.98f), skin.ArtPiggyBank, Color.white);
                piggyArt.raycastTarget = false;
            }
            GameObject piggyBadge = MilestoneTwoSandboxSetup.CreateUiPanel(
                "PiggyBadge", piggyWidget.transform,
                new Vector2(0.02f, 0.00f), new Vector2(0.98f, 0.28f),
                new Color(0.10f, 0.15f, 0.25f, 0.95f), skin.Pill);
            piggyBadge.GetComponent<Image>().raycastTarget = false;
            CreateFixedIcon("CoinIcon", piggyBadge.transform, new Vector2(0.64f, 0.12f), new Vector2(0.94f, 0.88f), skin.IconCoin, Color.white);
            TMP_Text piggyTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "PiggyLabel", piggyBadge.transform,
                new Vector2(0.06f, 0.04f), new Vector2(0.62f, 0.96f),
                "120", 19f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
            piggyTxt.raycastTarget = false;
            AddCrispTextShadow(piggyTxt.gameObject);

            // Right Side Widget 1: Interactive Daily Fortune Wheel + matching Spin pill badge
            Transform oldWheel = safeRoot.Find("DailyWheelWidget");
            if (oldWheel != null) Object.DestroyImmediate(oldWheel.gameObject);
            GameObject wheelWidget = new GameObject("DailyWheelWidget", typeof(RectTransform), typeof(Image), typeof(Button));
            wheelWidget.transform.SetParent(safeRoot, false);
            RepositionRect(wheelWidget.transform, new Vector2(0.800f, 0.705f), new Vector2(0.970f, 0.855f));
            Image wheelHit = wheelWidget.GetComponent<Image>();
            wheelHit.color = new Color(1f, 1f, 1f, 0.004f);
            wheelHit.raycastTarget = true;
            Button wheelBtn = wheelWidget.GetComponent<Button>();
            wheelBtn.targetGraphic = wheelHit;
            if (skin.ArtDailySpinner != null)
            {
                Image wheelArt = CreateFixedIcon("WheelArt", wheelWidget.transform, new Vector2(0.06f, 0.29f), new Vector2(0.94f, 0.98f), skin.ArtDailySpinner, Color.white);
                wheelArt.raycastTarget = false;
            }
            GameObject wheelSpinPill = MilestoneTwoSandboxSetup.CreateUiPanel(
                "WheelSpinPill", wheelWidget.transform,
                new Vector2(0.02f, 0.00f), new Vector2(0.98f, 0.28f),
                new Color(0.10f, 0.15f, 0.25f, 0.95f), skin.Pill);
            wheelSpinPill.GetComponent<Image>().raycastTarget = false;
            TMP_Text wheelSpinTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "WheelSpinLabel", wheelSpinPill.transform,
                new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.96f),
                "Spin!", 19f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(1f, 0.92f, 0.45f, 1f), skin.Font);
            wheelSpinTxt.raycastTarget = false;
            AddCrispTextShadow(wheelSpinTxt.gameObject);

            GameObject wheelDot = MilestoneTwoSandboxSetup.CreateUiPanel(
                "WheelNotifyDot", wheelWidget.transform,
                new Vector2(0.72f, 0.72f), new Vector2(0.98f, 0.98f),
                new Color(0.96f, 0.24f, 0.20f, 1f), skin.Orb);
            wheelDot.GetComponent<Image>().raycastTarget = false;
            TMP_Text wheelDotTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "DotLabel", wheelDot.transform,
                new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f),
                "!", 18f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
            wheelDotTxt.raycastTarget = false;
            AddCrispTextShadow(wheelDotTxt.gameObject);

            // Right Side Widget 2: Interactive Star Chest with Live UTC Countdown Timer
            Transform oldOwl = safeRoot.Find("TimedOwlWidget");
            if (oldOwl != null) Object.DestroyImmediate(oldOwl.gameObject);
            GameObject owlWidget = new GameObject("TimedOwlWidget", typeof(RectTransform), typeof(Image), typeof(Button));
            owlWidget.transform.SetParent(safeRoot, false);
            RepositionRect(owlWidget.transform, new Vector2(0.800f, 0.540f), new Vector2(0.970f, 0.690f));
            Image owlHit = owlWidget.GetComponent<Image>();
            owlHit.color = new Color(1f, 1f, 1f, 0.004f);
            owlHit.raycastTarget = true;
            Button owlBtn = owlWidget.GetComponent<Button>();
            owlBtn.targetGraphic = owlHit;
            if (skin.ArtTreasureChest != null)
            {
                Image owlArt = CreateFixedIcon("OwlArt", owlWidget.transform, new Vector2(0.06f, 0.29f), new Vector2(0.94f, 0.98f), skin.ArtTreasureChest, Color.white);
                owlArt.raycastTarget = false;
            }
            GameObject owlTimerPill = MilestoneTwoSandboxSetup.CreateUiPanel(
                "OwlTimerPill", owlWidget.transform,
                new Vector2(0.00f, 0.00f), new Vector2(1.00f, 0.28f),
                new Color(0.08f, 0.18f, 0.32f, 0.94f), skin.Pill);
            owlTimerPill.GetComponent<Image>().raycastTarget = false;
            TMP_Text owlTimerTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "OwlTimerLabel", owlTimerPill.transform,
                new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f),
                "00:00:00", 17f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
            owlTimerTxt.raycastTarget = false;
            AddCrispTextShadow(owlTimerTxt.gameObject);

            // Interactive Star Chest Progress Pill cleanly centered above PlayButton
            Transform oldMiniPill = safeRoot.Find("HomeEventMiniPill");
            if (oldMiniPill != null) Object.DestroyImmediate(oldMiniPill.gameObject);
            Sprite btn3dHero = skin.Button3D != null ? skin.Button3D : skin.Pill;
            GameObject miniPill = MilestoneTwoSandboxSetup.CreateUiPanel(
                "HomeEventMiniPill", safeRoot,
                new Vector2(0.32f, 0.296f), new Vector2(0.68f, 0.348f),
                new Color(0.16f, 0.56f, 0.90f, 0.96f), btn3dHero);
            Image miniPillImg = miniPill.GetComponent<Image>();
            miniPillImg.raycastTarget = true;
            Button starProgressPillBtn = miniPill.AddComponent<Button>();
            starProgressPillBtn.targetGraphic = miniPillImg;
            CreateFixedIcon("MiniStarIcon", miniPill.transform, new Vector2(0.08f, 0.14f), new Vector2(0.28f, 0.86f), skin.IconStarGold, Color.white);
            TMP_Text starProgressPillTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "MiniStarLabel", miniPill.transform,
                new Vector2(0.28f, 0.06f), new Vector2(0.94f, 0.94f),
                "0 / 15", 22f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
            starProgressPillTxt.raycastTarget = false;
            AddCrispTextShadow(starProgressPillTxt.gameObject);

            // Primary Play CTA Button cleanly separated from bottom-left Panda Avatar
            Transform playTf = safeRoot.Find("PlayButton");
            GameObject firstTryTagRoot = null;
            if (playTf != null)
            {
                RepositionRect(playTf, new Vector2(0.23f, 0.174f), new Vector2(0.77f, 0.276f));
                StyleButton(playTf, btn3dHero, new Color(0.24f, 0.82f, 0.16f, 1f), addShadow: true);

                TMP_Text playTxt = playTf.GetComponentInChildren<TMP_Text>();
                if (playTxt != null)
                {
                    playTxt.text = "Level 1";
                    playTxt.fontSize = 44f;
                    playTxt.fontStyle = FontStyles.Bold;
                    playTxt.color = Color.white;
                    playTxt.raycastTarget = false;
                    AddCrispTextShadow(playTxt.gameObject);
                }

                // Attached X2 1st Try luggage tag on top-right edge tilted like home.jpg
                Transform oldTag = playTf.Find("Tag_FirstTry");
                if (oldTag != null) Object.DestroyImmediate(oldTag.gameObject);
                firstTryTagRoot = MilestoneTwoSandboxSetup.CreateUiPanel(
                    "Tag_FirstTry", playTf,
                    new Vector2(0.78f, 0.34f), new Vector2(1.06f, 1.04f),
                    new Color(0.98f, 0.46f, 0.08f, 1f), skin.Pill);
                firstTryTagRoot.GetComponent<Image>().raycastTarget = false;
                firstTryTagRoot.transform.localRotation = Quaternion.Euler(0f, 0f, -14f);
                TMP_Text tagTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                    "TagLabel", firstTryTagRoot.transform,
                    new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f),
                    "<color=#FFF066>X2</color>\n1st Try", 18f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
                tagTxt.raycastTarget = false;
                AddCrispTextShadow(tagTxt.gameObject);
            }

            // Bottom-Left Avatar Badge: Framed circular Panda Avatar + Rank badge (zero overlap with PlayButton or Banner)
            Transform oldPanda = safeRoot.Find("PandaAvatarBadge");
            if (oldPanda != null) Object.DestroyImmediate(oldPanda.gameObject);
            GameObject pandaBadge = new GameObject("PandaAvatarBadge", typeof(RectTransform), typeof(Image), typeof(Button));
            pandaBadge.transform.SetParent(safeRoot, false);
            RepositionRect(pandaBadge.transform, new Vector2(0.025f, 0.070f), new Vector2(0.195f, 0.174f));
            Image pandaHit = pandaBadge.GetComponent<Image>();
            pandaHit.color = new Color(1f, 1f, 1f, 0.004f);
            pandaHit.raycastTarget = true;
            Button pandaBtn = pandaBadge.GetComponent<Button>();
            pandaBtn.targetGraphic = pandaHit;

            GameObject pandaRing = MilestoneTwoSandboxSetup.CreateUiPanel(
                "PandaRing", pandaBadge.transform,
                new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Color(0.16f, 0.50f, 0.84f, 0.96f), skin.Orb);
            AspectRatioFitter pandaRingFitter = pandaRing.AddComponent<AspectRatioFitter>();
            pandaRingFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            pandaRingFitter.aspectRatio = 1f;
            pandaRing.GetComponent<Image>().raycastTarget = false;

            if (skin.ArtPandaAvatar != null)
            {
                Image pandaArt = CreateFixedIcon("PandaArt", pandaRing.transform, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f), skin.ArtPandaAvatar, Color.white);
                pandaArt.raycastTarget = false;
            }
            GameObject pandaRank = MilestoneTwoSandboxSetup.CreateUiPanel(
                "RankBadge", pandaRing.transform,
                new Vector2(0.64f, -0.02f), new Vector2(1.04f, 0.38f),
                new Color(0.98f, 0.68f, 0.12f, 1f), skin.Orb);
            pandaRank.GetComponent<Image>().raycastTarget = false;
            TMP_Text rankTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "RankLabel", pandaRank.transform,
                new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f),
                "1", 21f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
            rankTxt.raycastTarget = false;
            AddCrispTextShadow(rankTxt.gameObject);

            // Interactive Piggy Bank / Star Chest popup overlay
            Transform oldHomeAction = safeRoot.Find("HomeActionPopupOverlay");
            if (oldHomeAction != null) Object.DestroyImmediate(oldHomeAction.gameObject);
            Sprite creamPopupCard = skin.CreamCard != null ? skin.CreamCard : skin.ModalCard;
            GameObject homeActionOverlay = MilestoneTwoSandboxSetup.CreateUiPanel(
                "HomeActionPopupOverlay", safeRoot,
                new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Color(0.03f, 0.06f, 0.14f, 0.72f), null);
            GameObject homeActionCard = MilestoneTwoSandboxSetup.CreateUiPanel(
                "PopupCard", homeActionOverlay.transform,
                new Vector2(0.08f, 0.28f), new Vector2(0.92f, 0.74f),
                Color.white, creamPopupCard);
            CreateFixedIcon(
                "HeaderWave", homeActionCard.transform,
                new Vector2(0.00f, 0.78f), new Vector2(1.00f, 1.00f),
                skin.BlueWaveHeader != null ? skin.BlueWaveHeader : skin.ModalCard, Color.white);
            TMP_Text popupTitle = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "PopupTitleLabel", homeActionCard.transform,
                new Vector2(0.12f, 0.80f), new Vector2(0.88f, 0.97f),
                "Piggy Bank", 38f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
            AddCrispTextShadow(popupTitle.gameObject);
            Button popupCloseBtn = CreateCircularIconOrbButton(
                "PopupCloseButton", homeActionCard.transform,
                new Vector2(0.84f, 0.82f), new Vector2(1.03f, 1.03f),
                skin.RedCloseOrb != null ? skin.RedCloseOrb : skin.Orb,
                null, Color.white);
            TMP_Text popupBody = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "PopupBodyLabel", homeActionCard.transform,
                new Vector2(0.08f, 0.28f), new Vector2(0.92f, 0.74f),
                "Collect bonus coins as you win levels!", 26f, FontStyles.Normal, TextAlignmentOptions.Center,
                new Color(0.18f, 0.24f, 0.34f, 1f), skin.Font);
            GameObject popupPrimaryGo = MilestoneTwoSandboxSetup.CreateUiPanel(
                "PopupPrimaryButton", homeActionCard.transform,
                new Vector2(0.18f, 0.06f), new Vector2(0.82f, 0.23f),
                new Color(0.24f, 0.80f, 0.18f, 1f), btn3dHero);
            Button popupPrimaryBtn = popupPrimaryGo.AddComponent<Button>();
            popupPrimaryBtn.targetGraphic = popupPrimaryGo.GetComponent<Image>();
            TMP_Text popupPrimaryTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "PopupPrimaryLabel", popupPrimaryGo.transform,
                new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f),
                "Collect", 30f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
            popupPrimaryTxt.raycastTarget = false;
            AddCrispTextShadow(popupPrimaryTxt.gameObject);
            homeActionOverlay.SetActive(false);

            // Wire all interactive MainMenu widgets on MainMenuController
            var finalMenuSo = new SerializedObject(menuCtrl);
            finalMenuSo.FindProperty("coinsPillButton").objectReferenceValue = coinsPillBtn;
            finalMenuSo.FindProperty("piggyBankButton").objectReferenceValue = piggyBtn;
            finalMenuSo.FindProperty("piggyCoinsLabel").objectReferenceValue = piggyTxt;
            finalMenuSo.FindProperty("dailyWheelButton").objectReferenceValue = wheelBtn;
            finalMenuSo.FindProperty("dailyWheelBadge").objectReferenceValue = wheelDot;
            finalMenuSo.FindProperty("timedChestButton").objectReferenceValue = owlBtn;
            finalMenuSo.FindProperty("timedChestTimerLabel").objectReferenceValue = owlTimerTxt;
            finalMenuSo.FindProperty("pandaAvatarButton").objectReferenceValue = pandaBtn;
            finalMenuSo.FindProperty("explorerRankLabel").objectReferenceValue = rankTxt;
            finalMenuSo.FindProperty("starProgressPillButton").objectReferenceValue = starProgressPillBtn;
            finalMenuSo.FindProperty("starProgressPillLabel").objectReferenceValue = starProgressPillTxt;
            finalMenuSo.FindProperty("firstTryTagRoot").objectReferenceValue = firstTryTagRoot;
            finalMenuSo.FindProperty("homeActionPopupRoot").objectReferenceValue = homeActionOverlay;
            finalMenuSo.FindProperty("homeActionTitleLabel").objectReferenceValue = popupTitle;
            finalMenuSo.FindProperty("homeActionBodyLabel").objectReferenceValue = popupBody;
            finalMenuSo.FindProperty("homeActionPrimaryButton").objectReferenceValue = popupPrimaryBtn;
            finalMenuSo.FindProperty("homeActionPrimaryLabel").objectReferenceValue = popupPrimaryTxt;
            finalMenuSo.FindProperty("homeActionCloseButton").objectReferenceValue = popupCloseBtn;
            finalMenuSo.ApplyModifiedPropertiesWithoutUndo();

            // Hide redundant bottom-right map button (top bar has the globe orb matching home.jpg)
            HideElement(safeRoot.Find("LevelMapButton"));

            HideElement(safeRoot.Find("ShopButton"));
            HideElement(safeRoot.Find("DailyRewardsButton"));
            HideElement(safeRoot.Find("ProfileSyncButton"));
            HideElement(safeRoot.Find("StagePillBg"));
            HideElement(safeRoot.Find("StageLabel"));

            // Ensure all modals render cleanly above MainMenu widgets
            safeRoot.Find("HomeActionPopupOverlay")?.SetAsLastSibling();
            safeRoot.Find("SettingsOverlay")?.SetAsLastSibling();
            safeRoot.Find("ProfileOverlay")?.SetAsLastSibling();
            safeRoot.Find("ShopOverlay")?.SetAsLastSibling();
            safeRoot.Find("DailyRewardsOverlay")?.SetAsLastSibling();

            // Restyle all Modals on MainMenu
            RestyleMenuModals(safeRoot, skin);
            RestyleTestAdOverlayInScene(skin);
            DisableNavigationOnAllButtons(safeRoot);

            EditorSceneManager.SaveScene(scene, MilestoneThreeProjectSetup.MainMenuScenePath);
        }

        private static void RestyleMenuModals(Transform safeRoot, UiSkinPack skin)
        {
            Color cardCreamTint = Color.white;
            Sprite creamCard = skin.CreamCard != null ? skin.CreamCard : skin.ModalCard;

            // =========================================================================
            // 1. SETTINGS MODAL (matching settings.jpg)
            // =========================================================================
            Transform settingsOverlay = safeRoot.Find("SettingsOverlay");
            Transform settingsCard = settingsOverlay != null ? settingsOverlay.Find("SettingsCard") : null;
            if (settingsCard != null)
            {
                RepositionRect(settingsCard, new Vector2(0.06f, 0.12f), new Vector2(0.94f, 0.88f));
                ApplyImageSkin(settingsCard.GetComponent<Image>(), creamCard, cardCreamTint);

                // Blue cloud header across top edge
                Transform oldHeader = settingsCard.Find("SettingsWaveHeader");
                if (oldHeader != null) Object.DestroyImmediate(oldHeader.gameObject);
                Sprite blueHdr = skin.BlueWaveHeader != null ? skin.BlueWaveHeader : skin.Ribbon;
                GameObject headerGo = MilestoneTwoSandboxSetup.CreateUiPanel(
                    "SettingsWaveHeader", settingsCard,
                    new Vector2(0.10f, 0.90f), new Vector2(0.90f, 1.015f),
                    Color.white, blueHdr);
                headerGo.GetComponent<Image>().raycastTarget = false;
                TMP_Text hdrTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                    "SettingsTitle", headerGo.transform,
                    new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f),
                    "Settings", 36f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
                hdrTxt.raycastTarget = false;
                AddCrispTextShadow(hdrTxt.gameObject);
                HideElement(settingsCard.Find("SettingsTitle"));

                // Red circular close orb at top-right (above header)
                Transform closeBtn = settingsCard.Find("CloseSettingsButton");
                if (closeBtn != null)
                {
                    ConvertExistingButtonToIconOrb(
                        closeBtn,
                        new Vector2(0.865f, 0.895f), new Vector2(0.995f, 1.005f),
                        skin.RedCloseOrb != null ? skin.RedCloseOrb : skin.Orb, null, Color.white);
                    closeBtn.SetAsLastSibling();
                }

                // Row of 5 circular buttons (Music, Sound SFX, Profile, Vibrate/Haptics, Notifications Bell)
                // Orb 0: Music Note
                Transform oldMusic = settingsCard.Find("MusicOrbButton");
                if (oldMusic != null) Object.DestroyImmediate(oldMusic.gameObject);
                Button musicOrbBtn = CreateCircularIconOrbButton(
                    "MusicOrbButton", settingsCard,
                    new Vector2(0.04f, 0.74f), new Vector2(0.20f, 0.87f),
                    skin.Orb, skin.IconMusicNote, new Color(0.18f, 0.74f, 0.38f, 1f));

                // Orb 1: Speaker (SoundToggleButton)
                Transform soundBtn = settingsCard.Find("SoundToggleButton");
                if (soundBtn != null)
                {
                    ConvertExistingButtonToIconOrb(
                        soundBtn,
                        new Vector2(0.23f, 0.74f), new Vector2(0.39f, 0.87f),
                        skin.Orb, skin.IconSpeaker, new Color(0.18f, 0.74f, 0.38f, 1f));
                    HideElement(soundBtn.Find("SoundToggleLabel"));
                }

                // Orb 2: Profile Silhouette
                Transform oldUser = settingsCard.Find("UserOrbButton");
                if (oldUser != null) Object.DestroyImmediate(oldUser.gameObject);
                Button profileOrbBtn = CreateCircularIconOrbButton(
                    "UserOrbButton", settingsCard,
                    new Vector2(0.42f, 0.74f), new Vector2(0.58f, 0.87f),
                    skin.Orb, skin.IconProfile, new Color(0.18f, 0.74f, 0.38f, 1f));

                // Orb 3: Vibrate / Haptics (HapticsToggleButton)
                Transform oldVib = settingsCard.Find("VibrateOrbButton");
                if (oldVib != null) Object.DestroyImmediate(oldVib.gameObject);
                Transform hapticsBtn = settingsCard.Find("HapticsToggleButton");
                if (hapticsBtn != null)
                {
                    ConvertExistingButtonToIconOrb(
                        hapticsBtn,
                        new Vector2(0.61f, 0.74f), new Vector2(0.77f, 0.87f),
                        skin.Orb, skin.IconVibrate, new Color(0.18f, 0.74f, 0.38f, 1f));
                    HideElement(hapticsBtn.Find("HapticsToggleLabel"));
                }

                // Orb 4: Green Bell (Notifications)
                Transform oldBell = settingsCard.Find("BellOrbButton");
                if (oldBell != null) Object.DestroyImmediate(oldBell.gameObject);
                Button bellOrbBtn = CreateCircularIconOrbButton(
                    "BellOrbButton", settingsCard,
                    new Vector2(0.80f, 0.74f), new Vector2(0.96f, 0.87f),
                    skin.Orb, skin.IconBell, new Color(0.18f, 0.74f, 0.38f, 1f));

                // Color-friendly Mode row (interactive slider switch)
                Transform oldColorRow = settingsCard.Find("ColorFriendlyRow");
                if (oldColorRow != null) Object.DestroyImmediate(oldColorRow.gameObject);
                GameObject colorRow = new GameObject("ColorFriendlyRow", typeof(RectTransform));
                colorRow.transform.SetParent(settingsCard, false);
                RepositionRect(colorRow.transform, new Vector2(0.06f, 0.63f), new Vector2(0.94f, 0.71f));
                MilestoneTwoSandboxSetup.CreateTmpLabel(
                    "ColorFriendlyLabel", colorRow.transform,
                    new Vector2(0.02f, 0.10f), new Vector2(0.68f, 0.90f),
                    "Color-friendly Mode", 26f, FontStyles.Bold, TextAlignmentOptions.Left, new Color(0.20f, 0.24f, 0.32f, 1f), skin.Font);
                GameObject switchBg = MilestoneTwoSandboxSetup.CreateUiPanel(
                    "SwitchTrack", colorRow.transform,
                    new Vector2(0.72f, 0.14f), new Vector2(0.96f, 0.86f),
                    new Color(0.48f, 0.48f, 0.56f, 1f), skin.SwitchTrack != null ? skin.SwitchTrack : skin.Pill);
                Image switchTrackImg = switchBg.GetComponent<Image>();
                switchTrackImg.raycastTarget = true;
                Button colorFriendlyBtn = switchBg.AddComponent<Button>();
                colorFriendlyBtn.targetGraphic = switchTrackImg;
                Image switchHandleImg = CreateFixedIcon("SwitchHandle", switchBg.transform, new Vector2(0.08f, 0.10f), new Vector2(0.48f, 0.90f), skin.Orb, Color.white);
                switchHandleImg.raycastTarget = false;
                RectTransform switchHandleRect = switchHandleImg.GetComponent<RectTransform>();

                // Community box: "Join Us!"
                Transform oldJoinBox = settingsCard.Find("JoinUsBox");
                if (oldJoinBox != null) Object.DestroyImmediate(oldJoinBox.gameObject);
                Sprite innerBoxSprite = skin.CreamInnerBox != null ? skin.CreamInnerBox : skin.ModalCard;
                GameObject joinBox = MilestoneTwoSandboxSetup.CreateUiPanel(
                    "JoinUsBox", settingsCard,
                    new Vector2(0.06f, 0.47f), new Vector2(0.94f, 0.61f),
                    Color.white, innerBoxSprite);
                MilestoneTwoSandboxSetup.CreateTmpLabel(
                    "JoinTitle", joinBox.transform,
                    new Vector2(0.06f, 0.15f), new Vector2(0.48f, 0.85f),
                    "Join Us!", 30f, FontStyles.Bold, TextAlignmentOptions.Left, new Color(0.20f, 0.24f, 0.32f, 1f), skin.Font);

                Button fbBtn = CreateCircularIconOrbButton(
                    "FacebookButton", joinBox.transform,
                    new Vector2(0.54f, 0.15f), new Vector2(0.72f, 0.85f),
                    skin.Orb, null, new Color(0.16f, 0.46f, 0.92f, 1f));
                TMP_Text fbTxt = MilestoneTwoSandboxSetup.CreateTmpLabel("FbTxt", fbBtn.transform, new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.9f), "f", 34f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
                fbTxt.raycastTarget = false;

                Button friendsBtn = CreateCircularIconOrbButton(
                    "FriendsButton", joinBox.transform,
                    new Vector2(0.76f, 0.15f), new Vector2(0.94f, 0.85f),
                    skin.Orb, skin.IconProfile, new Color(0.18f, 0.54f, 0.94f, 1f));

                // Vertically stacked 3D buttons (matching settings.jpg)
                Sprite btn3d = skin.Button3D != null ? skin.Button3D : skin.Pill;
                // Stacked Button 1 (Yellow 3D): "Language"
                Transform langBtn = settingsCard.Find("PrivacyConsentButton");
                if (langBtn != null)
                {
                    RepositionRect(langBtn, new Vector2(0.10f, 0.325f), new Vector2(0.90f, 0.435f));
                    StyleButton(langBtn, btn3d, new Color(0.98f, 0.68f, 0.08f, 1f), addShadow: true);
                    TMP_Text lTxt = langBtn.GetComponentInChildren<TMP_Text>();
                    if (lTxt != null)
                    {
                        lTxt.text = "Language";
                        lTxt.fontSize = 32f;
                        lTxt.fontStyle = FontStyles.Bold;
                        lTxt.color = Color.white;
                        AddCrispTextShadow(lTxt.gameObject);
                    }
                }

                // Stacked Button 2 (Blue 3D): "Support"
                Transform suppBtn = settingsCard.Find("ResetProgressButton");
                if (suppBtn != null)
                {
                    RepositionRect(suppBtn, new Vector2(0.10f, 0.195f), new Vector2(0.90f, 0.305f));
                    StyleButton(suppBtn, btn3d, new Color(0.20f, 0.62f, 0.94f, 1f), addShadow: true);
                    TMP_Text sTxt = suppBtn.GetComponentInChildren<TMP_Text>();
                    if (sTxt != null)
                    {
                        sTxt.text = "Support";
                        sTxt.fontSize = 32f;
                        sTxt.fontStyle = FontStyles.Bold;
                        sTxt.color = Color.white;
                        AddCrispTextShadow(sTxt.gameObject);
                    }
                }

                // Status feedback line cleanly positioned above footer
                Transform privacyInfoTf = settingsCard.Find("PrivacyInfoLabel");
                TMP_Text privacyInfoTxt = null;
                if (privacyInfoTf != null)
                {
                    privacyInfoTf.gameObject.SetActive(true);
                    RepositionRect(privacyInfoTf, new Vector2(0.06f, 0.132f), new Vector2(0.94f, 0.186f));
                    privacyInfoTxt = privacyInfoTf.GetComponent<TMP_Text>();
                    if (privacyInfoTxt != null)
                    {
                        privacyInfoTxt.text = "Audio, notifications & cloud profile active.";
                        privacyInfoTxt.fontSize = 18f;
                        privacyInfoTxt.fontStyle = FontStyles.Normal;
                        privacyInfoTxt.alignment = TextAlignmentOptions.Center;
                        privacyInfoTxt.color = new Color(0.24f, 0.32f, 0.42f, 1f);
                    }
                }

                // Footer links: clickable Privacy Policy | clickable Terms of Service | Version
                Transform oldFooter = settingsCard.Find("SettingsFooter");
                if (oldFooter != null) Object.DestroyImmediate(oldFooter.gameObject);
                GameObject footerGo = new GameObject("SettingsFooter", typeof(RectTransform));
                footerGo.transform.SetParent(settingsCard, false);
                RepositionRect(footerGo.transform, new Vector2(0.06f, 0.02f), new Vector2(0.94f, 0.125f));

                GameObject privBtnGo = MilestoneTwoSandboxSetup.CreateUiPanel(
                    "PrivacyPolicyButton", footerGo.transform,
                    new Vector2(0.04f, 0.42f), new Vector2(0.48f, 0.96f),
                    new Color(1f, 1f, 1f, 0.004f), null);
                Button privPolicyBtn = privBtnGo.AddComponent<Button>();
                privPolicyBtn.targetGraphic = privBtnGo.GetComponent<Image>();
                TMP_Text privTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                    "Label", privBtnGo.transform,
                    new Vector2(0f, 0f), new Vector2(1f, 1f),
                    "<u>Privacy Policy</u>", 20f, FontStyles.Bold, TextAlignmentOptions.Center,
                    new Color(0.24f, 0.32f, 0.42f, 1f), skin.Font);
                privTxt.raycastTarget = false;

                GameObject termsBtnGo = MilestoneTwoSandboxSetup.CreateUiPanel(
                    "TermsServiceButton", footerGo.transform,
                    new Vector2(0.52f, 0.42f), new Vector2(0.96f, 0.96f),
                    new Color(1f, 1f, 1f, 0.004f), null);
                Button termsServiceBtn = termsBtnGo.AddComponent<Button>();
                termsServiceBtn.targetGraphic = termsBtnGo.GetComponent<Image>();
                TMP_Text termsTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                    "Label", termsBtnGo.transform,
                    new Vector2(0f, 0f), new Vector2(1f, 1f),
                    "<u>Terms of Service</u>", 20f, FontStyles.Bold, TextAlignmentOptions.Center,
                    new Color(0.24f, 0.32f, 0.42f, 1f), skin.Font);
                termsTxt.raycastTarget = false;

                MilestoneTwoSandboxSetup.CreateTmpLabel(
                    "VersionText", footerGo.transform,
                    new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.40f),
                    "Version 1.84.1", 16f, FontStyles.Normal, TextAlignmentOptions.Center,
                    new Color(0.50f, 0.58f, 0.68f, 1f), skin.Font);

                SettingsModalView setView = settingsOverlay.GetComponent<SettingsModalView>() ?? settingsCard.GetComponentInParent<SettingsModalView>(true);
                ProfileModalView linkedProfile = safeRoot.Find("ProfileOverlay")?.GetComponent<ProfileModalView>();
                if (setView != null)
                {
                    var so = new SerializedObject(setView);
                    so.FindProperty("soundToggleLabel").objectReferenceValue = null;
                    so.FindProperty("hapticsToggleLabel").objectReferenceValue = null;
                    so.FindProperty("musicOrbButton").objectReferenceValue = musicOrbBtn;
                    so.FindProperty("profileOrbButton").objectReferenceValue = profileOrbBtn;
                    so.FindProperty("notificationsOrbButton").objectReferenceValue = bellOrbBtn;
                    so.FindProperty("colorFriendlyButton").objectReferenceValue = colorFriendlyBtn;
                    so.FindProperty("colorFriendlyTrackImage").objectReferenceValue = switchTrackImg;
                    so.FindProperty("colorFriendlyHandleRect").objectReferenceValue = switchHandleRect;
                    so.FindProperty("facebookButton").objectReferenceValue = fbBtn;
                    so.FindProperty("friendsButton").objectReferenceValue = friendsBtn;
                    so.FindProperty("privacyPolicyButton").objectReferenceValue = privPolicyBtn;
                    so.FindProperty("termsServiceButton").objectReferenceValue = termsServiceBtn;
                    so.FindProperty("linkedProfileModal").objectReferenceValue = linkedProfile;
                    so.FindProperty("privacyPolicyUrl").stringValue = "https://praveen-bhusaraddi.github.io/TileExplorer3pleMatch/privacy-policy.html";
                    so.FindProperty("termsOfServiceUrl").stringValue = "https://praveen-bhusaraddi.github.io/TileExplorer3pleMatch/terms-of-service.html";
                    so.FindProperty("accountDeletionUrl").stringValue = "https://praveen-bhusaraddi.github.io/TileExplorer3pleMatch/delete-account.html";
                    if (privacyInfoTxt != null)
                    {
                        so.FindProperty("privacyInfoLabel").objectReferenceValue = privacyInfoTxt;
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // Profile Modal -> CreamCard + BlueWaveHeader + Top-Right RedCloseOrb + High-Contrast Text
            Transform profileOverlay = safeRoot.Find("ProfileOverlay");
            Transform profileCard = profileOverlay != null ? profileOverlay.Find("ProfileCard") : null;
            if (profileCard != null)
            {
                RepositionRect(profileCard, new Vector2(0.05f, 0.11f), new Vector2(0.95f, 0.88f));
                ApplyImageSkin(profileCard.GetComponent<Image>(), creamCard, cardCreamTint);

                Sprite blueHdr = skin.BlueWaveHeader != null ? skin.BlueWaveHeader : skin.Ribbon;
                AddTopRibbonToCard(
                    profileCard, "ProfileWaveHeader", blueHdr, Color.white,
                    "Player Profile", skin.Font, 34f,
                    new Vector2(0.12f, 0.90f), new Vector2(0.88f, 1.015f));
                HideElement(profileCard.Find("ProfileTitle"));

                Transform closeProfileTf = profileCard.Find("CloseProfileButton");
                if (closeProfileTf != null)
                {
                    ConvertExistingButtonToIconOrb(
                        closeProfileTf,
                        new Vector2(0.86f, 0.89f), new Vector2(1.00f, 1.01f),
                        skin.RedCloseOrb != null ? skin.RedCloseOrb : skin.Orb,
                        null, Color.white);
                    closeProfileTf.SetAsLastSibling();
                }

                Transform accStatusTf = profileCard.Find("AccountStatusLabel");
                if (accStatusTf != null)
                {
                    RepositionRect(accStatusTf, new Vector2(0.06f, 0.818f), new Vector2(0.94f, 0.882f));
                    TMP_Text accTxt = accStatusTf.GetComponent<TMP_Text>();
                    if (accTxt != null)
                    {
                        accTxt.fontSize = 23f;
                        accTxt.fontStyle = FontStyles.Bold;
                        accTxt.color = new Color(0.11f, 0.22f, 0.40f, 1f);
                        accTxt.alignment = TextAlignmentOptions.Center;
                        accTxt.raycastTarget = false;
                    }
                }

                Transform syncStatusTf = profileCard.Find("SyncStatusLabel");
                if (syncStatusTf != null)
                {
                    RepositionRect(syncStatusTf, new Vector2(0.06f, 0.762f), new Vector2(0.94f, 0.816f));
                    TMP_Text syncTxt = syncStatusTf.GetComponent<TMP_Text>();
                    if (syncTxt != null)
                    {
                        syncTxt.fontSize = 19f;
                        syncTxt.color = new Color(0.28f, 0.36f, 0.48f, 1f);
                        syncTxt.alignment = TextAlignmentOptions.Center;
                        syncTxt.raycastTarget = false;
                    }
                }

                void StyleProfileInput(string name, Vector2 aMin, Vector2 aMax)
                {
                    Transform tf = profileCard.Find(name);
                    if (tf == null) return;
                    RepositionRect(tf, aMin, aMax);
                    Image img = tf.GetComponent<Image>();
                    ApplyImageSkin(img, skin.Pill, new Color(0.11f, 0.17f, 0.27f, 1f));
                }

                StyleProfileInput("DisplayNameInput", new Vector2(0.06f, 0.655f), new Vector2(0.67f, 0.740f));
                StyleProfileInput("EmailInput", new Vector2(0.06f, 0.548f), new Vector2(0.94f, 0.633f));
                StyleProfileInput("PasswordInput", new Vector2(0.06f, 0.441f), new Vector2(0.94f, 0.526f));

                Sprite btn3d = skin.Button3D != null ? skin.Button3D : skin.Pill;
                void StyleProfileButton(string name, Vector2 aMin, Vector2 aMax, Color col)
                {
                    Transform tf = profileCard.Find(name);
                    if (tf == null) return;
                    RepositionRect(tf, aMin, aMax);
                    StyleButton(tf, btn3d, col, addShadow: true);
                    TMP_Text lbl = tf.GetComponentInChildren<TMP_Text>();
                    if (lbl != null)
                    {
                        lbl.color = Color.white;
                        lbl.raycastTarget = false;
                    }
                }

                StyleProfileButton("SaveNameButton", new Vector2(0.69f, 0.655f), new Vector2(0.94f, 0.740f), new Color(0.22f, 0.78f, 0.22f, 1f));
                StyleProfileButton("GuestSignInButton", new Vector2(0.06f, 0.330f), new Vector2(0.94f, 0.415f), new Color(0.18f, 0.54f, 0.92f, 1f));
                StyleProfileButton("LinkEmailButton", new Vector2(0.06f, 0.330f), new Vector2(0.94f, 0.415f), new Color(0.92f, 0.56f, 0.12f, 1f));
                StyleProfileButton("SignInButton", new Vector2(0.06f, 0.225f), new Vector2(0.485f, 0.310f), new Color(0.20f, 0.74f, 0.34f, 1f));
                StyleProfileButton("SignUpButton", new Vector2(0.515f, 0.225f), new Vector2(0.94f, 0.310f), new Color(0.22f, 0.48f, 0.88f, 1f));
                StyleProfileButton("SyncNowButton", new Vector2(0.06f, 0.120f), new Vector2(0.94f, 0.205f), new Color(0.14f, 0.62f, 0.80f, 1f));
                StyleProfileButton("SignOutButton", new Vector2(0.515f, 0.218f), new Vector2(0.94f, 0.296f), new Color(0.84f, 0.42f, 0.18f, 1f));

                Transform oldDeleteBtn = profileCard.Find("DeleteAccountButton");
                if (oldDeleteBtn != null) Object.DestroyImmediate(oldDeleteBtn.gameObject);
                GameObject deleteBtnGo = MilestoneTwoSandboxSetup.CreateUiPanel(
                    "DeleteAccountButton", profileCard,
                    new Vector2(0.06f, 0.120f), new Vector2(0.94f, 0.198f),
                    new Color(0.76f, 0.16f, 0.20f, 1f), btn3d);
                Button deleteAccountBtn = deleteBtnGo.AddComponent<Button>();
                deleteAccountBtn.targetGraphic = deleteBtnGo.GetComponent<Image>();
                TMP_Text deleteAccountLbl = MilestoneTwoSandboxSetup.CreateTmpLabel(
                    "DeleteAccountLabel", deleteBtnGo.transform,
                    new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f),
                    "Delete Cloud Account & Data", 22f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
                deleteAccountLbl.raycastTarget = false;
                AddCrispTextShadow(deleteAccountLbl.gameObject);
                deleteBtnGo.SetActive(false);

                ProfileModalView profileView = profileOverlay.GetComponent<ProfileModalView>() ?? profileCard.GetComponentInParent<ProfileModalView>(true);
                if (profileView != null)
                {
                    var pSo = new SerializedObject(profileView);
                    pSo.FindProperty("deleteAccountButton").objectReferenceValue = deleteAccountBtn;
                    pSo.FindProperty("deleteAccountButtonLabel").objectReferenceValue = deleteAccountLbl;
                    pSo.ApplyModifiedPropertiesWithoutUndo();
                }

                Transform profileFbTf = profileCard.Find("FeedbackLabel");
                if (profileFbTf != null)
                {
                    RepositionRect(profileFbTf, new Vector2(0.06f, 0.025f), new Vector2(0.94f, 0.105f));
                    TMP_Text fbTxt = profileFbTf.GetComponent<TMP_Text>();
                    if (fbTxt != null)
                    {
                        fbTxt.fontSize = 20f;
                        fbTxt.fontStyle = FontStyles.Bold;
                        fbTxt.alignment = TextAlignmentOptions.Center;
                        fbTxt.color = new Color(0.76f, 0.28f, 0.06f, 1f);
                        fbTxt.enableWordWrapping = true;
                        fbTxt.raycastTarget = false;
                    }
                }
            }

            // =========================================================================
            // 2. SHOP MODAL (matching shop.jpg)
            // =========================================================================
            Transform shopOverlay = safeRoot.Find("ShopOverlay");
            Transform shopCard = shopOverlay != null ? shopOverlay.Find("ShopCard") : null;
            if (shopCard != null)
            {
                RepositionRect(shopCard, new Vector2(0.00f, 0.056f), new Vector2(1.00f, 1.00f));
                ApplyImageSkin(shopCard.GetComponent<Image>(), null, new Color(0.12f, 0.18f, 0.32f, 1f));

                // Sky blue top band (drawn first so back button, title & resource pills render above it)
                Transform oldHeaderBand = shopCard.Find("ShopTopBand");
                if (oldHeaderBand != null) Object.DestroyImmediate(oldHeaderBand.gameObject);
                GameObject topBand = MilestoneTwoSandboxSetup.CreateUiPanel(
                    "ShopTopBand", shopCard,
                    new Vector2(0.00f, 0.84f), new Vector2(1.00f, 1.00f),
                    new Color(0.16f, 0.56f, 0.90f, 1f), null);
                topBand.GetComponent<Image>().raycastTarget = false;
                topBand.transform.SetAsFirstSibling();

                // Circular back orb button at top-left
                Transform closeShopBtn = shopCard.Find("CloseShopButton");
                if (closeShopBtn != null)
                {
                    closeShopBtn.gameObject.SetActive(true);
                    ConvertExistingButtonToIconOrb(
                        closeShopBtn,
                        new Vector2(0.03f, 0.925f), new Vector2(0.14f, 0.985f),
                        skin.Orb, skin.IconBack, new Color(0.10f, 0.38f, 0.68f, 1f));
                    closeShopBtn.SetAsLastSibling();
                }

                // "Shop" title text centered
                Transform titleTf = shopCard.Find("ShopTitle");
                if (titleTf != null)
                {
                    titleTf.gameObject.SetActive(true);
                    RepositionRect(titleTf, new Vector2(0.25f, 0.925f), new Vector2(0.75f, 0.985f));
                    TMP_Text st = titleTf.GetComponent<TMP_Text>();
                    if (st != null)
                    {
                        st.text = "Shop";
                        st.fontSize = 38f;
                        st.fontStyle = FontStyles.Bold;
                        st.color = Color.white;
                        st.alignment = TextAlignmentOptions.Center;
                        AddCrispTextShadow(st.gameObject);
                    }
                    titleTf.SetAsLastSibling();
                }

                // Top resource balance bar: live Coins, Undo, Wand, Shuffle
                Transform oldResBar = shopCard.Find("ShopResourceBar");
                if (oldResBar != null) Object.DestroyImmediate(oldResBar.gameObject);
                GameObject resBar = new GameObject("ShopResourceBar", typeof(RectTransform));
                resBar.transform.SetParent(shopCard, false);
                RepositionRect(resBar.transform, new Vector2(0.02f, 0.855f), new Vector2(0.98f, 0.915f));
                resBar.transform.SetAsLastSibling();

                (string rName, Sprite rIcon, string rVal, Color rColor)[] resSpecs =
                {
                    ("Coins", skin.IconCoin, "300", new Color(0.08f, 0.28f, 0.52f, 0.95f)),
                    ("Undo", skin.IconUndo, "1", new Color(0.08f, 0.28f, 0.52f, 0.95f)),
                    ("Wand", skin.IconHint, "2", new Color(0.08f, 0.28f, 0.52f, 0.95f)),
                    ("Shuffle", skin.IconShuffle, "1", new Color(0.08f, 0.28f, 0.52f, 0.95f))
                };

                TMP_Text[] resValLabels = new TMP_Text[4];
                for (int r = 0; r < 4; r++)
                {
                    float rMinX = 0.01f + r * 0.25f;
                    float rMaxX = rMinX + 0.23f;
                    GameObject rPill = MilestoneTwoSandboxSetup.CreateUiPanel(
                        $"Res_{resSpecs[r].rName}", resBar.transform,
                        new Vector2(rMinX, 0.05f), new Vector2(rMaxX, 0.95f),
                        resSpecs[r].rColor, skin.Pill);
                    rPill.GetComponent<Image>().raycastTarget = false;
                    CreateFixedIcon("Icon", rPill.transform, new Vector2(0.06f, 0.12f), new Vector2(0.36f, 0.88f), resSpecs[r].rIcon, Color.white);
                    TMP_Text valTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                        "Val", rPill.transform,
                        new Vector2(0.38f, 0.04f), new Vector2(0.94f, 0.96f),
                        resSpecs[r].rVal, 22f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
                    valTxt.raycastTarget = false;
                    AddCrispTextShadow(valTxt.gameObject);
                    resValLabels[r] = valTxt;
                }

                // Scalloped blue/cyan awning directly below top band (matching shop.jpg)
                Transform oldAwning = shopCard.Find("ShopAwningHeader");
                if (oldAwning != null) Object.DestroyImmediate(oldAwning.gameObject);
                Sprite awningSprite = skin.ShopAwningHeader != null ? skin.ShopAwningHeader : skin.Ribbon;
                GameObject awningGo = MilestoneTwoSandboxSetup.CreateUiPanel(
                    "ShopAwningHeader", shopCard,
                    new Vector2(0.00f, 0.812f), new Vector2(1.00f, 0.842f),
                    Color.white, awningSprite);
                awningGo.GetComponent<Image>().raycastTarget = false;

                Sprite bundleCardSprite = skin.PurpleBundleCard != null ? skin.PurpleBundleCard : skin.ModalCard;
                Sprite creamCardSprite = skin.CreamCard != null ? skin.CreamCard : skin.ModalCard;
                Sprite btn3d = skin.Button3D != null ? skin.Button3D : skin.Pill;

                // Card 1: Super Bundle (BuyBoosterPackButton)
                Transform superBtn = shopCard.Find("BuyBoosterPackButton");
                if (superBtn != null)
                {
                    RepositionRect(superBtn, new Vector2(0.03f, 0.655f), new Vector2(0.97f, 0.800f));
                    ApplyImageSkin(superBtn.GetComponent<Image>(), bundleCardSprite, Color.white);
                    ClearChildrenExceptButton(superBtn);

                    CreateFixedIcon("Art", superBtn, new Vector2(0.04f, 0.28f), new Vector2(0.38f, 0.96f), skin.ArtGiftBundleGreen, Color.white);
                    GameObject sb = MilestoneTwoSandboxSetup.CreateUiPanel("Starburst", superBtn, new Vector2(-0.01f, 0.64f), new Vector2(0.14f, 1.05f), Color.white, skin.StarburstBadge);
                    MilestoneTwoSandboxSetup.CreateTmpLabel("SbTxt", sb.transform, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), "40%\nOFF", 15f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
                    MilestoneTwoSandboxSetup.CreateTmpLabel("Title", superBtn, new Vector2(0.04f, 0.04f), new Vector2(0.55f, 0.28f), "Super Bundle", 24f, FontStyles.Bold, TextAlignmentOptions.Left, new Color(0.34f, 0.20f, 0.08f, 1f), skin.Font);

                    BuildCardItemsRow(superBtn, skin, "1200", "3", "3", "3");
                    CreateCardPriceButton(superBtn, btn3d, "₹239.00", skin.Font, new Vector2(0.63f, 0.06f), new Vector2(0.96f, 0.34f));
                }

                // Card 2: Mega Bundle (BuyPlusMonthlyButton)
                Transform megaBtn = shopCard.Find("BuyPlusMonthlyButton");
                if (megaBtn != null)
                {
                    RepositionRect(megaBtn, new Vector2(0.03f, 0.500f), new Vector2(0.97f, 0.645f));
                    ApplyImageSkin(megaBtn.GetComponent<Image>(), bundleCardSprite, Color.white);
                    ClearChildrenExceptButton(megaBtn);

                    CreateFixedIcon("Art", megaBtn, new Vector2(0.04f, 0.28f), new Vector2(0.38f, 0.96f), skin.ArtGiftBundleBlue, Color.white);
                    GameObject sb = MilestoneTwoSandboxSetup.CreateUiPanel("Starburst", megaBtn, new Vector2(-0.01f, 0.64f), new Vector2(0.14f, 1.05f), Color.white, skin.StarburstBadge);
                    MilestoneTwoSandboxSetup.CreateTmpLabel("SbTxt", sb.transform, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), "50%\nOFF", 15f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
                    MilestoneTwoSandboxSetup.CreateTmpLabel("Title", megaBtn, new Vector2(0.04f, 0.04f), new Vector2(0.55f, 0.28f), "Mega Bundle", 24f, FontStyles.Bold, TextAlignmentOptions.Left, new Color(0.34f, 0.20f, 0.08f, 1f), skin.Font);

                    BuildCardItemsRow(megaBtn, skin, "3000", "6", "6", "6");
                    CreateCardPriceButton(megaBtn, btn3d, "₹479.00", skin.Font, new Vector2(0.63f, 0.06f), new Vector2(0.96f, 0.34f));
                }

                // Card 3: Brilliance Bundle (BuyPlusYearlyButton)
                Transform brillBtn = shopCard.Find("BuyPlusYearlyButton");
                if (brillBtn != null)
                {
                    RepositionRect(brillBtn, new Vector2(0.03f, 0.345f), new Vector2(0.97f, 0.490f));
                    ApplyImageSkin(brillBtn.GetComponent<Image>(), bundleCardSprite, Color.white);
                    ClearChildrenExceptButton(brillBtn);

                    CreateFixedIcon("Art", brillBtn, new Vector2(0.04f, 0.28f), new Vector2(0.38f, 0.96f), skin.ArtGiftBundleRed, Color.white);
                    GameObject sb = MilestoneTwoSandboxSetup.CreateUiPanel("Starburst", brillBtn, new Vector2(-0.01f, 0.64f), new Vector2(0.14f, 1.05f), Color.white, skin.StarburstBadge);
                    MilestoneTwoSandboxSetup.CreateTmpLabel("SbTxt", sb.transform, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), "50%\nOFF", 15f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
                    MilestoneTwoSandboxSetup.CreateTmpLabel("Title", brillBtn, new Vector2(0.04f, 0.04f), new Vector2(0.55f, 0.28f), "Brilliance Bundle", 24f, FontStyles.Bold, TextAlignmentOptions.Left, new Color(0.34f, 0.20f, 0.08f, 1f), skin.Font);

                    BuildCardItemsRow(brillBtn, skin, "6800", "12", "12", "12");
                    CreateCardPriceButton(brillBtn, btn3d, "₹959.00", skin.Font, new Vector2(0.63f, 0.06f), new Vector2(0.96f, 0.34f));
                }

                // Card 4: Remove ADS (BuyAdFreeButton)
                Transform noAdsBtn = shopCard.Find("BuyAdFreeButton");
                if (noAdsBtn != null)
                {
                    RepositionRect(noAdsBtn, new Vector2(0.03f, 0.200f), new Vector2(0.97f, 0.330f));
                    ApplyImageSkin(noAdsBtn.GetComponent<Image>(), creamCardSprite, Color.white);
                    ClearChildrenExceptButton(noAdsBtn);

                    GameObject hotBadge = MilestoneTwoSandboxSetup.CreateUiPanel("HotBadge", noAdsBtn, new Vector2(-0.01f, 0.62f), new Vector2(0.12f, 1.06f), new Color(0.96f, 0.32f, 0.12f, 1f), skin.Orb);
                    MilestoneTwoSandboxSetup.CreateTmpLabel("HotTxt", hotBadge.transform, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), "HOT", 14f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);

                    CreateFixedIcon("Art", noAdsBtn, new Vector2(0.04f, 0.14f), new Vector2(0.24f, 0.86f), skin.ArtNoAds, Color.white);
                    MilestoneTwoSandboxSetup.CreateTmpLabel("Title", noAdsBtn, new Vector2(0.25f, 0.48f), new Vector2(0.62f, 0.88f), "Remove ADS", 26f, FontStyles.Bold, TextAlignmentOptions.Left, new Color(0.18f, 0.24f, 0.32f, 1f), skin.Font);
                    MilestoneTwoSandboxSetup.CreateTmpLabel("Subtitle", noAdsBtn, new Vector2(0.25f, 0.12f), new Vector2(0.62f, 0.48f), "No Ads & +300 Coins", 18f, FontStyles.Normal, TextAlignmentOptions.Left, new Color(0.42f, 0.48f, 0.58f, 1f), skin.Font);

                    CreateCardPriceButton(noAdsBtn, btn3d, "₹239.00", skin.Font, new Vector2(0.63f, 0.18f), new Vector2(0.96f, 0.82f));
                }

                // Card 5: Coins 1500 (BuyCoins1500Button)
                Transform coinPackBtn = shopCard.Find("BuyCoins1500Button");
                if (coinPackBtn != null)
                {
                    RepositionRect(coinPackBtn, new Vector2(0.03f, 0.055f), new Vector2(0.97f, 0.185f));
                    ApplyImageSkin(coinPackBtn.GetComponent<Image>(), creamCardSprite, Color.white);
                    ClearChildrenExceptButton(coinPackBtn);

                    CreateFixedIcon("Art", coinPackBtn, new Vector2(0.05f, 0.15f), new Vector2(0.24f, 0.85f), skin.ArtCoinStack, Color.white);
                    TMP_Text xTxt = MilestoneTwoSandboxSetup.CreateTmpLabel("Amount", coinPackBtn, new Vector2(0.25f, 0.15f), new Vector2(0.55f, 0.85f), "x1500", 32f, FontStyles.Bold, TextAlignmentOptions.Left, new Color(0.94f, 0.62f, 0.08f, 1f), skin.Font);
                    AddCrispTextShadow(xTxt.gameObject);

                    CreateCardPriceButton(coinPackBtn, btn3d, "₹199.00", skin.Font, new Vector2(0.63f, 0.18f), new Vector2(0.96f, 0.82f));
                }

                // Bottom collapse chevron button (matching shop.jpg)
                Transform oldCollapse = shopCard.Find("ShopBottomChevron");
                if (oldCollapse != null) Object.DestroyImmediate(oldCollapse.gameObject);
                GameObject collapsePill = MilestoneTwoSandboxSetup.CreateUiPanel(
                    "ShopBottomChevron", shopCard,
                    new Vector2(0.41f, 0.008f), new Vector2(0.59f, 0.044f),
                    new Color(0.08f, 0.18f, 0.34f, 0.95f), skin.Pill);
                Image collapseImg = collapsePill.GetComponent<Image>();
                collapseImg.raycastTarget = true;
                Button collapseBtn = collapsePill.AddComponent<Button>();
                collapseBtn.targetGraphic = collapseImg;
                TMP_Text colTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                    "ChevronTxt", collapsePill.transform,
                    new Vector2(0.1f, 0.05f), new Vector2(0.9f, 0.95f),
                    "v", 22f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
                colTxt.raycastTarget = false;

                // Accessible Free Coins (Rewarded Ad) pill at bottom-left
                Transform watchAdBtn = shopCard.Find("WatchRewardedAdButton");
                if (watchAdBtn != null)
                {
                    watchAdBtn.gameObject.SetActive(true);
                    RepositionRect(watchAdBtn, new Vector2(0.03f, 0.008f), new Vector2(0.37f, 0.046f));
                    StyleButton(watchAdBtn, btn3d, new Color(0.20f, 0.74f, 0.32f, 1f), addShadow: true);
                    TMP_Text adTxt = watchAdBtn.GetComponentInChildren<TMP_Text>();
                    if (adTxt != null)
                    {
                        adTxt.text = "Free +50 Coins";
                        adTxt.fontSize = 18f;
                        adTxt.fontStyle = FontStyles.Bold;
                        adTxt.color = Color.white;
                        AddCrispTextShadow(adTxt.gameObject);
                    }
                }

                // Sleek footer toast feedback label at bottom-right (hidden via empty string until feedback arrives)
                Transform shopFeedbackTf = shopCard.Find("ShopFeedbackLabel");
                TMP_Text shopFeedbackTxt = null;
                if (shopFeedbackTf != null)
                {
                    shopFeedbackTf.gameObject.SetActive(true);
                    RepositionRect(shopFeedbackTf, new Vector2(0.61f, 0.008f), new Vector2(0.97f, 0.046f));
                    shopFeedbackTxt = shopFeedbackTf.GetComponent<TMP_Text>();
                    if (shopFeedbackTxt != null)
                    {
                        shopFeedbackTxt.text = string.Empty;
                        shopFeedbackTxt.fontSize = 16f;
                        shopFeedbackTxt.fontStyle = FontStyles.Normal;
                        shopFeedbackTxt.alignment = TextAlignmentOptions.Right;
                        shopFeedbackTxt.color = new Color(0.86f, 0.96f, 1f, 1f);
                        shopFeedbackTxt.raycastTarget = false;
                    }
                }

                HideElement(shopCard.Find("ShopBalancesLabel"));
                HideElement(shopCard.Find("EntitlementStatusLabel"));
                HideElement(shopCard.Find("BoosterSectionLabel"));
                HideElement(shopCard.Find("PremiumSectionLabel"));
                HideElement(shopCard.Find("PacksSectionLabel"));
                HideElement(shopCard.Find("BuyCoins500Button"));
                HideElement(shopCard.Find("BuyCoins4000Button"));
                HideElement(shopCard.Find("BuyCoins10000Button"));
                HideElement(shopCard.Find("BuyHintButton"));
                HideElement(shopCard.Find("BuyUndoButton"));
                HideElement(shopCard.Find("BuyShuffleButton"));
                HideElement(shopCard.Find("BuyHammerButton"));
                HideElement(shopCard.Find("RestorePurchasesButton"));

                ShopModalView shopView = shopOverlay.GetComponent<ShopModalView>() ?? shopCard.GetComponentInParent<ShopModalView>(true);
                if (shopView != null)
                {
                    var so = new SerializedObject(shopView);
                    SerializedProperty listProp = so.FindProperty("productButtons");
                    for (int i = 0; i < listProp.arraySize; i++)
                    {
                        SerializedProperty elem = listProp.GetArrayElementAtIndex(i);
                        elem.FindPropertyRelative("buttonLabel").objectReferenceValue = null;
                    }
                    so.FindProperty("resourceCoinsLabel").objectReferenceValue = resValLabels[0];
                    so.FindProperty("resourceUndosLabel").objectReferenceValue = resValLabels[1];
                    so.FindProperty("resourceHintsLabel").objectReferenceValue = resValLabels[2];
                    so.FindProperty("resourceShufflesLabel").objectReferenceValue = resValLabels[3];
                    so.FindProperty("secondaryCloseButton").objectReferenceValue = collapseBtn;
                    if (shopFeedbackTxt != null)
                    {
                        SerializedProperty fbProp = so.FindProperty("storeFeedbackLabel") ?? so.FindProperty("feedbackLabel");
                        if (fbProp != null)
                        {
                            fbProp.objectReferenceValue = shopFeedbackTxt;
                        }
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // Daily Rewards -> Animated Fortune Wheel Spinner Modal
            Transform dailyOverlay = safeRoot.Find("DailyRewardsOverlay");
            Transform dailyCard = dailyOverlay != null ? dailyOverlay.Find("DailyRewardsCard") : null;
            if (dailyCard != null)
            {
                RepositionRect(dailyCard, new Vector2(0.05f, 0.11f), new Vector2(0.95f, 0.89f));
                ApplyImageSkin(dailyCard.GetComponent<Image>(), creamCard, cardCreamTint);

                // Hide legacy 7-day text slots while keeping them serialized for PlayMode test compatibility
                for (int d = 1; d <= 7; d++)
                {
                    Transform slot = dailyCard.Find($"DaySlot_{d}");
                    if (slot != null) slot.gameObject.SetActive(false);
                }

                Sprite blueHdr = skin.BlueWaveHeader != null ? skin.BlueWaveHeader : skin.Ribbon;
                AddTopRibbonToCard(
                    dailyCard, "DailyWaveHeader", blueHdr, Color.white,
                    "Daily Spin", skin.Font, 36f,
                    new Vector2(0.12f, 0.90f), new Vector2(0.88f, 1.015f));
                HideElement(dailyCard.Find("DailyTitle"));

                // Status header below top wave
                Transform statusTf = dailyCard.Find("DailyHeaderLabel") ?? dailyCard.Find("StatusHeaderLabel");
                if (statusTf != null)
                {
                    RepositionRect(statusTf, new Vector2(0.08f, 0.815f), new Vector2(0.92f, 0.880f));
                    TMP_Text statusTxt = statusTf.GetComponent<TMP_Text>();
                    if (statusTxt != null)
                    {
                        statusTxt.text = "Day 1 Free Spin Ready!";
                        statusTxt.fontSize = 24f;
                        statusTxt.fontStyle = FontStyles.Bold;
                        statusTxt.color = new Color(0.12f, 0.24f, 0.42f, 1f);
                        statusTxt.alignment = TextAlignmentOptions.Center;
                        statusTxt.raycastTarget = false;
                    }
                }

                // Close Orb on top-right corner
                Transform closeTf = dailyCard.Find("CloseDailyButton");
                if (closeTf != null)
                {
                    ConvertExistingButtonToIconOrb(
                        closeTf,
                        new Vector2(0.86f, 0.89f), new Vector2(1.00f, 1.02f),
                        skin.RedCloseOrb != null ? skin.RedCloseOrb : skin.Orb,
                        null, Color.white);
                }

                // Centered Square Wheel Slot with rotating 8-slice disc, labels, and fixed top pointer
                Transform oldWheelSlot = dailyCard.Find("SpinnerWheelSlot");
                if (oldWheelSlot != null) Object.DestroyImmediate(oldWheelSlot.gameObject);
                GameObject wheelSlot = new GameObject("SpinnerWheelSlot", typeof(RectTransform));
                wheelSlot.transform.SetParent(dailyCard, false);
                RepositionRect(wheelSlot.transform, new Vector2(0.08f, 0.255f), new Vector2(0.92f, 0.775f));

                GameObject wheelDiscGo = new GameObject("SpinnerWheelDisc", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
                wheelDiscGo.transform.SetParent(wheelSlot.transform, false);
                RepositionRect(wheelDiscGo.transform, Vector2.zero, Vector2.one);
                AspectRatioFitter discFitter = wheelDiscGo.GetComponent<AspectRatioFitter>();
                discFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                discFitter.aspectRatio = 1f;
                Image discImg = wheelDiscGo.GetComponent<Image>();
                discImg.sprite = skin.SpinnerWheelDisc != null ? skin.SpinnerWheelDisc : skin.ArtDailySpinner;
                discImg.preserveAspect = true;
                discImg.color = Color.white;
                discImg.raycastTarget = false;

                string[] wedgeText =
                {
                    "+50\nCoins", "+1\nHint", "+100\nCoins", "+1\nUndo",
                    "+150\nCoins", "+1\nShuf", "+250\nJackpot", "+75\nBonus"
                };
                var wedgeLabelRefs = new TMP_Text[8];
                for (int i = 0; i < 8; i++)
                {
                    float rad = i * 45f * Mathf.Deg2Rad;
                    Vector2 center = new Vector2(0.5f + Mathf.Sin(rad) * 0.285f, 0.5f + Mathf.Cos(rad) * 0.285f);
                    Vector2 half = new Vector2(0.11f, 0.085f);
                    TMP_Text wl = MilestoneTwoSandboxSetup.CreateTmpLabel(
                        $"WedgeLabel_{i}", wheelDiscGo.transform,
                        center - half, center + half,
                        wedgeText[i], 19f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
                    wl.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -i * 45f);
                    wl.raycastTarget = false;
                    AddCrispTextShadow(wl.gameObject);
                    wedgeLabelRefs[i] = wl;
                }

                // Stationary Top Pointer Pin at 12 o'clock overlapping rim
                GameObject pointerGo = new GameObject("SpinnerPointer", typeof(RectTransform), typeof(Image));
                pointerGo.transform.SetParent(wheelSlot.transform, false);
                RepositionRect(pointerGo.transform, new Vector2(0.41f, 0.845f), new Vector2(0.59f, 1.015f));
                Image pointerImg = pointerGo.GetComponent<Image>();
                pointerImg.sprite = skin.SpinnerPointer != null ? skin.SpinnerPointer : skin.Orb;
                pointerImg.preserveAspect = true;
                pointerImg.color = Color.white;
                pointerImg.raycastTarget = false;

                // Feedback label above Spin button
                Transform fbTf = dailyCard.Find("FeedbackLabel");
                if (fbTf != null)
                {
                    RepositionRect(fbTf, new Vector2(0.06f, 0.200f), new Vector2(0.94f, 0.252f));
                    TMP_Text fbTxt = fbTf.GetComponent<TMP_Text>();
                    if (fbTxt != null)
                    {
                        fbTxt.fontSize = 21f;
                        fbTxt.fontStyle = FontStyles.Bold;
                        fbTxt.color = new Color(0.16f, 0.42f, 0.16f, 1f);
                        fbTxt.alignment = TextAlignmentOptions.Center;
                        fbTxt.raycastTarget = false;
                    }
                }

                // Primary Green 3D SPIN CTA Button
                Sprite btn3d = skin.Button3D != null ? skin.Button3D : skin.Pill;
                Transform claimTf = dailyCard.Find("ClaimDailyButton");
                if (claimTf != null)
                {
                    RepositionRect(claimTf, new Vector2(0.14f, 0.110f), new Vector2(0.86f, 0.196f));
                    StyleButton(claimTf, btn3d, new Color(0.24f, 0.80f, 0.18f, 1f), addShadow: true);
                    TMP_Text claimTxt = claimTf.GetComponentInChildren<TMP_Text>();
                    if (claimTxt != null)
                    {
                        claimTxt.text = "SPIN! (Day 1)";
                        claimTxt.fontSize = 28f;
                        claimTxt.fontStyle = FontStyles.Bold;
                        claimTxt.color = Color.white;
                        claimTxt.raycastTarget = false;
                    }
                }

                // Amber 3D Rewarded Ad Bonus Spin Button
                Transform oldBonusAdBtn = dailyCard.Find("BonusSpinAdButton");
                if (oldBonusAdBtn != null) Object.DestroyImmediate(oldBonusAdBtn.gameObject);
                GameObject bonusAdGo = MilestoneTwoSandboxSetup.CreateUiPanel(
                    "BonusSpinAdButton", dailyCard,
                    new Vector2(0.18f, 0.025f), new Vector2(0.82f, 0.098f),
                    new Color(0.96f, 0.64f, 0.10f, 1f), btn3d);
                Button bonusAdBtn = bonusAdGo.AddComponent<Button>();
                bonusAdBtn.targetGraphic = bonusAdGo.GetComponent<Image>();
                TMP_Text bonusAdTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                    "BonusSpinAdLabel", bonusAdGo.transform,
                    new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f),
                    "Watch Ad: +50 Bonus Spin", 21f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
                bonusAdTxt.raycastTarget = false;
                AddCrispTextShadow(bonusAdTxt.gameObject);

                DailyRewardsModalView dailyView = dailyOverlay.GetComponent<DailyRewardsModalView>() ?? Object.FindFirstObjectByType<DailyRewardsModalView>(FindObjectsInactive.Include);
                if (dailyView != null)
                {
                    var dailySo = new SerializedObject(dailyView);
                    dailySo.FindProperty("spinnerWheelDisc").objectReferenceValue = wheelDiscGo.GetComponent<RectTransform>();
                    dailySo.FindProperty("pointerNeedle").objectReferenceValue = pointerGo.GetComponent<RectTransform>();
                    SerializedProperty wedgesProp = dailySo.FindProperty("wedgeLabels");
                    if (wedgesProp != null)
                    {
                        wedgesProp.arraySize = 8;
                        for (int i = 0; i < 8; i++)
                        {
                            wedgesProp.GetArrayElementAtIndex(i).objectReferenceValue = wedgeLabelRefs[i];
                        }
                    }
                    dailySo.FindProperty("bonusSpinAdButton").objectReferenceValue = bonusAdBtn;
                    dailySo.FindProperty("bonusSpinAdButtonLabel").objectReferenceValue = bonusAdTxt;
                    dailySo.ApplyModifiedPropertiesWithoutUndo();
                }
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
            RepositionRect(scrollTf, new Vector2(0.02f, 0.058f), new Vector2(0.98f, 0.868f));
            Transform contentTf = scrollTf != null ? scrollTf.Find("Viewport/Content") : null;
            if (contentTf == null)
            {
                throw new InvalidOperationException("MapScrollView/Viewport/Content missing in LevelMap.unity.");
            }

            for (int i = contentTf.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(contentTf.GetChild(i).gameObject);
            }

            string[] countryTitles =
            {
                "Meadow France", "Patagonia Falls", "Royal Alpine Citadel",
                "Nordic Fjords", "Stockholm Arch", "Aurora Pines",
                "Kyoto Torii", "Mount Fuji Summit", "Swiss Glacier",
                "Grand Explorer Apex"
            };

            string[] levelRanges =
            {
                "Level 1 - 10", "Level 11 - 20", "Level 21 - 30",
                "Level 31 - 40", "Level 41 - 50", "Level 51 - 60",
                "Level 61 - 70", "Level 71 - 80", "Level 81 - 90",
                "Level 91 - 100"
            };

            int[] postcardUnlockThresholds =
            {
                1, 4, 8,
                11, 14, 18,
                21, 24, 28,
                31, 41, 51,
                61, 71, 81
            };

            var nodes = new LevelNodeView[CuratedLevelPackBuilder.TotalLevelCount];
            var postcardBindings = new LevelMapController.PostcardSlotBinding[PostcardPaths.Length];

            int postcardCursor = 0;
            for (int c = 0; c < 10; c++)
            {
                GameObject chapterCard = new GameObject($"Chapter_{c + 1}");
                chapterCard.transform.SetParent(contentTf, false);
                Image cardImg = chapterCard.AddComponent<Image>();
                cardImg.sprite = skin.CreamCard != null ? skin.CreamCard : skin.ModalCard;
                cardImg.type = Image.Type.Sliced;
                cardImg.color = Color.white;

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
                    countryTitles[c], 36f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(0.12f, 0.20f, 0.32f, 1f), skin.Font);
                AddCrispTextShadow(countryLbl.gameObject);

                GameObject rangePill = MilestoneTwoSandboxSetup.CreateUiPanel(
                    "LevelRangePill", titleBox.transform,
                    new Vector2(0.30f, 0.00f), new Vector2(0.70f, 0.42f),
                    new Color(0.18f, 0.54f, 0.88f, 1f), skin.Pill);
                MilestoneTwoSandboxSetup.CreateTmpLabel(
                    "RangeText", rangePill.transform,
                    new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f),
                    levelRanges[c], 22f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);

                // Row of Destination Postcards (3 postcards for first 3 chapters, 1 postcard for chapters 4-9)
                int postcardsInThisChapter = (c < 3) ? 3 : (c < 9 ? 1 : 0);
                if (postcardsInThisChapter > 0)
                {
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

                    for (int p = 0; p < postcardsInThisChapter && postcardCursor < PostcardPaths.Length; p++)
                    {
                        int pcIndex = postcardCursor++;
                        GameObject pcFrame = new GameObject($"PostcardFrame_{pcIndex + 1:D2}");
                        pcFrame.transform.SetParent(postcardsRow.transform, false);
                        Image frameImg = pcFrame.AddComponent<Image>();
                        frameImg.sprite = skin.ModalCard;
                        frameImg.type = Image.Type.Sliced;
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
                            requiredUnlockedLevel = pcIndex < postcardUnlockThresholds.Length ? postcardUnlockThresholds[pcIndex] : 1,
                            postcardImage = artImg,
                            lockBadge = lockBadge
                        };
                    }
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
                    bg.sprite = skin.Button3D != null ? skin.Button3D : skin.ModalCard;
                    bg.type = Image.Type.Sliced;
                    bg.color = new Color(0.20f, 0.58f, 0.92f, 1f);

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

                    // Top-right HARD level badge (shown dynamically for Hard levels)
                    GameObject hardBadge = MilestoneTwoSandboxSetup.CreateUiPanel(
                        "HardBadge", nodeGo.transform,
                        new Vector2(0.46f, 0.78f), new Vector2(1.04f, 1.04f),
                        new Color(0.86f, 0.14f, 0.22f, 1f), skin.Pill);
                    hardBadge.GetComponent<Image>().raycastTarget = false;
                    TMP_Text hardTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                        "HardTxt", hardBadge.transform,
                        new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f),
                        "HARD", 13f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
                    hardTxt.raycastTarget = false;
                    AddCrispTextShadow(hardTxt.gameObject);
                    hardBadge.SetActive(CuratedLevelPackBuilder.IsHardLevel(levelNum));

                    var nodeSo = new SerializedObject(nodeView);
                    nodeSo.FindProperty("button").objectReferenceValue = btn;
                    nodeSo.FindProperty("backgroundImage").objectReferenceValue = bg;
                    nodeSo.FindProperty("numberLabel").objectReferenceValue = numTxt;
                    nodeSo.FindProperty("starsLabel").objectReferenceValue = starTxt;
                    nodeSo.FindProperty("lockIconImage").objectReferenceValue = nodeLockImg;
                    nodeSo.FindProperty("hardBadgeRoot").objectReferenceValue = hardBadge;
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
            Transform mapScrollContainerTf = contentTf.parent != null ? contentTf.parent.parent : null;
            var mapSo = new SerializedObject(mapCtrl);
            mapSo.FindProperty("levelCatalog").objectReferenceValue = levelCatalog;
            mapSo.FindProperty("mapScrollRect").objectReferenceValue = mapScrollContainerTf != null ? mapScrollContainerTf.GetComponent<ScrollRect>() : null;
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

            MilestoneFiveMonetizationSetup.EnsureTestAdOverlayObject();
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

            Transform banner = adView.transform.Find("SafeBannerArea/TestBannerRoot") ?? adView.transform.Find("TestBannerRoot");
            if (banner != null)
            {
                Transform safeBannerTf = adView.transform.Find("SafeBannerArea");
                if (safeBannerTf == null)
                {
                    var safeGo = new GameObject("SafeBannerArea", typeof(RectTransform));
                    safeGo.transform.SetParent(adView.transform, false);
                    var sr = safeGo.GetComponent<RectTransform>();
                    sr.anchorMin = Vector2.zero;
                    sr.anchorMax = Vector2.one;
                    sr.offsetMin = Vector2.zero;
                    sr.offsetMax = Vector2.zero;
                    safeGo.AddComponent<SafeAreaFitter>();
                    safeBannerTf = safeGo.transform;
                }

                banner.SetParent(safeBannerTf, false);
                RepositionRect(banner, new Vector2(0.025f, 0.002f), new Vector2(0.975f, 0.054f));
                ApplyImageSkin(banner.GetComponent<Image>(), skin.Pill, new Color(0.07f, 0.14f, 0.24f, 0.96f));

                Transform oldAdTag = banner.Find("BannerAdBadge");
                if (oldAdTag != null) Object.DestroyImmediate(oldAdTag.gameObject);
                GameObject adTag = MilestoneTwoSandboxSetup.CreateUiPanel(
                    "BannerAdBadge", banner,
                    new Vector2(0.015f, 0.16f), new Vector2(0.115f, 0.84f),
                    new Color(0.98f, 0.72f, 0.12f, 1f), skin.Pill);
                adTag.GetComponent<Image>().raycastTarget = false;
                TMP_Text adTagTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                    "AdTagTxt", adTag.transform,
                    new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f),
                    "AD", 18f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(0.10f, 0.14f, 0.22f, 1f), skin.Font);
                adTagTxt.raycastTarget = false;

                Transform bannerLblTf = banner.Find("TestBannerLabel");
                if (bannerLblTf != null)
                {
                    RepositionRect(bannerLblTf, new Vector2(0.130f, 0.06f), new Vector2(0.985f, 0.94f));
                    TMP_Text bt = bannerLblTf.GetComponent<TMP_Text>();
                    if (bt != null)
                    {
                        bt.fontSize = 18f;
                        bt.fontStyle = FontStyles.Bold;
                        bt.color = new Color(0.90f, 0.96f, 1f, 1f);
                        bt.alignment = TextAlignmentOptions.Left;
                    }
                }
            }

            // =========================================================================
            // INTERSTITIAL & REWARDED TEST AD DIALOG (matching ads.jpg)
            // =========================================================================
            Transform card = adView.transform.Find("FullScreenTestAdModal/AdCard");
            if (card != null)
            {
                RepositionRect(card, new Vector2(0.08f, 0.18f), new Vector2(0.92f, 0.82f));
                Sprite creamCard = skin.CreamCard != null ? skin.CreamCard : skin.ModalCard;
                ApplyImageSkin(card.GetComponent<Image>(), creamCard, Color.white);

                // Warm beige inner panel
                Transform oldInner = card.Find("FreeCoinsInnerBox");
                if (oldInner != null) Object.DestroyImmediate(oldInner.gameObject);
                Sprite innerBoxSprite = skin.CreamInnerBox != null ? skin.CreamInnerBox : skin.ModalCard;
                GameObject innerBox = MilestoneTwoSandboxSetup.CreateUiPanel(
                    "FreeCoinsInnerBox", card,
                    new Vector2(0.055f, 0.34f), new Vector2(0.945f, 0.875f),
                    new Color(0.98f, 0.94f, 0.88f, 1f), innerBoxSprite);
                innerBox.GetComponent<Image>().raycastTarget = false;
                innerBox.transform.SetAsFirstSibling();

                // Blue wave / cloud header across top
                Transform oldHeader = card.Find("FreeCoinsHeader");
                if (oldHeader != null) Object.DestroyImmediate(oldHeader.gameObject);
                Sprite blueHdr = skin.BlueWaveHeader != null ? skin.BlueWaveHeader : skin.Ribbon;
                GameObject headerGo = MilestoneTwoSandboxSetup.CreateUiPanel(
                    "FreeCoinsHeader", card,
                    new Vector2(0.10f, 0.89f), new Vector2(0.90f, 1.018f),
                    Color.white, blueHdr);
                headerGo.GetComponent<Image>().raycastTarget = false;
                TMP_Text hdrTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                    "FreeCoinsTitle", headerGo.transform,
                    new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f),
                    "Free Coins", 36f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, skin.Font);
                hdrTxt.raycastTarget = false;
                AddCrispTextShadow(hdrTxt.gameObject);

                // Cleanly position AdTitle (shown on Interstitial) & AdUnit inside inner box
                Transform adTitleTf = card.Find("AdTitle");
                if (adTitleTf != null)
                {
                    adTitleTf.gameObject.SetActive(true);
                    RepositionRect(adTitleTf, new Vector2(0.09f, 0.56f), new Vector2(0.91f, 0.78f));
                    TMP_Text tt = adTitleTf.GetComponent<TMP_Text>();
                    if (tt != null)
                    {
                        tt.fontSize = 34f;
                        tt.fontStyle = FontStyles.Bold;
                        tt.color = new Color(0.14f, 0.22f, 0.34f, 1f);
                        tt.alignment = TextAlignmentOptions.Center;
                    }
                    adTitleTf.SetAsLastSibling();
                }

                Transform adUnitTf = card.Find("AdUnit");
                if (adUnitTf != null)
                {
                    adUnitTf.gameObject.SetActive(true);
                    RepositionRect(adUnitTf, new Vector2(0.08f, 0.355f), new Vector2(0.92f, 0.445f));
                    TMP_Text ut = adUnitTf.GetComponent<TMP_Text>();
                    if (ut != null)
                    {
                        ut.fontSize = 17f;
                        ut.fontStyle = FontStyles.Normal;
                        ut.color = new Color(0.36f, 0.44f, 0.54f, 1f);
                        ut.alignment = TextAlignmentOptions.Center;
                    }
                    adUnitTf.SetAsLastSibling();
                }

                // Red circular close orb at top-right (above header)
                Transform skipBtn = card.Find("SkipAdButton");
                if (skipBtn != null)
                {
                    ConvertExistingButtonToIconOrb(
                        skipBtn,
                        new Vector2(0.865f, 0.89f), new Vector2(0.995f, 1.005f),
                        skin.RedCloseOrb != null ? skin.RedCloseOrb : skin.Orb, null, Color.white);
                    skipBtn.SetAsLastSibling();
                }

                // Rewarded Art Container (Coins stack + x50 shown cleanly on Rewarded Video Ads)
                Transform oldCoinArt = card.Find("FreeCoinsStackArt");
                if (oldCoinArt != null) Object.DestroyImmediate(oldCoinArt.gameObject);
                Transform oldX50 = card.Find("X50Label");
                if (oldX50 != null) Object.DestroyImmediate(oldX50.gameObject);
                Transform oldRewGroup = card.Find("RewardedArtGroup");
                if (oldRewGroup != null) Object.DestroyImmediate(oldRewGroup.gameObject);

                var rewardedGroupGo = new GameObject("RewardedArtGroup", typeof(RectTransform));
                rewardedGroupGo.transform.SetParent(card, false);
                var rgRect = rewardedGroupGo.GetComponent<RectTransform>();
                rgRect.anchorMin = Vector2.zero;
                rgRect.anchorMax = Vector2.one;
                rgRect.offsetMin = Vector2.zero;
                rgRect.offsetMax = Vector2.zero;

                if (skin.ArtCoinStack != null)
                {
                    Image coinImg = CreateFixedIcon("FreeCoinsStackArt", rewardedGroupGo.transform, new Vector2(0.22f, 0.50f), new Vector2(0.78f, 0.84f), skin.ArtCoinStack, Color.white);
                    coinImg.raycastTarget = false;
                }

                TMP_Text x50Txt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                    "X50Label", rewardedGroupGo.transform,
                    new Vector2(0.20f, 0.42f), new Vector2(0.80f, 0.51f),
                    "x50", 44f, FontStyles.Bold, TextAlignmentOptions.Center,
                    new Color(1.00f, 0.78f, 0.12f, 1f), skin.Font);
                x50Txt.raycastTarget = false;
                AddCrispTextShadow(x50Txt.gameObject);

                // Subtitle cleanly below inner box
                Transform descTf = card.Find("AdDesc");
                if (descTf != null)
                {
                    descTf.gameObject.SetActive(true);
                    RepositionRect(descTf, new Vector2(0.06f, 0.215f), new Vector2(0.94f, 0.320f));
                    TMP_Text dTxt = descTf.GetComponent<TMP_Text>();
                    if (dTxt != null)
                    {
                        dTxt.text = "Watch a video for <color=#F59E0B>50 FREE COINS</color>";
                        dTxt.fontSize = 23f;
                        dTxt.fontStyle = FontStyles.Bold;
                        dTxt.color = new Color(0.20f, 0.26f, 0.36f, 1f);
                        dTxt.alignment = TextAlignmentOptions.Center;
                    }
                    descTf.SetAsLastSibling();
                }

                // CTA Watch / Continue Button with circular play icon (for Rewarded Ads)
                Transform completeBtn = card.Find("CompleteAdButton");
                GameObject ringGo = null;
                if (completeBtn != null)
                {
                    RepositionRect(completeBtn, new Vector2(0.18f, 0.065f), new Vector2(0.82f, 0.195f));
                    Sprite btn3d = skin.Button3D != null ? skin.Button3D : skin.Pill;
                    StyleButton(completeBtn, btn3d, new Color(0.22f, 0.80f, 0.18f, 1f), addShadow: true);

                    Transform oldPlayIco = completeBtn.Find("PlayIconRing");
                    if (oldPlayIco != null) Object.DestroyImmediate(oldPlayIco.gameObject);
                    ringGo = MilestoneTwoSandboxSetup.CreateUiPanel(
                        "PlayIconRing", completeBtn,
                        new Vector2(0.18f, 0.24f), new Vector2(0.30f, 0.76f),
                        Color.white, skin.Orb);
                    ringGo.GetComponent<Image>().preserveAspect = true;
                    ringGo.GetComponent<Image>().raycastTarget = false;
                    if (skin.IconPlayTriangle != null)
                    {
                        CreateFixedIcon("PlayTri", ringGo.transform, new Vector2(0.24f, 0.20f), new Vector2(0.80f, 0.80f), skin.IconPlayTriangle, new Color(0.18f, 0.72f, 0.16f, 1f));
                    }

                    TMP_Text wTxt = completeBtn.GetComponentInChildren<TMP_Text>();
                    if (wTxt != null)
                    {
                        RepositionRect(wTxt.transform, new Vector2(0.10f, 0.05f), new Vector2(0.90f, 0.95f));
                        wTxt.text = "Watch";
                        wTxt.fontSize = 30f;
                        wTxt.fontStyle = FontStyles.Bold;
                        wTxt.color = Color.white;
                        wTxt.alignment = TextAlignmentOptions.Center;
                        AddCrispTextShadow(wTxt.gameObject);
                    }
                    completeBtn.SetAsLastSibling();
                }

                if (skipBtn != null) skipBtn.SetAsLastSibling();

                var adSo = new SerializedObject(adView);
                adSo.FindProperty("headerTitleLabel").objectReferenceValue = hdrTxt;
                adSo.FindProperty("rewardedArtGroup").objectReferenceValue = rewardedGroupGo;
                adSo.FindProperty("completeAdButtonImage").objectReferenceValue = completeBtn != null ? completeBtn.GetComponent<Image>() : null;
                adSo.FindProperty("completeButtonPlayIcon").objectReferenceValue = ringGo;
                adSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // =========================================================================
        // UI STYLING HELPERS
        // =========================================================================

        private static void BuildCardItemsRow(Transform card, UiSkinPack skin, string coins, string undos, string hints, string shuffles)
        {
            GameObject row = new GameObject("ItemsRow", typeof(RectTransform));
            row.transform.SetParent(card, false);
            RepositionRect(row.transform, new Vector2(0.38f, 0.40f), new Vector2(0.98f, 0.95f));

            (Sprite icon, string qty)[] items =
            {
                (skin.IconCoin, $"x{coins}"),
                (skin.IconUndo, $"x{undos}"),
                (skin.IconHint, $"x{hints}"),
                (skin.IconShuffle, $"x{shuffles}")
            };

            for (int i = 0; i < 4; i++)
            {
                float xMin = i * 0.25f;
                float xMax = xMin + 0.24f;
                GameObject itemGo = new GameObject($"Item_{i}", typeof(RectTransform));
                itemGo.transform.SetParent(row.transform, false);
                RepositionRect(itemGo.transform, new Vector2(xMin, 0.0f), new Vector2(xMax, 1.0f));

                CreateFixedIcon("Ico", itemGo.transform, new Vector2(0.12f, 0.35f), new Vector2(0.88f, 0.95f), items[i].icon, Color.white);
                TMP_Text qTxt = MilestoneTwoSandboxSetup.CreateTmpLabel("Qty", itemGo.transform, new Vector2(0.00f, 0.00f), new Vector2(1.00f, 0.35f), items[i].qty, 16f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(1f, 0.90f, 0.20f, 1f), skin.Font);
                AddCrispTextShadow(qTxt.gameObject);
            }
        }

        private static void CreateCardPriceButton(Transform card, Sprite btn3d, string priceText, TMP_FontAsset font, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject priceBtn = MilestoneTwoSandboxSetup.CreateUiPanel(
                "PriceBadge", card,
                anchorMin, anchorMax,
                new Color(0.18f, 0.78f, 0.36f, 1f), btn3d);
            priceBtn.GetComponent<Image>().raycastTarget = false;
            TMP_Text pTxt = MilestoneTwoSandboxSetup.CreateTmpLabel(
                "PriceTxt", priceBtn.transform,
                new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f),
                priceText, 24f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, font);
            AddCrispTextShadow(pTxt.gameObject);
        }

        private static void ClearChildrenExceptButton(Transform card)
        {
            for (int i = card.childCount - 1; i >= 0; i--)
            {
                Transform child = card.GetChild(i);
                Object.DestroyImmediate(child.gameObject);
            }
        }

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

        private static void DisableNavigationOnAllButtons(Transform root)
        {
            if (root == null) return;
            Button[] buttons = root.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                Navigation nav = buttons[i].navigation;
                nav.mode = Navigation.Mode.None;
                buttons[i].navigation = nav;
            }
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

        private static void EnsureSymbolFallbackFont(TMP_FontAsset baseFont)
        {
            if (baseFont == null) return;
            MilestoneTwoSandboxSetup.EnsureFolder("Assets/Art");
            MilestoneTwoSandboxSetup.EnsureFolder("Assets/Art/Fonts");
            const string fallbackPath = "Assets/Art/Fonts/SymbolFallbackSDF.asset";

            TMP_FontAsset fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fallbackPath);
            if (fallback == null)
            {
                string ttfPath = System.IO.File.Exists(@"C:\Windows\Fonts\segoeuib.ttf")
                    ? @"C:\Windows\Fonts\segoeuib.ttf"
                    : @"C:\Windows\Fonts\arialbd.ttf";
                if (!System.IO.File.Exists(ttfPath)) return;

                fallback = TMP_FontAsset.CreateFontAsset(ttfPath, 0, 72, 6, GlyphRenderMode.SDFAA, 512, 512);
                if (fallback == null) return;

                fallback.TryAddCharacters("₹•×—");
                fallback.atlasPopulationMode = AtlasPopulationMode.Static;

                AssetDatabase.CreateAsset(fallback, fallbackPath);
                if (fallback.atlasTextures != null)
                {
                    for (int i = 0; i < fallback.atlasTextures.Length; i++)
                    {
                        if (fallback.atlasTextures[i] != null)
                        {
                            fallback.atlasTextures[i].name = $"SymbolFallbackAtlas_{i}";
                            AssetDatabase.AddObjectToAsset(fallback.atlasTextures[i], fallback);
                        }
                    }
                }
                if (fallback.material != null)
                {
                    fallback.material.name = "SymbolFallbackMat";
                    AssetDatabase.AddObjectToAsset(fallback.material, fallback);
                }
                EditorUtility.SetDirty(fallback);
            }

            if (baseFont.fallbackFontAssetTable == null)
            {
                baseFont.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset>();
            }
            if (!baseFont.fallbackFontAssetTable.Contains(fallback))
            {
                baseFont.fallbackFontAssetTable.Add(fallback);
                EditorUtility.SetDirty(baseFont);
            }
        }
    }
}
