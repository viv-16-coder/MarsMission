// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// Learn cards: one-paragraph explanations of the real ideas behind the game (texts.json keys learn.{id}.title/body).
    /// The always-visible "?" button opens the cards that fit the current screen; "Next topic" cycles through them.
    /// </summary>
    public static class LearnCards
    {
        public const string Mass = "mass";
        public const string Shielding = "shielding";
        public const string Solar = "solar";
        public const string Delay = "delay";
        public const string Landing = "landing";
        public const string Data = "data";

        private const float PanelWidth = 940f;
        private const float PanelHeight = 620f;
        private const float FadeSeconds = 0.25f;

        private static readonly string[] All = { Mass, Shielding, Solar, Delay, Landing, Data };

        private static RectTransform layer;
        private static GameObject overlay;
        private static CanvasGroup group;
        private static RectTransform panel;
        private static UILabel title;
        private static UILabel body;
        private static UILabel pager;
        private static string[] topics = All;
        private static int index;

        /// <summary>Resets static state (used when entering Play mode without a domain reload).</summary>
        public static void ResetStatics()
        {
            layer = null; overlay = null; group = null; panel = null; title = null; body = null; pager = null;
            topics = All; index = 0;
        }

        /// <summary>Sets the full-screen layer the cards appear in. Called once by Bootstrap.</summary>
        public static void Configure(RectTransform popupLayer) => layer = popupLayer;

        /// <summary>The topics that fit a screen, most relevant first.</summary>
        public static string[] TopicsFor(ScreenId id)
        {
            switch (id)
            {
                case ScreenId.DesignRoom: return new[] { Mass, Shielding, Data, Solar, Delay };
                case ScreenId.Takeoff: return new[] { Mass };
                case ScreenId.Transit: return new[] { Delay, Solar, Mass };
                case ScreenId.Strike: return new[] { Shielding, Mass };
                case ScreenId.Landing:
                case ScreenId.Descent: return new[] { Landing, Solar };
                case ScreenId.Base: return new[] { Solar, Data, Delay };
                default: return All;
            }
        }

        /// <summary>Opens the learn cards for the current screen.</summary>
        public static void ShowForCurrentScreen()
        {
            var manager = ScreenManager.Instance;
            Show(manager != null && manager.Current != null ? TopicsFor(manager.Current.Id) : All);
        }

        /// <summary>Opens the learn cards for specific topics.</summary>
        public static void Show(params string[] topicIds)
        {
            if (layer == null) return;
            if (overlay == null) Build();
            topics = topicIds != null && topicIds.Length > 0 ? topicIds : All;
            index = 0;
            Refresh();
            overlay.SetActive(true);
            overlay.transform.SetAsLastSibling();
            Tween.To(0f, 1f, FadeSeconds, Ease.OutCubic, a => { if (group != null) group.alpha = a; });
            Tween.To(0.9f, 1f, FadeSeconds * 1.6f, Ease.OutBack, s => { if (panel != null) panel.localScale = new Vector3(s, s, 1f); });
        }

        /// <summary>Closes the card.</summary>
        public static void Hide()
        {
            if (overlay != null) overlay.SetActive(false);
        }

        private static void Next()
        {
            index = (index + 1) % topics.Length;
            Refresh();
            Tween.To(0.96f, 1f, 0.3f, Ease.OutBack, s => { if (panel != null) panel.localScale = new Vector3(s, s, 1f); });
        }

        private static void Refresh()
        {
            string id = topics[Mathf.Clamp(index, 0, topics.Length - 1)];
            title.Text = GameData.Text("learn." + id + ".title");
            body.Text = GameData.Text("learn." + id + ".body");
            pager.Text = "LEARN  ·  " + (index + 1) + " of " + topics.Length;
        }

        private static void Build()
        {
            var root = UIKit.Stretch(UIKit.Rect("Learn Card", layer));
            overlay = root.gameObject;
            group = overlay.AddComponent<CanvasGroup>();
            var dim = overlay.AddComponent<Image>();
            dim.color = Palette.WithAlpha(Palette.SpaceNavy, 0.78f);
            dim.raycastTarget = true;

            var bg = UIKit.Panel(root, new Vector4(0.5f, 0.5f, 0.5f, 0.5f), Palette.WithAlpha(Palette.PanelOpaque, 0.97f), Palette.CyanBorder);
            panel = bg.rectTransform;
            panel.sizeDelta = new Vector2(PanelWidth, PanelHeight);

            pager = UIKit.Label(panel, string.Empty, Style.SmallSize, Palette.Beige, true, TextAnchor.UpperLeft);
            UIKit.Stretch(pager.Rect, 48f, 0f, 48f, 36f);
            title = UIKit.Label(panel, string.Empty, Style.Heading2Size + 4f, Palette.Text, true, TextAnchor.UpperLeft);
            UIKit.Stretch(title.Rect, 48f, 0f, 48f, 76f);
            body = UIKit.Label(panel, string.Empty, Style.BodySize, Palette.Text, false, TextAnchor.UpperLeft);
            UIKit.Stretch(body.Rect, 48f, 130f, 48f, 150f);
            body.AutoSize();

            var next = UIKit.Button(panel, "Next topic", ButtonStyle.Secondary, Next);
            UIKit.Place((RectTransform)next.transform, new Vector2(0f, 0f), new Vector2(48f, 40f), new Vector2(300f, 72f));
            var close = UIKit.Button(panel, "Got it", ButtonStyle.Primary, Hide);
            UIKit.Place((RectTransform)close.transform, new Vector2(1f, 0f), new Vector2(-48f, 40f), new Vector2(300f, 72f));
            overlay.SetActive(false);
        }
    }
}
