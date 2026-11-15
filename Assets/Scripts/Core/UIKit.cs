// AI-assisted: Claude Code
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LegacyText = UnityEngine.UI.Text;

namespace MarsMission
{
    /// <summary>Button looks.</summary>
    public enum ButtonStyle { Primary, Secondary, Danger, Ghost }

    /// <summary>
    /// A text element that is TextMeshPro when TMP resources are imported, and legacy UI Text otherwise.
    /// The rest of the code never needs to know which one it is.
    /// </summary>
    public sealed class UILabel
    {
        private readonly TextMeshProUGUI tmp;
        private readonly LegacyText legacy;

        /// <summary>The label's RectTransform.</summary>
        public RectTransform Rect { get; }

        /// <summary>The underlying Graphic (for tweens, pulses and raycast settings).</summary>
        public Graphic Graphic => tmp != null ? tmp : (Graphic)legacy;

        internal UILabel(RectTransform rect, TextMeshProUGUI tmp, LegacyText legacy)
        {
            Rect = rect;
            this.tmp = tmp;
            this.legacy = legacy;
        }

        public string Text
        {
            get => tmp != null ? tmp.text : legacy.text;
            set
            {
                value = UIKit.Rich(value);
                if (tmp != null) { tmp.maxVisibleCharacters = AllCharacters; tmp.text = value; }
                else legacy.text = value;
            }
        }

        public Color Color
        {
            get => Graphic.color;
            set => Graphic.color = value;
        }

        private const int AllCharacters = 99999;
        private float baseSize;

        /// <summary>
        /// Design size on the 1920x1080 stage. The rendered size is scaled by the Large text setting and never
        /// drops below <see cref="Style.MinSize"/>.
        /// </summary>
        public float Size
        {
            get => baseSize > 0f ? baseSize : (tmp != null ? tmp.fontSize : legacy.fontSize);
            set
            {
                baseSize = value;
                float rendered = Mathf.Max(Style.MinSize, value * GameSettings.TextScale);
                if (tmp != null) tmp.fontSize = rendered; else legacy.fontSize = Mathf.RoundToInt(rendered);
            }
        }

        /// <summary>The size actually drawn (after Large text and the minimum).</summary>
        public float RenderedSize => tmp != null ? tmp.fontSize : legacy.fontSize;

        /// <summary>True when this label is TextMeshPro (supports revealing characters without re-layout).</summary>
        public bool IsTmp => tmp != null;

        /// <summary>Number of visible characters in the current text (rich-text tags excluded).</summary>
        public int CharacterCount
        {
            get
            {
                if (tmp == null) return legacy.text != null ? legacy.text.Length : 0;
                tmp.ForceMeshUpdate();
                return tmp.textInfo != null ? tmp.textInfo.characterCount : 0;
            }
        }

        /// <summary>Shows only the first n characters without changing the layout (TextMeshPro only).</summary>
        public void SetVisibleCharacters(int n)
        {
            if (tmp != null) tmp.maxVisibleCharacters = n;
        }

        /// <summary>Lets the text shrink (never below the minimum size) to fit its rectangle.</summary>
        public void AutoSize(float min = Style.MinSize)
        {
            if (tmp != null)
            {
                tmp.fontSizeMax = tmp.fontSize;
                tmp.fontSizeMin = Mathf.Min(min, tmp.fontSize);
                tmp.enableAutoSizing = true;
            }
            else
            {
                legacy.resizeTextMaxSize = legacy.fontSize;
                legacy.resizeTextMinSize = Mathf.RoundToInt(Mathf.Min(min, legacy.fontSize));
                legacy.resizeTextForBestFit = true;
            }
        }

        public bool Bold
        {
            set
            {
                if (tmp != null) tmp.fontStyle = value ? FontStyles.Bold : FontStyles.Normal;
                else legacy.fontStyle = value ? FontStyle.Bold : FontStyle.Normal;
            }
        }

        public TextAnchor Align
        {
            set
            {
                if (tmp != null) tmp.alignment = UIKit.ToTmp(value);
                else legacy.alignment = value;
            }
        }

