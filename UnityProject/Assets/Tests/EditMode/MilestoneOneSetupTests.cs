using System.Linq;
using NUnit.Framework;
using TileExplorer.Core;
using TileExplorer.Editor;
using TileExplorer.Tiles;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TileExplorer.Tests.EditMode
{
    public sealed class MilestoneOneSetupTests
    {
        [Test]
        public void GameStateController_TransitionsDeterministically()
        {
            var controller = new GameStateController();
            Assert.That(controller.CurrentState, Is.EqualTo(GameState.Bootstrapping));

            int eventCount = 0;
            controller.StateChanged += (prev, next) =>
            {
                eventCount++;
                Assert.That(prev, Is.EqualTo(GameState.Bootstrapping));
                Assert.That(next, Is.EqualTo(GameState.TestSandbox));
            };

            Assert.That(controller.TryTransitionTo(GameState.TestSandbox), Is.True);
            Assert.That(controller.TryTransitionTo(GameState.TestSandbox), Is.False);
            Assert.That(eventCount, Is.EqualTo(1));
        }

        [Test]
        public void PlayerSettings_AreConfiguredForPortraitMobileProductionBaseline()
        {
            Assert.That(PlayerSettings.productName, Is.EqualTo(MilestoneOneProjectSetup.ProductName));
            Assert.That(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android), Is.EqualTo(MilestoneOneProjectSetup.AppId));
            Assert.That(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS), Is.EqualTo(MilestoneOneProjectSetup.AppId));
            Assert.That(PlayerSettings.defaultInterfaceOrientation, Is.EqualTo(UIOrientation.Portrait));
            Assert.That(PlayerSettings.allowedAutorotateToLandscapeLeft, Is.False);
            Assert.That(PlayerSettings.allowedAutorotateToLandscapeRight, Is.False);
            Assert.That(PlayerSettings.allowedAutorotateToPortraitUpsideDown, Is.False);
            Assert.That(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android), Is.EqualTo(ScriptingImplementation.IL2CPP));
            Assert.That(PlayerSettings.Android.targetArchitectures.HasFlag(AndroidArchitecture.ARM64), Is.True);
        }

        [Test]
        public void BuildSettings_ContainAllMilestoneThreeScenesInOrder()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            Assert.That(scenes.Length, Is.GreaterThanOrEqualTo(5));
            Assert.That(scenes[0].path, Is.EqualTo(MilestoneOneProjectSetup.BootstrapScenePath));
            Assert.That(scenes[0].enabled, Is.True);
            Assert.That(scenes[1].path, Is.EqualTo(MilestoneThreeProjectSetup.MainMenuScenePath));
            Assert.That(scenes[1].enabled, Is.True);
            Assert.That(scenes[2].path, Is.EqualTo(MilestoneThreeProjectSetup.LevelMapScenePath));
            Assert.That(scenes[2].enabled, Is.True);
            Assert.That(scenes[3].path, Is.EqualTo(MilestoneTwoSandboxSetup.GameplayScenePath));
            Assert.That(scenes[3].enabled, Is.True);
            Assert.That(scenes[4].path, Is.EqualTo(MilestoneOneProjectSetup.TileTestScenePath));
            Assert.That(scenes[4].enabled, Is.True);
        }

        [Test]
        public void UrpMobileAsset_IsConfiguredForMobilePerformance()
        {
            UniversalRenderPipelineAsset asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(MilestoneOneProjectSetup.MobileRpAssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(GraphicsSettings.currentRenderPipeline, Is.Not.Null);
            Assert.That(asset.supportsHDR, Is.False);
            Assert.That(asset.msaaSampleCount, Is.EqualTo(2));
        }

        [Test]
        public void AppConfigAndTilePrefab_AreValidAssets()
        {
            AppConfig config = AssetDatabase.LoadAssetAtPath<AppConfig>(MilestoneOneProjectSetup.AppConfigPath);
            Assert.That(config, Is.Not.Null);
            Assert.That(config.TargetFrameRate, Is.EqualTo(60));
            Assert.That(config.InitialSceneName, Is.EqualTo("MainMenu"));

            GameObject tilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MilestoneOneProjectSetup.TilePrefabPath);
            Assert.That(tilePrefab, Is.Not.Null);
            Assert.That(tilePrefab.GetComponent<TileVisualPrototype>(), Is.Not.Null);
            Assert.That(tilePrefab.GetComponent<BoxCollider>(), Is.Not.Null);

            Mesh bodyMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MilestoneOneProjectSetup.TileBodyMeshPath);
            Assert.That(bodyMesh, Is.Not.Null);
            Assert.That(bodyMesh.vertexCount, Is.GreaterThan(24));
            Assert.That(bodyMesh.triangles.Any(), Is.True);
        }
    }
}
