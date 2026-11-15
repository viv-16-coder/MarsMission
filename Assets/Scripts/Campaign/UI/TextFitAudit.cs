// AI-assisted: Claude Code
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LegacyText = UnityEngine.UI.Text;

namespace MarsMission
{
    /// <summary>
    /// Dev tool (F9 or the DEV menu): checks every visible text element for overflow, overlap, small sizes and low
    /// contrast. Results go to the Console and, in the Editor, to Logs/TextAudit.txt. It audits what is on screen
    /// now, so run it on each screen and state (pass append = true to keep earlier results in the file).
    /// </summary>
    public static class TextFitAudit
    {
        private const float Tolerance = 2f;
        private const float MinSize = 18f;
        private const float BodyContrast = 4.5f;
        private const float LargeContrast = 3f;
        private const float LargeTextSize = 30f;
        private const float MinVisibleAlpha = 0.08f;
        private const float BackingAlpha = 0.3f;
        private const int SnippetLength = 36;

        private struct Item
        {
            public Graphic Graphic;
            public RectTransform Rt;
            public string Text;
            public float Size;
            public Vector2 Needed;
            public bool AutoSize;
            public Rect Bounds;   // bounds of the drawn text in canvas-root space
            public Transform Group; // overlay or layer this text belongs to
        }

        private static readonly Vector3[] corners = new Vector3[4];

        private const float MinPanelPadding = 16f;

        /// <summary>
        /// Smallest distance (in the panel's own units) from the drawn text to the border of the nearest panel or
        /// card behind it. Buttons, chips and small tiles are not panels. Returns a large number when there is none.
        /// </summary>
        private static float PanelGap(Item it)
        {
            Transform p = it.Rt.parent;
            RectTransform panel = null;
            while (p != null)
            {
                var img = p.GetComponent<Image>();
                var prt = p as RectTransform;
                if (p.GetComponent<KitButton>() != null) return 999f;
                if (img != null && prt != null && img.type == Image.Type.Sliced && img.color.a >= 0.5f &&
                    prt.rect.width >= 300f && prt.rect.height >= 120f) { panel = prt; break; }
                if (p.GetComponent<Canvas>() != null) break;
                p = p.parent;
            }
            if (panel == null) return 999f;
            Vector3 min, max;
            var tmp = it.Graphic as TextMeshProUGUI;
            if (tmp != null) { var b = tmp.textBounds; if (b.size.x <= 0f) return 999f; min = b.min; max = b.max; }
            else { var r = it.Rt.rect; min = r.min; max = r.max; }
            Vector3 a = panel.InverseTransformPoint(it.Rt.TransformPoint(min));
            Vector3 c = panel.InverseTransformPoint(it.Rt.TransformPoint(max));
            var pr = panel.rect;
            float gap = Mathf.Min(Mathf.Min(a.x - pr.xMin, pr.xMax - c.x), Mathf.Min(a.y - pr.yMin, pr.yMax - c.y));
            return gap;
        }

        /// <summary>Audits the text that is visible now. Returns the number of findings.</summary>
        public static int Run() => Run(false);

        /// <summary>Audits the text that is visible now; append keeps earlier results in Logs/TextAudit.txt.</summary>
        public static int Run(bool append)
        {
            var items = new List<Item>(256);
            Transform canvasRoot = null;
            var tmps = Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None);
            for (int i = 0; i < tmps.Length; i++)
            {
                var t = tmps[i];
                if (!Usable(t, t.text)) continue;
                if (canvasRoot == null && t.canvas != null) canvasRoot = t.canvas.rootCanvas.transform;
                t.ForceMeshUpdate();
                var rt = t.rectTransform;
                float w = rt.rect.width;
                var item = new Item
                {
                    Graphic = t, Rt = rt, Text = t.GetParsedText(), Size = t.fontSize, AutoSize = t.enableAutoSizing,
                    Needed = w > 1f ? t.GetPreferredValues(t.text, w, 0f) : Vector2.zero
                };
                var b = t.textBounds;
                item.Bounds = ToRoot(rt, b.min, b.max, t.canvas);
                items.Add(item);
            }
            var legacy = Object.FindObjectsByType<LegacyText>(FindObjectsSortMode.None);
            for (int i = 0; i < legacy.Length; i++)
            {
                var t = legacy[i];
                if (!Usable(t, t.text)) continue;
                if (canvasRoot == null && t.canvas != null) canvasRoot = t.canvas.rootCanvas.transform;
                var rt = t.rectTransform;
                var item = new Item
                {
                    Graphic = t, Rt = rt, Text = t.text, Size = t.fontSize, AutoSize = t.resizeTextForBestFit,
                    Needed = new Vector2(Mathf.Min(LayoutUtility.GetPreferredWidth(rt), rt.rect.width), LayoutUtility.GetPreferredHeight(rt))
                };
                var r = rt.rect;
                item.Bounds = ToRoot(rt, r.min, r.max, t.canvas);
                items.Add(item);
            }

