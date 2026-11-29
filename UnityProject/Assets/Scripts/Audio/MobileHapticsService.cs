using TileExplorer.Core;
using UnityEngine;

namespace TileExplorer.Audio
{
    /// <summary>
    /// Mobile haptic feedback adapter safely guarded for Editor and device targets.
    /// </summary>
    public sealed class MobileHapticsService : IHapticsService
    {
        public bool IsHapticsEnabled { get; private set; } = true;

        public MobileHapticsService(bool enabled = true)
        {
            IsHapticsEnabled = enabled;
        }

        public void SetHapticsEnabled(bool enabled)
        {
            IsHapticsEnabled = enabled;
        }

        public void Trigger(HapticStrength strength)
        {
            if (!IsHapticsEnabled)
            {
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            long durationMs = strength switch
            {
                HapticStrength.Light => 14L,
                HapticStrength.Medium => 28L,
                HapticStrength.Success => 45L,
                HapticStrength.Failure => 70L,
                _ => 20L
            };
            TryAndroidVibrate(durationMs, strength);
#elif UNITY_IOS && !UNITY_EDITOR
            if (strength == HapticStrength.Success || strength == HapticStrength.Failure)
            {
                Handheld.Vibrate();
            }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void TryAndroidVibrate(long milliseconds, HapticStrength strength)
        {
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                if (activity == null) return;

                using var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (vibrator == null || !vibrator.Call<bool>("hasVibrator")) return;

                using var buildVersion = new AndroidJavaClass("android.os.Build$VERSION");
                int sdkInt = buildVersion.GetStatic<int>("SDK_INT");
                if (sdkInt >= 26)
                {
                    using var effectClass = new AndroidJavaClass("android.os.VibrationEffect");
                    int defaultAmplitude = effectClass.GetStatic<int>("DEFAULT_AMPLITUDE");
                    using var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, defaultAmplitude);
                    vibrator.Call("vibrate", effect);
                }
                else
                {
                    vibrator.Call("vibrate", milliseconds);
                }
            }
            catch
            {
                if (strength == HapticStrength.Failure)
                {
                    Handheld.Vibrate();
                }
            }
        }
#endif
    }
}
