using System;
using System.Collections.Generic;
using System.IO;
using TileExplorer.Audio;
using TileExplorer.Core;
using UnityEditor;
using UnityEngine;

namespace TileExplorer.Editor
{
    /// <summary>
    /// Generates lightweight synthesized PCM WAV sound effects and AudioCueCatalogSO for Milestone 3.
    /// </summary>
    public static class MilestoneThreeAudioGenerator
    {
        public const string SfxFolderPath = "Assets/Audio/SFX";
        public const string AudioCatalogPath = "Assets/Audio/AudioCueCatalog.asset";

        private const int SampleRate = 22050;

        public static AudioCueCatalogSO EnsureAudioCatalog()
        {
            Directory.CreateDirectory(Path.GetFullPath(SfxFolderPath));

            var entries = new List<AudioCueCatalogSO.CueEntry>
            {
                BuildCue(AudioCueId.UiClick, "Sfx_UiClick.wav", 0.55f, GenerateToneSweep(660f, 940f, 0.055f, 18f)),
                BuildCue(AudioCueId.TileSelect, "Sfx_TileSelect.wav", 0.65f, GenerateMarimbaPluck(520f, 0.085f)),
                BuildCue(AudioCueId.TrayInsert, "Sfx_TrayInsert.wav", 0.50f, GenerateToneSweep(410f, 340f, 0.06f, 22f)),
                BuildCue(AudioCueId.TripleMatch, "Sfx_TripleMatch.wav", 0.72f, GenerateArpeggio(new[] { 523.25f, 659.25f, 783.99f }, 0.26f)),
                BuildCue(AudioCueId.BoosterUse, "Sfx_BoosterUse.wav", 0.68f, GenerateToneSweep(440f, 920f, 0.17f, 10f)),
                BuildCue(AudioCueId.LevelWin, "Sfx_LevelWin.wav", 0.78f, GenerateArpeggio(new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.52f)),
                BuildCue(AudioCueId.LevelLose, "Sfx_LevelLose.wav", 0.72f, GenerateArpeggio(new[] { 392.00f, 349.23f, 311.13f }, 0.42f)),
                BuildCue(AudioCueId.TileBlocked, "Sfx_TileBlocked.wav", 0.50f, GenerateToneSweep(210f, 130f, 0.075f, 20f))
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            AudioCueCatalogSO catalog = AssetDatabase.LoadAssetAtPath<AudioCueCatalogSO>(AudioCatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<AudioCueCatalogSO>();
                AssetDatabase.CreateAsset(catalog, AudioCatalogPath);
            }

            catalog.SetCues(entries);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return AssetDatabase.LoadAssetAtPath<AudioCueCatalogSO>(AudioCatalogPath);
        }

        private static AudioCueCatalogSO.CueEntry BuildCue(AudioCueId cueId, string fileName, float volume, float[] samples)
        {
            string assetPath = $"{SfxFolderPath}/{fileName}";
            WriteWavFile(Path.GetFullPath(assetPath), samples);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            return new AudioCueCatalogSO.CueEntry
            {
                cueId = cueId,
                clip = clip,
                volume = volume
            };
        }

        private static float[] GenerateToneSweep(float startFreq, float endFreq, float durationSec, float decayRate)
        {
            int count = Mathf.Max(64, Mathf.RoundToInt(SampleRate * durationSec));
            var samples = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)(count - 1);
                float freq = Mathf.Lerp(startFreq, endFreq, u);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float env = SmoothEdgeEnvelope(u) * Mathf.Exp(-decayRate * t);
                samples[i] = Mathf.Sin(phase) * env * 0.65f;
            }

            return samples;
        }

        private static float[] GenerateMarimbaPluck(float baseFreq, float durationSec)
        {
            int count = Mathf.Max(64, Mathf.RoundToInt(SampleRate * durationSec));
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)(count - 1);
                float env = SmoothEdgeEnvelope(u) * Mathf.Exp(-24f * t);
                float fundamental = Mathf.Sin(2f * Mathf.PI * baseFreq * t);
                float harmonic = Mathf.Sin(2f * Mathf.PI * (baseFreq * 2f) * t) * 0.35f * Mathf.Exp(-40f * t);
                samples[i] = (fundamental + harmonic) * env * 0.60f;
            }

            return samples;
        }

        private static float[] GenerateArpeggio(float[] notes, float totalDurationSec)
        {
            int count = Mathf.Max(128, Mathf.RoundToInt(SampleRate * totalDurationSec));
            var samples = new float[count];
            float noteStep = totalDurationSec / notes.Length;

            for (int n = 0; n < notes.Length; n++)
            {
                float noteStart = n * noteStep * 0.72f;
                float freq = notes[n];
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)SampleRate;
                    float localT = t - noteStart;
                    if (localT < 0f)
                    {
                        continue;
                    }

                    float env = Mathf.Min(1f, localT / 0.008f) * Mathf.Exp(-9f * localT);
                    float u = i / (float)(count - 1);
                    float tailFade = 1f - Mathf.Clamp01((u - 0.85f) / 0.15f);
                    float wave = Mathf.Sin(2f * Mathf.PI * freq * localT) + 0.25f * Mathf.Sin(2f * Mathf.PI * freq * 2f * localT);
                    samples[i] = Mathf.Clamp(samples[i] + wave * env * tailFade * 0.36f, -0.95f, 0.95f);
                }
            }

            return samples;
        }

        private static float SmoothEdgeEnvelope(float normalizedTime)
        {
            float fadeIn = Mathf.Clamp01(normalizedTime / 0.06f);
            float fadeOut = Mathf.Clamp01((1f - normalizedTime) / 0.12f);
            return Mathf.Min(fadeIn, fadeOut);
        }

        private static void WriteWavFile(string fullPath, float[] samples)
        {
            using var stream = new FileStream(fullPath, FileMode.Create, FileAccess.Write);
            using var writer = new BinaryWriter(stream);

            int dataBytes = samples.Length * 2;
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + dataBytes);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write((short)1); // PCM
            writer.Write((short)1); // Mono
            writer.Write(SampleRate);
            writer.Write(SampleRate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(dataBytes);

            for (int i = 0; i < samples.Length; i++)
            {
                short pcm = (short)Mathf.Clamp(Mathf.RoundToInt(samples[i] * 32767f), short.MinValue, short.MaxValue);
                writer.Write(pcm);
            }
        }
    }
}
