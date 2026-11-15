// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>Which planet to draw.</summary>
    public enum PlanetKind { Mars, Earth }

    /// <summary>Resource icons (override with Resources/Art/icon_fuel.png and so on).</summary>
    public enum IconKind { Fuel, Food, Power, Oxygen }

    /// <summary>Parts of a procedural ship, so cinematics can animate them.</summary>
    public sealed class ShipRig
    {
        /// <summary>The whole ship (pivot at the bottom centre).</summary>
        public RectTransform Root;
        /// <summary>A point at the engine nozzle, for the EngineFlame emitter.</summary>
        public RectTransform Engine;
        /// <summary>The round window.</summary>
        public RectTransform Window;
    }

    /// <summary>Parts of the procedural astronaut.</summary>
    public sealed class AstronautRig
    {
        public RectTransform Root;
        /// <summary>The waving arm (null when a designer PNG override is used).</summary>
        public RectTransform Arm;
        /// <summary>The wave animation; disable it to stop waving.</summary>
        public WaveArm Wave;
    }

    /// <summary>
    /// Procedural scenery built from generated shapes: rotating planets, a ship, a waving astronaut, a habitat,
    /// a rover and resource icons. Designer PNGs in Resources/Art override habitat, rover, astronaut_wave and icon_*.
    /// </summary>
    public static class SceneryKit
    {
        private static readonly Color Hull = new Color(0.78f, 0.72f, 0.64f);
        private static readonly Color HullShadow = new Color(0.55f, 0.5f, 0.47f);
        private static readonly Color SuitWhite = new Color(0.94f, 0.95f, 0.98f);
        private static readonly Color Visor = new Color(0.1f, 0.28f, 0.42f);
        private static readonly Color MarsGlow = new Color(1f, 0.45f, 0.25f, 0.5f);
        private static readonly Color EarthGlow = new Color(0.35f, 0.65f, 1f, 0.5f);
        private static readonly Color MarsRim = new Color(1f, 0.7f, 0.5f, 0.55f);
        private static readonly Color EarthRim = new Color(0.55f, 0.85f, 1f, 0.75f);
        private const float PlanetGlowScale = 1.55f;
        private const float VisibleLongitudeFraction = 0.5f;

        // ---------------- Planets ----------------

        /// <summary>
        /// A rotating planet: atmosphere glow, a circular disc showing a scrolling surface map, sphere shading and a rim.
        /// spinUvPerSecond 0.01 = one full turn every 100 s.
        /// </summary>
        public static RectTransform Planet(Transform parent, PlanetKind kind, float diameter, float spinUvPerSecond)
        {
            bool mars = kind == PlanetKind.Mars;
            var root = UIKit.Rect(kind + " Planet", parent);
            UIKit.Size(root, diameter, diameter);

            var glow = UIKit.Rect("Atmosphere Glow", root);
            UIKit.PlaceCentered(glow, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * diameter * PlanetGlowScale);
            var glowImg = glow.gameObject.AddComponent<Image>();
            glowImg.sprite = ProcTex.GlowCircle;
            glowImg.color = mars ? MarsGlow : EarthGlow;
            glowImg.raycastTarget = false;

            var disc = UIKit.AddImage(root, "Disc", ProcTex.LargeCircle, Color.white);
            var mask = disc.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            var surface = UIKit.AddRaw(disc.rectTransform, "Surface", mars ? ProcTex.MarsSurface : ProcTex.EarthSurface, Color.white);
            surface.uvRect = new Rect(0f, 0f, VisibleLongitudeFraction, 1f);
            var scroller = surface.gameObject.AddComponent<UVScroller>();
            scroller.Speed = new Vector2(spinUvPerSecond, 0f);

            UIKit.AddImage(root, "Shade", ProcTex.SphereShade, Color.white);
            UIKit.AddImage(root, "Rim", ProcTex.AtmosphereRim, mars ? MarsRim : EarthRim);
            return root;
        }

        // ---------------- Ship ----------------

        /// <summary>A side-view ship: hull, nose cone, window, stripe, fins and engine bell. Pivot at the bottom centre.</summary>
        public static ShipRig Ship(Transform parent, float height) => ShipPainter.Build(parent, height, GameState.rocketId);

        private static ShipRig LegacyShip(Transform parent, float height)
        {
            float w = height * 0.3f;
            var root = UIKit.Rect("Ship", parent);
            root.pivot = new Vector2(0.5f, 0f);
            UIKit.Size(root, w * 2.2f, height);

            float engineH = height * 0.07f;
            float bodyH = height * 0.62f;
            float noseH = height * 0.28f;
            var bottom = new Vector2(0.5f, 0f);

            // Fins behind the body.
            Shape(root, "Fin L", ProcTex.Triangle, Palette.Rust, bottom, new Vector2(-w * 0.62f, engineH), new Vector2(w * 0.7f, height * 0.26f));
            Shape(root, "Fin R", ProcTex.Triangle, Palette.Rust, bottom, new Vector2(w * 0.62f, engineH), new Vector2(w * 0.7f, height * 0.26f));

            var engine = Rounded(root, "Engine Bell", new Color(0.25f, 0.28f, 0.34f), bottom, new Vector2(0f, 0f), new Vector2(w * 0.62f, engineH + 6f), 6f);
            var body = Rounded(root, "Body", Hull, bottom, new Vector2(0f, engineH), new Vector2(w, bodyH), w * 0.3f);
            var shadow = Rounded(body.rectTransform, "Body Shadow", HullShadow, new Vector2(1f, 0f), Vector2.zero, new Vector2(w * 0.28f, bodyH), w * 0.14f);
            shadow.color = Palette.WithAlpha(HullShadow, 0.6f);
            Rounded(body.rectTransform, "Stripe", Palette.MarsOrange, new Vector2(0.5f, 0f), new Vector2(0f, bodyH * 0.18f), new Vector2(w, bodyH * 0.07f), 2f);
            Shape(root, "Nose", ProcTex.Triangle, Hull, bottom, new Vector2(0f, engineH + bodyH - 2f), new Vector2(w, noseH));

            var window = UIKit.Rect("Window", body.rectTransform);
            UIKit.PlaceCentered(window, new Vector2(0.5f, 0.68f), Vector2.zero, Vector2.one * w * 0.46f);
            var frame = window.gameObject.AddComponent<Image>();
            frame.sprite = ProcTex.Circle;
            frame.color = HullShadow;
            frame.raycastTarget = false;
            var glass = UIKit.AddImage(window, "Glass", ProcTex.Circle, new Color(0.42f, 0.66f, 0.7f));
            UIKit.Stretch(glass.rectTransform, 4f, 4f, 4f, 4f);

            var nozzle = UIKit.Rect("Engine Point", root);
            UIKit.Place(nozzle, bottom, Vector2.zero, Vector2.one * 4f);

            return new ShipRig { Root = root, Engine = nozzle, Window = window };
        }

        // ---------------- Astronaut ----------------

        /// <summary>A vector astronaut whose right arm waves (arm rotates on a sine). Uses astronaut_wave.png if present.</summary>
        public static AstronautRig Astronaut(Transform parent, float size)
        {
            var root = UIKit.Rect("Astronaut", parent);
            UIKit.Size(root, size * 0.8f, size);
            var art = ProcTex.Override("astronaut_wave");
            if (art != null)
            {
                var img = UIKit.AddImage(root, "Astronaut Art", art, Color.white);
                img.preserveAspect = true;
                var bob = root.gameObject.AddComponent<WaveArm>();
                bob.BaseAngle = 0f;
                bob.Amplitude = 4f;
                bob.Frequency = 0.8f;
                return new AstronautRig { Root = root, Arm = null, Wave = bob };
            }

            {
                // The detailed rig: helmet with gold visor, life-support pack, chest panel, joints, gloves and boots.
                var actor = new AstronautActor { Scale = size / 220f };
                actor.Build(root, SuitKind.Eva, Palette.MarsOrange);
                actor.Root.anchorMin = actor.Root.anchorMax = new Vector2(0.5f, 0f);
                actor.Root.anchoredPosition = Vector2.zero;
                actor.SetBootGlow(false);
                actor.SetRim(new Color(0.6f, 0.8f, 1f));
                root.gameObject.AddComponent<AstronautFloatDriver>().Actor = actor;
                return new AstronautRig { Root = root, Arm = null, Wave = null };
            }
#pragma warning disable CS0162
            var bottom = new Vector2(0.5f, 0f);
            Rounded(root, "Backpack", HullShadow, bottom, new Vector2(-size * 0.08f, size * 0.22f), new Vector2(size * 0.42f, size * 0.38f), size * 0.06f);
            Rounded(root, "Leg L", SuitWhite, bottom, new Vector2(-size * 0.1f, 0f), new Vector2(size * 0.14f, size * 0.26f), size * 0.05f);
            Rounded(root, "Leg R", SuitWhite, bottom, new Vector2(size * 0.1f, 0f), new Vector2(size * 0.14f, size * 0.26f), size * 0.05f);
            Rounded(root, "Body", SuitWhite, bottom, new Vector2(0f, size * 0.2f), new Vector2(size * 0.4f, size * 0.38f), size * 0.1f);
            Rounded(root, "Badge", Palette.MarsOrange, bottom, new Vector2(-size * 0.08f, size * 0.42f), new Vector2(size * 0.08f, size * 0.06f), 2f);

            var arm = UIKit.Rect("Arm", root);
            arm.anchorMin = arm.anchorMax = bottom;
            arm.pivot = new Vector2(0.5f, 0.08f);
            arm.anchoredPosition = new Vector2(size * 0.2f, size * 0.5f);
            arm.sizeDelta = new Vector2(size * 0.11f, size * 0.32f);
            var armImg = arm.gameObject.AddComponent<Image>();
            armImg.color = SuitWhite;
            armImg.raycastTarget = false;
            UIKit.MakeRounded(armImg, ProcTex.RoundedFill, size * 0.05f);
            var hand = UIKit.Rect("Hand", arm);
            UIKit.PlaceCentered(hand, new Vector2(0.5f, 1f), Vector2.zero, Vector2.one * size * 0.12f);
            var handImg = hand.gameObject.AddComponent<Image>();
            handImg.sprite = ProcTex.Circle;
            handImg.color = SuitWhite;
            handImg.raycastTarget = false;
            var wave = arm.gameObject.AddComponent<WaveArm>();
            wave.BaseAngle = -25f;
            wave.Amplitude = 30f;
            wave.Frequency = 1.6f;

            var helmet = UIKit.Rect("Helmet", root);
            UIKit.PlaceCentered(helmet, bottom, new Vector2(0f, size * 0.72f), Vector2.one * size * 0.4f);
            var helmetImg = helmet.gameObject.AddComponent<Image>();
            helmetImg.sprite = ProcTex.Circle;
            helmetImg.color = SuitWhite;
            helmetImg.raycastTarget = false;
            var visor = UIKit.AddImage(helmet, "Visor", ProcTex.Circle, Visor);
            UIKit.Stretch(visor.rectTransform, size * 0.06f, size * 0.07f, size * 0.06f, size * 0.07f);
            var shine = UIKit.Rect("Visor Shine", visor.rectTransform);
            UIKit.PlaceCentered(shine, new Vector2(0.32f, 0.68f), Vector2.zero, Vector2.one * size * 0.07f);
            var shineImg = shine.gameObject.AddComponent<Image>();
            shineImg.sprite = ProcTex.Circle;
            shineImg.color = new Color(1f, 1f, 1f, 0.7f);
            shineImg.raycastTarget = false;

            return new AstronautRig { Root = root, Arm = arm, Wave = wave };
        }

        // ---------------- Base silhouettes ----------------

        /// <summary>A habitat dome silhouette in the given colour (habitat.png overrides). Pivot at the bottom centre.</summary>
        public static RectTransform Habitat(Transform parent, float width, Color tint)
        {
            var root = UIKit.Rect("Habitat", parent);
            root.pivot = new Vector2(0.5f, 0f);
            UIKit.Size(root, width, width * 0.6f);
            var art = ProcTex.Override("habitat");
            if (art != null)
            {
                UIKit.AddImage(root, "Habitat Art", art, Color.white).preserveAspect = true;
                return root;
            }
            var bottom = new Vector2(0.5f, 0f);
            root.gameObject.AddComponent<RectMask2D>(); // clips the lower half of the dome at ground level
            Shape(root, "Dome", ProcTex.LargeCircle, tint, bottom, new Vector2(0f, -width * 0.2f), new Vector2(width * 0.72f, width * 0.72f));
            Rounded(root, "Base", tint, bottom, Vector2.zero, new Vector2(width, width * 0.22f), 6f);
            Rounded(root, "Airlock", tint, bottom, new Vector2(width * 0.42f, 0f), new Vector2(width * 0.18f, width * 0.3f), 8f);
            var light = Rounded(root, "Window Strip", Palette.WithAlpha(Palette.Amber, 0.85f), bottom,
                new Vector2(0f, width * 0.24f), new Vector2(width * 0.4f, width * 0.04f), 3f);
            light.raycastTarget = false;
            return root;
        }

        /// <summary>A six-wheeled rover silhouette with mast camera and solar deck (rover.png overrides). Pivot at the bottom centre.</summary>
        public static RectTransform Rover(Transform parent, float width, Color tint)
        {
            var root = UIKit.Rect("Rover", parent);
            root.pivot = new Vector2(0.5f, 0f);
            UIKit.Size(root, width, width * 0.7f);
            var art = ProcTex.Override("rover");
            if (art != null)
            {
                UIKit.AddImage(root, "Rover Art", art, Color.white).preserveAspect = true;
                return root;
            }
            var bottom = new Vector2(0.5f, 0f);
            float wheel = width * 0.2f;
            for (int i = -1; i <= 1; i++)
            {
                Shape(root, "Wheel", ProcTex.Circle, tint, bottom, new Vector2(i * width * 0.34f, 0f), new Vector2(wheel, wheel));
            }
            Rounded(root, "Chassis", tint, bottom, new Vector2(0f, wheel * 0.6f), new Vector2(width * 0.86f, width * 0.16f), 6f);
            Rounded(root, "Solar Deck", tint, bottom, new Vector2(-width * 0.05f, wheel * 0.6f + width * 0.16f), new Vector2(width * 0.7f, width * 0.04f), 2f);
            Rounded(root, "Mast", tint, bottom, new Vector2(width * 0.3f, wheel * 0.6f + width * 0.16f), new Vector2(width * 0.04f, width * 0.28f), 2f);
            Rounded(root, "Camera Head", tint, bottom, new Vector2(width * 0.3f, wheel * 0.6f + width * 0.42f), new Vector2(width * 0.14f, width * 0.08f), 3f);
            return root;
        }

        // ---------------- Icons ----------------

        /// <summary>A resource icon (icon_fuel/food/power/oxygen.png override; otherwise a coloured badge with a short code).</summary>
        public static RectTransform Icon(Transform parent, IconKind kind, float size)
        {
            var root = UIKit.Rect("Icon " + kind, parent);
            UIKit.Size(root, size, size);
            var art = ProcTex.Override(IconArtName(kind));
            if (art != null)
            {
                UIKit.AddImage(root, "Icon Art", art, Color.white).preserveAspect = true;
                return root;
            }
            Color color;
            string code;
            switch (kind)
            {
                case IconKind.Fuel: color = Palette.Amber; code = "FU"; break;
                case IconKind.Food: color = Palette.Success; code = "FD"; break;
                case IconKind.Power: color = Palette.Cyan; code = "PW"; break;
                default: color = new Color(0.6f, 0.85f, 1f); code = "O2"; break;
            }
            UIKit.AddImage(root, "Badge", ProcTex.Circle, Palette.WithAlpha(color, 0.2f));
            UIKit.AddImage(root, "Ring", ProcTex.Ring, color);
            UIKit.Label(root, code, size * 0.36f, color, true, TextAnchor.MiddleCenter);
            return root;
        }

        private static string IconArtName(IconKind kind)
        {
            switch (kind)
            {
                case IconKind.Fuel: return "icon_fuel";
                case IconKind.Food: return "icon_food";
                case IconKind.Power: return "icon_power";
                default: return "icon_oxygen";
            }
        }

        // ---------------- Helpers ----------------

        private static Image Shape(Transform parent, string name, Sprite sprite, Color color, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = UIKit.Rect(name, parent);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static Image Rounded(Transform parent, string name, Color color, Vector2 anchor, Vector2 pos, Vector2 size, float radius)
        {
            var img = Shape(parent, name, null, color, anchor, pos, size);
            if (anchor.x >= 1f) img.rectTransform.pivot = new Vector2(1f, 0f);
            UIKit.MakeRounded(img, ProcTex.RoundedFill, radius);
            return img;
        }
    }
}
