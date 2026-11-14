// AI-assisted: Claude Code
using System.Text;
using UnityEngine;

namespace MarsMission
{
    /// <summary>
    /// Data and Sources: every real NASA data item, which numbers are game-balance placeholders,
    /// how the game meets the challenge brief, and the AI-use statement.
    /// </summary>
    public sealed class SourcesScreen : GameScreen
    {
        /// <summary>Where the Back button goes (Title by default; Debrief sets itself before opening).</summary>
        public static ScreenId ReturnTo = ScreenId.Title;

        private UILabel dataLabel;

        public override ScreenId Id => ScreenId.Sources;

        public override void Build(RectTransform root)
        {
            var stage = C1Layout.Stage(root);
            var title = UIKit.Label(stage, "DATA AND SOURCES", Style.HeadingSize, Palette.Text, true, TextAnchor.MiddleLeft);
            UIKit.Anchor(title.Rect, C1Layout.Anchors(40f, 18f, 900f, 84f));

            var left = C1Layout.Glass(stage, 40f, 104f, 1000f, 940f).rectTransform;
            C1Layout.Caption(left, "REAL DATA USED IN THE GAME");
            dataLabel = UIKit.Label(left, string.Empty, 18f, Palette.Text, false, TextAnchor.UpperLeft);
            UIKit.Stretch(dataLabel.Rect, 30f, 20f, 26f, 50f);

            var balance = C1Layout.Glass(stage, 1020f, 104f, 1880f, 360f).rectTransform;
            C1Layout.Caption(balance, "GAME-BALANCE PLACEHOLDERS (NOT MEASURED DATA)");
            var balanceText = UIKit.Label(balance,
                GameData.Text("sources.balance") + " This includes: rocket capacities and costs, part masses and effects, instrument values, " +
                "launch-window distances (80, 150, 250 million km), transfer days (240, 210, 170), the Equatorial Plain and High-Latitude Ice " +
                "sites, and Jezero's slope, rock, sunlight, ice and science numbers.",
                18f, Palette.Text, false, TextAnchor.UpperLeft);
            UIKit.Stretch(balanceText.Rect, 30f, 16f, 26f, 50f);

            var brief = C1Layout.Glass(stage, 1020f, 376f, 1880f, 720f).rectTransform;
            C1Layout.Caption(brief, "HOW THIS GAME MEETS THE CHALLENGE");
            var briefText = UIKit.Label(brief, GameData.Text("sources.brief"), 18f, Palette.Text, false, TextAnchor.UpperLeft);
            UIKit.Stretch(briefText.Rect, 30f, 16f, 26f, 50f);

            var ai = C1Layout.Glass(stage, 1020f, 736f, 1880f, 940f).rectTransform;
            C1Layout.Caption(ai, "AI USE");
            var aiText = UIKit.Label(ai, GameData.Text("sources.ai") + " No NASA logos, patches or wordmarks are used. " +
                                         "The game never calls live web services; all values are stored with the game.",
                18f, Palette.Text, false, TextAnchor.UpperLeft);
            UIKit.Stretch(aiText.Rect, 30f, 16f, 26f, 50f);

            var back = UIKit.Button(stage, "Back", ButtonStyle.Primary, () => Go(ReturnTo));
            UIKit.Anchor((RectTransform)back.transform, C1Layout.Anchors(40f, 960f, 400f, 1040f));
        }

        public override void OnShow()
        {
            var sb = new StringBuilder();
            var sources = GameData.Sources;
            for (int i = 0; i < sources.Count; i++)
            {
                if (i > 0) sb.Append("\n\n");
                sb.Append("<color=#38E1FF><b>").Append(sources[i].title).Append("</b></color>\n").Append(sources[i].detail);
            }
            dataLabel.Text = sb.ToString();
        }
    }
}
