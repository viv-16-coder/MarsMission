// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>Small drawing helpers for world scenes: everything is placed from the parent's bottom-left corner.</summary>
    public static class Draw
    {
        /// <summary>An empty rect at (x, y) from the parent's bottom-left, with its pivot at its own bottom-left.</summary>
        public static RectTransform Node(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = UIKit.Rect(name, parent);
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>A rounded box.</summary>
        public static Image Box(Transform parent, string name, float x, float y, float w, float h, Color color, float radius = 6f)
        {
            var rt = Node(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            UIKit.MakeRounded(img, ProcTex.RoundedFill, Mathf.Max(1f, radius));
            return img;
        }

        /// <summary>A sprite image (circle, glow, triangle, ring).</summary>
        public static Image Shape(Transform parent, string name, Sprite sprite, float x, float y, float w, float h, Color color)
        {
            var rt = Node(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>A vertical gradient rectangle (top colour to bottom colour).</summary>
        public static RawImage Gradient(Transform parent, string name, float x, float y, float w, float h, Color top, Color bottom)
        {
            var rt = Node(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<RawImage>();
            img.texture = GradientTex(top, bottom);
            img.raycastTarget = false;
            return img;
        }

        private static readonly System.Collections.Generic.Dictionary<long, Texture2D> gradients = new System.Collections.Generic.Dictionary<long, Texture2D>();

        /// <summary>Cached 2 x 64 vertical gradient texture.</summary>
        public static Texture2D GradientTex(Color top, Color bottom)
        {
            Color32 a = top, b = bottom;
            long key = ((long)(a.r << 24 | a.g << 16 | a.b << 8 | a.a) << 32) ^ (uint)(b.r << 24 | b.g << 16 | b.b << 8 | b.a);
            if (gradients.TryGetValue(key, out var t) && t != null) return t;
            t = ProcTex.GradientVertical(64, top, bottom);
            gradients[key] = t;
            return t;
        }

        /// <summary>A text label in a box at (x, y) from the bottom-left.</summary>
        public static UILabel Text(Transform parent, string text, float x, float y, float w, float h, float size, Color color,
            bool bold = false, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var label = UIKit.Label(parent, text, size, color, bold, align);
            var rt = label.Rect;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return label;
        }

        /// <summary>Colour helpers: darker or lighter by a factor.</summary>
        public static Color Shade(Color c, float f) => new Color(c.r * f, c.g * f, c.b * f, c.a);
        public static Color Mix(Color a, Color b, float t) => Color.Lerp(a, b, t);
    }
}
