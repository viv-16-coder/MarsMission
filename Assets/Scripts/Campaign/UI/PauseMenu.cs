// AI-assisted: Claude Code
using System;
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// Pause menu (Esc, P or the MENU button): Resume, Settings, Skip to next event (campaign only), Restart and
    /// Quit to Title. Game time stops while it is open; screens that tick on unscaled time should check IsOpen.
    /// </summary>
    public static class PauseMenu
    {
        private const float PanelWidth = 620f;
        private const float RowHeight = 72f;
        private const float RowGap = 14f;

        private static GameObject overlay;

        /// <summary>True while the pause menu is showing.</summary>
        public static bool IsOpen;

        /// <summary>Raised when the player chooses "Skip to next event" (for judges and testers).</summary>
        public static event Action SkipRequested;

        /// <summary>Clears static state (Play mode without a domain reload).</summary>
        public static void ResetStatics()
        {
            overlay = null;
            IsOpen = false;
            SkipRequested = null;
        }

        /// <summary>Opens the menu, or closes it if it is open.</summary>
        public static void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        /// <summary>Opens the pause menu and stops game time.</summary>
        public static void Open()
        {
            var layer = Bootstrap.PopupLayer;
            if (layer == null || IsOpen) return;
            var manager = ScreenManager.Instance;
            if (manager == null || manager.IsTransitioning) return;
            if (overlay != null) UnityEngine.Object.Destroy(overlay);

            bool campaign = CampaignState.active;
            bool onTitle = manager.Current != null && manager.Current.Id == ScreenId.Title;
            int rows = 2 + (campaign ? 1 : 0) + (onTitle ? 0 : 2);

            var root = UIKit.Stretch(UIKit.Rect("Pause Menu", layer));
            overlay = root.gameObject;
            var dim = overlay.AddComponent<Image>();
            dim.color = Palette.WithAlpha(Palette.NightNavy, 0.8f);
            dim.raycastTarget = true;

            float height = 130f + rows * (RowHeight + RowGap) + 30f;
            var bg = UIKit.Panel(root, new Vector4(0.5f, 0.5f, 0.5f, 0.5f), Palette.WithAlpha(Palette.PanelOpaque, 0.97f), Palette.CyanBorder);
            var panel = bg.rectTransform;
            panel.sizeDelta = new Vector2(PanelWidth, height);

            var title = UIKit.Label(panel, "PAUSED", Style.HeadingSize, Palette.Text, true, TextAnchor.UpperCenter);
            UIKit.Place(title.Rect, new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(PanelWidth - 80f, 56f));
            var sub = UIKit.Label(panel, campaign ? "Full Campaign" : "Mars Mission Control", Style.SmallSize, Palette.Beige, false, TextAnchor.UpperCenter);
            UIKit.Place(sub.Rect, new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(PanelWidth - 80f, 30f));

            float y = -130f;
            AddRow(panel, "Resume", ButtonStyle.Primary, Close, ref y);
            AddRow(panel, "Settings", ButtonStyle.Secondary, SettingsPanel.Open, ref y);
            if (campaign) AddRow(panel, ScreenManager.Instance != null && ScreenManager.Instance.Current != null &&
                ScreenManager.Instance.Current.Id == ScreenId.LanderGame ? "Auto-land (score penalty)" : "Skip to next event", ButtonStyle.Secondary, Skip, ref y);
            if (!onTitle)
            {
                AddRow(panel, "Restart", ButtonStyle.Secondary, Restart, ref y);
                AddRow(panel, "Quit to Title", ButtonStyle.Ghost, Quit, ref y);
            }

            IsOpen = true;
            Time.timeScale = 0f;
            overlay.transform.SetAsLastSibling();
            Tween.To(0.94f, 1f, 0.3f, Ease.OutBack, s => { if (panel != null) panel.localScale = new Vector3(s, s, 1f); });
        }

        private static void AddRow(RectTransform panel, string text, ButtonStyle style, Action onClick, ref float y)
        {
            var b = UIKit.Button(panel, text, style, onClick);
            UIKit.Place((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(PanelWidth - 120f, RowHeight));
            y -= RowHeight + RowGap;
        }

        /// <summary>Closes the menu and resumes game time.</summary>
        public static void Close()
        {
            if (overlay != null) UnityEngine.Object.Destroy(overlay);
            overlay = null;
            IsOpen = false;
            Time.timeScale = 1f;
        }

        private static void Skip()
        {
            Close();
            SkipRequested?.Invoke();
        }

        private static void Restart()
        {
            bool campaign = CampaignState.active;
            Close();
            LearnCards.Hide();
            if (campaign && Balance.CampaignEnabled)
            {
                CampaignState.StartCampaign();
                return;
            }
            GameState.ResetAll();
            if (ScreenManager.Instance != null) ScreenManager.Instance.Show(ScreenId.DesignRoom);
        }

        private static void Quit()
        {
            Close();
            LearnCards.Hide();
            GameState.ResetAll();
            if (ScreenManager.Instance != null) ScreenManager.Instance.Show(ScreenId.Title);
        }
    }
}
