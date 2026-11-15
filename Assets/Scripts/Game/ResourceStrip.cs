// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>The six mission resources from the challenge brief.</summary>
    public enum ResourceKind { Mass, Power, Budget, Data, Comms, Time }

    /// <summary>
    /// The shared six-resource HUD strip: Mass, Power, Budget, Data, Communications, Time. Each tile has an icon,
    /// a colour, a smooth bar, a readout, a pulsing warning state and a "Why this matters" tooltip.
    /// Call Set() when values change and Tick() every frame.
    /// </summary>
    public sealed class ResourceStrip
    {
        private const int Count = 6;
        private const float Gap = 10f;
        private const float BarHeight = 8f;
        private const float WarnPulseSpeed = 2.4f;
        private const string Why = "Why this matters: ";

        private static readonly string[] Names = { "MASS", "POWER", "BUDGET", "DATA", "COMMS", "TIME" };
        private static readonly string[] Codes = { "KG", "PW", "$", "DT", "CM", "T" };
        private static readonly string[] ArtNames = { "icon_mass", "icon_power", "icon_budget", "icon_data", "icon_comms", "icon_time" };
        private static readonly string[] Tips =
        {
            "every kilogram must be lifted by the rocket. A ship heavier than the rocket's capacity cannot launch.",
            "instruments, heaters and radios all draw power. Mars gets about 43 percent of Earth's sunlight.",
            "every part costs money. What you save is margin; what you spend is capability.",
            "science only counts when the data reaches Earth. Instruments generate it; the antenna must return it.",
            "the antenna sets how much data each pass can send, and signals take minutes to cross space.",
            "launch windows, travel days and sols on Mars are limited, and supplies drain every day."
        };
        private static readonly Color[] Colors =
        {
            Palette.MarsOrange, Palette.Amber, Palette.Success, Palette.Cyan, new Color(0.62f, 0.72f, 1f), Palette.Text
        };

        private sealed class Tile
        {
            public RectTransform Fill;
            public Image FillImage;
            public Image Border;
            public UILabel Readout;
            public UILabel Name;
            public float Target;
            public float Shown;
            public bool Warning;
            public bool Critical;
            public string Text;
        }

        private readonly Tile[] tiles = new Tile[Count];
        private float time;

        /// <summary>Builds the six tiles as a grid filling the parent (columns 6 = one row, 3 = two rows, 1 = a column).</summary>
        public void Build(RectTransform parent, int columns)
        {
            columns = Mathf.Clamp(columns, 1, Count);
            int rows = Mathf.CeilToInt((float)Count / columns);
            for (int i = 0; i < Count; i++)
            {
                int col = i % columns;
                int row = i / columns;
                var rt = UIKit.Rect("Resource " + Names[i], parent);
                rt.anchorMin = new Vector2((float)col / columns, 1f - (float)(row + 1) / rows);
                rt.anchorMax = new Vector2((float)(col + 1) / columns, 1f - (float)row / rows);
                rt.offsetMin = new Vector2(Gap * 0.5f, Gap * 0.5f);
                rt.offsetMax = new Vector2(-Gap * 0.5f, -Gap * 0.5f);
                tiles[i] = BuildTile(rt, i);
            }
        }

        private static Tile BuildTile(RectTransform rt, int i)
        {
            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = Palette.WithAlpha(Palette.SpaceNavy, 0.55f);
            bg.raycastTarget = true;
            UIKit.MakeRounded(bg, ProcTex.RoundedFill, 10f);
            var border = UIKit.AddBorder(rt, Palette.WithAlpha(Colors[i], 0.45f), 10f);
            UIKit.Tooltip(rt.gameObject, Why + Tips[i]);

            var icon = UIKit.Rect("Icon", rt);
            UIKit.Place(icon, new Vector2(0f, 0.5f), new Vector2(10f, 5f), new Vector2(36f, 36f));
            var art = ProcTex.Override(ArtNames[i]);
            if (art != null)
            {
                UIKit.AddImage(icon, "Art", art, Color.white).preserveAspect = true;
            }
            else
            {
                UIKit.AddImage(icon, "Badge", ProcTex.Circle, Palette.WithAlpha(Colors[i], 0.2f));
                UIKit.AddImage(icon, "Ring", ProcTex.Ring, Colors[i]);
                UIKit.Label(icon, Codes[i], 14f, Colors[i], true, TextAnchor.MiddleCenter);
            }

            var name = UIKit.Label(rt, Names[i], 15f, Colors[i], true, TextAnchor.UpperLeft);
            UIKit.Stretch(name.Rect, 54f, 0f, 6f, 3f);
            var readout = UIKit.Label(rt, "-", 17f, Palette.Text, true, TextAnchor.LowerLeft);
            UIKit.Stretch(readout.Rect, 54f, BarHeight + 5f, 6f, 26f);
            readout.AutoSize();

            var track = UIKit.Rect("Track", rt);
            track.anchorMin = new Vector2(0f, 0f);
            track.anchorMax = new Vector2(1f, 0f);
            track.pivot = new Vector2(0.5f, 0f);
            track.offsetMin = new Vector2(10f, 6f);
            track.offsetMax = new Vector2(-10f, 6f + BarHeight);
            var trackImg = track.gameObject.AddComponent<Image>();
            trackImg.color = Palette.BarTrack;
            trackImg.raycastTarget = false;
            UIKit.MakeRounded(trackImg, ProcTex.RoundedFill, 4f);

            var fill = UIKit.Rect("Fill", track);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            var fillImg = fill.gameObject.AddComponent<Image>();
            fillImg.color = Colors[i];
            fillImg.raycastTarget = false;
            UIKit.MakeRounded(fillImg, ProcTex.RoundedFill, 4f);

            return new Tile { Fill = fill, FillImage = fillImg, Border = border, Readout = readout, Name = name };
        }

        /// <summary>Sets a resource's bar (0..1), readout text and warning state.</summary>
        public void Set(ResourceKind kind, float fraction, string readout, bool warning = false)
        {
            var t = tiles[(int)kind];
            if (t == null) return;
            t.Target = Mathf.Clamp01(fraction);
            t.Warning = warning;
            if (t.Text == readout) return;
            t.Text = readout;
            t.Readout.Text = readout;
        }

        /// <summary>Marks a resource as most critical for the chosen objective (brighter border and a KEY tag).</summary>
        public void SetCritical(ResourceKind kind, bool critical)
        {
            var t = tiles[(int)kind];
            if (t == null || t.Critical == critical) return;
            t.Critical = critical;
            t.Name.Text = Names[(int)kind] + (critical ? "  · KEY" : string.Empty);
        }

        /// <summary>Animates bars and warning pulses.</summary>
        public void Tick(float dt)
        {
            time += dt;
            float k = 1f - Mathf.Exp(-Style.UiSharpness * 0.6f * dt);
            float wave = 0.5f + 0.5f * Mathf.Sin(time * WarnPulseSpeed * Mathf.PI * 2f);
            for (int i = 0; i < Count; i++)
            {
                var t = tiles[i];
                if (t == null) continue;
                t.Shown = Mathf.Abs(t.Shown - t.Target) < 0.001f ? t.Target : Mathf.Lerp(t.Shown, t.Target, k);
                t.Fill.anchorMax = new Vector2(t.Shown, 1f);
                var baseColor = Colors[i];
                t.FillImage.color = t.Warning ? Color.Lerp(baseColor, Palette.Danger, 0.5f + 0.5f * wave) : baseColor;
                t.Readout.Color = t.Warning ? Palette.Danger : Palette.Text;
                float borderAlpha = t.Warning ? 0.5f + 0.5f * wave : t.Critical ? 0.6f + 0.4f * wave : 0.45f;
                t.Border.color = Palette.WithAlpha(t.Warning ? Palette.Danger : t.Critical ? Palette.Amber : baseColor, borderAlpha);
            }
        }
    }
}
