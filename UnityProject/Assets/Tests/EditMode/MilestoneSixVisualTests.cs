using System.Collections.Generic;
using NUnit.Framework;
using TileExplorer.Editor;
using TileExplorer.Gameplay;
using TileExplorer.Levels;
using TileExplorer.Tiles;
using TileExplorer.UI;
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
            Assert.That(catalog.TotalLevels, Is.EqualTo(30));

            var usedTileIds = new HashSet<int>();
            for (int i = 1; i <= 30; i++)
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
                Assert.That(mapSo.FindProperty("levelNodes").arraySize, Is.EqualTo(30));
                Assert.That(mapSo.FindProperty("postcardSlots").arraySize, Is.EqualTo(9));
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
    }
}