        /// <summary>Sets only the alpha of the text colour.</summary>
        public void SetAlpha(float alpha) => Color = Palette.WithAlpha(Color, alpha);

        /// <summary>Height the text needs at the label's current width.</summary>
        public float PreferredHeight => tmp != null
            ? tmp.GetPreferredValues(tmp.text, Rect.rect.width, 0f).y
            : LayoutUtility.GetPreferredHeight(Rect);

        /// <summary>Width the text needs on one line.</summary>
        public float PreferredWidth => LayoutUtility.GetPreferredWidth(Rect);
    }

    /// <summary>
    /// Builds all runtime UI: panels, labels, buttons, bars, cards, toasts, typewriter text and tooltips.
    /// Everything uses the generated 9-sliced rounded-rectangle sprites from <see cref="ProcTex"/>.
    /// </summary>
    public static class UIKit
    {
        private const float ToastWidth = 1000f;
        private const float ToastHeight = 92f;
        private const float ToastTopOffset = 110f;
        private const float ToastFadeSeconds = 0.25f;
        private const float ToastSlide = 30f;
        private const float TooltipWidth = 440f;
        private const float TooltipGap = 12f;
        private const string LegacyFontName = "LegacyRuntime.ttf";
        private const string TmpSettingsResource = "TMP Settings";

        private static RectTransform toastLayer;
        private static RectTransform tooltipLayer;
        private static RectTransform activeToast;
        private static Image tooltipPanel;
        private static UILabel tooltipLabel;
        private static UITooltip tooltipOwner;
        private static Font legacyFont;
        private static int tmpState; // 0 unknown, 1 available, 2 missing
        private const string FontFolder = "Fonts/JetBrainsMono-";
        private static Font gameFont;
        private static TMP_FontAsset gameFontAsset;
        private static int gameFontState; // 0 unknown, 1 ready, 2 unavailable

        /// <summary>Resets cached state (used when entering Play mode without a domain reload).</summary>
        public static void ResetStatics()
        {
            toastLayer = null; tooltipLayer = null; activeToast = null;
            tooltipPanel = null; tooltipLabel = null; tooltipOwner = null;
            legacyFont = null; tmpState = 0;
            gameFont = null; gameFontAsset = null; gameFontState = 0;
        }

        /// <summary>Tells the kit where to put toasts and tooltips. Called once by Bootstrap.</summary>
        public static void Configure(RectTransform toasts, RectTransform tooltips)
        {
            toastLayer = toasts;
            tooltipLayer = tooltips;
        }

        // ---------------- Emphasis markup ----------------

        private const string EmOpen = "<i><color=#D9A877>";
        private const string EmClose = "</color></i>";

        /// <summary>Wraps a word as calm italic emphasis (desert sand).</summary>
        public static string Em(string word) => EmOpen + word + EmClose;

        /// <summary>Converts *word* markup into italic plus accent colour. Text without a pair of asterisks is returned unchanged.</summary>
        public static string Rich(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            int first = text.IndexOf('*');
            if (first < 0 || text.IndexOf('*', first + 1) < 0) return text;
            var sb = new System.Text.StringBuilder(text.Length + 48);
            int i = 0;
            while (i < text.Length)
            {
                int open = text.IndexOf('*', i);
                int close = open >= 0 ? text.IndexOf('*', open + 1) : -1;
                if (open < 0 || close < 0 || close == open + 1 || text.IndexOf('\n', open, close - open) >= 0)
                {
                    sb.Append(text, i, text.Length - i);
                    break;
                }
                sb.Append(text, i, open - i).Append(EmOpen).Append(text, open + 1, close - open - 1).Append(EmClose);
                i = close + 1;
            }
            return sb.ToString();
        }

        // ---------------- Rect helpers ----------------

