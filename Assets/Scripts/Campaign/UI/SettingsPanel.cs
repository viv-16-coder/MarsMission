// AI-assisted: Claude Code
using System;
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// Settings (saved in PlayerPrefs through GameSettings): Reduce motion, Large text, Touch controls, Mute,
    /// Sound volume and Quality tier. Opens over anything, including the pause menu.
    /// </summary>
    public static class SettingsPanel
    {
        private const float PanelWidth = 900f;
        private const float RowHeight = 64f;
        private const float RowGap = 12f;
        private const float ValueWidth = 260f;
        private const int VolumeSteps = 5;

        private static readonly string[] QualityNames = { "High", "Medium", "Low" };

        private static GameObject overlay;
        private static KitButton motion, large, touch, mute, quality, alerts, hints;
        private static UILabel volume;

        /// <summary>True while the settings panel is showing.</summary>
        public static bool IsOpen => overlay != null;

        /// <summary>Clears static state (Play mode without a domain reload).</summary>
        public static void ResetStatics()
        {
            overlay = null; motion = null; large = null; touch = null; mute = null; quality = null; volume = null;
        }

        /// <summary>Opens the settings panel.</summary>
        public static void Open()
        {
            var layer = Bootstrap.PopupLayer;
            if (layer == null) return;
            if (overlay != null) UnityEngine.Object.Destroy(overlay);

            var root = UIKit.Stretch(UIKit.Rect("Settings", layer));
            overlay = root.gameObject;
            var dim = overlay.AddComponent<Image>();
            dim.color = Palette.WithAlpha(Palette.NightNavy, 0.8f);
            dim.raycastTarget = true;

            const int rows = 8;
            float height = 120f + rows * (RowHeight + RowGap) + 130f;
            var bg = UIKit.Panel(root, new Vector4(0.5f, 0.5f, 0.5f, 0.5f), Palette.WithAlpha(Palette.PanelOpaque, 0.97f), Palette.CyanBorder);
            var panel = bg.rectTransform;
            panel.sizeDelta = new Vector2(PanelWidth, height);

            var title = UIKit.Label(panel, "SETTINGS", Style.HeadingSize, Palette.Text, true, TextAnchor.UpperLeft);
            UIKit.Place(title.Rect, new Vector2(0f, 1f), new Vector2(48f, -28f), new Vector2(PanelWidth - 96f, 56f));

            float y = -110f;
            motion = Row(panel, "Reduce motion", "Halves shake, flashes and parallax.", () => GameSettings.ReduceMotion = !GameSettings.ReduceMotion, ref y);
            large = Row(panel, "Large text", "Text 20% larger on newly opened screens.", () => GameSettings.LargeText = !GameSettings.LargeText, ref y);
            touch = Row(panel, "Touch controls", "Shows on-screen movement buttons.", () => GameSettings.TouchControls = !GameSettings.TouchControls, ref y);
            mute = Row(panel, "Sound", "Turns all sound on or off.", () => { AudioSynth.ToggleMute(); Refresh(); }, ref y);
            VolumeRow(panel, ref y);
            quality = Row(panel, "Quality tier", "Lower tiers draw fewer effects.", () => GameSettings.Quality = (GameSettings.Quality + 1) % QualityNames.Length, ref y);

            alerts = Row(panel, "Alerts", "Reduced shows critical alerts only.", () => GameSettings.AlertsReduced = !GameSettings.AlertsReduced, ref y);
            hints = Row(panel, "Hints", "First-time hint cards and guide rings.", () => GameSettings.HintsOff = !GameSettings.HintsOff, ref y);
            var controls = UIKit.Button(panel, "Controls", ButtonStyle.Secondary, () => HelpPanel.Open(0));
            UIKit.Place((RectTransform)controls.transform, new Vector2(0f, 0f), new Vector2(48f, 36f), new Vector2(230f, 72f));
            controls.Label.Size = 22f;
            var how = UIKit.Button(panel, "How to play", ButtonStyle.Secondary, () => HelpPanel.Open(1));
            UIKit.Place((RectTransform)how.transform, new Vector2(0f, 0f), new Vector2(294f, 36f), new Vector2(250f, 72f));
            how.Label.Size = 22f;
            var close = UIKit.Button(panel, "Close", ButtonStyle.Primary, Close);
            UIKit.Place((RectTransform)close.transform, new Vector2(1f, 0f), new Vector2(-48f, 36f), new Vector2(260f, 72f));

            GameSettings.Changed -= Refresh;
            GameSettings.Changed += Refresh;
            Refresh();
            overlay.transform.SetAsLastSibling();
            Tween.To(0.94f, 1f, 0.3f, Ease.OutBack, s => { if (panel != null) panel.localScale = new Vector3(s, s, 1f); });
        }

        /// <summary>Closes the settings panel.</summary>
        public static void Close()
        {
            GameSettings.Changed -= Refresh;
            if (overlay != null) UnityEngine.Object.Destroy(overlay);
            overlay = null;
        }

        private static void RowText(RectTransform panel, string name, string hint, float y)
        {
            var label = UIKit.Label(panel, name, Style.BodySize, Palette.Text, true, TextAnchor.UpperLeft);
            UIKit.Place(label.Rect, new Vector2(0f, 1f), new Vector2(48f, y), new Vector2(PanelWidth - ValueWidth - 130f, 34f));
            var sub = UIKit.Label(panel, hint, Style.MinSize, Palette.MutedText, false, TextAnchor.UpperLeft);
            UIKit.Place(sub.Rect, new Vector2(0f, 1f), new Vector2(48f, y - 34f), new Vector2(PanelWidth - ValueWidth - 130f, 28f));
        }

        private static KitButton Row(RectTransform panel, string name, string hint, Action onClick, ref float y)
        {
            RowText(panel, name, hint, y);
            var b = UIKit.Button(panel, string.Empty, ButtonStyle.Secondary, onClick);
            UIKit.Place((RectTransform)b.transform, new Vector2(1f, 1f), new Vector2(-48f, y), new Vector2(ValueWidth, RowHeight - 4f));
            b.Label.Size = Style.SmallSize;
            y -= RowHeight + RowGap;
            return b;
        }

        private static void VolumeRow(RectTransform panel, ref float y)
        {
            RowText(panel, "Sound volume", "Five steps from quiet to full.", y);
            var minus = UIKit.Button(panel, "-", ButtonStyle.Secondary, () => StepVolume(-1));
            UIKit.Place((RectTransform)minus.transform, new Vector2(1f, 1f), new Vector2(-48f - ValueWidth + 72f, y), new Vector2(72f, RowHeight - 4f));
            var plus = UIKit.Button(panel, "+", ButtonStyle.Secondary, () => StepVolume(1));
            UIKit.Place((RectTransform)plus.transform, new Vector2(1f, 1f), new Vector2(-48f, y), new Vector2(72f, RowHeight - 4f));
            volume = UIKit.Label(panel, string.Empty, Style.SmallSize, Palette.Cyan, true, TextAnchor.MiddleCenter);
            UIKit.Place(volume.Rect, new Vector2(1f, 1f), new Vector2(-48f - 72f, y), new Vector2(ValueWidth - 144f, RowHeight - 4f));
            y -= RowHeight + RowGap;
        }

        private static void StepVolume(int direction)
        {
            int step = Mathf.RoundToInt(GameSettings.Volume * VolumeSteps) + direction;
            GameSettings.Volume = Mathf.Clamp(step, 0, VolumeSteps) / (float)VolumeSteps;
        }

        private static string OnOff(bool on) => on ? "ON" : "off";

        private static void Refresh()
        {
            if (overlay == null) return;
            motion.Text = OnOff(GameSettings.ReduceMotion);
            large.Text = OnOff(GameSettings.LargeText);
            touch.Text = OnOff(GameSettings.TouchControls);
            mute.Text = AudioSynth.Muted ? "MUTED" : "SOUND ON";
            alerts.Text = GameSettings.AlertsReduced ? "Reduced" : "Full";
            hints.Text = OnOff(!GameSettings.HintsOff);
            quality.Text = QualityNames[Mathf.Clamp(GameSettings.Quality, 0, QualityNames.Length - 1)];
            volume.Text = Mathf.RoundToInt(GameSettings.Volume * 100f) + "%";
        }
    }
}
