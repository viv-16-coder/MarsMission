// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// Coder1 layout helper: positions are given in 1920x1080 reference pixels measured from the top-left corner,
    /// and converted to anchors so every region stretches with the browser window.
    /// </summary>
    internal static class C1Layout
    {
        /// <summary>
        /// A 1920x1080 stage centred in the screen root and scaled uniformly to fit the window. Build fixed layouts
        /// inside it; keep full-screen backgrounds and vignettes on the root.
        /// </summary>
        public static RectTransform Stage(RectTransform root)
        {
            var stage = UIKit.Rect("Stage", root);
            UIKit.PlaceCentered(stage, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Style.ReferenceWidth, Style.ReferenceHeight));
            stage.gameObject.AddComponent<C1StageFitter>();
            return stage;
        }

        /// <summary>Anchors (xMin, yMin, xMax, yMax) for a reference-pixel box.</summary>
        public static Vector4 Anchors(float left, float top, float right, float bottom) => new Vector4(
            left / Style.ReferenceWidth, 1f - bottom / Style.ReferenceHeight,
            right / Style.ReferenceWidth, 1f - top / Style.ReferenceHeight);

        /// <summary>An empty region stretched over a reference-pixel box.</summary>
        public static RectTransform Region(Transform parent, string name, float left, float top, float right, float bottom) =>
            UIKit.Anchor(UIKit.Rect(name, parent), Anchors(left, top, right, bottom));

        /// <summary>A glass panel stretched over a reference-pixel box.</summary>
        public static Image Glass(Transform parent, float left, float top, float right, float bottom) =>
            UIKit.GlassPanel(parent, Anchors(left, top, right, bottom));

        /// <summary>Places a fixed-size rect inside its parent, measured from the parent's top-left corner.</summary>
        public static RectTransform TopLeft(RectTransform rt, float x, float y, float width, float height) =>
            UIKit.Place(rt, new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(width, height));

        /// <summary>A small uppercase section caption at the top-left of a panel.</summary>
        public static UILabel Caption(Transform parent, string text, float x = Style.Padding, float y = 16f, float width = 600f)
        {
            var label = UIKit.Label(parent, text, Style.SmallSize, Palette.Cyan, true, TextAnchor.UpperLeft);
            TopLeft(label.Rect, x, y, width, 28f);
            return label;
        }
    }
}
