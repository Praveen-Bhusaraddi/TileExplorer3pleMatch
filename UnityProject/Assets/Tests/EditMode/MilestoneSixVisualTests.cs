using System;
using System.Collections.Generic;
using NUnit.Framework;
using TileExplorer.Board;
using TileExplorer.Boosters;
using TileExplorer.Economy;
using TileExplorer.Editor;
using TileExplorer.Gameplay;
using TileExplorer.Levels;
using TileExplorer.Monetization;
using TileExplorer.Persistence;
using TileExplorer.Tiles;
using TileExplorer.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TileExplorer.Tests.EditMode
{
    public sealed class MilestoneSixVisualTests
    {
        [Test]
        public void EighteenFullColorTiles_AndMarblePrefabAssets_AreValid()
        {
            TileCatalogSO catalog = AssetDatabase.LoadAssetAtPath<TileCatalogSO>(MilestoneTwoSandboxSetup.TileCatalogPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Definitions.Count, Is.EqualTo(18));

            var seenNames = new HashSet<string>();
            for (int i = 0; i < catalog.Definitions.Count; i++)
            {
                TileDefinitionSO def = catalog.Definitions[i];
                Assert.That(def, Is.Not.Null);
                Assert.That(def.TileId, Is.EqualTo(i));
                Assert.That(def.IconSprite, Is.Not.Null);
                Assert.That(seenNames.Add(def.DisplayName), Is.True, $"Duplicate tile display name: {def.DisplayName}");
            }

            Texture2D marbleTex = AssetDatabase.LoadAssetAtPath<Texture2D>(MilestoneSixUiSpriteGenerator.MarbleTexPath);
            Texture2D shadowTex = AssetDatabase.LoadAssetAtPath<Texture2D>(MilestoneSixUiSpriteGenerator.TileShadowTexPath);
            Assert.That(marbleTex, Is.Not.Null);
            Assert.That(shadowTex, Is.Not.Null);

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MilestoneTwoSandboxSetup.GameplayTilePrefabPath);
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.transform.Find("VisualRoot/DropShadow"), Is.Not.Null);

            MeshRenderer bodyRenderer = prefab.transform.Find("VisualRoot/Body")?.GetComponent<MeshRenderer>();
            Assert.That(bodyRenderer, Is.Not.Null);
            Assert.That(bodyRenderer.sharedMaterial, Is.Not.Null);
        }

        [Test]
        public void BackdropsPostcardsAndUiSprites_AreImportedCleanly()
        {
            string[] expectedSprites =
            {
                "Assets/Art/Textures/Backgrounds/Bg_Home_TravelHero.png",
                "Assets/Art/Textures/Backgrounds/Bg_Chapter1_Meadow.png",
                "Assets/Art/Textures/Backgrounds/Bg_Chapter2_Patagonia.png",
                "Assets/Art/Textures/Backgrounds/Bg_Chapter3_RoyalAlpine.png",
                "Assets/Art/Textures/Backgrounds/Bg_WorldMap_Vista.png",
                "Assets/Art/Textures/UI/UI_TileExplorerLogo.png",
                "Assets/Art/Textures/UI/UI_PillButton.png",
                "Assets/Art/Textures/UI/UI_CircleOrb.png",
                "Assets/Art/Textures/UI/UI_ModalCardFrame.png",
                "Assets/Art/Textures/UI/UI_RibbonBanner.png",
                "Assets/Art/Textures/UI/Icons/UI_Icon_Coin.png",
                "Assets/Art/Textures/UI/Icons/UI_Icon_StarGold.png",
                "Assets/Art/Textures/UI/Icons/UI_Icon_StarDim.png",
                "Assets/Art/Textures/UI/Icons/UI_Icon_Hint.png",
                "Assets/Art/Textures/UI/Icons/UI_Icon_Undo.png",
                "Assets/Art/Textures/UI/Icons/UI_Icon_Restart.png",
                "Assets/Art/Textures/UI/Icons/UI_Icon_Shuffle.png",
                "Assets/Art/Textures/UI/Icons/UI_Icon_Hammer.png",
                "Assets/Art/Textures/UI/Icons/UI_Icon_Lock.png"
            };

            foreach (string path in expectedSprites)
            {
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Assert.That(s, Is.Not.Null, $"Expected Sprite missing at {path}");
            }

            string[] postcardFiles =
            {
                "Postcard_01_LavenderFields.png",
                "Postcard_02_AlpineLakePier.png",
                "Postcard_03_GardenShore.png",
                "Postcard_04_WaterfallGorge.png",
                "Postcard_05_GraniteGlacier.png",
                "Postcard_06_AutumnCanyon.png",
                "Postcard_07_GoldenLake.png",
                "Postcard_08_ChateauRidge.png",
                "Postcard_09_RoyalTerrace.png"
            };

            foreach (string file in postcardFiles)
            {
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/Textures/Postcards/{file}");
                Assert.That(s, Is.Not.Null, $"Expected Postcard missing: {file}");
            }
        }

        [Test]
        public void CuratedLevels_UseRotatedSubsetAcrossAllEighteenTileTypes()
        {
            LevelCatalogSO catalog = AssetDatabase.LoadAssetAtPath<LevelCatalogSO>(MilestoneThreeProjectSetup.LevelCatalogPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.TotalLevels, Is.EqualTo(CuratedLevelPackBuilder.TotalLevelCount));

            var usedTileIds = new HashSet<int>();
            for (int i = 1; i <= CuratedLevelPackBuilder.TotalLevelCount; i++)
            {
                Assert.That(catalog.TryGetLevel(i, out LevelDefinitionSO level), Is.True);
                foreach (LevelPlacementData p in level.Placements)
                {
                    usedTileIds.Add(p.tileTypeId);
                }
            }

            Assert.That(usedTileIds.Count, Is.EqualTo(18), "Curated 30-level pack should exercise all 18 tile varieties.");
        }

        [Test]
        public void UpgradedScenes_BindScenicBackdropsVfxAndPostcardSlots()
        {
            CheckSceneAdditive(MilestoneTwoSandboxSetup.GameplayScenePath, scene =>
            {
                GameplayBackdropController backdrop = FindInScene<GameplayBackdropController>(scene);
                Assert.That(backdrop, Is.Not.Null);
                var backdropSo = new SerializedObject(backdrop);
                Assert.That(backdropSo.FindProperty("backdropImage").objectReferenceValue, Is.Not.Null);
                Assert.That(backdropSo.FindProperty("chapterBackdrops").arraySize, Is.EqualTo(3));

                MatchVfxService vfx = FindInScene<MatchVfxService>(scene);
                Assert.That(vfx, Is.Not.Null);

                GameplaySceneController ctrl = FindInScene<GameplaySceneController>(scene);
                Assert.That(ctrl, Is.Not.Null);
                var ctrlSo = new SerializedObject(ctrl);
                Assert.That(ctrlSo.FindProperty("backdropController").objectReferenceValue, Is.EqualTo(backdrop));
                Assert.That(ctrlSo.FindProperty("matchVfxService").objectReferenceValue, Is.EqualTo(vfx));

                GameplayHudView hud = FindInScene<GameplayHudView>(scene);
                Assert.That(hud, Is.Not.Null);
                var hudSo = new SerializedObject(hud);
                Assert.That(hudSo.FindProperty("coinsLabel").objectReferenceValue, Is.Not.Null);
                Assert.That(hudSo.FindProperty("backButton").objectReferenceValue, Is.Not.Null);
                Assert.That(hudSo.FindProperty("outcomeStarIcons").arraySize, Is.EqualTo(3));
            });

            CheckSceneAdditive(MilestoneThreeProjectSetup.LevelMapScenePath, scene =>
            {
                LevelMapController map = FindInScene<LevelMapController>(scene);
                Assert.That(map, Is.Not.Null);
                var mapSo = new SerializedObject(map);
                Assert.That(mapSo.FindProperty("levelNodes").arraySize, Is.EqualTo(CuratedLevelPackBuilder.TotalLevelCount));
                Assert.That(mapSo.FindProperty("postcardSlots").arraySize, Is.EqualTo(15));
            });

            CheckSceneAdditive(MilestoneThreeProjectSetup.MainMenuScenePath, scene =>
            {
                Assert.That(FindInScene<MainMenuController>(scene), Is.Not.Null);
                bool hasBgCanvas = false;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    if (root.name == "MainMenuBackgroundCanvas") hasBgCanvas = true;
                }
                Assert.That(hasBgCanvas, Is.True);
            });
        }

        private static void CheckSceneAdditive(string scenePath, System.Action<Scene> validate)
        {
            Scene opened = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            try
            {
                validate(opened);
            }
            finally
            {
                EditorSceneManager.CloseScene(opened, true);
            }
        }

        private static T FindInScene<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T found = root.GetComponentInChildren<T>(true);
                if (found != null) return found;
            }

            return null;
        }

        [Test]
        public void All100Levels_AreSolvable_AndChallengingAfterTutorial()
        {
            LevelCatalogSO catalog = AssetDatabase.LoadAssetAtPath<LevelCatalogSO>(MilestoneThreeProjectSetup.LevelCatalogPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.TotalLevels, Is.EqualTo(100));

            Assert.That(CuratedLevelPackBuilder.IsHardLevel(1), Is.False);
            Assert.That(CuratedLevelPackBuilder.IsHardLevel(5), Is.True);
            Assert.That(CuratedLevelPackBuilder.IsHardLevel(50), Is.True);
            Assert.That(CuratedLevelPackBuilder.IsHardLevel(100), Is.True);

            for (int levelNum = 1; levelNum <= 100; levelNum++)
            {
                Assert.That(catalog.TryGetLevel(levelNum, out LevelDefinitionSO level), Is.True, $"Missing level {levelNum}");
                var placements = level.ToTilePlacements();
                LevelValidationResult report = LevelValidator.Validate(placements);
                Assert.That(report.IsValid, Is.True, $"Level {levelNum} validation failed");
                Assert.That(report.IsSolvable, Is.True, $"Level {levelNum} not solvable");

                if (levelNum >= 15)
                {
                    var distinctTypes = new HashSet<int>();
                    int maxLayer = 0;
                    for (int i = 0; i < placements.Count; i++)
                    {
                        distinctTypes.Add(placements[i].TypeId.Value);
                        if (placements[i].Layer > maxLayer) maxLayer = placements[i].Layer;
                    }
                    Assert.That(distinctTypes.Count, Is.GreaterThanOrEqualTo(12), $"Level {levelNum} lacks strategic type variety.");
                    Assert.That(maxLayer, Is.GreaterThanOrEqualTo(4), $"Level {levelNum} should have at least 5 vertical layers (0..4).");

                    if (levelNum >= 31)
                    {
                        Assert.That(maxLayer, Is.GreaterThanOrEqualTo(5), $"Level {levelNum} should reach at least 6 vertical layers (0..5).");
                    }

                    if (levelNum >= 75)
                    {
                        Assert.That(maxLayer, Is.GreaterThanOrEqualTo(6), $"Level {levelNum} should reach 7 vertical layers (0..6).");
                    }

                    int adjacentIdenticalTriplets = 0;
                    for (int i = 0; i <= placements.Count - 3; i += 3)
                    {
                        if (placements[i].TypeId.Value == placements[i + 1].TypeId.Value &&
                            placements[i].TypeId.Value == placements[i + 2].TypeId.Value)
                        {
                            adjacentIdenticalTriplets++;
                        }
                    }
                    Assert.That(adjacentIdenticalTriplets, Is.LessThan(placements.Count / 6),
                        $"Level {levelNum} contains too many sequential identical triplets.");
                }
            }
        }

        [Test]
        public void LocalSaveService_PersistsPreferences_PiggyBank_StarChest_AndBroadcastsSync()
        {
            string storedJson = string.Empty;
            var save = new LocalSaveService(() => storedJson, json => storedJson = json, () => string.Empty);

            int syncNotifications = 0;
            void OnSync() => syncNotifications++;
            LevelSessionBridge.ProgressChanged += OnSync;

            try
            {
                save.SetMusicEnabled(false);
                save.SetNotificationsEnabled(false);
                save.SetColorFriendlyMode(true);
                save.SetLanguageCode("French");
                Assert.That(syncNotifications, Is.GreaterThanOrEqualTo(4));

                var reloaded = new LocalSaveService(() => storedJson, json => storedJson = json, () => string.Empty);
                Assert.That(reloaded.MusicEnabled, Is.False);
                Assert.That(reloaded.NotificationsEnabled, Is.False);
                Assert.That(reloaded.ColorFriendlyMode, Is.True);
                Assert.That(reloaded.LanguageCode, Is.EqualTo("French"));

                int coinsBefore = save.Coins;
                save.CompleteLevel(1, 3, 9, 25, 30);
                save.DepositPiggyAndAdvanceStreak(25, firstTrySuccess: true, out int bonusCoins1, out int piggyDeposited1);
                Assert.That(bonusCoins1, Is.EqualTo(0));
                Assert.That(piggyDeposited1, Is.GreaterThan(0));
                Assert.That(save.WinStreak, Is.EqualTo(1));
                Assert.That(save.IsFirstTryBonusActive, Is.True);

                save.CompleteLevel(2, 3, 9, 25, 30);
                save.DepositPiggyAndAdvanceStreak(25, firstTrySuccess: true, out int bonusCoins2, out int piggyDeposited2);
                Assert.That(bonusCoins2, Is.EqualTo(25));
                Assert.That(piggyDeposited2, Is.GreaterThan(0));
                Assert.That(save.Coins, Is.EqualTo(coinsBefore + 50 + bonusCoins2));
                Assert.That(save.WinStreak, Is.EqualTo(2));

                save.RecordLevelFailure();
                Assert.That(save.IsFirstTryBonusActive, Is.False);
                Assert.That(save.WinStreak, Is.EqualTo(0));

                int piggyBeforeClaim = save.PiggyBankCoins;
                Assert.That(piggyBeforeClaim, Is.GreaterThanOrEqualTo(120));
                int coinsBeforeClaim = save.Coins;
                Assert.That(save.TryClaimPiggyBank(out int claimedPiggy), Is.True);
                Assert.That(claimedPiggy, Is.EqualTo(piggyBeforeClaim));
                Assert.That(save.Coins, Is.EqualTo(coinsBeforeClaim + claimedPiggy));
                Assert.That(save.PiggyBankCoins, Is.EqualTo(0));

                for (int lv = 3; lv <= 5; lv++)
                {
                    save.CompleteLevel(lv, 3, 8, 25, 30);
                }
                Assert.That(save.CanClaimStarChest(out _), Is.True);
                Assert.That(save.TryClaimStarChest(out int chestCoins, out int chestBoosts), Is.True);
                Assert.That(chestCoins, Is.GreaterThan(0));
                Assert.That(chestBoosts, Is.GreaterThan(0));

                DateTime today = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
                Assert.That(save.CanSpinWheelToday(today), Is.True);
                Assert.That(save.TryRecordDailyWheelSpin(today, 50, 1, 0, 0), Is.True);
                Assert.That(save.CanSpinWheelToday(today), Is.False);
            }
            finally
            {
                LevelSessionBridge.ProgressChanged -= OnSync;
            }
        }

        [Test]
        public void EconomyService_TryConsumeOrBuyBooster_ConsumesInventoryThenCoins()
        {
            string storedJson = string.Empty;
            var save = new LocalSaveService(() => storedJson, json => storedJson = json, () => string.Empty);
            var economy = new EconomyService(save);

            int initialHints = economy.GetBoosterCount(BoosterType.Hint);
            Assert.That(initialHints, Is.GreaterThan(0));

            int coinsBefore = economy.Coins;
            for (int i = 0; i < initialHints; i++)
            {
                Assert.That(economy.TryConsumeOrBuyBooster(BoosterType.Hint, out bool spentCoins, out int coinCost), Is.True);
                Assert.That(spentCoins, Is.False);
                Assert.That(coinCost, Is.EqualTo(0));
            }

            Assert.That(economy.GetBoosterCount(BoosterType.Hint), Is.EqualTo(0));
            Assert.That(economy.Coins, Is.EqualTo(coinsBefore));

            Assert.That(economy.TryConsumeOrBuyBooster(BoosterType.Hint, out bool boughtWithCoins, out int paidAmount), Is.True);
            Assert.That(boughtWithCoins, Is.True);
            Assert.That(paidAmount, Is.EqualTo(50));
            Assert.That(economy.Coins, Is.EqualTo(coinsBefore - paidAmount));

            while (economy.Coins >= paidAmount)
            {
                Assert.That(economy.TryConsumeOrBuyBooster(BoosterType.Hint, out _, out _), Is.True);
            }
            Assert.That(economy.TryConsumeOrBuyBooster(BoosterType.Hint, out _, out _), Is.False);
        }

        [Test]
        public void TileView_ColorFriendlyMode_DisplaysLetterCodeAndResetsCleanly()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MilestoneTwoSandboxSetup.GameplayTilePrefabPath);
            TileCatalogSO catalog = AssetDatabase.LoadAssetAtPath<TileCatalogSO>(MilestoneTwoSandboxSetup.TileCatalogPath);
            Assert.That(prefab, Is.Not.Null);
            Assert.That(catalog, Is.Not.Null);

            GameObject instance = UnityEngine.Object.Instantiate(prefab);
            try
            {
                TileView tileView = instance.GetComponent<TileView>();
                Assert.That(tileView, Is.Not.Null);

                tileView.Bind(1, catalog.GetOrDefault(0));
                tileView.SetColorFriendlyMode(true);
                TMP_Text badgeText = instance.GetComponentInChildren<TMP_Text>(false);
                Assert.That(badgeText, Is.Not.Null);
                Assert.That(badgeText.text, Is.EqualTo("A"));

                tileView.Bind(2, catalog.GetOrDefault(17));
                Assert.That(badgeText.text, Is.EqualTo("R"));

                tileView.SetColorFriendlyMode(false);
                Assert.That(badgeText.gameObject.activeSelf, Is.False);

                tileView.SetColorFriendlyMode(true);
                Assert.That(badgeText.gameObject.activeSelf, Is.True);
                tileView.ResetForPool();
                Assert.That(badgeText.gameObject.activeSelf, Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void UpgradedScenes_WireInteractiveShopSettingsMapAndMainMenuWidgets()
        {
            CheckSceneAdditive(MilestoneTwoSandboxSetup.GameplayScenePath, scene =>
            {
                GameplayHudView hud = FindInScene<GameplayHudView>(scene);
                Assert.That(hud, Is.Not.Null);
                var hudSo = new SerializedObject(hud);
                Assert.That(hudSo.FindProperty("shopButton").objectReferenceValue, Is.Not.Null);
                Assert.That(hudSo.FindProperty("coinsPillButton").objectReferenceValue, Is.Not.Null);
                Assert.That(hudSo.FindProperty("hardLevelBannerRoot").objectReferenceValue, Is.Not.Null);
                Assert.That(hudSo.FindProperty("coinContinueButton").objectReferenceValue, Is.Not.Null);
                Assert.That(hudSo.FindProperty("undoBadge").FindPropertyRelative("valueLabel").objectReferenceValue, Is.Not.Null);
                Assert.That(hudSo.FindProperty("hintBadge").FindPropertyRelative("valueLabel").objectReferenceValue, Is.Not.Null);
                Assert.That(hudSo.FindProperty("shuffleBadge").FindPropertyRelative("valueLabel").objectReferenceValue, Is.Not.Null);

                GameplaySceneController ctrl = FindInScene<GameplaySceneController>(scene);
                Assert.That(ctrl, Is.Not.Null);
                var ctrlSo = new SerializedObject(ctrl);
                Assert.That(ctrlSo.FindProperty("gameplayShopModal").objectReferenceValue, Is.Not.Null);
            });

            CheckSceneAdditive(MilestoneThreeProjectSetup.MainMenuScenePath, scene =>
            {
                MainMenuController menu = FindInScene<MainMenuController>(scene);
                Assert.That(menu, Is.Not.Null);
                var menuSo = new SerializedObject(menu);
                Assert.That(menuSo.FindProperty("piggyBankButton").objectReferenceValue, Is.Not.Null);
                Assert.That(menuSo.FindProperty("dailyWheelButton").objectReferenceValue, Is.Not.Null);
                Assert.That(menuSo.FindProperty("timedChestButton").objectReferenceValue, Is.Not.Null);
                Assert.That(menuSo.FindProperty("pandaAvatarButton").objectReferenceValue, Is.Not.Null);
                Assert.That(menuSo.FindProperty("coinsPillButton").objectReferenceValue, Is.Not.Null);
                Assert.That(menuSo.FindProperty("homeActionPopupRoot").objectReferenceValue, Is.Not.Null);

                SettingsModalView settings = FindInScene<SettingsModalView>(scene);
                Assert.That(settings, Is.Not.Null);
                var setSo = new SerializedObject(settings);
                Assert.That(setSo.FindProperty("musicOrbButton").objectReferenceValue, Is.Not.Null);
                Assert.That(setSo.FindProperty("profileOrbButton").objectReferenceValue, Is.Not.Null);
                Assert.That(setSo.FindProperty("notificationsOrbButton").objectReferenceValue, Is.Not.Null);
                Assert.That(setSo.FindProperty("colorFriendlyButton").objectReferenceValue, Is.Not.Null);
                Assert.That(setSo.FindProperty("linkedProfileModal").objectReferenceValue, Is.Not.Null);

                ShopModalView shop = FindInScene<ShopModalView>(scene);
                Assert.That(shop, Is.Not.Null);
                var shopSo = new SerializedObject(shop);
                Assert.That(shopSo.FindProperty("resourceCoinsLabel").objectReferenceValue, Is.Not.Null);
                Assert.That(shopSo.FindProperty("secondaryCloseButton").objectReferenceValue, Is.Not.Null);
            });

            CheckSceneAdditive(MilestoneThreeProjectSetup.LevelMapScenePath, scene =>
            {
                LevelMapController map = FindInScene<LevelMapController>(scene);
                Assert.That(map, Is.Not.Null);
                var mapSo = new SerializedObject(map);
                Assert.That(mapSo.FindProperty("mapScrollRect").objectReferenceValue, Is.Not.Null);
            });
        }

        [Test]
        public void AdMobConfigAsset_UsesTestUnits_WithPerLevelInterstitialAndEveryScreenBanner()
        {
            AdMobConfigSO cfg = AssetDatabase.LoadAssetAtPath<AdMobConfigSO>(MilestoneFiveMonetizationSetup.AdMobConfigAssetPath);
            Assert.That(cfg, Is.Not.Null);
            Assert.That(cfg.UseTestAdsOnly, Is.True);
            Assert.That(cfg.AreAllConfiguredUnitsTestIds(), Is.True);
            Assert.That(cfg.ShowHomeShopBanner, Is.True);
            Assert.That(cfg.MinimumLevelForInterstitial, Is.EqualTo(1));
            Assert.That(cfg.InterstitialIntervalLevels, Is.EqualTo(1));
            Assert.That(cfg.PostFullScreenAdCooldownSeconds, Is.EqualTo(0));

            DateTime now = new DateTime(2026, 12, 3, 1, 0, 0, DateTimeKind.Utc);
            InterstitialDecision afterL1 = AdFrequencyPolicy.EvaluateAfterLevelCompletion(
                1, 0, false, string.Empty, now,
                cfg.MinimumLevelForInterstitial, cfg.InterstitialIntervalLevels, cfg.PostFullScreenAdCooldownSeconds);
            Assert.That(afterL1.ShouldShow, Is.True);

            CheckSceneAdditive(MilestoneOneProjectSetup.BootstrapScenePath, scene =>
            {
                TestAdOverlayView adView = FindInScene<TestAdOverlayView>(scene);
                Assert.That(adView, Is.Not.Null);
                var so = new SerializedObject(adView);
                Assert.That(so.FindProperty("headerTitleLabel").objectReferenceValue, Is.Not.Null);
                Assert.That(so.FindProperty("rewardedArtGroup").objectReferenceValue, Is.Not.Null);
                Assert.That(so.FindProperty("completeAdButtonImage").objectReferenceValue, Is.Not.Null);
                Assert.That(so.FindProperty("completeButtonPlayIcon").objectReferenceValue, Is.Not.Null);
            });
        }
    }
}
