// AI-assisted: Claude Code
using UnityEngine;

namespace MarsMission
{
    /// <summary>
    /// Stand-in shown for any ScreenId that has no real screen yet, so the full flow (and the DevMenu) works
    /// before every phase is built. Created by ScreenManager, never discovered as a real screen.
    /// </summary>
    public sealed class PlaceholderScreen : GameScreen
    {
        private readonly ScreenId id;

        /// <summary>Creates a placeholder for a screen id.</summary>
        public PlaceholderScreen(ScreenId screenId) => id = screenId;

        public override ScreenId Id => id;

        public override void Build(RectTransform root)
        {
            var panel = UIKit.GlassPanel(root, new Vector4(0.5f, 0.5f, 0.5f, 0.5f));
            UIKit.Size(panel.rectTransform, 900f, 460f);

            var heading = UIKit.Label(panel.rectTransform, ScreenFlow.DisplayName(id), Style.HeadingSize, Palette.Cyan, true, TextAnchor.UpperCenter);
            UIKit.Stretch(heading.Rect, Style.Gutter, 0f, Style.Gutter, Style.Gutter);

            var body = UIKit.Label(panel.rectTransform,
                "Placeholder screen.\nThis screen is built in " + ScreenFlow.Owner(id) + ".",
                Style.BodySize, Palette.MutedText, false, TextAnchor.MiddleCenter);
            UIKit.Stretch(body.Rect, Style.Gutter, 140f, Style.Gutter, 110f);

            var next = ScreenFlow.Next(id);
            var cont = UIKit.Button(panel.rectTransform, "Continue to " + ScreenFlow.DisplayName(next), ButtonStyle.Primary, () => Go(next));
            UIKit.Place((RectTransform)cont.transform, new Vector2(0.5f, 0f), new Vector2(-210f, Style.Gutter), new Vector2(400f, Style.ButtonHeight));

            var title = UIKit.Button(panel.rectTransform, "Back to Title", ButtonStyle.Secondary, () => Go(ScreenId.Title));
            UIKit.Place((RectTransform)title.transform, new Vector2(0.5f, 0f), new Vector2(210f, Style.Gutter), new Vector2(400f, Style.ButtonHeight));
        }
    }
}
