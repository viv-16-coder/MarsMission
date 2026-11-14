// AI-assisted: Claude Code
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MarsMission
{
    /// <summary>
    /// Procedural textures and sprites, generated once (all 512x512 or smaller) and cached.
    /// Any art name in SPEC section 10 can be overridden by dropping Assets/Resources/Art/&lt;name&gt;.png.
    /// </summary>
    public static class ProcTex
    {
        /// <summary>Corner radius in texels of the rounded-rect sprites. Image.pixelsPerUnitMultiplier = TexRadius / wanted radius.</summary>
        public const float TexRadius = 32f;
        /// <summary>Width in texels of the glow band around the glow sprite.</summary>
        public const float GlowTexWidth = 32f;
        /// <summary>Outline thickness in texels (1 UI unit at the default 16 radius).</summary>
        public const float OutlineTexThickness = 2f;
        /// <summary>Pixels per unit for every generated sprite (matches the canvas reference).</summary>
        public const float PixelsPerUnit = 100f;

        private const int RoundedTexSize = 96;
        private const int GlowTexSize = 160;
        private const int ShapeTexSize = 128;
        private const int LargeCircleTexSize = 512;
        private const int StarTexSize = 512;
        private const int NebulaTexSize = 256;
        private const int SurfaceWidth = 512;
        private const int SurfaceHeight = 256;
        private const int VignetteTexSize = 256;
        private const string ArtFolder = "Art/";

        private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Sprite> overrides = new Dictionary<string, Sprite>();

        /// <summary>Clears every cache (used when entering Play mode without a domain reload).</summary>
        public static void ResetCache()
        {
            sprites.Clear();
            textures.Clear();
            overrides.Clear();
        }

        // ---------------- Shared sprites ----------------

        /// <summary>9-sliced filled rounded rectangle.</summary>
        public static Sprite RoundedFill => GetSprite("roundedFill", () => RoundedRect9Slice(0f));
        /// <summary>9-sliced rounded rectangle outline.</summary>
        public static Sprite RoundedOutline => GetSprite("roundedOutline", () => RoundedRect9Slice(OutlineTexThickness));
        /// <summary>9-sliced soft glow that sits outside a rounded rectangle (transparent inside).</summary>
        public static Sprite RoundedGlow => GetSprite("roundedGlow", RoundedGlow9Slice);
        public static Sprite Circle => GetSprite("circle", () => ShapeSprite(CircleTexture(ShapeTexSize)));
        /// <summary>High-resolution circle for masking large discs such as planets (smooth edge at 800+ px).</summary>
        public static Sprite LargeCircle => GetSprite("largeCircle", () => ShapeSprite(CircleTexture(LargeCircleTexSize)));
        public static Sprite GlowCircle => GetSprite("glowCircle", () => ShapeSprite(GlowCircleTexture(ShapeTexSize)));
        public static Sprite Ring => GetSprite("ring", () => ShapeSprite(RingTexture(ShapeTexSize, 6f)));
        public static Sprite Triangle => GetSprite("triangle", () => ShapeSprite(TriangleTexture(ShapeTexSize)));
        public static Sprite Vignette => GetSprite("vignette", () => ShapeSprite(VignetteTexture(VignetteTexSize)));
        /// <summary>Black sphere shading (lit from the upper left) to lay over a planet disc.</summary>
        public static Sprite SphereShade => GetSprite("sphereShade", () => ShapeSprite(SphereShadeTexture(256)));
        /// <summary>White limb glow inside the planet edge; tint it with the atmosphere colour.</summary>
        public static Sprite AtmosphereRim => GetSprite("atmosphereRim", () => ShapeSprite(AtmosphereRimTexture(256)));

        // ---------------- Shared textures ----------------

        /// <summary>Star layer 0 (slow, many faint), 1 (medium), 2 (fast, few bright). Wraps.</summary>
        public static Texture2D StarLayer(int layer) => GetTexture("stars" + layer, () => StarLayerTexture(StarTexSize, layer));
        public static Texture2D Nebula => GetTexture("nebula", () => NebulaTexture(NebulaTexSize, 7));
        /// <summary>Equirectangular Mars surface (wraps horizontally) for the rotating planet.</summary>
        public static Texture2D MarsSurface => GetTexture("marsSurface", () => PlanetMars(SurfaceWidth, SurfaceHeight, 42));
        /// <summary>Equirectangular Earth surface (wraps horizontally).</summary>
        public static Texture2D EarthSurface => GetTexture("earthSurface", () => PlanetEarth(SurfaceWidth, SurfaceHeight, 11));
        /// <summary>Navy-to-deep-blue background gradient.</summary>
        public static Texture2D SpaceGradient => GetTexture("spaceGradient",
            () => GradientVertical(256, Palette.SpaceNavy, Color.Lerp(Palette.SpaceNavy, Palette.DeepBlue, 0.6f)));

        /// <summary>
        /// Generates the expensive textures a few per frame so the first screen opens without a hitch.
        /// Run as a coroutine before the title screen.
        /// </summary>
        public static IEnumerator WarmUp()
        {
            _ = RoundedFill; _ = RoundedOutline; _ = RoundedGlow; _ = Circle; _ = GlowCircle; _ = Ring; _ = Triangle;
            yield return null;
            _ = Vignette; _ = LargeCircle; _ = SphereShade; _ = AtmosphereRim; _ = SpaceGradient;
            yield return null;
            for (int i = 0; i < 3; i++) { _ = StarLayer(i); yield return null; }
            _ = Nebula; yield return null;
            _ = MarsSurface; yield return null;
            _ = EarthSurface; yield return null;
        }

        // ---------------- Designer overrides ----------------

        /// <summary>Returns the designer PNG at Resources/Art/{name}.png as a sprite, or null if there is none.</summary>
        public static Sprite Override(string name)
        {
            if (overrides.TryGetValue(name, out var cached)) return cached;
            Sprite sprite = null;
            var tex = Resources.Load<Texture2D>(ArtFolder + name);
            if (tex != null)
            {
                sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), PixelsPerUnit);
                sprite.name = name;
            }
            overrides[name] = sprite;
            return sprite;
        }

        /// <summary>Designer override if present, otherwise the generated sprite.</summary>
        public static Sprite OverrideOr(string name, Func<Sprite> generate) => Override(name) ?? GetSprite("gen_" + name, generate);

        // ---------------- Cache helpers ----------------

        private static Sprite GetSprite(string key, Func<Sprite> make)
        {
            if (sprites.TryGetValue(key, out var s) && s != null) return s;
            s = make();
            s.name = key;
            sprites[key] = s;
            return s;
        }

        private static Texture2D GetTexture(string key, Func<Texture2D> make)
        {
            if (textures.TryGetValue(key, out var t) && t != null) return t;
            t = make();
            t.name = key;
            textures[key] = t;
            return t;
        }

        /// <summary>Creates a new RGBA32 texture with no mipmaps.</summary>
        public static Texture2D NewTexture(int width, int height, TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            return new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = wrap,
                filterMode = FilterMode.Bilinear
            };
        }

        private static Texture2D Finish(Texture2D tex, Color32[] pixels)
        {
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Sprite ShapeSprite(Texture2D tex) =>
            Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), PixelsPerUnit);

        private static Color32 White(float alpha) => new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha) * 255f));

        // ---------------- Shapes ----------------

        /// <summary>Signed distance from p to a rounded box centred at c with half size h and corner radius r (negative inside).</summary>
        private static float RoundedBoxDistance(Vector2 p, Vector2 c, Vector2 h, float r)
        {
            float qx = Mathf.Abs(p.x - c.x) - (h.x - r);
            float qy = Mathf.Abs(p.y - c.y) - (h.y - r);
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
            return outside + inside - r;
        }

        /// <summary>
        /// 9-sliced rounded rectangle with a TexRadius corner. thickness 0 = filled, otherwise an outline of that many texels.
        /// </summary>
        public static Sprite RoundedRect9Slice(float thickness)
        {
            int size = RoundedTexSize;
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            var c = new Vector2(size * 0.5f, size * 0.5f);
            var h = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = RoundedBoxDistance(new Vector2(x + 0.5f, y + 0.5f), c, h, TexRadius);
                    float a = Mathf.Clamp01(0.5f - d);
                    if (thickness > 0f) a *= Mathf.Clamp01(0.5f + d + thickness);
                    px[y * size + x] = White(a);
                }
            }
            Finish(tex, px);
            float border = TexRadius + 1f;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), PixelsPerUnit, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        /// <summary>9-sliced soft glow outside a rounded rectangle inset by GlowTexWidth.</summary>
        private static Sprite RoundedGlow9Slice()
        {
            int size = GlowTexSize;
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            var c = new Vector2(size * 0.5f, size * 0.5f);
            var h = new Vector2(size * 0.5f - GlowTexWidth, size * 0.5f - GlowTexWidth);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = RoundedBoxDistance(new Vector2(x + 0.5f, y + 0.5f), c, h, TexRadius);
                    float a = d <= 0f ? 0f : Mathf.Pow(1f - Mathf.Clamp01(d / GlowTexWidth), 2.2f);
                    px[y * size + x] = White(a);
                }
            }
            Finish(tex, px);
            float border = GlowTexWidth + TexRadius;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), PixelsPerUnit, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        private static Texture2D CircleTexture(int size)
        {
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = new Vector2(x + 0.5f - r, y + 0.5f - r).magnitude;
                    px[y * size + x] = White(Mathf.Clamp01(r - d));
                }
            return Finish(tex, px);
        }

        /// <summary>Soft round glow with a bright core.</summary>
        public static Texture2D GlowCircleTexture(int size)
        {
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = new Vector2(x + 0.5f - r, y + 0.5f - r).magnitude / r;
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.4f);
                    px[y * size + x] = White(a);
                }
            return Finish(tex, px);
        }

        private static Texture2D RingTexture(int size, float thickness)
        {
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            float r = size * 0.5f;
            float mid = r - thickness * 0.5f - 1f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = new Vector2(x + 0.5f - r, y + 0.5f - r).magnitude;
                    float a = Mathf.Clamp01(thickness * 0.5f - Mathf.Abs(d - mid) + 0.5f);
                    px[y * size + x] = White(a);
                }
            return Finish(tex, px);
        }

        /// <summary>Upward-pointing triangle filling the texture.</summary>
        private static Texture2D TriangleTexture(int size)
        {
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            var a = new Vector2(size * 0.5f, size - 1f);
            var b = new Vector2(1f, 1f);
            var c = new Vector2(size - 1f, 1f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = Mathf.Min(EdgeDistance(p, a, b), Mathf.Min(EdgeDistance(p, b, c), EdgeDistance(p, c, a)));
                    px[y * size + x] = White(Mathf.Clamp01(d + 0.5f));
                }
            return Finish(tex, px);
        }

        /// <summary>Signed distance to the edge a-b, positive on the inner (left) side for counter-clockwise winding.</summary>
        private static float EdgeDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            var e = b - a;
            var n = new Vector2(e.y, -e.x).normalized;
            return -Vector2.Dot(p - a, n);
        }

        private static Texture2D VignetteTexture(int size)
        {
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = new Vector2(x + 0.5f - r, y + 0.5f - r).magnitude / (r * 1.41421f);
                    px[y * size + x] = White(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, d)));
                }
            return Finish(tex, px);
        }

        private static Texture2D SphereShadeTexture(int size)
        {
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            float r = size * 0.5f;
            var light = new Vector3(-0.55f, 0.45f, 0.7f).normalized;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - r) / r;
                    float ny = (y + 0.5f - r) / r;
                    float rr = nx * nx + ny * ny;
                    if (rr > 1f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }
                    float nz = Mathf.Sqrt(1f - rr);
                    float lit = Vector3.Dot(new Vector3(nx, ny, nz), light);
                    float dark = 1f - Mathf.Clamp01(lit * 1.25f + 0.2f);
                    float limb = Mathf.Pow(rr, 3f) * 0.35f;
                    px[y * size + x] = new Color32(0, 0, 0, (byte)(Mathf.Clamp01(dark * 0.92f + limb) * 255f));
                }
            return Finish(tex, px);
        }

        private static Texture2D AtmosphereRimTexture(int size)
        {
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = new Vector2(x + 0.5f - r, y + 0.5f - r).magnitude / r;
                    float a = d > 1f ? Mathf.Clamp01(1f - (d - 1f) * 12f) * 0.8f : Mathf.Pow(d, 8f);
                    // Brighter on the lit (upper-left) side.
                    float side = 0.55f + 0.45f * Mathf.Clamp01(((r - x) + (y - r)) / (2f * r) + 0.5f);
                    px[y * size + x] = White(a * side * 0.9f);
                }
            return Finish(tex, px);
        }

        // ---------------- Gradients and noise ----------------

        /// <summary>Vertical gradient (2 x height), top colour at the top.</summary>
        public static Texture2D GradientVertical(int height, Color top, Color bottom)
        {
            var tex = NewTexture(2, height);
            var px = new Color32[2 * height];
            for (int y = 0; y < height; y++)
            {
                Color32 c = Color.Lerp(bottom, top, y / (height - 1f));
                px[y * 2] = c;
                px[y * 2 + 1] = c;
            }
            return Finish(tex, px);
        }

        /// <summary>Radial gradient from the centre colour to the edge colour.</summary>
        public static Texture2D GradientRadial(int size, Color inner, Color outer)
        {
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Clamp01(new Vector2(x + 0.5f - r, y + 0.5f - r).magnitude / r);
                    px[y * size + x] = Color.Lerp(inner, outer, d);
                }
            return Finish(tex, px);
        }

        /// <summary>Fractal Perlin noise in 0..1 with seeded offsets.</summary>
        public static float Fbm(float x, float y, int octaves, Vector2 offset)
        {
            float sum = 0f, amp = 0.5f, freq = 1f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += amp * Mathf.Clamp01(Mathf.PerlinNoise(x * freq + offset.x + i * 17.3f, y * freq + offset.y + i * 9.1f));
                norm += amp;
                amp *= 0.5f;
                freq *= 2f;
            }
            return sum / norm;
        }

        /// <summary>Fbm that tiles horizontally across a period (blends two samples).</summary>
        private static float FbmWrapX(float x, float y, float period, int octaves, Vector2 offset)
        {
            float t = x / period;
            return Mathf.Lerp(Fbm(x, y, octaves, offset), Fbm(x - period, y, octaves, offset), t);
        }

        private static Vector2 SeedOffset(int seed)
        {
            var rng = new System.Random(seed);
            return new Vector2((float)rng.NextDouble() * 1000f, (float)rng.NextDouble() * 1000f);
        }

        /// <summary>Samples a colour ramp (evenly spaced stops) at t in 0..1.</summary>
        public static Color Ramp(Color[] stops, float t)
        {
            if (stops == null || stops.Length == 0) return Color.magenta;
            if (stops.Length == 1) return stops[0];
            float f = Mathf.Clamp01(t) * (stops.Length - 1);
            int i = Mathf.Min(Mathf.FloorToInt(f), stops.Length - 2);
            return Color.Lerp(stops[i], stops[i + 1], f - i);
        }

        /// <summary>Seeded Perlin noise mapped through a colour ramp.</summary>
        public static Texture2D NoiseTexture(int size, int seed, float scale, int octaves, Color[] ramp)
        {
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            var off = SeedOffset(seed);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = Ramp(ramp, Fbm(x * scale / size, y * scale / size, octaves, off));
            return Finish(tex, px);
        }

        // ---------------- Planets ----------------

        /// <summary>Equirectangular Mars surface: orange and rust noise, dark albedo regions, crater rings, polar caps. Wraps on X.</summary>
        public static Texture2D PlanetMars(int width, int height, int seed)
        {
            var tex = NewTexture(width, height, TextureWrapMode.Repeat);
            tex.wrapModeV = TextureWrapMode.Clamp;
            var px = new Color[width * height];
            var off = SeedOffset(seed);
            var off2 = SeedOffset(seed + 1);
            var ramp = new[]
            {
                new Color(0.36f, 0.14f, 0.09f), (Color)Palette.Rust, (Color)Palette.MarsOrange, new Color(0.93f, 0.6f, 0.42f)
            };
            const float scale = 6f;
            float period = scale;
            for (int y = 0; y < height; y++)
            {
                float lat = (y + 0.5f) / height; // 0 south .. 1 north
                for (int x = 0; x < width; x++)
                {
                    float u = x * scale / width;
                    float v = y * scale * 0.5f / height;
                    float n = FbmWrapX(u, v, period, 5, off);
                    float dark = FbmWrapX(u * 0.5f, v * 0.5f, period * 0.5f, 3, off2);
                    var c = Ramp(ramp, Mathf.Clamp01((n - 0.3f) * 1.8f));
                    if (dark < 0.42f) c = Color.Lerp(c, ramp[0], (0.42f - dark) * 2.2f);
                    float pole = Mathf.Max(Mathf.InverseLerp(0.9f, 0.97f, lat), Mathf.InverseLerp(0.1f, 0.04f, lat));
                    c = Color.Lerp(c, new Color(0.95f, 0.92f, 0.9f), pole * 0.85f);
                    px[y * width + x] = c;
                }
            }

            var rng = new System.Random(seed);
            const int craters = 46;
            for (int i = 0; i < craters; i++)
            {
                float cx = (float)rng.NextDouble() * width;
                float cy = height * (0.15f + 0.7f * (float)rng.NextDouble());
                float radius = 2.5f + (float)Math.Pow(rng.NextDouble(), 2.5) * 14f;
                StampCrater(px, width, height, cx, cy, radius);
            }

            var px32 = new Color32[px.Length];
            for (int i = 0; i < px.Length; i++) { var c = px[i]; c.a = 1f; px32[i] = c; }
            return Finish(tex, px32);
        }

        /// <summary>Darkens a crater floor and brightens its rim, wrapping on X.</summary>
        private static void StampCrater(Color[] px, int width, int height, float cx, float cy, float radius)
        {
            int r = Mathf.CeilToInt(radius * 1.4f);
            for (int dy = -r; dy <= r; dy++)
            {
                int y = Mathf.RoundToInt(cy) + dy;
                if (y < 0 || y >= height) continue;
                for (int dx = -r; dx <= r; dx++)
                {
                    int x = ((Mathf.RoundToInt(cx) + dx) % width + width) % width;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / radius;
                    if (d > 1.35f) continue;
                    int i = y * width + x;
                    if (d < 0.85f) px[i] = Color.Lerp(px[i], px[i] * 0.72f, 0.8f * (1f - d * 0.5f));
                    else
                    {
                        float rim = 1f - Mathf.Abs(d - 1f) / 0.35f;
                        px[i] = Color.Lerp(px[i], px[i] * 1.25f + new Color(0.05f, 0.03f, 0.02f), Mathf.Clamp01(rim) * 0.6f);
                    }
                }
            }
        }

        /// <summary>Equirectangular Earth surface: oceans, land, polar ice and clouds. Wraps on X.</summary>
        public static Texture2D PlanetEarth(int width, int height, int seed)
        {
            var tex = NewTexture(width, height, TextureWrapMode.Repeat);
            tex.wrapModeV = TextureWrapMode.Clamp;
            var px = new Color32[width * height];
            var landOff = SeedOffset(seed);
            var cloudOff = SeedOffset(seed + 5);
            var deep = new Color(0.05f, 0.18f, 0.45f);
            var shallow = new Color(0.12f, 0.42f, 0.72f);
            var green = new Color(0.2f, 0.5f, 0.24f);
            var brown = new Color(0.55f, 0.47f, 0.3f);
            const float scale = 5f;
            for (int y = 0; y < height; y++)
            {
                float lat = (y + 0.5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float u = x * scale / width;
                    float v = y * scale * 0.5f / height;
                    float land = FbmWrapX(u, v, scale, 5, landOff);
                    Color c = land < 0.52f
                        ? Color.Lerp(deep, shallow, Mathf.InverseLerp(0.3f, 0.52f, land))
                        : Color.Lerp(green, brown, Mathf.InverseLerp(0.55f, 0.7f, land));
                    float pole = Mathf.Max(Mathf.InverseLerp(0.88f, 0.95f, lat), Mathf.InverseLerp(0.12f, 0.05f, lat));
                    c = Color.Lerp(c, Color.white, pole);
                    float cloud = FbmWrapX(u * 1.6f, v * 2.2f, scale * 1.6f, 4, cloudOff);
                    c = Color.Lerp(c, Color.white, Mathf.Clamp01((cloud - 0.55f) * 3f) * 0.85f);
                    c.a = 1f;
                    px[y * width + x] = c;
                }
            }
            return Finish(tex, px);
        }

        // ---------------- Space ----------------

        /// <summary>Transparent tile of soft star dots. Layer 0 = many faint, 2 = few bright. Wraps.</summary>
        public static Texture2D StarLayerTexture(int size, int layer)
        {
            var tex = NewTexture(size, size, TextureWrapMode.Repeat);
            var px = new Color[size * size];
            var rng = new System.Random(100 + layer);
            int count = layer == 0 ? 260 : layer == 1 ? 110 : 40;
            float minR = layer == 0 ? 0.6f : layer == 1 ? 0.9f : 1.3f;
            float maxR = layer == 0 ? 1.1f : layer == 1 ? 1.6f : 2.4f;
            for (int i = 0; i < count; i++)
            {
                float cx = (float)rng.NextDouble() * size;
                float cy = (float)rng.NextDouble() * size;
                float radius = Mathf.Lerp(minR, maxR, (float)rng.NextDouble());
                float bright = Mathf.Lerp(0.45f, 1f, (float)rng.NextDouble());
                double tint = rng.NextDouble();
                var color = tint < 0.15 ? new Color(1f, 0.85f, 0.7f) : tint < 0.4 ? new Color(0.75f, 0.88f, 1f) : Color.white;
                int r = Mathf.CeilToInt(radius * 2f);
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int x = ((Mathf.FloorToInt(cx) + dx) % size + size) % size;
                        int y = ((Mathf.FloorToInt(cy) + dy) % size + size) % size;
                        float d = Mathf.Sqrt(dx * dx + dy * dy) / radius;
                        float a = Mathf.Clamp01(1f - d * 0.5f);
                        a = a * a * bright;
                        int idx = y * size + x;
                        if (a > px[idx].a) px[idx] = new Color(color.r, color.g, color.b, a);
                    }
            }
            var px32 = new Color32[px.Length];
            for (int i = 0; i < px.Length; i++) px32[i] = px[i];
            return Finish(tex, px32);
        }

        /// <summary>Low-alpha Perlin nebula in purple, blue and cyan.</summary>
        public static Texture2D NebulaTexture(int size, int seed)
        {
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            var off = SeedOffset(seed);
            var off2 = SeedOffset(seed + 3);
            var purple = new Color(0.42f, 0.2f, 0.62f);
            var blue = new Color(0.13f, 0.3f, 0.65f);
            var cyan = new Color(0.2f, 0.75f, 0.9f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x * 3f / size, v = y * 3f / size;
                    float n = Fbm(u, v, 5, off);
                    float hue = Fbm(u * 0.7f, v * 0.7f, 3, off2);
                    var c = hue < 0.5f ? Color.Lerp(purple, blue, hue * 2f) : Color.Lerp(blue, cyan, (hue - 0.5f) * 2f);
                    float a = Mathf.Clamp01((n - 0.42f) * 2.4f) * 0.38f;
                    // Fade out towards the edges so the stretched image has no hard border.
                    float ex = Mathf.Min(x, size - 1 - x) / (size * 0.18f);
                    float ey = Mathf.Min(y, size - 1 - y) / (size * 0.18f);
                    a *= Mathf.Clamp01(Mathf.Min(ex, ey));
                    c.a = a;
                    px[y * size + x] = c;
                }
            return Finish(tex, px);
        }
    }
}