        /// <summary>Creates an empty UI object with a RectTransform under a parent.</summary>
        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI") >= 0 ? LayerMask.NameToLayer("UI") : 0;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Stretches a rect to fill its parent with insets (left, bottom, right, top).</summary>
        public static RectTransform Stretch(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Anchors a rect to a fraction of its parent: anchors = (xMin, yMin, xMax, yMax), with zero offsets.</summary>
        public static RectTransform Anchor(RectTransform rt, Vector4 anchors)
        {
            rt.anchorMin = new Vector2(anchors.x, anchors.y);
            rt.anchorMax = new Vector2(anchors.z, anchors.w);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>
        /// Places a fixed-size rect at an anchor point of its parent. The pivot equals the anchor, so
        /// anchor (1,1) with position (-20,-20) puts the rect's top-right corner 20 units in from the parent's.
        /// </summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Like Place, but the rect is centred on the point (pivot 0.5, 0.5).</summary>
        public static RectTransform PlaceCentered(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Sets a rect's size.</summary>
        public static RectTransform Size(RectTransform rt, float width, float height)
        {
            rt.sizeDelta = new Vector2(width, height);
            return rt;
        }

        /// <summary>Sets (or adds) a LayoutElement with preferred size, for children of Row/Column.</summary>
        public static LayoutElement LayoutSize(Component c, float width, float height)
        {
            var le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            le.preferredHeight = height;
            le.minWidth = width;
            le.minHeight = height;
            return le;
        }

        /// <summary>A horizontal layout container. Give children sizes with LayoutSize.</summary>
        public static RectTransform Row(Transform parent, float spacing, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var rt = Rect("Row", parent);
            var g = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            ConfigureLayout(g, spacing, align);
            return rt;
        }

        /// <summary>A vertical layout container. Give children sizes with LayoutSize.</summary>
        public static RectTransform Column(Transform parent, float spacing, TextAnchor align = TextAnchor.UpperCenter)
        {
            var rt = Rect("Column", parent);
            var g = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            ConfigureLayout(g, spacing, align);
            return rt;
        }

        private static void ConfigureLayout(HorizontalOrVerticalLayoutGroup g, float spacing, TextAnchor align)
        {
            g.spacing = spacing;
            g.childAlignment = align;
            g.childControlWidth = true;
            g.childControlHeight = true;
            g.childForceExpandWidth = false;
            g.childForceExpandHeight = false;
        }

        // ---------------- Images ----------------

        /// <summary>Adds a child Image stretched over its parent.</summary>
        public static Image AddImage(Transform parent, string name, Sprite sprite, Color color, bool raycast = false)
        {
            var rt = Stretch(Rect(name, parent));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        /// <summary>Adds a child RawImage stretched over its parent.</summary>
        public static RawImage AddRaw(Transform parent, string name, Texture texture, Color color)
        {
            var rt = Stretch(Rect(name, parent));
            var img = rt.gameObject.AddComponent<RawImage>();
            img.texture = texture;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Configures an Image as a 9-sliced rounded rect with the given corner radius in UI units.</summary>
        public static Image MakeRounded(Image img, Sprite sprite, float radius)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.fillCenter = true;
            img.pixelsPerUnitMultiplier = ProcTex.TexRadius / Mathf.Max(1f, radius);
            return img;
        }

        /// <summary>Adds a rounded-rect child stretched over its parent.</summary>
        public static Image AddRounded(Transform parent, string name, Color color, float radius, bool raycast = false)
        {
            var img = AddImage(parent, name, null, color, raycast);
            return MakeRounded(img, ProcTex.RoundedFill, radius);
        }

        /// <summary>Adds a soft glow outside the parent's rounded edge. Returns the glow image (alpha controls strength).</summary>
        public static Image AddGlow(Transform parent, Color color, float radius)
        {
            var img = AddImage(parent, "Glow", null, color);
            MakeRounded(img, ProcTex.RoundedGlow, radius);
            float extend = ProcTex.GlowTexWidth / img.pixelsPerUnitMultiplier;
            img.rectTransform.offsetMin = new Vector2(-extend, -extend);
            img.rectTransform.offsetMax = new Vector2(extend, extend);
            return img;
        }

        /// <summary>Adds a 1 px rounded outline over the parent.</summary>
        public static Image AddBorder(Transform parent, Color color, float radius)
        {
            var img = AddImage(parent, "Border", null, color);
            return MakeRounded(img, ProcTex.RoundedOutline, radius);
        }

        /// <summary>
        /// A rounded panel: fill, soft outer glow and 1 px border. anchors = (xMin, yMin, xMax, yMax) of the parent.
        /// Returns the fill Image; add content under its rectTransform.
        /// </summary>
        public static Image Panel(Transform parent, Vector4 anchors, Color color, Color borderColor, float radius = Style.PanelRadius)
        {
            var rt = Anchor(Rect("Panel", parent), anchors);
            var fill = rt.gameObject.AddComponent<Image>();
            fill.color = color;
            fill.raycastTarget = true;
            MakeRounded(fill, ProcTex.RoundedFill, radius);
            AddGlow(rt, Palette.WithAlpha(borderColor, borderColor.a * 0.22f), radius);
            AddBorder(rt, borderColor, radius);
            return fill;
        }

        /// <summary>The standard glassmorphism panel: dark translucent, cyan border, 16 px radius, soft glow.</summary>
        public static Image GlassPanel(Transform parent, Vector4 anchors) =>
            Panel(parent, anchors, Palette.Panel, Palette.CyanBorder, Style.PanelRadius);

        /// <summary>Full-screen vignette overlay (transparent centre, coloured edges). Does not block clicks.</summary>
        public static Image Vignette(Transform parent, Color color) => AddImage(parent, "Vignette", ProcTex.Vignette, color);

        // ---------------- Labels ----------------

        /// <summary>True when TextMeshPro default resources (TMP Settings and a default font) are imported.</summary>
        public static bool TmpAvailable
        {
            get
            {
                if (tmpState == 0)
                {
                    bool ok = false;
                    try
                    {
                        // Check the settings asset first so a missing import never triggers TMP's importer pop-up.
                        var settings = Resources.Load<TMP_Settings>(TmpSettingsResource);
                        ok = settings != null && TMP_Settings.defaultFontAsset != null;
                    }
                    catch (Exception)
                    {
                        ok = false;
                    }
                    tmpState = ok ? 1 : 2;
                    if (!ok)
                    {
                        Debug.LogWarning("[MarsMission] TextMeshPro resources not imported; using legacy UI Text. " +
                                         "Import them via Window > TextMeshPro > Import TMP Essential Resources for sharper text.");
                    }
                }
                return tmpState == 1;
            }
        }

        private static Font LegacyFont
        {
            get
            {
                if (legacyFont == null) legacyFont = Resources.GetBuiltinResource<Font>(LegacyFontName);
                return legacyFont;
            }
        }

        private static TMP_FontAsset MakeFontAsset(string style)
        {
            var font = Resources.Load<Font>(FontFolder + style);
            if (font == null) return null;
            var asset = TMP_FontAsset.CreateFontAsset(font);
            if (asset != null) asset.name = "JetBrainsMono-" + style + " (runtime)";
            return asset;
        }

        /// <summary>
        /// Loads JetBrains Mono from Resources/Fonts and builds dynamic TextMeshPro font assets from it (once).
        /// If anything is missing the game keeps the previous default font.
        /// </summary>
        private static void EnsureGameFont()
        {
            if (gameFontState != 0) return;
            gameFontState = 2;
            try
            {
                gameFont = Resources.Load<Font>(FontFolder + "Regular");
                if (gameFont == null) return;
                if (TmpAvailable)
                {
                    var regular = MakeFontAsset("Regular");
                    if (regular == null) return;
                    var bold = MakeFontAsset("Bold");
                    var italic = MakeFontAsset("Italic");
                    var boldItalic = MakeFontAsset("BoldItalic");
                    var table = regular.fontWeightTable;
                    if (table != null && table.Length > 7)
                    {
                        if (italic != null) table[4].italicTypeface = italic;
                        if (bold != null) table[7].regularTypeface = bold;
                        if (boldItalic != null) table[7].italicTypeface = boldItalic;
                    }
                    var fallback = TMP_Settings.defaultFontAsset;
                    if (fallback != null)
                    {
                        var list = new System.Collections.Generic.List<TMP_FontAsset> { fallback };
                        regular.fallbackFontAssetTable = list;
                        if (bold != null) bold.fallbackFontAssetTable = list;
                        if (italic != null) italic.fallbackFontAssetTable = list;
                        if (boldItalic != null) boldItalic.fallbackFontAssetTable = list;
                    }
                    gameFontAsset = regular;
                }
                gameFontState = 1;
            }
            catch (Exception e)
            {
                gameFont = null;
                gameFontAsset = null;
                Debug.LogWarning("[MarsMission] JetBrains Mono could not be set up; using the default font. " + e.Message);
            }
        }

        /// <summary>Creates a text label stretched over its parent. Use Place/Stretch on label.Rect to position it.</summary>
        public static UILabel Label(Transform parent, string text, float size, Color color, bool bold = false,
            TextAnchor align = TextAnchor.MiddleLeft)
        {
            var rt = Stretch(Rect("Label", parent));
            UILabel label;
            if (TmpAvailable)
            {
                var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
                EnsureGameFont();
                if (gameFontAsset != null) t.font = gameFontAsset;
                t.richText = true;
                t.raycastTarget = false;
                label = new UILabel(rt, t, null);
            }
            else
            {
                var t = rt.gameObject.AddComponent<LegacyText>();
                EnsureGameFont();
                t.font = gameFont != null ? gameFont : LegacyFont;
                t.supportRichText = true;
                t.raycastTarget = false;
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                t.verticalOverflow = VerticalWrapMode.Overflow;
                label = new UILabel(rt, null, t);
            }
            label.Text = text ?? string.Empty;
            label.Size = size;
            label.Color = color;
            label.Bold = bold;
            label.Align = align;
            return label;
        }

        internal static TextAlignmentOptions ToTmp(TextAnchor a)
        {
            switch (a)
            {
                case TextAnchor.UpperLeft: return TextAlignmentOptions.TopLeft;
                case TextAnchor.UpperCenter: return TextAlignmentOptions.Top;
                case TextAnchor.UpperRight: return TextAlignmentOptions.TopRight;
                case TextAnchor.MiddleLeft: return TextAlignmentOptions.Left;
                case TextAnchor.MiddleCenter: return TextAlignmentOptions.Center;
                case TextAnchor.MiddleRight: return TextAlignmentOptions.Right;
                case TextAnchor.LowerLeft: return TextAlignmentOptions.BottomLeft;
                case TextAnchor.LowerCenter: return TextAlignmentOptions.Bottom;
                default: return TextAlignmentOptions.BottomRight;
            }
        }

        /// <summary>A label that types its text out character by character (with a radio blip).</summary>
        public static UITypewriter TypewriterLabel(Transform parent, float size, Color color, TextAnchor align = TextAnchor.UpperLeft)
        {
            var label = Label(parent, string.Empty, size, color, false, align);
            var tw = label.Rect.gameObject.AddComponent<UITypewriter>();
            tw.Init(label);
            return tw;
        }

        // ---------------- Buttons, bars, cards ----------------

        /// <summary>
        /// A button with hover scale 1.05, press 0.97, glow and a disabled state. Default size 420 x 76; resize with Size or LayoutSize.
        /// </summary>
        public static KitButton Button(Transform parent, string text, ButtonStyle style, Action onClick)
        {
            var rt = Rect("Button " + text, parent);
            Size(rt, Style.ButtonWidth, Style.ButtonHeight);
            GetButtonColors(style, out var fillColor, out var borderColor, out var textColor, out var glowColor);

            var fill = rt.gameObject.AddComponent<Image>();
            fill.color = fillColor;
            fill.raycastTarget = true;
            MakeRounded(fill, ProcTex.RoundedFill, Style.ButtonRadius);
            var glow = AddGlow(rt, glowColor, Style.ButtonRadius);
            var border = AddBorder(rt, borderColor, Style.ButtonRadius);
            var label = Label(rt, text, Style.BodySize, textColor, true, TextAnchor.MiddleCenter);
            Stretch(label.Rect, 16f, 4f, 16f, 4f);
            label.AutoSize();
            rt.gameObject.AddComponent<CanvasGroup>();

            var button = rt.gameObject.AddComponent<KitButton>();
            button.Init(fill, border, glow, label, style == ButtonStyle.Primary);
            button.OnClick = onClick;
            return button;
        }

        private static void GetButtonColors(ButtonStyle style, out Color fill, out Color border, out Color text, out Color glow)
        {
            switch (style)
            {
                case ButtonStyle.Primary:
                    fill = Palette.WithAlpha(Palette.MarsOrange, 0.95f); border = Palette.Sand; text = Palette.NightNavy; glow = Palette.MarsOrange;
                    break;
                case ButtonStyle.Danger:
                    fill = Palette.WithAlpha(Palette.Danger, 0.85f); border = Palette.Danger; text = Palette.Text; glow = Palette.Danger;
                    break;
                case ButtonStyle.Ghost:
                    fill = Palette.WithAlpha(Palette.SpaceNavy, 0.45f); border = Palette.WithAlpha(Palette.MutedText, 0.6f);
                    text = Palette.MutedText; glow = Palette.WithAlpha(Palette.Cyan, 0.6f);
                    break;
                default:
                    fill = Palette.Panel; border = Palette.CyanBorder; text = Palette.Text; glow = Palette.Cyan;
                    break;
            }
        }

        /// <summary>
        /// A labelled bar with smooth fill, count-up readout and warning colours below 25 percent.
        /// Default size 520 x 64. Call SetValue(value, max) every frame or on change.
        /// </summary>
        public static UIBar Bar(Transform parent, string label, Gradient gradient)
        {
            var rt = Rect("Bar " + label, parent);
            Size(rt, 520f, Style.BarHeight);

            var name = Label(rt, label, Style.SmallSize, Palette.MutedText, true, TextAnchor.UpperLeft);
            var readout = Label(rt, "0", Style.SmallSize, Palette.Text, true, TextAnchor.UpperRight);

            var track = Rect("Track", rt);
            track.anchorMin = new Vector2(0f, 0f);
            track.anchorMax = new Vector2(1f, 0f);
            track.pivot = new Vector2(0.5f, 0f);
            track.sizeDelta = new Vector2(0f, Style.BarTrackHeight);
            track.anchoredPosition = Vector2.zero;
            var trackImg = track.gameObject.AddComponent<Image>();
            trackImg.color = Palette.BarTrack;
            trackImg.raycastTarget = false;
            MakeRounded(trackImg, ProcTex.RoundedFill, Style.BarRadius);
            AddBorder(track, Palette.WithAlpha(Palette.Cyan, 0.25f), Style.BarRadius);

            var fillRt = Rect("Fill", track);
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = new Vector2(0f, 1f);
            fillRt.pivot = new Vector2(0f, 0.5f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            var fill = fillRt.gameObject.AddComponent<Image>();
            fill.raycastTarget = false;
            MakeRounded(fill, ProcTex.RoundedFill, Style.BarRadius);

            // Name and readout sit above the track.
            name.Rect.offsetMin = new Vector2(0f, Style.BarTrackHeight + 4f);
            readout.Rect.offsetMin = new Vector2(0f, Style.BarTrackHeight + 4f);

            var bar = rt.gameObject.AddComponent<UIBar>();
            bar.Init(name, readout, fillRt, fill, gradient ?? Palette.ResourceGradient());
            return bar;
        }

        /// <summary>A glass card with a title and body; selectable cards glow when selected. Default size 380 x 200.</summary>
        public static UICard Card(Transform parent, string title, string body, bool selectable, bool selected = false)
        {
            var rt = Rect("Card " + title, parent);
            Size(rt, Style.CardWidth, Style.CardHeight);
            var fill = rt.gameObject.AddComponent<Image>();
            fill.color = Palette.Panel;
            fill.raycastTarget = true;
            MakeRounded(fill, ProcTex.RoundedFill, Style.PanelRadius);
            var glow = AddGlow(rt, Palette.Cyan, Style.PanelRadius);
            var border = AddBorder(rt, Palette.CyanBorderDim, Style.PanelRadius);

            var titleLabel = Label(rt, title, Style.BodySize, Palette.Text, true, TextAnchor.UpperLeft);
            Stretch(titleLabel.Rect, Style.Padding, 0f, Style.Padding, Style.Padding);
            var bodyLabel = Label(rt, body, Style.SmallSize, Palette.MutedText, false, TextAnchor.UpperLeft);
            Stretch(bodyLabel.Rect, Style.Padding, 16f, Style.Padding, Style.Padding + 52f);
            titleLabel.AutoSize();
            bodyLabel.AutoSize();
            rt.gameObject.AddComponent<CanvasGroup>();

            var card = rt.gameObject.AddComponent<UICard>();
            card.Init(fill, border, glow, titleLabel, bodyLabel, selectable);
            card.Selected = selected;
            return card;
        }

        // ---------------- Toasts ----------------

        /// <summary>Shows a short message at the top of the screen for a few seconds (replaces any current toast).</summary>
        public static void Toast(string text, float seconds = 2.5f)
        {
            AlertManager.Toast(text, AlertSeverity.Info, null, Mathf.Max(seconds, 4f));
        }

        // ---------------- Tooltips ----------------

        /// <summary>Attaches a hover tooltip to a UI object (makes its Graphic receive pointer events).</summary>
        public static UITooltip Tooltip(GameObject target, string text)
        {
            var graphic = target.GetComponent<Graphic>();
            if (graphic != null) graphic.raycastTarget = true;
            var tip = target.GetComponent<UITooltip>();
            if (tip == null) tip = target.AddComponent<UITooltip>();
            tip.Text = text;
            return tip;
        }

        internal static void ShowTooltip(UITooltip owner, string text, RectTransform target)
        {
            if (tooltipLayer == null || target == null || string.IsNullOrEmpty(text)) return;
            if (tooltipPanel == null)
            {
                tooltipPanel = Panel(tooltipLayer, new Vector4(0f, 0f, 0f, 0f), Palette.WithAlpha(Palette.PanelOpaque, 0.95f), Palette.CyanBorder);
                tooltipPanel.raycastTarget = false;
                var group = tooltipPanel.gameObject.AddComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                group.interactable = false;
                tooltipLabel = Label(tooltipPanel.rectTransform, string.Empty, Style.SmallSize, Palette.Text, false, TextAnchor.UpperLeft);
                Stretch(tooltipLabel.Rect, 16f, 12f, 16f, 12f);
            }
            tooltipOwner = owner;
            var rt = tooltipPanel.rectTransform;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(TooltipWidth, 100f);
            tooltipLabel.Text = text;
            float height = tooltipLabel.PreferredHeight + 24f;
            rt.sizeDelta = new Vector2(TooltipWidth, height);

            // Position above the target, flipping below if there is no room, clamped to the screen.
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 top = tooltipLayer.InverseTransformPoint((corners[1] + corners[2]) * 0.5f);
            Vector2 bottom = tooltipLayer.InverseTransformPoint((corners[0] + corners[3]) * 0.5f);
            var layerRect = tooltipLayer.rect;
            Vector2 pos = top + new Vector2(0f, TooltipGap);
            if (pos.y + height > layerRect.yMax)
            {
                rt.pivot = new Vector2(0.5f, 1f);
                pos = bottom - new Vector2(0f, TooltipGap);
            }
            float half = TooltipWidth * 0.5f;
            pos.x = Mathf.Clamp(pos.x, layerRect.xMin + half + 8f, layerRect.xMax - half - 8f);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            tooltipPanel.gameObject.SetActive(true);
            rt.SetAsLastSibling();
        }

        /// <summary>Hides the tooltip. If an owner is given, hides only if that owner is showing it.</summary>
        public static void HideTooltip(UITooltip owner = null)
        {
            if (tooltipPanel == null) return;
            if (owner != null && owner != tooltipOwner) return;
            tooltipPanel.gameObject.SetActive(false);
            tooltipOwner = null;
        }
    }
}
