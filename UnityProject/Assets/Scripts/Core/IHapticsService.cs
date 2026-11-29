namespace TileExplorer.Core
{
    public enum HapticStrength
    {
        Light = 0,
        Medium = 1,
        Success = 2,
        Failure = 3
    }

    /// <summary>
    /// Tactile haptic feedback abstraction decoupled from platform APIs.
    /// </summary>
    public interface IHapticsService
    {
        bool IsHapticsEnabled { get; }
        void SetHapticsEnabled(bool enabled);
        void Trigger(HapticStrength strength);
    }

    public sealed class NullHapticsService : IHapticsService
    {
        public bool IsHapticsEnabled { get; private set; } = true;

        public void SetHapticsEnabled(bool enabled)
        {
            IsHapticsEnabled = enabled;
        }

        public void Trigger(HapticStrength strength)
        {
        }
    }
}
