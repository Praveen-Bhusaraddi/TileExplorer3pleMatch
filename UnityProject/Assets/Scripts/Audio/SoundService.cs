using TileExplorer.Core;
using UnityEngine;

namespace TileExplorer.Audio
{
    /// <summary>
    /// Persistent one-shot SFX service driven by AudioCueCatalogSO and registered in RuntimeServices.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SoundService : MonoBehaviour, IAudioService
    {
        private static SoundService activeInstance;

        [SerializeField]
        private AudioCueCatalogSO catalog;

        private AudioSource sfxSource;

        public bool IsSoundEnabled { get; private set; } = true;

        public static SoundService EnsureInstance(AudioCueCatalogSO fallbackCatalog = null, bool initialEnabled = true)
        {
            if (activeInstance != null)
            {
                if (activeInstance.catalog == null && fallbackCatalog != null)
                {
                    activeInstance.catalog = fallbackCatalog;
                }

                activeInstance.SetSoundEnabled(initialEnabled);
                return activeInstance;
            }

            var go = new GameObject("SoundService");
            SoundService svc = go.AddComponent<SoundService>();
            svc.catalog = fallbackCatalog;
            svc.SetSoundEnabled(initialEnabled);
            return svc;
        }

        private void Awake()
        {
            if (activeInstance != null && activeInstance != this)
            {
                Destroy(gameObject);
                return;
            }

            activeInstance = this;
            DontDestroyOnLoad(gameObject);

            sfxSource = GetComponent<AudioSource>();
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
            }

            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0f;

            RuntimeServices.Audio = this;
        }

        private void OnDestroy()
        {
            if (activeInstance == this)
            {
                activeInstance = null;
                if (ReferenceEquals(RuntimeServices.Audio, this))
                {
                    RuntimeServices.Audio = new NullAudioService();
                }
            }
        }

        public void SetCatalog(AudioCueCatalogSO cueCatalog)
        {
            if (cueCatalog != null)
            {
                catalog = cueCatalog;
            }
        }

        public void SetSoundEnabled(bool enabled)
        {
            IsSoundEnabled = enabled;
        }

        public void PlaySfx(AudioCueId cueId)
        {
            if (!IsSoundEnabled || catalog == null || sfxSource == null)
            {
                return;
            }

            if (catalog.TryGetCue(cueId, out AudioClip clip, out float volume))
            {
                sfxSource.pitch = cueId == AudioCueId.TileSelect
                    ? Random.Range(0.96f, 1.05f)
                    : 1f;
                sfxSource.PlayOneShot(clip, volume);
            }
        }
    }
}
