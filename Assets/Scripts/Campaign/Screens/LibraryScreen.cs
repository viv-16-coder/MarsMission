// AI-assisted: Claude Code
using System.Collections.Generic;
using UnityEngine;

namespace MarsMission
{
    /// <summary>Mission Library: verified NASA facts as cards (left) with a detail panel (right).</summary>
    public sealed class LibraryScreen : GameScreen
    {
        /// <summary>Where Back goes (Title by default; the campaign debrief sets itself before opening).</summary>
        public static ScreenId ReturnTo = ScreenId.Title;

        private const float CardWidth = 500f;
        private const float CardHeight = 74f;
        private const float CardGap = 8f;

        private readonly List<UICard> cards = new List<UICard>();
        private UILabel detailTitle, detailBody, detailSource;
        private int selected;

        public override ScreenId Id => ScreenId.Library;

        public override void Build(RectTransform root)
        {
            var stage = C1Layout.Stage(root);
            var title = UIKit.Label(stage, "MISSION LIBRARY", Style.HeadingSize, Palette.Text, true, TextAnchor.MiddleLeft);
            UIKit.Anchor(title.Rect, C1Layout.Anchors(40f, 24f, 900f, 84f));
            var sub = UIKit.Label(stage, "Real missions and real numbers behind the game.", Style.SmallSize, Palette.Beige, false, TextAnchor.MiddleLeft);
            UIKit.Anchor(sub.Rect, C1Layout.Anchors(40f, 84f, 1000f, 116f));

            var left = C1Layout.Glass(stage, 40f, 136f, 1100f, 940f).rectTransform;
            var facts = CampaignLibrary.Facts;
            for (int i = 0; i < facts.Length; i++)
            {
                int index = i;
                var card = UIKit.Card(left, facts[i].title, string.Empty, true);
                int col = i % 2, row = i / 2;
                C1Layout.TopLeft((RectTransform)card.transform, 20f + col * (CardWidth + 20f), 24f + row * (CardHeight + CardGap), CardWidth, CardHeight);
                card.Title.Size = Style.SmallSize;
                card.OnClick = _ => Select(index);
                cards.Add(card);
            }

            var right = C1Layout.Glass(stage, 1120f, 136f, 1880f, 940f).rectTransform;
            C1Layout.Caption(right, "FACT CARD");
            detailTitle = UIKit.Label(right, string.Empty, Style.Heading2Size, Palette.Beige, true, TextAnchor.UpperLeft);
            C1Layout.TopLeft(detailTitle.Rect, 30f, 56f, 700f, 90f);
            detailBody = UIKit.Label(right, string.Empty, Style.BodySize, Palette.Text, false, TextAnchor.UpperLeft);
            C1Layout.TopLeft(detailBody.Rect, 30f, 160f, 700f, 440f);
            var sourceCaption = C1Layout.Caption(right, "SOURCE", 30f, 620f);
            sourceCaption.Color = Palette.Cyan;
            detailSource = UIKit.Label(right, string.Empty, Style.SmallSize, Palette.MutedText, false, TextAnchor.UpperLeft);
            C1Layout.TopLeft(detailSource.Rect, 30f, 656f, 700f, 120f);

            var back = UIKit.Button(stage, "Back", ButtonStyle.Primary, () => Go(ReturnTo));
            UIKit.Anchor((RectTransform)back.transform, C1Layout.Anchors(40f, 960f, 400f, 1040f));
        }

        public override void OnShow() => Select(0);

        private void Select(int index)
        {
            selected = Mathf.Clamp(index, 0, cards.Count - 1);
            for (int i = 0; i < cards.Count; i++) cards[i].Selected = i == selected;
            var fact = CampaignLibrary.Facts[selected];
            detailTitle.Text = fact.title;
            detailBody.Text = fact.body;
            detailSource.Text = fact.source;
        }
    }
}
