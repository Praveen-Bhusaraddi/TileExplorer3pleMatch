using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TileExplorer.Editor
{
    /// <summary>
    /// Generates crisp, anti-aliased 256x256 PNG sprites for Milestone 2 tile symbols and 9-sliced UI cards.
    /// </summary>
    public static class MilestoneTwoIconGenerator
    {
        private const int IconSize = 256;

        public static Sprite EnsureTileIconSprite(string assetPath, int shapeIndex)
        {
            string fullPath = Path.GetFullPath(assetPath);
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var texture = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false);
            var pixels = new Color32[IconSize * IconSize];

            for (int y = 0; y < IconSize; y++)
            {
                float ny = ((y + 0.5f) / IconSize) * 2f - 1f;
                for (int x = 0; x < IconSize; x++)
                {
                    float nx = ((x + 0.5f) / IconSize) * 2f - 1f;
                    float alpha = SampleShapeAlpha(shapeIndex, nx, ny);
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f);
                    pixels[y * IconSize + x] = new Color32(255, 255, 255, a);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(fullPath, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 256f;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        public static Sprite EnsureRoundedCardSprite(string assetPath)
        {
            const int size = 64;
            const float radius = 14f;
            string fullPath = Path.GetFullPath(assetPath);
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs((x + 0.5f) - size * 0.5f) - (size * 0.5f - radius));
                    float dy = Mathf.Max(0f, Mathf.Abs((y + 0.5f) - size * 0.5f) - (size * 0.5f - radius));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                    float alpha = Mathf.Clamp01(0.5f - dist);
                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(fullPath, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = new Vector4(16f, 16f, 16f, 16f);
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static float SampleShapeAlpha(int shapeIndex, float x, float y)
        {
            const float aa = 0.035f;
            float dist;

            switch (shapeIndex % 8)
            {
                case 0: // Heart / Berry
                {
                    float sx = x * 1.15f;
                    float sy = (y - 0.08f) * 1.15f;
                    float a = sx * sx + Mathf.Pow(sy - Mathf.Sqrt(Mathf.Abs(sx)) * 0.62f, 2f) - 0.42f;
                    return SmoothSdf(a * 0.65f, aa);
                }
                case 1: // Leaf
                {
                    float rot = 0.785398f;
                    float rx = x * Mathf.Cos(rot) - y * Mathf.Sin(rot);
                    float ry = x * Mathf.Sin(rot) + y * Mathf.Cos(rot);
                    float d1 = Mathf.Sqrt(rx * rx * 2.2f + (ry - 0.12f) * (ry - 0.12f)) - 0.68f;
                    float d2 = Mathf.Abs(ry) - 0.78f;
                    float leaf = Mathf.Max(d1, d2);
                    float vein = Mathf.Max(Mathf.Abs(rx) - 0.035f, Mathf.Abs(ry + 0.05f) - 0.42f);
                    return Mathf.Max(0f, SmoothSdf(leaf, aa) - SmoothSdf(vein, aa) * 0.85f);
                }
                case 2: // Sun
                {
                    float r = Mathf.Sqrt(x * x + y * y);
                    float angle = Mathf.Atan2(y, x);
                    float rays = Mathf.Cos(angle * 8f) * 0.12f;
                    dist = r - (0.50f + rays);
                    return SmoothSdf(dist, aa);
                }
                case 3: // Diamond
                {
                    dist = (Mathf.Abs(x) * 1.18f + Mathf.Abs(y) * 0.92f) - 0.68f;
                    return SmoothSdf(dist, aa);
                }
                case 4: // 5-Point Star
                {
                    float r = Mathf.Sqrt(x * x + y * y);
                    float angle = Mathf.Atan2(y, x) - Mathf.PI * 0.5f;
                    float sector = Mathf.PI * 2f / 5f;
                    float a = Mathf.Repeat(angle + sector * 0.5f, sector) - sector * 0.5f;
                    float spike = Mathf.Cos(a * 2.5f) * 0.24f;
                    dist = r - (0.46f + spike);
                    return SmoothSdf(dist, aa);
                }
                case 5: // Crescent Moon
                {
                    float outer = Mathf.Sqrt(x * x + y * y) - 0.62f;
                    float cut = Mathf.Sqrt((x - 0.26f) * (x - 0.26f) + (y - 0.16f) * (y - 0.16f)) - 0.50f;
                    dist = Mathf.Max(outer, -cut);
                    return SmoothSdf(dist, aa);
                }
                case 6: // Four-Leaf Clover
                {
                    float c1 = Mathf.Sqrt((x - 0.24f) * (x - 0.24f) + (y - 0.24f) * (y - 0.24f)) - 0.30f;
                    float c2 = Mathf.Sqrt((x + 0.24f) * (x + 0.24f) + (y - 0.24f) * (y - 0.24f)) - 0.30f;
                    float c3 = Mathf.Sqrt((x - 0.24f) * (x - 0.24f) + (y + 0.24f) * (y + 0.24f)) - 0.30f;
                    float c4 = Mathf.Sqrt((x + 0.24f) * (x + 0.24f) + (y + 0.24f) * (y + 0.24f)) - 0.30f;
                    dist = Mathf.Min(Mathf.Min(c1, c2), Mathf.Min(c3, c4));
                    return SmoothSdf(dist, aa);
                }
                default: // Crown
                {
                    float baseRect = Mathf.Max(Mathf.Abs(x) - 0.58f, Mathf.Abs(y + 0.26f) - 0.24f);
                    float p1 = Mathf.Max(Mathf.Abs(x + 0.36f) * 1.45f + (y - 0.36f) * 0.65f, -(y + 0.12f));
                    float p2 = Mathf.Max(Mathf.Abs(x) * 1.45f + (y - 0.52f) * 0.65f, -(y + 0.12f));
                    float p3 = Mathf.Max(Mathf.Abs(x - 0.36f) * 1.45f + (y - 0.36f) * 0.65f, -(y + 0.12f));
                    float peaks = Mathf.Min(p1, Mathf.Min(p2, p3));
                    dist = Mathf.Min(baseRect, peaks);
                    return SmoothSdf(dist, aa);
                }
            }
        }

        private static float SmoothSdf(float signedDistance, float aa)
        {
            float t = Mathf.InverseLerp(aa, -aa, signedDistance);
            return t * t * (3f - 2f * t);
        }
    }
}
