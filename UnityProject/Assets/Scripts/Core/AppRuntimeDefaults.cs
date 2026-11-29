using UnityEngine;

namespace TileExplorer.Core
{
    /// <summary>
    /// Applies mobile-friendly display, orientation, and frame-pacing defaults.
    /// </summary>
    public static class AppRuntimeDefaults
    {
        public const int FallbackTargetFrameRate = 60;
        public const int FallbackVSyncCount = 0;

        public static void Apply(AppConfig config)
        {
            int targetFps = config != null ? config.TargetFrameRate : FallbackTargetFrameRate;
            int vSync = config != null ? config.VSyncCount : FallbackVSyncCount;
            bool lockPortrait = config == null || config.LockPortraitOrientation;

            QualitySettings.vSyncCount = Mathf.Max(0, vSync);
            Application.targetFrameRate = Mathf.Clamp(targetFps, 30, 120);

            if (lockPortrait)
            {
                Screen.autorotateToPortrait = true;
                Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToLandscapeLeft = false;
                Screen.autorotateToLandscapeRight = false;
                Screen.orientation = ScreenOrientation.Portrait;
            }
        }
    }
}
