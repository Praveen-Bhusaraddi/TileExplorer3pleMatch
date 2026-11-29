using System;
using System.Collections.Generic;
using TileExplorer.Core;
using UnityEngine;

namespace TileExplorer.Audio
{
    /// <summary>
    /// Maps AudioCueId events to Sound Effect clips and playback volumes.
    /// </summary>
    [CreateAssetMenu(fileName = "AudioCueCatalog", menuName = "TileExplorer/Audio/Audio Cue Catalog")]
    public sealed class AudioCueCatalogSO : ScriptableObject
    {
        [Serializable]
        public struct CueEntry
        {
            public AudioCueId cueId;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume;
        }

        [SerializeField]
        private List<CueEntry> cues = new List<CueEntry>();

        private Dictionary<AudioCueId, CueEntry> cache;

        public IReadOnlyList<CueEntry> Cues => cues;

        public void SetCues(IEnumerable<CueEntry> entries)
        {
            cues.Clear();
            if (entries != null)
            {
                cues.AddRange(entries);
            }

            cache = null;
        }

        public bool TryGetCue(AudioCueId cueId, out AudioClip clip, out float volume)
        {
            EnsureCache();
            if (cache.TryGetValue(cueId, out CueEntry entry) && entry.clip != null)
            {
                clip = entry.clip;
                volume = Mathf.Clamp01(entry.volume <= 0f ? 0.7f : entry.volume);
                return true;
            }

            clip = null;
            volume = 0f;
            return false;
        }

        private void OnEnable()
        {
            cache = null;
        }

        private void EnsureCache()
        {
            if (cache != null)
            {
                return;
            }

            cache = new Dictionary<AudioCueId, CueEntry>(cues.Count);
            for (int i = 0; i < cues.Count; i++)
            {
                CueEntry entry = cues[i];
                cache[entry.cueId] = entry;
            }
        }
    }
}
