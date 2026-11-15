// AI-assisted: Claude Code
using UnityEngine;

namespace MarsMission
{
    /// <summary>Colours from the visual design bible (SPEC section 10).</summary>
    public static class Palette
    {
        /// <summary>Glass panel opacity (84 percent, so body text always has a calm dark backing).</summary>
        public const float PanelAlpha = 0.84f;

        // Space and panels
        public static readonly Color NightNavy = new Color32(0x0A, 0x10, 0x22, 0xFF);
        public static readonly Color Midnight = new Color32(0x10, 0x1A, 0x3A, 0xFF);
        public static readonly Color PanelOpaque = new Color32(0x14, 0x1F, 0x45, 0xFF);
        public static readonly Color PanelBorder = new Color32(0x2A, 0x3A, 0x6B, 0xFF);
        public static readonly Color Panel = WithAlpha(PanelOpaque, PanelAlpha);
        // Mars tones (primary actions, objectives, highlights)
        public static readonly Color Rust = new Color32(0xB5, 0x44, 0x2B, 0xFF);
        public static readonly Color MarsOrange = new Color32(0xE2, 0x71, 0x3C, 0xFF);
        public static readonly Color BurntOrange = new Color32(0xC9, 0x5A, 0x1E, 0xFF);
        public static readonly Color Sand = new Color32(0xD9, 0xA8, 0x77, 0xFF);
        public static readonly Color Beige = new Color32(0xEF, 0xE3, 0xD0, 0xFF);
        // High-tech accents (data, schematics, navigation, secondary controls)
        public static readonly Color Cyan = new Color32(0x5B, 0xC8, 0xE8, 0xFF);
        public static readonly Color CoolBlue = new Color32(0x5C, 0x8F, 0xEA, 0xFF);
        // Text
        public static readonly Color Text = new Color32(0xF2, 0xEF, 0xE9, 0xF0);
        public static readonly Color MutedText = new Color32(0xA9, 0xB3, 0xCB, 0xFF);
        // Status
        public static readonly Color Success = new Color32(0x6C, 0xC5, 0x9A, 0xFF);
        public static readonly Color Amber = new Color32(0xF2, 0xB0, 0x4A, 0xFF);
        public static readonly Color Danger = new Color32(0xE5, 0x53, 0x5F, 0xFF);

        // Older names kept so existing screens compile; they map onto the new tokens.
        public static readonly Color SpaceNavy = NightNavy;
        public static readonly Color DeepBlue = Midnight;
        public static readonly Color Warning = Amber;

        /// <summary>Calm panel border (navy-blue; cyan is reserved for data).</summary>
        public static readonly Color CyanBorder = new Color32(0x3A, 0x50, 0x8C, 0xFF);
        /// <summary>Dimmed border for unselected cards.</summary>
        public static readonly Color CyanBorderDim = PanelBorder;
        /// <summary>Dark track behind bars.</summary>
        public static readonly Color BarTrack = WithAlpha(NightNavy, 0.9f);
        /// <summary>Highest glow alpha allowed on UI (world effects may go higher).</summary>
        public const float UiGlowMax = 0.35f;

        /// <summary>Returns the colour with a new alpha.</summary>
        public static Color WithAlpha(Color c, float alpha)
        {
            c.a = alpha;
            return c;
        }

        /// <summary>Danger to amber to success: for resources where low is bad (fuel, food, oxygen, budget).</summary>
        public static Gradient ResourceGradient() => Make(Danger, Amber, Success);

        /// <summary>Success to amber to danger: for loads where high is bad (mass used, risk).</summary>
        public static Gradient LoadGradient() => Make(Success, Amber, Danger);

        /// <summary>Deep blue to cyan: neutral progress.</summary>
        public static Gradient CyanGradient() => Make(DeepBlue, Cyan, Cyan);

        private static Gradient Make(Color low, Color mid, Color high)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(low, 0f), new GradientColorKey(mid, 0.5f), new GradientColorKey(high, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return g;
        }
    }

    /// <summary>Sizes, spacing and timings from the visual design bible.</summary>
    public static class Style
    {
        public const float ReferenceWidth = 1920f;
        public const float ReferenceHeight = 1080f;
        public const float CanvasMatch = 0.5f;

        public const float TitleSize = 64f;
        public const float HeadingSize = 40f;
        public const float BodySize = 24f;
        public const float SmallSize = 20f;
        public const float Heading2Size = 30f;
        public const float MinSize = 18f;

        public const float PanelRadius = 16f;
        public const float ButtonRadius = 14f;
        public const float BarRadius = 9f;
        public const float Gutter = 32f;
        public const float Spacing = 16f;
        public const float Padding = 20f;

        public const float ButtonWidth = 420f;
        public const float ButtonHeight = 76f;
        public const float BarHeight = 64f;
        public const float BarTrackHeight = 18f;
        public const float CardWidth = 380f;
        public const float CardHeight = 200f;

        public const float ScreenFadeSeconds = 0.4f;
        public const float ButtonHoverScale = 1.05f;
        public const float ButtonPressScale = 0.97f;
        public const float CardHoverScale = 1.02f;
        public const float DisabledAlpha = 0.45f;
        /// <summary>Bars switch to warning colours below this fraction.</summary>
        public const float WarningFraction = 0.25f;
        /// <summary>Exponential smoothing rate for hover and bar animations.</summary>
        public const float UiSharpness = 14f;
    }
}