            var sb = new StringBuilder(2048);
            int findings = 0;
            string screen = ScreenManager.Instance != null && ScreenManager.Instance.Current != null
                ? ScreenManager.Instance.Current.Name : "?";

            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                it.Group = GroupOf(it.Rt, canvasRoot);
                items[i] = it;
                var rect = it.Rt.rect;

                if (!it.AutoSize && rect.width > 1f && rect.height > 1f &&
                    (it.Needed.x > rect.width + Tolerance || it.Needed.y > rect.height + Tolerance))
                {
                    findings++;
                    sb.Append("[OVERFLOW] ").Append(screen).Append('/').Append(Path(it.Rt)).Append(" \"").Append(Snippet(it.Text))
                        .Append("\" needs ").Append(Mathf.CeilToInt(it.Needed.x)).Append('x').Append(Mathf.CeilToInt(it.Needed.y))
                        .Append(", has ").Append(Mathf.FloorToInt(rect.width)).Append('x').Append(Mathf.FloorToInt(rect.height)).Append('\n');
                }
                if (it.Size < MinSize - 0.01f)
                {
                    findings++;
                    sb.Append("[SIZE] ").Append(screen).Append('/').Append(Path(it.Rt)).Append(" \"").Append(Snippet(it.Text))
                        .Append("\" is ").Append(it.Size.ToString("0.#")).Append(", minimum ").Append(MinSize.ToString("0")).Append('\n');
                }
                float gap = PanelGap(it);
                if (gap < MinPanelPadding - 0.5f)
                {
                    findings++;
                    sb.Append("[PADDING] ").Append(screen).Append('/').Append(Path(it.Rt)).Append(" \"").Append(Snippet(it.Text))
                        .Append("\" is ").Append(gap.ToString("0")).Append(" px from its panel border, minimum ").Append(MinPanelPadding.ToString("0")).Append('\n');
                }
                float ratio = Contrast(it.Graphic);
                float needed = it.Size >= LargeTextSize ? LargeContrast : BodyContrast;
                if (ratio < needed)
                {
                    findings++;
                    sb.Append("[CONTRAST] ").Append(screen).Append('/').Append(Path(it.Rt)).Append(" \"").Append(Snippet(it.Text))
                        .Append("\" is ").Append(ratio.ToString("0.0")).Append(" to 1, needs ").Append(needed.ToString("0.0")).Append('\n');
                }
            }

            for (int i = 0; i < items.Count; i++)
            {
                var a = items[i];
                if (a.Bounds.width <= 0f || a.Bounds.height <= 0f) continue;
                for (int j = i + 1; j < items.Count; j++)
                {
                    var b = items[j];
                    if (a.Group != b.Group || b.Bounds.width <= 0f || b.Bounds.height <= 0f) continue;
                    if (a.Rt.IsChildOf(b.Rt) || b.Rt.IsChildOf(a.Rt)) continue;
                    float ox = Mathf.Min(a.Bounds.xMax, b.Bounds.xMax) - Mathf.Max(a.Bounds.xMin, b.Bounds.xMin);
                    float oy = Mathf.Min(a.Bounds.yMax, b.Bounds.yMax) - Mathf.Max(a.Bounds.yMin, b.Bounds.yMin);
                    if (ox <= Tolerance || oy <= Tolerance) continue;
                    findings++;
                    sb.Append("[OVERLAP] ").Append(screen).Append('/').Append(Path(a.Rt)).Append(" \"").Append(Snippet(a.Text))
                        .Append("\" and ").Append(Path(b.Rt)).Append(" \"").Append(Snippet(b.Text)).Append("\" by ")
                        .Append(Mathf.RoundToInt(ox)).Append('x').Append(Mathf.RoundToInt(oy)).Append('\n');
                }
            }

