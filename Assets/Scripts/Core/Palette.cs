// AI-assisted: Claude Code
using UnityEngine;

namespace MarsMission
{
    /// <summary>Colours from the visual design bible (SPEC section 10).</summary>
    public static class Palette
    {
        /// <summary>Glass panel opacity (70 percent).</summary>
        public const float PanelAlpha = 0.7f;

        public static readonly Color SpaceNavy = new Color32(0x0B, 0x10, 0x26, 0xFF);
        public static readonly Color DeepBlue = new Color32(0x1B, 0x2A, 0x4E, 0xFF);
        public static readonly Color PanelOpaque = new Color32(0x12, 0x18, 0x3A, 0xFF);
        public static readonly Color Panel = WithAlpha(PanelOpaque, PanelAlpha);
        public static readonly Color Cyan = new Color32(0x38, 0xE1, 0xFF, 0xFF);
        public static readonly Color MarsOrange = new Color32(0xE2, 0x61, 0x3C, 0xFF);
        public static readonly Color Rust = new Color32(0xB5, 0x44, 0x2B, 0xFF);
        public static readonly Color Amber = new Color32(0xFF, 0xB3, 0x47, 0xFF);
        public static readonly Color Success = new Color32(0x4A, 0xDE, 0x80, 0xFF);
        public static readonly Color Danger = new Color32(0xFF, 0x4D, 0x5E, 0xFF);
        public static readonly Color Text = new Color32(0xEA, 0xF2, 0xFF, 0xFF);
        public static readonly Color MutedText = new Color32(0x8F, 0xA3, 0xC7, 0xFF);

        /// <summary>Cyan border used on glass panels.</summary>
        public static readonly Color CyanBorder = WithAlpha(Cyan, 0.65f);
        /// <summary>Dimmed cyan border for unselected cards.</summary>
        public static readonly Color CyanBorderDim = WithAlpha(Cyan, 0.3f);
        /// <summary>Dark track behind bars.</summary>
        public static readonly Color BarTrack = WithAlpha(SpaceNavy, 0.85f);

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

        public const float TitleSize = 72f;
        public const float HeadingSize = 40f;
        public const float BodySize = 26f;
        public const float SmallSize = 20f;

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
