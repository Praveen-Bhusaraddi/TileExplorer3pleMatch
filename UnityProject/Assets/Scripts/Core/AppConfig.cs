using UnityEngine;

namespace TileExplorer.Core
{
    /// <summary>
    /// Versioned baseline application configuration loaded during bootstrap.
    /// </summary>
    [CreateAssetMenu(fileName = "AppConfig", menuName = "TileExplorer/Config/App Config")]
    public sealed class AppConfig : ScriptableObject
    {
        [Header("Runtime Display")]
        [SerializeField, Range(30, 120)]
        private int targetFrameRate = 60;

        [SerializeField, Min(0)]
        private int vSyncCount;

        [SerializeField]
        private bool lockPortraitOrientation = true;

        [Header("Startup Flow")]
        [SerializeField]
        private string initialSceneName = "TileTest";

        public int TargetFrameRate => targetFrameRate;
        public int VSyncCount => vSyncCount;
        public bool LockPortraitOrientation => lockPortraitOrientation;
        public string InitialSceneName => initialSceneName;

        private void OnValidate()
        {
            targetFrameRate = Mathf.Clamp(targetFrameRate, 30, 120);
            vSyncCount = Mathf.Max(0, vSyncCount);
            if (string.IsNullOrWhiteSpace(initialSceneName))
            {
                initialSceneName = "TileTest";
            }
        }
    }
}
