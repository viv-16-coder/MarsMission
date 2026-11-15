// AI-assisted: Claude Code
using System.Text;
using UnityEngine;

namespace MarsMission
{
    /// <summary>
    /// Data and Sources, in four tabs so nothing overflows: the real data used, which numbers are game balance,
    /// how the game meets the challenge brief, and the credits.
    /// </summary>
    public sealed class SourcesScreen : GameScreen
    {
        /// <summary>Where the Back button goes (Title by default; Debrief sets itself before opening).</summary>
        public static ScreenId ReturnTo = ScreenId.Title;

        private const int SourcesPerPage = 6;
        private const float BodySize = 22f;

        private static readonly string[] TabNames = { "Real data", "Game balance", "Meets the challenge", "Credits" };
        private static readonly string[] Captions =
        {
            "REAL DATA USED IN THE GAME", "GAME-BALANCE VALUES (NOT MEASURED DATA)", "HOW THIS GAME MEETS THE CHALLENGE", "CREDITS"
        };

        private readonly KitButton[] tabs = new KitButton[TabNames.Length];
        private UILabel caption;
        private UILabel body;
        private UILabel pager;
        private KitButton nextPage;
        private int tab;
        private int page;

        public override ScreenId Id => ScreenId.Sources;

        public override void Build(RectTransform root)
        {
            var stage = C1Layout.Stage(root);
            var title = UIKit.Label(stage, "DATA AND SOURCES", Style.HeadingSize, Palette.Text, true, TextAnchor.MiddleLeft);
            UIKit.Anchor(title.Rect, C1Layout.Anchors(40f, 18f, 1000f, 84f));

            const float tabWidth = 448f, tabGap = 16f;
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i] = UIKit.Button(stage, TabNames[i], ButtonStyle.Secondary, () => SelectTab(index));
                float left = 40f + i * (tabWidth + tabGap);
                UIKit.Anchor((RectTransform)tabs[i].transform, C1Layout.Anchors(left, 104f, left + tabWidth, 164f));
                tabs[i].Label.Size = Style.SmallSize;
            }

            var panel = C1Layout.Glass(stage, 40f, 184f, 1880f, 940f).rectTransform;
            caption = C1Layout.Caption(panel, string.Empty, 40f, 20f, 1400f);
            caption.Color = Palette.Beige;
            body = UIKit.Label(panel, string.Empty, BodySize, Palette.Text, false, TextAnchor.UpperLeft);
            UIKit.Stretch(body.Rect, 40f, 96f, 40f, 64f);
            body.AutoSize();

            pager = UIKit.Label(panel, string.Empty, Style.SmallSize, Palette.MutedText, true, TextAnchor.MiddleRight);
            UIKit.Place(pager.Rect, new Vector2(1f, 0f), new Vector2(-320f, 20f), new Vector2(200f, 56f));
            nextPage = UIKit.Button(panel, "Next page", ButtonStyle.Secondary, NextPage);
            UIKit.Place((RectTransform)nextPage.transform, new Vector2(1f, 0f), new Vector2(-40f, 20f), new Vector2(260f, 56f));
            nextPage.Label.Size = Style.SmallSize;

            var back = UIKit.Button(stage, "Back", ButtonStyle.Primary, () => Go(ReturnTo));
            UIKit.Anchor((RectTransform)back.transform, C1Layout.Anchors(40f, 960f, 400f, 1040f));
        }

        public override void OnShow()
        {
            tab = 0;
            page = 0;
            Refresh();
        }

        private void SelectTab(int index)
        {
            tab = index;
            page = 0;
            Refresh();
        }

        private void NextPage()
        {
            page = (page + 1) % PageCount();
            Refresh();
        }

        private static int PageCount() => Mathf.Max(1, Mathf.CeilToInt(GameData.Sources.Count / (float)SourcesPerPage));

        private void Refresh()
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                bool on = i == tab;
                tabs[i].Label.Color = on ? Palette.Beige : Palette.MutedText;
                tabs[i].Border.color = on ? Palette.Sand : Palette.CyanBorderDim;
            }
            caption.Text = Captions[tab];
            bool paged = tab == 0 && PageCount() > 1;
            pager.Rect.gameObject.SetActive(paged);
            nextPage.gameObject.SetActive(paged);

            switch (tab)
            {
                case 0: body.Text = RealData(); pager.Text = (page + 1) + " of " + PageCount(); break;
                case 1: body.Text = GameData.Text("sources.balance") + "\n\n" + GameData.Text("sources.balanceList"); break;
                case 2: body.Text = GameData.Text("sources.brief"); break;
                default: body.Text = GameData.Text("sources.credits"); break;
            }
        }

        private string RealData()
        {
            var sb = new StringBuilder();
            var sources = GameData.Sources;
            int start = page * SourcesPerPage;
            int end = Mathf.Min(sources.Count, start + SourcesPerPage);
            for (int i = start; i < end; i++)
            {
                if (i > start) sb.Append("\n\n");
                sb.Append("<color=#5BC8E8><b>").Append(sources[i].title).Append("</b></color>\n").Append(sources[i].detail);
            }
            return sb.ToString();
        }
    }
}
