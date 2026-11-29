using System.Collections;
using NUnit.Framework;
using TileExplorer.Core;
using TileExplorer.Tiles;
using UnityEngine;
using UnityEngine.TestTools;

namespace TileExplorer.Tests.PlayMode
{
    public sealed class MilestoneOnePlayModeTests
    {
        [UnityTest]
        public IEnumerator TileVisualPrototype_TapFeedbackUpdatesTapCountAndReturnsToRest()
        {
            var root = new GameObject("TestTile");
            var tile = root.AddComponent<TileVisualPrototype>();
            tile.Configure("X", Color.cyan);
            tile.TriggerTapFeedback();

            Assert.That(tile.TapCount, Is.EqualTo(1));
            Assert.That(tile.TileCode, Is.EqualTo("X"));

            // Wait one frame to verify upward bounce begins, then wait until bounce completes (0.24s)
            yield return null;
            Assert.That(root.transform.localPosition.y, Is.GreaterThan(0f));

            float elapsed = 0f;
            while (elapsed < 0.35f)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            Assert.That(root.transform.localPosition.y, Is.EqualTo(0f).Within(0.001f));
            Object.Destroy(root);
        }

        [UnityTest]
        public IEnumerator AppRuntimeDefaults_AppliesPortraitAndTargetFrameRate()
        {
            AppConfig config = ScriptableObject.CreateInstance<AppConfig>();
            AppRuntimeDefaults.Apply(config);
            yield return null;

            Assert.That(Application.targetFrameRate, Is.EqualTo(config.TargetFrameRate));
            Assert.That(QualitySettings.vSyncCount, Is.EqualTo(config.VSyncCount));
            Object.Destroy(config);
        }
    }
}
