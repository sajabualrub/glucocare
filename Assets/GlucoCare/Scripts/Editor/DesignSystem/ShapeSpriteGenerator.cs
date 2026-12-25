using System;
using System.Collections.Generic;
using System.IO;
using GlucoCare.UI.DesignSystem;
using UnityEditor;
using UnityEngine;

namespace GlucoCare.Editor.DesignSystem
{
    /// <summary>
    /// Renders the shape sprites and line icons from signed distance functions, so every
    /// pixel is reproducible from code. Output is white + alpha, tinted at runtime by tokens.
    /// </summary>
    static class ShapeSpriteGenerator
    {
        const float Px = DesignTokens.PxPerDp;

        public const int ShadowRadiusPx = 48;
        public const int ShadowBlurPx = 30;
        /// <summary>Distance from the shadow sprite's edge to the casting surface's edge.</summary>
        public const int ShadowInsetPx = ShadowBlurPx + 2;

        public static ShapeLibrary BuildLibrary(ShapeLibrary library)
        {
            DesignSystemPaths.Ensure(DesignSystemPaths.Sprites);
            DesignSystemPaths.Ensure(DesignSystemPaths.Icons);

            int sm = Mathf.RoundToInt(DesignTokens.Radius.SM * Px);
            int md = Mathf.RoundToInt(DesignTokens.Radius.MD * Px);
            int lg = Mathf.RoundToInt(DesignTokens.Radius.LG * Px);
            int xl = Mathf.RoundToInt(DesignTokens.Radius.XL * Px);
            const int pill = 96; // supports pills up to 192 px (64 dp) tall without flat sides
            int hairline = Mathf.RoundToInt(DesignTokens.Size.StrokeHairline * Px);
            int focus = Mathf.RoundToInt(DesignTokens.Size.StrokeFocus * Px);

            library.fillSm = RoundedRect("Fill_R8", sm, 0);
            library.fillMd = RoundedRect("Fill_R12", md, 0);
            library.fillLg = RoundedRect("Fill_R16", lg, 0);
            library.fillXl = RoundedRect("Fill_R24", xl, 0);
            library.fillPill = RoundedRect("Fill_Pill", pill, 0);
            library.circle = Circle("Circle", 64);

            library.strokeMd = RoundedRect("Stroke_R12_1dp", md, hairline);
            library.strokeMdFocus = RoundedRect("Stroke_R12_2dp", md, focus);
            library.strokeLg = RoundedRect("Stroke_R16_1dp", lg, hairline);
            library.strokeXl = RoundedRect("Stroke_R24_1dp", xl, hairline);
            library.strokePill = RoundedRect("Stroke_Pill_1dp", pill, hairline);

            library.shadow = Shadow("Shadow_Soft", ShadowRadiusPx, ShadowBlurPx);

            library.EditorSetIcons(BuildIcons());
            EditorUtility.SetDirty(library);
            return library;
        }

        // ---------- Shapes ----------

        static Sprite RoundedRect(string name, int radius, int stroke)
        {
            int n = radius * 2 + 4;
            float half = n * 0.5f;
            float extent = half - 1f;
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                var p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                float d = SdRoundBox(p, extent, extent, radius);
                if (stroke > 0) d = Mathf.Max(d, -(d + stroke));
                pixels[y * n + x] = White(Mathf.Clamp01(0.5f - d));
            }
            int border = radius + 2;
            return Save(DesignSystemPaths.Sprites, name, n, n, pixels, new Vector4(border, border, border, border));
        }