            string summary = "Text audit: " + findings + " findings (" + screen + ", " + items.Count + " texts" +
                             (GameSettings.LargeText ? ", Large text" : string.Empty) + ")";
            if (findings > 0) Debug.LogWarning("[MarsMission] " + summary + "\n" + sb);
            else Debug.Log("[MarsMission] " + summary);
            WriteFile(summary + "\n" + sb, append);
            UIKit.Toast(summary);
            return findings;
        }

        private static void WriteFile(string text, bool append)
        {
#if UNITY_EDITOR
            try
            {
                string dir = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath) ?? ".", "Logs");
                System.IO.Directory.CreateDirectory(dir);
                string path = System.IO.Path.Combine(dir, "TextAudit.txt");
                if (append) System.IO.File.AppendAllText(path, text + "\n");
                else System.IO.File.WriteAllText(path, text + "\n");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[MarsMission] Text audit could not write its file: " + e.Message);
            }
#endif
        }

        private static bool Usable(Graphic g, string text)
        {
            if (g == null || !g.isActiveAndEnabled || string.IsNullOrWhiteSpace(text)) return false;
            if (g.canvas == null) return false;
            float alpha = g.color.a;
            for (Transform t = g.transform; t != null; t = t.parent)
            {
                var group = t.GetComponent<CanvasGroup>();
                if (group != null) alpha *= group.alpha;
                if (t.localScale.x == 0f || t.localScale.y == 0f) return false;
            }
            return alpha > MinVisibleAlpha;
        }

        /// <summary>Bounds (given in the text's local space) converted to the root canvas's local space.</summary>
        private static Rect ToRoot(RectTransform rt, Vector2 min, Vector2 max, Canvas canvas)
        {
            if (canvas == null || max.x <= min.x || max.y <= min.y) return new Rect(0f, 0f, 0f, 0f);
            var root = canvas.rootCanvas.transform;
            corners[0] = root.InverseTransformPoint(rt.TransformPoint(new Vector3(min.x, min.y, 0f)));
            corners[1] = root.InverseTransformPoint(rt.TransformPoint(new Vector3(max.x, max.y, 0f)));
            float x0 = Mathf.Min(corners[0].x, corners[1].x), x1 = Mathf.Max(corners[0].x, corners[1].x);
            float y0 = Mathf.Min(corners[0].y, corners[1].y), y1 = Mathf.Max(corners[0].y, corners[1].y);
            return new Rect(x0, y0, x1 - x0, y1 - y0);
        }

        /// <summary>
        /// The overlay a text belongs to: the second level under the canvas (for example Popups/Pause Menu), so text on
        /// a pop-up is never compared with the screen it covers.
        /// </summary>
        private static Transform GroupOf(Transform t, Transform canvasRoot)
        {
            Transform child = t, grandChild = t;
            while (child.parent != null && child.parent != canvasRoot)
            {
                grandChild = child;
                child = child.parent;
            }
            return grandChild == child ? child : grandChild;
        }

        private static string Path(Transform t)
        {
            string a = t.name;
            if (t.parent != null) a = t.parent.name + "/" + a;
            if (t.parent != null && t.parent.parent != null) a = t.parent.parent.name + "/" + a;
            return a;
        }

        private static string Snippet(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            text = text.Replace('\n', ' ');
            return text.Length <= SnippetLength ? text : text.Substring(0, SnippetLength) + "...";
        }

        /// <summary>Contrast ratio of a text against its nearest solid-ish backing image (blended over night navy).</summary>
        private static float Contrast(Graphic text)
        {
            Color bg = Palette.NightNavy;
            for (Transform t = text.transform.parent; t != null; t = t.parent)
            {
                var img = t.GetComponent<Image>();
                if (img == null || !img.enabled || img.color.a < BackingAlpha) continue;
                bg = Color.Lerp(Palette.NightNavy, img.color, img.color.a);
                break;
            }
            Color fg = Color.Lerp(bg, text.color, text.color.a);
            float l1 = Luminance(fg), l2 = Luminance(bg);
            if (l1 < l2) { float s = l1; l1 = l2; l2 = s; }
            return (l1 + 0.05f) / (l2 + 0.05f);
        }

        private static float Luminance(Color c) => 0.2126f * Channel(c.r) + 0.7152f * Channel(c.g) + 0.0722f * Channel(c.b);

        private static float Channel(float v) => v <= 0.03928f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
    }
}
