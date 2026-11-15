// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// Draws the launch rocket from layered shapes: an ogive nose that matches the body width, a plated body with
    /// panel lines, rivets and a hazard band, a lit porthole, attached fins and boosters, and an engine bell with a
    /// heat glow. Light, Heavy and Super Heavy have different silhouettes. Everything keeps a fixed aspect: the
    /// root is sized once and only ever scaled uniformly.
    /// </summary>
    public static class ShipPainter
    {
        private static readonly Color Hull = new Color(0.86f, 0.82f, 0.74f);
        private static readonly Color HullLight = new Color(0.97f, 0.94f, 0.88f);
        private static readonly Color HullShade = new Color(0.16f, 0.2f, 0.36f);
        private static readonly Color Metal = new Color(0.42f, 0.43f, 0.5f);
        private static readonly Color DarkMetal = new Color(0.2f, 0.22f, 0.3f);
        private static readonly Color Seam = new Color(0.1f, 0.12f, 0.22f, 0.55f);

        /// <summary>0 light, 1 heavy, 2 super heavy, from the chosen rocket (heavy when none is chosen).</summary>
        public static int ClassOf(string rocketId)
        {
            if (string.IsNullOrEmpty(rocketId)) return 1;
            string id = rocketId.ToLowerInvariant();
            return id.Contains("super") ? 2 : id.Contains("light") ? 0 : 1;
        }

        /// <summary>Builds the rocket with its pivot at the bottom centre. Returns the same rig the old ship used.</summary>
        public static ShipRig Build(Transform parent, float height, string rocketId)
        {
            int cls = ClassOf(rocketId);
            float w = height * (cls == 2 ? 0.2f : cls == 0 ? 0.2f : 0.22f);
            var root = UIKit.Rect("Ship", parent);
            root.pivot = new Vector2(0.5f, 0f);
            root.sizeDelta = new Vector2(w * 3.2f, height);

            float bellH = height * 0.07f;
            float noseH = height * (cls == 0 ? 0.24f : 0.2f);
            float bodyH = height - bellH - noseH;
            float bodyY = bellH;

            // Fins and boosters sit behind the body so they read as attached.
            Fin(root, -1f, w, bodyY, height * 0.2f);
            Fin(root, 1f, w, bodyY, height * 0.2f);
            if (cls >= 1)
            {
                Booster(root, -1f, w, bodyY, bodyH * (cls == 2 ? 0.7f : 0.56f), height);
                Booster(root, 1f, w, bodyY, bodyH * (cls == 2 ? 0.7f : 0.56f), height);
            }

            // Engine bell with heat glow.
            Box(root, "Engine Glow", ProcTex.GlowCircle, 0f, -bellH * 0.6f, w * 1.5f, bellH * 2.4f, new Color(1f, 0.55f, 0.25f, 0.35f));
            Rounded(root, "Engine Bell", 0f, 0f, w * 0.62f, bellH + 6f, DarkMetal, 5f);
            Rounded(root, "Bell Lip", 0f, 0f, w * 0.72f, bellH * 0.3f, Metal, 3f);

            // Nose: a tall ellipse whose lower half hides behind the body, giving an ogive that matches the width.
            var nose = Box(root, "Nose", ProcTex.LargeCircle, 0f, bodyY + bodyH - noseH, w, noseH * 2f, Hull);
            Box(nose.transform, "Nose Shade", ProcTex.LargeCircle, w * 0.2f, 0f, w * 0.6f, noseH * 2f, Palette.WithAlpha(HullShade, 0.22f));
            Rounded(root, "Nose Tip", 0f, bodyY + bodyH + noseH - height * 0.035f, w * 0.14f, height * 0.05f, Palette.Rust, w * 0.07f);

            // Body.
            var body = Rounded(root, "Body", 0f, bodyY, w, bodyH, Hull, 4f);
            var bt = body.rectTransform;
            Strip(bt, "Shade", 0.7f, 1f, Palette.WithAlpha(HullShade, 0.3f));
            Strip(bt, "Core Shade", 0.86f, 1f, Palette.WithAlpha(HullShade, 0.25f));
            Strip(bt, "Specular", 0.12f, 0.2f, Palette.WithAlpha(HullLight, 0.7f));
            Strip(bt, "Rim Light", 0f, 0.035f, new Color(1f, 0.86f, 0.66f, 0.8f));
            int segments = cls == 2 ? 4 : 3;
            for (int i = 1; i <= segments; i++)
            {
                float y = bodyH * i / (segments + 1f);
                Line(bt, "Panel Line", y, w, 2f, Seam);
                Line(bt, "Panel Highlight", y - 2f, w, 1f, new Color(1f, 1f, 1f, 0.35f));
                for (int r = 0; r < 5; r++)
                    Dot(bt, w * (0.12f + r * 0.19f), y + 6f, 3f, Seam);
            }
            // Hazard band and accent bands.
            float bandY = bodyH * 0.1f;
            Line(bt, "Hazard Band", bandY, w, bodyH * 0.045f, Palette.Amber);
            for (int i = 0; i < 6; i++)
                Dot(bt, w * (0.08f + i * 0.17f), bandY, bodyH * 0.045f, new Color(0.1f, 0.1f, 0.14f, 0.85f), false);
            Line(bt, "Accent Band", bodyH * 0.2f, w, bodyH * 0.03f, Palette.BurntOrange);
            Line(bt, "Top Band", bodyH - bodyH * 0.03f, w, bodyH * 0.03f, Palette.Rust);
            // Weathering: a few soft scorch marks.
            for (int i = 0; i < 5; i++)
                Box(bt, "Weathering", ProcTex.GlowCircle, (i * 0.37f % 1f - 0.5f) * w * 0.7f, bodyH * (0.14f + i * 0.17f), w * 0.5f, bodyH * 0.08f,
                    new Color(0.2f, 0.16f, 0.14f, 0.1f), true);

            // Lit porthole.
            var window = UIKit.Rect("Window", bt);
            UIKit.PlaceCentered(window, new Vector2(0.5f, 0.78f), Vector2.zero, Vector2.one * w * 0.5f);
            var frame = window.gameObject.AddComponent<Image>();
            frame.sprite = ProcTex.Circle; frame.color = DarkMetal; frame.raycastTarget = false;
            var glass = UIKit.AddImage(window, "Glass", ProcTex.Circle, new Color(0.98f, 0.82f, 0.5f));
            UIKit.Stretch(glass.rectTransform, 4f, 4f, 4f, 4f);
            var glint = UIKit.AddImage(window, "Glass Highlight", ProcTex.GlowCircle, new Color(1f, 1f, 1f, 0.55f));
            UIKit.Stretch(glint.rectTransform, w * 0.08f, w * 0.22f, w * 0.2f, w * 0.06f);
            var glow = UIKit.AddImage(window, "Window Glow", ProcTex.GlowCircle, new Color(1f, 0.8f, 0.45f, 0.3f));
            UIKit.Stretch(glow.rectTransform, -w * 0.2f, -w * 0.2f, -w * 0.2f, -w * 0.2f);

            var nozzle = UIKit.Rect("Engine Point", root);
            UIKit.Place(nozzle, new Vector2(0.5f, 0f), Vector2.zero, Vector2.one * 4f);
            root.gameObject.AddComponent<UniformScaleGuard>();
            return new ShipRig { Root = root, Engine = nozzle, Window = window };
        }

        private static void Fin(RectTransform root, float side, float w, float y, float h)
        {
            // A swept fin: a rounded plate leaning outwards, tucked behind the body.
            var fin = Rounded(root, "Fin", side * w * 0.56f, y - 2f, w * 0.34f, h, Palette.Rust, 6f);
            fin.rectTransform.pivot = new Vector2(0.5f, 0f);
            fin.rectTransform.localEulerAngles = new Vector3(0f, 0f, -side * 22f);
            var edge = Rounded(fin.rectTransform, "Fin Edge", 0f, 0f, w * 0.1f, h, Palette.BurntOrange, 4f);
            edge.rectTransform.anchorMin = edge.rectTransform.anchorMax = new Vector2(side > 0f ? 1f : 0f, 0f);
            edge.rectTransform.pivot = new Vector2(side > 0f ? 1f : 0f, 0f);
            edge.rectTransform.anchoredPosition = Vector2.zero;
        }

        private static void Booster(RectTransform root, float side, float w, float y, float h, float height)
        {
            float bw = w * 0.42f;
            float x = side * (w * 0.5f + bw * 0.46f);
            Box(root, "Booster Glow", ProcTex.GlowCircle, x, y - height * 0.04f, bw * 1.6f, height * 0.1f, new Color(1f, 0.55f, 0.25f, 0.3f));
            Rounded(root, "Booster Bell", x, y - height * 0.012f, bw * 0.6f, height * 0.05f, DarkMetal, 4f);
            Box(root, "Booster Nose", ProcTex.LargeCircle, x, y + h - bw * 0.9f, bw, bw * 1.8f, Hull);
            var b = Rounded(root, "Booster", x, y + height * 0.02f, bw, h - height * 0.02f, Hull, 4f);
            Strip(b.rectTransform, "Shade", side > 0f ? 0.55f : 0.75f, 1f, Palette.WithAlpha(HullShade, 0.32f));
            Strip(b.rectTransform, "Specular", 0.14f, 0.26f, Palette.WithAlpha(HullLight, 0.6f));
            Line(b.rectTransform, "Tank Band", h * 0.3f, bw, h * 0.05f, Palette.BurntOrange);
            Line(b.rectTransform, "Tank Band", h * 0.62f, bw, h * 0.05f, Palette.BurntOrange);
            Line(b.rectTransform, "Strut", h * 0.46f, bw, 3f, Seam);
        }

        private static Image Rounded(Transform parent, string name, float x, float y, float w, float h, Color color, float radius)
        {
            var rt = UIKit.Rect(name, parent);
            UIKit.Place(rt, new Vector2(0.5f, 0f), new Vector2(x, y), new Vector2(w, h));
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color; img.raycastTarget = false;
            UIKit.MakeRounded(img, ProcTex.RoundedFill, Mathf.Max(1f, radius));
            return img;
        }

        private static Image Box(Transform parent, string name, Sprite sprite, float x, float y, float w, float h, Color color, bool centred = false)
        {
            var rt = UIKit.Rect(name, parent);
            UIKit.Place(rt, new Vector2(0.5f, 0f), new Vector2(x, y), new Vector2(w, h));
            if (centred) rt.pivot = new Vector2(0.5f, 0.5f);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite; img.color = color; img.raycastTarget = false;
            return img;
        }

        /// <summary>A full-height vertical strip between two fractions of the parent's width.</summary>
        private static void Strip(RectTransform parent, string name, float x0, float x1, Color color)
        {
            var rt = UIKit.Rect(name, parent);
            rt.anchorMin = new Vector2(x0, 0f); rt.anchorMax = new Vector2(x1, 1f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color; img.raycastTarget = false;
        }

        private static void Line(RectTransform parent, string name, float y, float w, float h, Color color)
        {
            var rt = UIKit.Rect(name, parent);
            UIKit.Place(rt, new Vector2(0.5f, 0f), new Vector2(0f, y), new Vector2(w, h));
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color; img.raycastTarget = false;
        }

        private static void Dot(RectTransform parent, float x, float y, float size, Color color, bool round = true)
        {
            var rt = UIKit.Rect(round ? "Rivet" : "Hazard Mark", parent);
            UIKit.Place(rt, new Vector2(0f, 0f), new Vector2(x, y), new Vector2(round ? size : size * 0.6f, size));
            var img = rt.gameObject.AddComponent<Image>();
            if (round) img.sprite = ProcTex.Circle;
            img.color = color; img.raycastTarget = false;
            if (!round) rt.localEulerAngles = new Vector3(0f, 0f, -30f);
        }
    }
}