        static Sprite Circle(string name, int size)
        {
            float half = size * 0.5f;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = new Vector2(x + 0.5f - half, y + 0.5f - half).magnitude - (half - 1f);
                pixels[y * size + x] = White(Mathf.Clamp01(0.5f - d));
            }
            return Save(DesignSystemPaths.Sprites, name, size, size, pixels, Vector4.zero);
        }

        static Sprite Shadow(string name, int radius, int blur)
        {
            int n = 2 * (radius + blur) + 4;
            float half = n * 0.5f;
            float extent = half - 2f - blur;
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                var p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                float d = SdRoundBox(p, extent, extent, radius);
                float t = Mathf.Clamp01(1f - d / blur);
                pixels[y * n + x] = White(d <= 0f ? 1f : t * t * t);
            }
            int border = radius + blur + 2;
            return Save(DesignSystemPaths.Sprites, name, n, n, pixels, new Vector4(border, border, border, border));
        }

        static float SdRoundBox(Vector2 p, float bx, float by, float r)
        {
            float qx = Mathf.Abs(p.x) - bx + r;
            float qy = Mathf.Abs(p.y) - by + r;
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
            return outside + inside - r;
        }

        // ---------- Icons (24-unit grid, y down, 2-unit stroke) ----------

        const int IconSize = 72;
        const float Stroke = 2f;

        static List<IconEntry> BuildIcons()
        {
            var v = (Func<float, float, Vector2>)((x, y) => new Vector2(x, y));
            var defs = new List<(IconId id, Func<Vector2, float>[] parts)>
            {
                (IconId.ArrowDown, new[] { Seg(v(12, 4.5f), v(12, 19)), Seg(v(6, 13), v(12, 19)), Seg(v(18, 13), v(12, 19)) }),
                (IconId.ArrowUp, new[] { Seg(v(12, 19.5f), v(12, 5)), Seg(v(6, 11), v(12, 5)), Seg(v(18, 11), v(12, 5)) }),
                (IconId.Check, new[] { Seg(v(5, 12.5f), v(10, 17.5f)), Seg(v(10, 17.5f), v(19, 7)) }),
                (IconId.Alert, new[]
                {
                    Seg(v(12, 3.5f), v(21.5f, 20)), Seg(v(21.5f, 20), v(2.5f, 20)), Seg(v(2.5f, 20), v(12, 3.5f)),
                    Seg(v(12, 9.5f), v(12, 13.5f)), Disc(v(12, 16.8f), 1.25f)
                }),
                (IconId.ChevronForward, new[] { Seg(v(9, 5.5f), v(15.5f, 12)), Seg(v(15.5f, 12), v(9, 18.5f)) }),
                (IconId.Close, new[] { Seg(v(6, 6), v(18, 18)), Seg(v(18, 6), v(6, 18)) }),
                (IconId.Home, new[]
                {
                    Seg(v(3, 11), v(12, 3.5f)), Seg(v(12, 3.5f), v(21, 11)),
                    Seg(v(5.5f, 9.5f), v(5.5f, 20)), Seg(v(5.5f, 20), v(18.5f, 20)), Seg(v(18.5f, 20), v(18.5f, 9.5f)),
                    Seg(v(10, 20), v(10, 14.5f)), Seg(v(10, 14.5f), v(14, 14.5f)), Seg(v(14, 14.5f), v(14, 20))
                }),
                (IconId.List, new[]
                {
                    Seg(v(9, 6.5f), v(20, 6.5f)), Seg(v(9, 12), v(20, 12)), Seg(v(9, 17.5f), v(20, 17.5f)),
                    Disc(v(4.5f, 6.5f), 1.4f), Disc(v(4.5f, 12), 1.4f), Disc(v(4.5f, 17.5f), 1.4f)
                }),
                (IconId.Chart, new[]
                {
                    Seg(v(3.5f, 15.5f), v(9, 10)), Seg(v(9, 10), v(13, 14)), Seg(v(13, 14), v(20.5f, 6.5f)),
                    Seg(v(3, 20.5f), v(21, 20.5f))
                }),
                (IconId.Person, new[] { Ring(v(12, 8), 3.8f), UpperArc(v(12, 21), 7.5f, 20.2f) }),
                (IconId.Plus, new[] { Seg(v(12, 5), v(12, 19)), Seg(v(5, 12), v(19, 12)) }),
                (IconId.Clock, new[] { Ring(v(12, 12), 8.8f), Seg(v(12, 12), v(12, 7.5f)), Seg(v(12, 12), v(15.2f, 14)) }),
                // Drop: apex joined by tangent lines to the lower arc of a circle (30° tangent geometry).
                (IconId.Droplet, new[] { Seg(v(12, 3), v(7.24f, 11.75f)), Seg(v(12, 3), v(16.76f, 11.75f)), LowerArc(v(12, 14.5f), 5.5f, 11.75f) }),
                (IconId.Pill, new[] { CapsuleRing(v(8, 16), v(16, 8), 4.2f), Seg(v(10, 10), v(14, 14)) }),
                (IconId.Bowl, new[] { Seg(v(3, 11), v(21, 11)), LowerArc(v(12, 11), 8f, 11f), Seg(v(9, 20.5f), v(15, 20.5f)), Seg(v(9, 7.5f), v(10.5f, 4.5f)), Seg(v(13.5f, 7.5f), v(15, 4.5f)) }),
                (IconId.Activity, new[]
                {
                    Seg(v(2.5f, 12.5f), v(7, 12.5f)), Seg(v(7, 12.5f), v(9.5f, 6)), Seg(v(9.5f, 6), v(13.5f, 18.5f)),
                    Seg(v(13.5f, 18.5f), v(16, 12.5f)), Seg(v(16, 12.5f), v(21.5f, 12.5f))
                }),
                (IconId.Calendar, new[]
                {
                    Seg(v(4, 6), v(20, 6)), Seg(v(20, 6), v(20, 20)), Seg(v(20, 20), v(4, 20)), Seg(v(4, 20), v(4, 6)),
                    Seg(v(4, 10.5f), v(20, 10.5f)), Seg(v(8.5f, 3.5f), v(8.5f, 7.5f)), Seg(v(15.5f, 3.5f), v(15.5f, 7.5f)),
                    Disc(v(9, 15), 1.3f), Disc(v(15, 15), 1.3f)
                }),
                (IconId.Bell, new[] { UpperArc(v(12, 10.5f), 5.8f, 10.5f), Seg(v(6.2f, 10.5f), v(6.2f, 16)), Seg(v(17.8f, 10.5f), v(17.8f, 16)), Seg(v(4, 16.5f), v(20, 16.5f)), Disc(v(12, 19.8f), 1.5f) }),
                // Food categories: wheat ear, apple, glass of milk, egg, carrot, mug, wrapped sweet, plate.
                (IconId.Grains, new[]
                {
                    Seg(v(12, 21), v(12, 8)), CapsuleRing(v(12, 4.2f), v(12, 6.2f), 1.5f),
                    CapsuleRing(v(9.2f, 8.6f), v(10.8f, 10.4f), 1.4f), CapsuleRing(v(14.8f, 8.6f), v(13.2f, 10.4f), 1.4f),
                    CapsuleRing(v(9.2f, 13.1f), v(10.8f, 14.9f), 1.4f), CapsuleRing(v(14.8f, 13.1f), v(13.2f, 14.9f), 1.4f)
                }),
                (IconId.Fruit, new[] { Ring(v(12, 14), 6.5f), Seg(v(12, 7.5f), v(13, 3.8f)), CapsuleRing(v(14.6f, 5.2f), v(17.4f, 4.6f), 1.2f) }),
                (IconId.Dairy, new[] { Seg(v(6.5f, 3.5f), v(17.5f, 3.5f)), Seg(v(6.5f, 3.5f), v(8, 20.5f)), Seg(v(17.5f, 3.5f), v(16, 20.5f)), Seg(v(8, 20.5f), v(16, 20.5f)), Seg(v(7.2f, 10), v(16.8f, 10)) }),
                (IconId.Protein, new[] { EllipseRing(v(12, 13), 6.2f, 8.2f) }),
                (IconId.Vegetables, new[]
                {
                    Seg(v(8, 9), v(16, 9)), Seg(v(8, 9), v(12, 21)), Seg(v(16, 9), v(12, 21)),
                    Seg(v(12, 9), v(12, 3.5f)), Seg(v(11, 9), v(8, 4.5f)), Seg(v(13, 9), v(16, 4.5f))
                }),
                (IconId.Drink, new[]
                {
                    Seg(v(4.5f, 8), v(16, 8)), Seg(v(4.5f, 8), v(5.5f, 19.5f)), Seg(v(16, 8), v(15, 19.5f)), Seg(v(5.5f, 19.5f), v(15, 19.5f)),
                    RightArc(v(16.4f, 12.6f), 2.9f, 16.4f), Seg(v(8.5f, 3), v(8.5f, 5)), Seg(v(12, 3), v(12, 5))
                }),
                (IconId.Sweets, new[]
                {
                    Ring(v(12, 12), 4.2f), Seg(v(7.8f, 12), v(3.5f, 8.5f)), Seg(v(3.5f, 8.5f), v(3.5f, 15.5f)), Seg(v(3.5f, 15.5f), v(7.8f, 12)),
                    Seg(v(16.2f, 12), v(20.5f, 8.5f)), Seg(v(20.5f, 8.5f), v(20.5f, 15.5f)), Seg(v(20.5f, 15.5f), v(16.2f, 12))
                }),
                (IconId.Dish, new[] { Ring(v(13.5f, 12.5f), 7f), Ring(v(13.5f, 12.5f), 3.8f), Seg(v(3.5f, 4), v(3.5f, 20.5f)) }),
                (IconId.Star, Star(v(12, 12.6f), 9.2f, 3.9f, v)),
                (IconId.Search, new[] { Ring(v(10.5f, 10.5f), 6.2f), Seg(v(15.2f, 15.2f), v(20.5f, 20.5f)) }),
            };

            var result = new List<IconEntry>();
            foreach (var (id, parts) in defs)
                result.Add(new IconEntry { id = id, sprite = RenderIcon("Icon_" + id, parts) });
            return result;
        }

        static Sprite RenderIcon(string name, Func<Vector2, float>[] parts)
        {
            float scale = IconSize / 24f;
            var pixels = new Color32[IconSize * IconSize];
            for (int y = 0; y < IconSize; y++)
            for (int x = 0; x < IconSize; x++)
            {
                // Texture rows go bottom-up; the icon grid is top-down.
                var p = new Vector2((x + 0.5f) / scale, 24f - (y + 0.5f) / scale);
                float d = float.MaxValue;
                foreach (var part in parts) d = Mathf.Min(d, part(p));
                pixels[y * IconSize + x] = White(Mathf.Clamp01(0.5f - d * scale));
            }
            return Save(DesignSystemPaths.Icons, name, IconSize, IconSize, pixels, Vector4.zero);
        }

        static Func<Vector2, float> Seg(Vector2 a, Vector2 b) => p =>
        {
            var pa = p - a;
            var ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - Stroke * 0.5f;
        };

        static Func<Vector2, float> Disc(Vector2 c, float r) => p => (p - c).magnitude - r;

        static Func<Vector2, float> Ring(Vector2 c, float r) => p => Mathf.Abs((p - c).magnitude - r) - Stroke * 0.5f;

        /// <summary>Top half of a ring, clipped flat at <paramref name="clipY"/> (shoulders of the person icon).</summary>
        static Func<Vector2, float> UpperArc(Vector2 c, float r, float clipY) => p =>
        {
            float ring = Mathf.Abs((p - c).magnitude - r) - Stroke * 0.5f;
            return Mathf.Max(ring, p.y - clipY);
        };

        /// <summary>Bottom half of a ring, clipped flat at <paramref name="clipY"/>.</summary>
        static Func<Vector2, float> LowerArc(Vector2 c, float r, float clipY) => p =>
        {
            float ring = Mathf.Abs((p - c).magnitude - r) - Stroke * 0.5f;
            return Mathf.Max(ring, clipY - p.y);
        };

        /// <summary>Right half of a ring, clipped flat at <paramref name="clipX"/> (mug handle).</summary>
        static Func<Vector2, float> RightArc(Vector2 c, float r, float clipX) => p =>
        {
            float ring = Mathf.Abs((p - c).magnitude - r) - Stroke * 0.5f;
            return Mathf.Max(ring, clipX - p.x);
        };

        /// <summary>Approximate outline of an axis-aligned ellipse (egg).</summary>
        static Func<Vector2, float> EllipseRing(Vector2 c, float rx, float ry) => p =>
        {
            var q = new Vector2((p.x - c.x) / rx, (p.y - c.y) / ry);
            float k = q.magnitude;
            // Scale the normalized distance back by the local radius for a near-uniform stroke.
            float local = k > 1e-4f ? new Vector2(q.x * rx, q.y * ry).magnitude / k : Mathf.Min(rx, ry);
            return Mathf.Abs((k - 1f) * local) - Stroke * 0.5f;
        };

        /// <summary>Five-point star outline as ten segments.</summary>
        static Func<Vector2, float>[] Star(Vector2 c, float outer, float inner, Func<float, float, Vector2> v)
        {
            var points = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float angle = -Mathf.PI / 2f + i * Mathf.PI / 5f;
                float r = i % 2 == 0 ? outer : inner;
                points[i] = v(c.x + Mathf.Cos(angle) * r, c.y + Mathf.Sin(angle) * r);
            }
            var parts = new Func<Vector2, float>[10];
            for (int i = 0; i < 10; i++) parts[i] = Seg(points[i], points[(i + 1) % 10]);
            return parts;
        }

        /// <summary>Outline of a capsule (stadium) around segment a–b.</summary>
        static Func<Vector2, float> CapsuleRing(Vector2 a, Vector2 b, float radius) => p =>
        {
            var pa = p - a;
            var ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return Mathf.Abs((pa - ba * h).magnitude - radius) - Stroke * 0.5f;
        };

        // ---------- IO ----------

        static Color32 White(float alpha) => new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));

        static Sprite Save(string folder, string name, int width, int height, Color32[] pixels, Vector4 border)
        {
            string path = $"{folder}/{name}.png";
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(Path.GetFullPath(path), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spritePixelsPerUnit = 100f;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteBorder = border;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
