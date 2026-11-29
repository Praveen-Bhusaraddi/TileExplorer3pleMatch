using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TileExplorer.Editor
{
    /// <summary>
    /// Generates crisp supersampled procedural textures and 9-sliced UI sprites/icons
    /// for marble tiles, drop shadows, match burst particles, glossy HUD orbs, tray dock, and ribbons.
    /// </summary>
    public static class MilestoneSixUiSpriteGenerator
    {
        public const string UiTexFolder = "Assets/Art/Textures/UI";
        public const string UiIconsFolder = "Assets/Art/Textures/UI/Icons";
        public const string MarbleTexPath = "Assets/Art/Textures/Tiles/Tex_MarbleTileFace.png";
        public const string TileShadowTexPath = "Assets/Art/Textures/Tiles/Tex_TileDropShadow.png";
        public const string SparkleParticleTexPath = "Assets/Art/Textures/VFX/Tex_MatchSparkle.png";

        public static Texture2D EnsureMarbleTileTexture()
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float fy = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float fx = x / (float)size;
                    // Layered low-frequency diagonal veins resembling warm porcelain marble
                    float wave1 = Mathf.Sin((fx * 4.2f + fy * 3.1f + 0.45f * Mathf.Sin(fy * 9f)) * Mathf.PI);
                    float wave2 = Mathf.Sin((fx * 7.5f - fy * 5.2f + 0.6f * Mathf.Cos(fx * 6f)) * Mathf.PI);
                    float vein = Mathf.Pow(1f - Mathf.Abs(wave1), 5f) * 0.55f +
                                 Mathf.Pow(1f - Mathf.Abs(wave2), 7f) * 0.35f;

                    float microNoise = Mathf.PerlinNoise(fx * 10f + 1.3f, fy * 10f + 2.7f) * 0.04f;
                    Color porcelain = new Color(0.975f, 0.968f, 0.952f, 1f);
                    Color veinColor = new Color(0.84f, 0.87f, 0.91f, 1f);
                    Color c = Color.Lerp(porcelain, veinColor, Mathf.Clamp01(vein * 0.48f + microNoise));
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            SaveTexturePng(MarbleTexPath, tex, isSprite: false, wrapRepeat: true);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(MarbleTexPath);
        }

        public static Texture2D EnsureTileDropShadowTexture()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float dist = SdfRoundedBox(nx, ny, 0.54f, 0.60f, 0.16f);
                    float alpha = Mathf.Clamp01(1f - Mathf.SmoothStep(-0.04f, 0.36f, dist));
                    pixels[y * size + x] = new Color(0.05f, 0.09f, 0.18f, alpha * 0.38f);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            SaveTexturePng(TileShadowTexPath, tex, isSprite: false);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(TileShadowTexPath);
        }

        public static Texture2D EnsureSparkleParticleTexture()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float radial = Mathf.Clamp01(1f - Mathf.Sqrt(nx * nx + ny * ny));
                    float starX = Mathf.Clamp01(1f - Mathf.Abs(nx) * 3.8f) * Mathf.Clamp01(1f - Mathf.Abs(ny) * 1.15f);
                    float starY = Mathf.Clamp01(1f - Mathf.Abs(ny) * 3.8f) * Mathf.Clamp01(1f - Mathf.Abs(nx) * 1.15f);
                    float combined = Mathf.Clamp01(Mathf.Pow(radial, 2.2f) * 0.75f + Mathf.Max(starX, starY));
                    pixels[y * size + x] = new Color(1f, 0.98f, 0.88f, combined);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            SaveTexturePng(SparkleParticleTexPath, tex, isSprite: false);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(SparkleParticleTexPath);
        }

        public static void GenerateAllUiSprites()
        {
            // Glossy UI 9-slice containers & orbs
            GenerateSlicedGlossySprite($"{UiTexFolder}/UI_PillButton.png", 128, 36f, new Vector4(40, 40, 40, 40), isCircle: false, fill: Color.white, rimWidth: 0f);
            GenerateSlicedGlossySprite($"{UiTexFolder}/UI_CircleOrb.png", 128, 56f, Vector4.zero, isCircle: true, fill: Color.white, rimWidth: 0.08f);
            GenerateSlicedGlossySprite($"{UiTexFolder}/UI_TrayBarFrame.png", 128, 28f, new Vector4(36, 36, 36, 36), isCircle: false,
                fill: new Color(0.08f, 0.24f, 0.36f, 0.94f), rimWidth: 0.065f, rimColor: new Color(0.84f, 0.95f, 1f, 0.95f));
            GenerateSlicedGlossySprite($"{UiTexFolder}/UI_TraySlotFrame.png", 128, 22f, new Vector4(28, 28, 28, 28), isCircle: false,
                fill: new Color(0.05f, 0.16f, 0.25f, 0.88f), rimWidth: 0.04f, rimColor: new Color(0.32f, 0.56f, 0.72f, 0.55f));
            GenerateSlicedGlossySprite($"{UiTexFolder}/UI_ModalCardFrame.png", 128, 26f, new Vector4(32, 32, 32, 32), isCircle: false,
                fill: Color.white, rimWidth: 0.045f, rimColor: new Color(0.92f, 0.96f, 1f, 0.92f));
            GenerateRibbonBannerSprite($"{UiTexFolder}/UI_RibbonBanner.png");

            // Vector HUD / Economy Icons
            GenerateVectorIcon($"{UiIconsFolder}/UI_Icon_Undo.png", SampleUndoIcon);
            GenerateVectorIcon($"{UiIconsFolder}/UI_Icon_Restart.png", SampleRestartIcon);
            GenerateVectorIcon($"{UiIconsFolder}/UI_Icon_Hint.png", SampleHintWandIcon);
            GenerateVectorIcon($"{UiIconsFolder}/UI_Icon_Shuffle.png", SampleShuffleIcon);
            GenerateVectorIcon($"{UiIconsFolder}/UI_Icon_Hammer.png", SampleHammerIcon);
            GenerateVectorIcon($"{UiIconsFolder}/UI_Icon_Gear.png", SampleGearIcon);
            GenerateVectorIcon($"{UiIconsFolder}/UI_Icon_ShopCart.png", SampleCartIcon);
            GenerateVectorIcon($"{UiIconsFolder}/UI_Icon_Back.png", SampleBackArrowIcon);
            GenerateVectorIcon($"{UiIconsFolder}/UI_Icon_Lock.png", SampleLockIcon);
            GenerateVectorIcon($"{UiIconsFolder}/UI_Icon_Gift.png", SampleGiftIcon);
            GenerateVectorIcon($"{UiIconsFolder}/UI_Icon_Profile.png", SampleProfileIcon);

            GenerateFullColorGoldCoin($"{UiIconsFolder}/UI_Icon_Coin.png");
            GenerateFullColorStar($"{UiIconsFolder}/UI_Icon_StarGold.png", gold: true);
            GenerateFullColorStar($"{UiIconsFolder}/UI_Icon_StarDim.png", gold: false);
        }

        private static void GenerateSlicedGlossySprite(
            string path,
            int size,
            float radiusPx,
            Vector4 border,
            bool isCircle,
            Color fill,
            float rimWidth,
            Color? rimColor = null)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            Color resolvedRim = rimColor ?? new Color(0.95f, 0.98f, 1f, 0.95f);

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float dist = isCircle
                        ? Mathf.Sqrt(nx * nx + ny * ny) - 0.90f
                        : SdfRoundedBox(nx, ny, 0.90f, 0.90f, radiusPx / (size * 0.5f));

                    float pxAlpha = Mathf.Clamp01(0.5f - dist * (size * 0.5f));
                    if (pxAlpha <= 0.001f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    // Glossy gradient: slight bright dome on top, soft darker bottom bevel lip
                    float gloss = Mathf.SmoothStep(0.15f, 0.85f, ny) * 0.14f;
                    float bottomLip = ny < -0.72f ? Mathf.InverseLerp(-0.72f, -0.92f, ny) * 0.22f : 0f;
                    Color baseCol = new Color(
                        Mathf.Clamp01(fill.r + gloss - bottomLip),
                        Mathf.Clamp01(fill.g + gloss - bottomLip),
                        Mathf.Clamp01(fill.b + gloss - bottomLip),
                        fill.a);

                    if (rimWidth > 0f && dist > -rimWidth)
                    {
                        float rimT = Mathf.SmoothStep(-rimWidth, -rimWidth * 0.45f, dist);
                        baseCol = Color.Lerp(baseCol, resolvedRim, rimT);
                    }

                    baseCol.a *= pxAlpha;
                    pixels[y * size + x] = baseCol;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            SaveTexturePng(path, tex, isSprite: true, spriteBorder: border);
        }

        private static void GenerateRibbonBannerSprite(string path)
        {
            const int w = 256;
            const int h = 96;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w * 2f - 1f;
                    float arcLift = Mathf.Cos(Mathf.Clamp(nx, -1f, 1f) * 1.15f) * 0.08f;
                    float dist = SdfRoundedBox(nx, ny - arcLift, 0.92f, 0.72f, 0.22f);
                    float alpha = Mathf.Clamp01(0.5f - dist * (h * 0.45f));
                    if (alpha <= 0.001f)
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float rimT = Mathf.SmoothStep(-0.08f, -0.02f, dist);
                    Color center = Color.Lerp(new Color(0.86f, 0.86f, 0.90f, 1f), Color.white, Mathf.SmoothStep(-0.5f, 0.5f, ny));
                    Color col = Color.Lerp(center, new Color(1f, 0.95f, 0.80f, 1f), rimT * 0.4f);
                    col.a = alpha;
                    pixels[y * w + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            SaveTexturePng(path, tex, isSprite: true, spriteBorder: new Vector4(48, 20, 48, 20));
        }

        private static void GenerateVectorIcon(string path, Func<float, float, float> sampleSignedDist)
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float d = sampleSignedDist(nx, ny);
                    float fillAlpha = Mathf.Clamp01(0.5f - d * (size * 0.38f));
                    float outlineAlpha = Mathf.Clamp01(0.5f - (d - 0.06f) * (size * 0.38f));

                    if (outlineAlpha <= 0.001f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color outline = new Color(0.08f, 0.12f, 0.22f, 0.55f);
                    float shade = Mathf.Lerp(0.88f, 1f, Mathf.Clamp01((ny + 0.8f) * 0.65f));
                    Color body = new Color(shade, shade, 1f, 1f);
                    Color col = Color.Lerp(outline, body, fillAlpha);
                    col.a = Mathf.Max(fillAlpha, outlineAlpha * 0.55f);
                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            SaveTexturePng(path, tex, isSprite: true);
        }

        private static void GenerateFullColorGoldCoin(string path)
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float outerAlpha = Mathf.Clamp01(0.5f - (r - 0.84f) * (size * 0.42f));
                    if (outerAlpha <= 0.001f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color darkRim = new Color(0.76f, 0.42f, 0.04f, 1f);
                    Color goldBright = new Color(1.00f, 0.88f, 0.24f, 1f);
                    Color goldInner = new Color(0.99f, 0.74f, 0.10f, 1f);
                    Color innerRim = new Color(0.84f, 0.50f, 0.05f, 1f);
                    float shine = Mathf.Exp(-((nx + 0.26f) * (nx + 0.26f) + (ny - 0.28f) * (ny - 0.28f)) * 12f) * 0.35f;

                    Color col = r > 0.70f ? Color.Lerp(goldBright, darkRim, Mathf.InverseLerp(0.70f, 0.84f, r)) : goldInner;
                    if (r >= 0.55f && r <= 0.62f)
                    {
                        col = Color.Lerp(col, innerRim, 0.75f);
                    }

                    // Crisp embossed 5-point star emblem at coin center
                    float centerEmblem = SampleStarSdf(nx, ny, 0.34f, 0.16f);
                    if (centerEmblem < 0f && r < 0.54f)
                    {
                        col = Color.Lerp(col, new Color(1f, 0.95f, 0.48f, 1f), 0.85f);
                    }

                    col = Color.Lerp(col, Color.white, shine);
                    col.a = outerAlpha;
                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            SaveTexturePng(path, tex, isSprite: true);
        }

        private static void GenerateFullColorStar(string path, bool gold)
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float d = SampleStarSdf(nx, ny, 0.76f, 0.38f);
                    float alpha = Mathf.Clamp01(0.5f - d * (size * 0.38f));
                    if (alpha <= 0.001f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color fill = gold
                        ? Color.Lerp(new Color(0.95f, 0.60f, 0.06f, 1f), new Color(1.00f, 0.90f, 0.28f, 1f), Mathf.Clamp01((ny + 0.6f) * 0.8f))
                        : new Color(0.28f, 0.35f, 0.45f, 0.78f);
                    Color border = gold ? new Color(0.75f, 0.38f, 0.02f, 1f) : new Color(0.16f, 0.20f, 0.28f, 0.9f);
                    Color col = d > -0.07f ? border : fill;
                    col.a *= alpha;
                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            SaveTexturePng(path, tex, isSprite: true);
        }

        // --- Vector SDF Icon Samplers ---

        private static float SampleUndoIcon(float x, float y)
        {
            float topBar = SdfSegment(new Vector2(-0.34f, 0.22f), new Vector2(0.18f, 0.22f), new Vector2(x, y)) - 0.09f;
            float rightLoop = Mathf.Abs(Mathf.Sqrt((x - 0.18f) * (x - 0.18f) + y * y) - 0.22f) - 0.09f;
            float clipLoop = Mathf.Max(rightLoop, 0.18f - x);
            float bottomBar = SdfSegment(new Vector2(0.18f, -0.22f), new Vector2(-0.38f, -0.22f), new Vector2(x, y)) - 0.09f;
            float arrowHead = SdfTriangle(x, y, new Vector2(-0.62f, 0.22f), new Vector2(-0.20f, 0.50f), new Vector2(-0.20f, -0.06f));
            return Mathf.Min(Mathf.Min(topBar, clipLoop), Mathf.Min(bottomBar, arrowHead));
        }

        private static float SampleRestartIcon(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float ring = Mathf.Abs(r - 0.44f) - 0.095f;
            float angle = Mathf.Atan2(y, x);
            // Leave an open gap in the top-right quadrant for the clockwise arrowhead
            bool inGap = angle > 0.25f && angle < 1.15f;
            float arc = inGap ? 1f : ring;
            float tip = SdfTriangle(x, y, new Vector2(0.56f, 0.06f), new Vector2(0.22f, 0.34f), new Vector2(0.62f, 0.46f));
            return Mathf.Min(arc, tip);
        }

        private static float SampleHintWandIcon(float x, float y)
        {
            float c = 0.7071f;
            float rx = (x + 0.18f) * c + (y + 0.18f) * c;
            float ry = -(x + 0.18f) * c + (y + 0.18f) * c;
            float shaft = SdfRoundedBox(rx, ry, 0.48f, 0.075f, 0.04f);
            float star = SampleStarSdf(x - 0.24f, y - 0.24f, 0.34f, 0.16f);
            float glint1 = Mathf.Sqrt((x + 0.32f) * (x + 0.32f) + (y - 0.34f) * (y - 0.34f)) - 0.075f;
            float glint2 = Mathf.Sqrt((x - 0.40f) * (x - 0.40f) + (y + 0.26f) * (y + 0.26f)) - 0.065f;
            return Mathf.Min(Mathf.Min(shaft, star), Mathf.Min(glint1, glint2));
        }

        private static float SampleShuffleIcon(float x, float y)
        {
            float diag1 = SdfSegment(new Vector2(-0.52f, -0.28f), new Vector2(0.36f, 0.28f), new Vector2(x, y)) - 0.085f;
            float diag2 = SdfSegment(new Vector2(-0.52f, 0.28f), new Vector2(0.36f, -0.28f), new Vector2(x, y)) - 0.085f;
            float tip1 = SdfTriangle(x, y, new Vector2(0.58f, 0.28f), new Vector2(0.24f, 0.48f), new Vector2(0.24f, 0.08f));
            float tip2 = SdfTriangle(x, y, new Vector2(0.58f, -0.28f), new Vector2(0.24f, -0.08f), new Vector2(0.24f, -0.48f));
            return Mathf.Min(Mathf.Min(diag1, diag2), Mathf.Min(tip1, tip2));
        }

        private static float SampleHammerIcon(float x, float y)
        {
            float c = 0.7071f;
            float rx = x * c + y * c;
            float ry = -x * c + y * c;
            float handle = SdfRoundedBox(rx + 0.16f, ry, 0.46f, 0.09f, 0.04f);
            float head = SdfRoundedBox(rx - 0.24f, ry, 0.18f, 0.42f, 0.07f);
            return Mathf.Min(handle, head);
        }

        private static float SampleGearIcon(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float ang = Mathf.Atan2(y, x);
            float teeth = Mathf.Cos(ang * 8f) * 0.09f;
            float ring = Mathf.Max(r - (0.56f + teeth), 0.22f - r);
            return ring;
        }

        private static float SampleCartIcon(float x, float y)
        {
            float basket = SdfRoundedBox(x - 0.04f, y - 0.12f, 0.44f, 0.24f, 0.05f);
            float handle = SdfSegment(new Vector2(-0.56f, 0.46f), new Vector2(-0.36f, 0.32f), new Vector2(x, y)) - 0.055f;
            float wheel1 = Mathf.Sqrt((x + 0.22f) * (x + 0.22f) + (y + 0.34f) * (y + 0.34f)) - 0.11f;
            float wheel2 = Mathf.Sqrt((x - 0.28f) * (x - 0.28f) + (y + 0.34f) * (y + 0.34f)) - 0.11f;
            return Mathf.Min(Mathf.Min(basket, handle), Mathf.Min(wheel1, wheel2));
        }

        private static float SampleBackArrowIcon(float x, float y)
        {
            float shaft = SdfRoundedBox(x - 0.10f, y, 0.38f, 0.11f, 0.05f);
            float head = SdfTriangle(x, y, new Vector2(-0.56f, 0f), new Vector2(-0.04f, 0.38f), new Vector2(-0.04f, -0.38f));
            return Mathf.Min(shaft, head);
        }

        private static float SampleLockIcon(float x, float y)
        {
            float body = SdfRoundedBox(x, y + 0.20f, 0.44f, 0.34f, 0.09f);
            float ringDist = Mathf.Sqrt(x * x + (y - 0.18f) * (y - 0.18f));
            float shackle = Mathf.Max(Mathf.Abs(ringDist - 0.28f) - 0.08f, -y + 0.14f);
            return Mathf.Min(body, shackle);
        }

        private static float SampleGiftIcon(float x, float y)
        {
            float box = SdfRoundedBox(x, y + 0.14f, 0.46f, 0.34f, 0.06f);
            float lid = SdfRoundedBox(x, y - 0.22f, 0.52f, 0.12f, 0.05f);
            float bow1 = Mathf.Sqrt((x + 0.16f) * (x + 0.16f) + (y - 0.44f) * (y - 0.44f)) - 0.12f;
            float bow2 = Mathf.Sqrt((x - 0.16f) * (x - 0.16f) + (y - 0.44f) * (y - 0.44f)) - 0.12f;
            return Mathf.Min(Mathf.Min(box, lid), Mathf.Min(bow1, bow2));
        }

        private static float SampleProfileIcon(float x, float y)
        {
            float head = Mathf.Sqrt(x * x + (y - 0.28f) * (y - 0.28f)) - 0.24f;
            float shoulders = SdfRoundedBox(x, y + 0.34f, 0.48f, 0.24f, 0.20f);
            return Mathf.Min(head, shoulders);
        }

        // --- Geometry Primitives ---

        private static float SdfRoundedBox(float x, float y, float halfW, float halfH, float r)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(x) - (halfW - r));
            float dy = Mathf.Max(0f, Mathf.Abs(y) - (halfH - r));
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }

        private static float SdfSegment(Vector2 a, Vector2 b, Vector2 p)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude;
        }

        private static float SdfTriangle(float px, float py, Vector2 a, Vector2 b, Vector2 c)
        {
            var p = new Vector2(px, py);
            Vector2 e0 = b - a, e1 = c - b, e2 = a - c;
            Vector2 v0 = p - a, v1 = p - b, v2 = p - c;
            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            Vector2 d = Vector2.Min(Vector2.Min(
                new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
                new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));
            return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
        }

        private static float SampleStarSdf(float x, float y, float outerR, float innerR)
        {
            const int vertexCount = 10;
            Vector2 p = new Vector2(x, y);
            float minDistSq = float.MaxValue;
            bool inside = false;

            Vector2 PrevVertex(int i)
            {
                float a = Mathf.PI * 0.5f + i * (Mathf.PI * 2f / vertexCount);
                float rad = (i % 2 == 0) ? outerR : innerR;
                return new Vector2(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad);
            }

            Vector2 prev = PrevVertex(vertexCount - 1);
            for (int i = 0; i < vertexCount; i++)
            {
                Vector2 curr = PrevVertex(i);
                Vector2 e = curr - prev;
                Vector2 w = p - prev;
                float proj = Mathf.Clamp01(Vector2.Dot(w, e) / Mathf.Max(0.00001f, Vector2.Dot(e, e)));
                Vector2 b = w - e * proj;
                minDistSq = Mathf.Min(minDistSq, Vector2.Dot(b, b));

                if ((prev.y <= y && curr.y > y && e.x * w.y - e.y * w.x > 0f) ||
                    (prev.y > y && curr.y <= y && e.x * w.y - e.y * w.x < 0f))
                {
                    inside = !inside;
                }

                prev = curr;
            }

            return (inside ? -1f : 1f) * Mathf.Sqrt(minDistSq);
        }

        private static void SaveTexturePng(
            string assetPath,
            Texture2D tex,
            bool isSprite,
            Vector4? spriteBorder = null,
            bool wrapRepeat = false)
        {
            string fullPath = Path.GetFullPath(assetPath);
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = isSprite ? TextureImporterType.Sprite : TextureImporterType.Default;
                if (isSprite)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = 100f;
                    if (spriteBorder.HasValue)
                    {
                        importer.spriteBorder = spriteBorder.Value;
                    }
                }

                importer.wrapMode = wrapRepeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
        }
    }
}
