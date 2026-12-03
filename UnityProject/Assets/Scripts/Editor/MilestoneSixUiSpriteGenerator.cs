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

                    float microNoise = Mathf.PerlinNoise(fx * 10f + 1.3f, fy * 10f + 2.7f) * 0.025f;
                    Color porcelain = new Color(0.985f, 0.982f, 0.976f, 1f);
                    Color veinColor = new Color(0.86f, 0.89f, 0.94f, 1f);
                    Color c = Color.Lerp(porcelain, veinColor, Mathf.Clamp01(vein * 0.24f + microNoise));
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

            // Studio-grade 9-slice & flagship mobile UI skins
            GenerateCreamCardSprite($"{UiTexFolder}/UI_CreamCardFrame.png");
            GenerateSlicedGlossySprite($"{UiTexFolder}/UI_CreamInnerBox.png", 128, 24f, new Vector4(30, 30, 30, 30), isCircle: false,
                fill: new Color(0.95f, 0.91f, 0.84f, 1f), rimWidth: 0.025f, rimColor: new Color(0.86f, 0.80f, 0.70f, 1f));
            GenerateBlueWaveHeaderSprite($"{UiTexFolder}/UI_BlueWaveHeader.png");
            GenerateButton3DSprite($"{UiTexFolder}/UI_Button3D.png");
            GenerateRedCloseOrbSprite($"{UiTexFolder}/UI_RedCloseOrb.png");
            GenerateFrostOrbRingSprite($"{UiTexFolder}/UI_FrostOrbRing.png");
            GenerateFrostTrayFrameSprite($"{UiTexFolder}/UI_FrostTrayFrame.png");
            GenerateSlicedGlossySprite($"{UiTexFolder}/UI_FrostTraySlotFrame.png", 128, 22f, new Vector4(26, 26, 26, 26), isCircle: false,
                fill: new Color(0.03f, 0.14f, 0.24f, 0.72f), rimWidth: 0.04f, rimColor: new Color(0.30f, 0.58f, 0.76f, 0.55f));
            GeneratePurpleBundleCardSprite($"{UiTexFolder}/UI_PurpleBundleCard.png");
            GenerateShopAwningHeaderSprite($"{UiTexFolder}/UI_ShopAwningHeader.png");
            GenerateStarburstBadgeSprite($"{UiTexFolder}/UI_StarburstBadge.png");
            GenerateHardLevelBannerSprite($"{UiTexFolder}/UI_HardLevelBanner.png");
            GenerateSlicedGlossySprite($"{UiTexFolder}/UI_SwitchTrack.png", 128, 56f, new Vector4(56, 12, 56, 12), isCircle: false,
                fill: Color.white, rimWidth: 0.05f, rimColor: new Color(0.85f, 0.88f, 0.95f, 0.9f));

            // Additional crisp UI icons
            GenerateVectorIcon($"{UiIconsFolder}/UI_Icon_MapGlobe.png", SampleMapIcon);
            GenerateVectorIcon($"{UiIconsFolder}/UI_Icon_Speaker.png", SampleSpeakerIcon);
            GenerateVectorIcon($"{UiIconsFolder}/UI_Icon_MusicNote.png", SampleMusicNoteIcon);
            GenerateVectorIcon($"{UiIconsFolder}/UI_Icon_Vibrate.png", SampleVibrateIcon);
            GenerateVectorIcon($"{UiIconsFolder}/UI_Icon_Bell.png", SampleBellIcon);
            GenerateVectorIcon($"{UiIconsFolder}/UI_Icon_PlayTriangle.png", SamplePlayTriangleIcon);
            GenerateSpinnerWheelDiscSprite($"{UiTexFolder}/UI_SpinnerWheelDisc.png");
            GenerateSpinnerPointerSprite($"{UiTexFolder}/UI_SpinnerPointer.png");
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

        private static float SampleMapIcon(float x, float y)
        {
            // Clean 3-panel folded travel map silhouette with notched folds (matching home.jpg)
            float leftFold = SdfRoundedBox(x + 0.34f, y - 0.04f, 0.16f, 0.42f, 0.04f);
            float midFold = SdfRoundedBox(x, y + 0.04f, 0.16f, 0.42f, 0.04f);
            float rightFold = SdfRoundedBox(x - 0.34f, y - 0.04f, 0.16f, 0.42f, 0.04f);
            float panels = Mathf.Min(leftFold, Mathf.Min(midFold, rightFold));
            float pinHole = Mathf.Sqrt(x * x + (y - 0.04f) * (y - 0.04f)) - 0.11f;
            return Mathf.Max(panels, -pinHole);
        }

        private static float SampleSpeakerIcon(float x, float y)
        {
            float box = SdfRoundedBox(x + 0.30f, y, 0.16f, 0.20f, 0.04f);
            float cone = SdfTriangle(x, y, new Vector2(-0.30f, 0f), new Vector2(0.08f, 0.42f), new Vector2(0.08f, -0.42f));
            float wave1 = Mathf.Abs(Mathf.Sqrt((x - 0.10f) * (x - 0.10f) + y * y) - 0.24f) - 0.05f;
            float wave2 = Mathf.Abs(Mathf.Sqrt((x - 0.10f) * (x - 0.10f) + y * y) - 0.44f) - 0.05f;
            float waves = Mathf.Max(Mathf.Min(wave1, wave2), 0.14f - x);
            waves = Mathf.Max(waves, Mathf.Abs(y) - 0.42f);
            return Mathf.Min(Mathf.Min(box, cone), waves);
        }

        private static float SampleMusicNoteIcon(float x, float y)
        {
            float head1 = Mathf.Sqrt((x + 0.26f) * (x + 0.26f) + (y + 0.28f) * (y + 0.28f)) - 0.16f;
            float head2 = Mathf.Sqrt((x - 0.22f) * (x - 0.22f) + (y + 0.20f) * (y + 0.20f)) - 0.16f;
            float stem1 = SdfRoundedBox(x + 0.14f, y - 0.04f, 0.055f, 0.36f, 0.02f);
            float stem2 = SdfRoundedBox(x - 0.34f, y - 0.02f, 0.055f, 0.34f, 0.02f);
            float bar = SdfSegment(new Vector2(-0.14f, 0.32f), new Vector2(0.34f, 0.42f), new Vector2(x, y)) - 0.075f;
            return Mathf.Min(Mathf.Min(head1, head2), Mathf.Min(Mathf.Min(stem1, stem2), bar));
        }

        private static float SampleVibrateIcon(float x, float y)
        {
            float phone = SdfRoundedBox(x, y, 0.22f, 0.40f, 0.06f);
            float l1 = SdfSegment(new Vector2(-0.36f, -0.22f), new Vector2(-0.44f, 0f), new Vector2(x, y)) - 0.045f;
            float l2 = SdfSegment(new Vector2(-0.44f, 0f), new Vector2(-0.36f, 0.22f), new Vector2(x, y)) - 0.045f;
            float r1 = SdfSegment(new Vector2(0.36f, -0.22f), new Vector2(0.44f, 0f), new Vector2(x, y)) - 0.045f;
            float r2 = SdfSegment(new Vector2(0.44f, 0f), new Vector2(0.36f, 0.22f), new Vector2(x, y)) - 0.045f;
            return Mathf.Min(phone, Mathf.Min(Mathf.Min(l1, l2), Mathf.Min(r1, r2)));
        }

        private static float SampleBellIcon(float x, float y)
        {
            float dome = Mathf.Sqrt(x * x + (y - 0.08f) * (y - 0.08f)) - 0.34f;
            dome = Mathf.Max(dome, -y - 0.08f);
            float body = SdfRoundedBox(x, y + 0.02f, 0.36f, 0.24f, 0.06f);
            float brim = SdfRoundedBox(x, y + 0.24f, 0.48f, 0.08f, 0.06f);
            float clapper = Mathf.Sqrt(x * x + (y + 0.40f) * (y + 0.40f)) - 0.12f;
            return Mathf.Min(Mathf.Min(dome, body), Mathf.Min(brim, clapper));
        }

        private static float SamplePlayTriangleIcon(float x, float y)
        {
            return SdfTriangle(x, y, new Vector2(-0.32f, 0.44f), new Vector2(0.48f, 0f), new Vector2(-0.32f, -0.44f));
        }

        // --- Studio-Grade UI Skin Builders ---

        private static void GenerateCreamCardSprite(string path)
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float d = SdfRoundedBox(nx, ny, 0.92f, 0.92f, 0.18f);
                    float alpha = Mathf.Clamp01(0.5f - d * (size * 0.45f));
                    if (alpha <= 0.001f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color creamTop = new Color(1.00f, 0.985f, 0.950f, 1f);
                    Color creamBot = new Color(0.96f, 0.92f, 0.85f, 1f);
                    Color col = Color.Lerp(creamBot, creamTop, Mathf.Clamp01((ny + 0.85f) * 0.65f));
                    // Subtle warm border & lower drop lip
                    if (d > -0.045f)
                    {
                        col = Color.Lerp(col, new Color(0.84f, 0.77f, 0.66f, 1f), Mathf.SmoothStep(-0.045f, -0.01f, d));
                    }
                    else if (ny < -0.78f)
                    {
                        col = Color.Lerp(col, new Color(0.90f, 0.84f, 0.74f, 1f), 0.55f);
                    }

                    col.a = alpha;
                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            SaveTexturePng(path, tex, isSprite: true, spriteBorder: new Vector4(48, 48, 48, 48));
        }

        private static void GenerateBlueWaveHeaderSprite(string path)
        {
            const int w = 256, h = 112;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w * 2f - 1f;
                    float dome = Mathf.Cos(Mathf.Clamp(nx, -1f, 1f) * 1.15f) * 0.14f;
                    float d = SdfRoundedBox(nx, ny - dome * 0.4f, 0.94f, 0.80f, 0.34f);
                    float alpha = Mathf.Clamp01(0.5f - d * (h * 0.46f));
                    if (alpha <= 0.001f)
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color skyTop = new Color(0.45f, 0.78f, 1.00f, 1f);
                    Color skyBot = new Color(0.18f, 0.56f, 0.92f, 1f);
                    Color col = Color.Lerp(skyBot, skyTop, Mathf.Clamp01((ny + 0.7f) * 0.75f));
                    if (ny > 0.25f && d < -0.05f)
                    {
                        col = Color.Lerp(col, Color.white, 0.22f);
                    }

                    if (d > -0.06f)
                    {
                        Color rim = ny < 0f ? new Color(0.12f, 0.40f, 0.72f, 1f) : new Color(0.76f, 0.92f, 1f, 1f);
                        col = Color.Lerp(col, rim, 0.65f);
                    }

                    col.a = alpha;
                    pixels[y * w + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            SaveTexturePng(path, tex, isSprite: true, spriteBorder: new Vector4(48, 22, 48, 24));
        }

        private static void GenerateButton3DSprite(string path)
        {
            const int w = 256, h = 112;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w * 2f - 1f;
                    float d = SdfRoundedBox(nx, ny, 0.94f, 0.84f, 0.42f);
                    float alpha = Mathf.Clamp01(0.5f - d * (h * 0.48f));
                    if (alpha <= 0.001f)
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    // Crisp white outer bevel outline, 3D shaded darker bottom extrude lip, bright top sheen
                    Color col = Color.white;
                    if (d > -0.055f)
                    {
                        col = new Color(0.98f, 0.98f, 1f, 1f);
                    }
                    else
                    {
                        float shade = ny < -0.45f
                            ? Mathf.Lerp(0.72f, 0.96f, Mathf.InverseLerp(-0.84f, -0.45f, ny))
                            : (ny > 0.35f ? 1.0f : Mathf.Lerp(0.95f, 1.0f, (ny + 0.45f) * 1.2f));
                        col = new Color(shade, shade, shade, 1f);
                    }

                    col.a = alpha;
                    pixels[y * w + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            SaveTexturePng(path, tex, isSprite: true, spriteBorder: new Vector4(44, 26, 44, 26));
        }

        private static void GenerateRedCloseOrbSprite(string path)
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
                    float outerAlpha = Mathf.Clamp01(0.5f - (r - 0.88f) * (size * 0.44f));
                    if (outerAlpha <= 0.001f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color col = Color.Lerp(new Color(0.78f, 0.12f, 0.18f, 1f), new Color(0.98f, 0.34f, 0.36f, 1f), Mathf.Clamp01((ny + 0.7f) * 0.8f));
                    if (r > 0.74f) col = Color.white;
                    float x1 = SdfSegment(new Vector2(-0.32f, -0.32f), new Vector2(0.32f, 0.32f), new Vector2(nx, ny)) - 0.105f;
                    float x2 = SdfSegment(new Vector2(-0.32f, 0.32f), new Vector2(0.32f, -0.32f), new Vector2(nx, ny)) - 0.105f;
                    float xMask = Mathf.Clamp01(0.5f - Mathf.Min(x1, x2) * (size * 0.42f));
                    col = Color.Lerp(col, Color.white, xMask);
                    col.a = outerAlpha;
                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            SaveTexturePng(path, tex, isSprite: true);
        }

        private static void GenerateFrostOrbRingSprite(string path)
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
                    float outerAlpha = Mathf.Clamp01(0.5f - (r - 0.90f) * (size * 0.44f));
                    if (outerAlpha <= 0.001f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color frost = new Color(0.08f, 0.24f, 0.42f, 0.74f);
                    Color gloss = new Color(0.96f, 0.98f, 1.00f, 0.96f);
                    float rimT = r > 0.79f ? Mathf.SmoothStep(0.79f, 0.85f, r) : 0f;
                    Color col = Color.Lerp(frost, gloss, rimT);
                    if (ny > 0.35f && r < 0.78f)
                    {
                        col = Color.Lerp(col, new Color(0.85f, 0.95f, 1f, 0.85f), 0.16f);
                    }
                    col.a *= outerAlpha;
                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            SaveTexturePng(path, tex, isSprite: true);
        }

        private static void GenerateFrostTrayFrameSprite(string path)
        {
            const int w = 256, h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w * 2f - 1f;
                    float d = SdfRoundedBox(nx, ny, 0.95f, 0.88f, 0.26f);
                    float alpha = Mathf.Clamp01(0.5f - d * (h * 0.46f));
                    if (alpha <= 0.001f)
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color innerGlass = new Color(0.05f, 0.20f, 0.34f, 0.82f);
                    Color steelRim = new Color(0.56f, 0.78f, 0.88f, 0.96f);
                    Color brightRim = new Color(0.95f, 0.99f, 1.00f, 0.98f);
                    Color col = d > -0.045f ? brightRim : (d > -0.09f ? steelRim : innerGlass);
                    col.a *= alpha;
                    pixels[y * w + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            SaveTexturePng(path, tex, isSprite: true, spriteBorder: new Vector4(36, 36, 36, 36));
        }

        private static void GeneratePurpleBundleCardSprite(string path)
        {
            const int w = 256, h = 192;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w * 2f - 1f;
                    float d = SdfRoundedBox(nx, ny, 0.94f, 0.92f, 0.16f);
                    float alpha = Mathf.Clamp01(0.5f - d * (h * 0.46f));
                    if (alpha <= 0.001f)
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float grad = Mathf.Clamp01((nx * 0.45f + ny * 0.55f + 0.85f) * 0.58f);
                    Color col = Color.Lerp(new Color(0.49f, 0.18f, 0.86f, 1f), new Color(0.84f, 0.34f, 0.96f, 1f), grad);
                    // Signature diagonal cream title strip across lower-left half
                    if (ny < -0.34f && nx < 0.25f - (ny + 0.34f) * 0.65f)
                    {
                        col = new Color(0.99f, 0.96f, 0.90f, 1f);
                    }

                    if (d > -0.045f) col = Color.white;
                    col.a = alpha;
                    pixels[y * w + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            SaveTexturePng(path, tex, isSprite: true, spriteBorder: new Vector4(44, 44, 44, 44));
        }

        private static void GenerateShopAwningHeaderSprite(string path)
        {
            const int w = 512, h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];

            const int scallops = 10;
            for (int y = 0; y < h; y++)
            {
                float fy = y / (float)h;
                for (int x = 0; x < w; x++)
                {
                    float fx = x / (float)w;
                    float cellX = (fx * scallops) % 1f - 0.5f;
                    float scallopR = Mathf.Sqrt(cellX * cellX + ((fy - 0.22f) * 3.8f) * ((fy - 0.22f) * 3.8f));
                    bool inBody = fy >= 0.22f || scallopR <= 0.52f;
                    if (!inBody)
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    bool alt = ((int)(fx * scallops)) % 2 == 0;
                    Color baseBlue = new Color(0.20f, 0.62f, 0.96f, 1f);
                    Color lightScallop = alt ? new Color(0.62f, 0.88f, 1f, 1f) : new Color(0.28f, 0.70f, 0.98f, 1f);
                    Color col = fy < 0.24f ? lightScallop : Color.Lerp(baseBlue, new Color(0.32f, 0.74f, 1.0f, 1f), fy);
                    pixels[y * w + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            SaveTexturePng(path, tex, isSprite: true, spriteBorder: new Vector4(24, 34, 24, 16));
        }

        private static void GenerateStarburstBadgeSprite(string path)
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
                    float ang = Mathf.Atan2(ny, nx);
                    float spikes = 0.76f + 0.14f * Mathf.Cos(ang * 12f);
                    float alpha = Mathf.Clamp01(0.5f - (r - spikes) * (size * 0.40f));
                    if (alpha <= 0.001f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color col = Color.Lerp(new Color(0.92f, 0.16f, 0.18f, 1f), new Color(1.00f, 0.44f, 0.18f, 1f), Mathf.Clamp01((ny + 0.7f) * 0.8f));
                    if (r > spikes - 0.07f) col = new Color(1.00f, 0.86f, 0.34f, 1f);
                    col.a = alpha;
                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            SaveTexturePng(path, tex, isSprite: true);
        }

        private static void GenerateHardLevelBannerSprite(string path)
        {
            const int w = 512, h = 160;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w * 2f - 1f;
                    float belly = -0.14f * Mathf.Cos(Mathf.Clamp(nx, -1f, 1f) * 1.4f);
                    float d = SdfRoundedBox(nx, ny - belly * (ny < 0f ? 1f : 0f), 0.90f, 0.72f, 0.20f);
                    float alpha = Mathf.Clamp01(0.5f - d * (h * 0.42f));
                    if (alpha <= 0.001f)
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float radial = Mathf.Abs(Mathf.Sin(Mathf.Atan2(ny + 0.2f, nx) * 8f)) * 0.12f;
                    Color greenTop = new Color(0.24f, 0.80f, 0.38f, 1f);
                    Color greenBot = new Color(0.14f, 0.62f, 0.30f, 1f);
                    Color col = Color.Lerp(greenBot, greenTop, Mathf.Clamp01((ny + 0.8f) * 0.7f)) + new Color(radial * 0.2f, radial * 0.4f, radial * 0.2f, 0f);
                    if (d > -0.04f) col = new Color(0.90f, 0.98f, 0.86f, 1f);
                    col.a = alpha;
                    pixels[y * w + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            SaveTexturePng(path, tex, isSprite: true, spriteBorder: new Vector4(64, 24, 64, 24));
        }

        private static void GenerateSpinnerWheelDiscSprite(string path)
        {
            const int size = 512;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];

            Color[] sliceColors =
            {
                new Color(0.20f, 0.64f, 0.96f, 1f), // Sky Blue
                new Color(0.98f, 0.72f, 0.14f, 1f), // Golden Amber
                new Color(0.24f, 0.80f, 0.42f, 1f), // Mint Emerald
                new Color(0.64f, 0.42f, 0.96f, 1f), // Violet
                new Color(0.98f, 0.44f, 0.20f, 1f), // Tangerine
                new Color(0.16f, 0.76f, 0.82f, 1f), // Cyan Teal
                new Color(0.94f, 0.34f, 0.56f, 1f), // Berry Rose
                new Color(0.32f, 0.78f, 0.24f, 1f)  // Fresh Lime
            };

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float edgeAlpha = Mathf.Clamp01((0.975f - r) * (size * 0.35f));
                    if (edgeAlpha <= 0.001f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    // Angle measured clockwise from top (+Y) in degrees [0, 360)
                    float deg = Mathf.Atan2(nx, ny) * Mathf.Rad2Deg;
                    if (deg < 0f) deg += 360f;

                    Color col;
                    if (r > 0.84f)
                    {
                        // Outer golden metallic rim + glowing jewel bulbs every 45 deg
                        float rimT = (r - 0.84f) / 0.135f;
                        col = Color.Lerp(new Color(0.94f, 0.62f, 0.08f, 1f), new Color(1f, 0.88f, 0.36f, 1f), Mathf.Sin(rimT * Mathf.PI));
                        if (r > 0.94f) col = new Color(0.76f, 0.44f, 0.04f, 1f);

                        // 8 bright bulbs aligned with spoke dividers
                        float sectorAngle = ((deg + 22.5f) % 45f) - 22.5f;
                        float radialOff = r - 0.905f;
                        float angWorld = sectorAngle * Mathf.Deg2Rad * 0.905f;
                        float bulbDist = Mathf.Sqrt(radialOff * radialOff + angWorld * angWorld);
                        if (bulbDist < 0.036f)
                        {
                            float glow = Mathf.Clamp01(1f - bulbDist / 0.036f);
                            col = Color.Lerp(new Color(1f, 0.92f, 0.45f, 1f), Color.white, glow);
                        }
                    }
                    else if (r < 0.16f)
                    {
                        // Raised central jewel cap
                        float capT = r / 0.16f;
                        col = Color.Lerp(new Color(1f, 0.92f, 0.48f, 1f), new Color(0.92f, 0.56f, 0.06f, 1f), capT);
                        if (r > 0.135f) col = Color.white;
                    }
                    else
                    {
                        // 8 wedge slices centered at 0, 45, 90, 135, 180, 225, 270, 315 deg
                        int sliceIdx = Mathf.FloorToInt(((deg + 22.5f) % 360f) / 45f) % 8;
                        Color baseSlice = sliceColors[sliceIdx];
                        float radialShade = 0.88f + 0.20f * ((r - 0.16f) / 0.68f);
                        col = baseSlice * radialShade;
                        col.a = 1f;

                        // Crisp white spoke border between adjacent wedges (at 22.5 + k*45 deg)
                        float spokeMod = Mathf.Abs(((deg + 22.5f) % 45f) - 22.5f);
                        float distFromBoundaryDeg = 22.5f - spokeMod;
                        float arcDist = distFromBoundaryDeg * Mathf.Deg2Rad * r;
                        if (arcDist < 0.015f)
                        {
                            col = Color.Lerp(Color.white, col, Mathf.Clamp01((arcDist - 0.008f) / 0.007f));
                        }
                    }

                    col.a = edgeAlpha;
                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            SaveTexturePng(path, tex, isSprite: true);
        }

        private static void GenerateSpinnerPointerSprite(string path)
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
                    // Downward pointing pin: top circle + sharp bottom triangle
                    float tri = SdfTriangle(nx, ny, new Vector2(-0.52f, 0.42f), new Vector2(0.52f, 0.42f), new Vector2(0f, -0.82f));
                    float cap = Mathf.Sqrt(nx * nx + (ny - 0.42f) * (ny - 0.42f)) - 0.52f;
                    float d = Mathf.Min(tri, cap);
                    float alpha = Mathf.Clamp01(0.5f - d * (size * 0.40f));
                    if (alpha <= 0.001f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color col = Color.Lerp(new Color(0.92f, 0.16f, 0.22f, 1f), new Color(1f, 0.36f, 0.24f, 1f), Mathf.Clamp01((ny + 0.8f) * 0.6f));
                    if (d > -0.09f) col = Color.white;
                    float jewel = Mathf.Sqrt(nx * nx + (ny - 0.42f) * (ny - 0.42f));
                    if (jewel < 0.20f) col = new Color(1f, 0.84f, 0.18f, 1f);
                    col.a = alpha;
                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            SaveTexturePng(path, tex, isSprite: true);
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
