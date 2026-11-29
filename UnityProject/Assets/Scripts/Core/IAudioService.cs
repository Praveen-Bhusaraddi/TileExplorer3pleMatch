namespace TileExplorer.Core
{
    /// <summary>
    /// Audio playback abstraction decoupled from gameplay logic.
    /// </summary>
    public interface IAudioService
    {
        bool IsSoundEnabled { get; }
        void SetSoundEnabled(bool enabled);
        void PlaySfx(AudioCueId cueId);
    }

    public sealed class NullAudioService : IAudioService
    {
        public bool IsSoundEnabled { get; private set; } = true;

        public void SetSoundEnabled(bool enabled)
        {
            IsSoundEnabled = enabled;
        }

        public void PlaySfx(AudioCueId cueId)
        {
        }
    }
}
