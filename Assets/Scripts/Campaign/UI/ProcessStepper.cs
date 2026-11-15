// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// NASA's six-step mission process as a calm horizontal stepper (from the webinar "Design and Develop
    /// Science Missions"). Steps before activeStep are done, activeStep is highlighted, later ones are dim.
    /// </summary>
    public static class ProcessStepper
    {
        public const float Width = 1140f;
        public const float Height = 100f;
        private const float Column = 190f;
        private const float Dot = 36f;

        public static readonly string[] Steps =
        {
            "Identify Need\nand Goals", "Define\nConcept", "Define\nRequirements", "Design", "Build and\nVerify", "Implement"
        };

        /// <summary>Builds the stepper (1140 x 100). activeStep is 0..5; pass 6 to mark every step done.</summary>
        public static RectTransform Build(Transform parent, int activeStep)
        {
            var root = UIKit.Rect("Process Stepper", parent);
            UIKit.Size(root, Width, Height);

            var line = UIKit.Rect("Line", root);
            UIKit.Place(line, new Vector2(0f, 1f), new Vector2(Column * 0.5f, -Dot * 0.5f + 1f), new Vector2(Column * (Steps.Length - 1), 2f));
            var lineImg = line.gameObject.AddComponent<Image>();
            lineImg.color = Palette.PanelBorder;
            lineImg.raycastTarget = false;

            for (int i = 0; i < Steps.Length; i++)
            {
                bool done = i < activeStep;
                bool active = i == activeStep;
                Color c = active ? Palette.MarsOrange : done ? Palette.Cyan : Palette.PanelBorder;

                var dot = UIKit.Rect("Step " + (i + 1), root);
                UIKit.PlaceCentered(dot, new Vector2(0f, 1f), new Vector2(Column * (i + 0.5f), -Dot * 0.5f), new Vector2(Dot, Dot));
                var img = dot.gameObject.AddComponent<Image>();
                img.sprite = ProcTex.Circle;
                img.color = c;
                img.raycastTarget = false;
                UIKit.Label(dot, (i + 1).ToString(), 20f, active || done ? Palette.NightNavy : Palette.MutedText, true, TextAnchor.MiddleCenter);

                var label = UIKit.Label(root, Steps[i], 18f, active ? Palette.Beige : done ? Palette.Text : Palette.MutedText,
                    active, TextAnchor.UpperCenter);
                UIKit.Place(label.Rect, new Vector2(0f, 1f), new Vector2(Column * i + 8f, -Dot - 6f), new Vector2(Column - 16f, Height - Dot - 6f));
            }
            return root;
        }
    }
}
