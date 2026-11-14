// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// The dotted Earth-to-Mars trajectory arc with a glowing ship marker. Positions are normalised anchors, so the arc
    /// stretches with the window. Dots behind the ship glow cyan; dots ahead stay dim.
    /// </summary>
    internal sealed class TransitTrajectory
    {
        private const int DotCount = 54;
        private const float DotSize = 9f;
        private const float StrikeDotSize = 18f;
        private static readonly Vector2 Start = new Vector2(0.11f, 0.32f);
        private static readonly Vector2 Control = new Vector2(0.5f, 1.05f);
        private static readonly Vector2 End = new Vector2(0.89f, 0.32f);
        private static readonly Color DotAhead = Palette.WithAlpha(Palette.MutedText, 0.35f);
        private static readonly Color DotBehind = Palette.WithAlpha(Palette.Cyan, 0.9f);

        private RectTransform area;
        private readonly Image[] dots = new Image[DotCount];
        private RectTransform marker;
        private RectTransform arrow;
        private Image markerGlow;
        private int litCount = -1;

        /// <summary>The marker's glow, for pulsing.</summary>
        public Image MarkerGlow => markerGlow;

        /// <summary>Builds Earth, Mars, the dots and the ship marker inside an area.</summary>
        public void Build(RectTransform parent, float earthSize, float marsSize)
        {
            area = parent;
            var earth = SceneryKit.Planet(area, PlanetKind.Earth, earthSize, 0.02f);
            UIKit.PlaceCentered(earth, Start, Vector2.zero, new Vector2(earthSize, earthSize));
            var mars = SceneryKit.Planet(area, PlanetKind.Mars, marsSize, 0.012f);
            UIKit.PlaceCentered(mars, End, Vector2.zero, new Vector2(marsSize, marsSize));

            for (int i = 0; i < DotCount; i++)
            {
                float t = (i + 0.5f) / DotCount;
                var rt = UIKit.Rect("Dot", area);
                bool strikeDot = Mathf.Abs(t - Balance.StrikeProgress) < 0.5f / DotCount;
                float size = strikeDot ? StrikeDotSize : DotSize;
                UIKit.PlaceCentered(rt, Point(t), Vector2.zero, new Vector2(size, size));
                var img = rt.gameObject.AddComponent<Image>();
                img.sprite = strikeDot ? ProcTex.Ring : ProcTex.Circle;
                img.raycastTarget = false;
                dots[i] = img;
            }

            marker = UIKit.Rect("Ship Marker", area);
            UIKit.PlaceCentered(marker, Start, Vector2.zero, new Vector2(30f, 30f));
            var glowRt = UIKit.Rect("Glow", marker);
            UIKit.PlaceCentered(glowRt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110f, 110f));
            markerGlow = glowRt.gameObject.AddComponent<Image>();
            markerGlow.sprite = ProcTex.GlowCircle;
            markerGlow.color = Palette.WithAlpha(Palette.Cyan, 0.8f);
            markerGlow.raycastTarget = false;
            arrow = UIKit.Rect("Arrow", marker);
            UIKit.PlaceCentered(arrow, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 34f));
            var arrowImg = arrow.gameObject.AddComponent<Image>();
            arrowImg.sprite = ProcTex.Triangle;
            arrowImg.color = Palette.Text;
            arrowImg.raycastTarget = false;
        }

        /// <summary>Normalised point on the arc for t in 0..1 (quadratic Bezier).</summary>
        public static Vector2 Point(float t)
        {
            float u = 1f - t;
            return u * u * Start + 2f * u * t * Control + t * t * End;
        }

        /// <summary>Moves the ship marker and lights the dots behind it.</summary>
        public void SetProgress(float progress)
        {
            if (marker == null) return;
            float p = Mathf.Clamp01(progress);
            var pos = Point(p);
            marker.anchorMin = marker.anchorMax = pos;

            // Point the arrow along the arc, correcting for the area's aspect ratio.
            var size = area.rect.size;
            var tangent = 2f * (1f - p) * (Control - Start) + 2f * p * (End - Control);
            float angle = Mathf.Atan2(tangent.y * size.y, tangent.x * size.x) * Mathf.Rad2Deg - 90f;
            arrow.localRotation = Quaternion.Euler(0f, 0f, angle);

            int lit = Mathf.FloorToInt(p * DotCount);
            if (lit == litCount) return;
            litCount = lit;
            for (int i = 0; i < DotCount; i++)
            {
                bool strikeDot = dots[i].sprite == ProcTex.Ring;
                dots[i].color = strikeDot ? Palette.WithAlpha(Palette.Danger, 0.8f) : i < lit ? DotBehind : DotAhead;
            }
        }
    }
}
