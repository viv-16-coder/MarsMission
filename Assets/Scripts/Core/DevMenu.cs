// AI-assisted: Claude Code
using System;
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// Developer menu (Editor and development builds only): a DEV button bottom-right that opens a list of every
    /// screen. Jumping to a screen first fills GameState with a plausible mid-run state for that point.
    /// </summary>
    public static class DevMenu
    {
        private const float PanelWidth = 380f;
        private const float RowHeight = 34f;
        private const float RowSpacing = 4f;

        private static GameObject panel;

        /// <summary>Resets static state (used when entering Play mode without a domain reload).</summary>
        public static void ResetStatics() => panel = null;

        /// <summary>Adds the DEV button and hidden panel to the HUD layer. Does nothing in release builds (Debug.isDebugBuild is true only in the Editor and development builds).</summary>
        public static void Install(RectTransform hud)
        {
            if (!Debug.isDebugBuild || !Balance.DevMenuEnabled) return;

            var toggle = UIKit.Button(hud, "DEV", ButtonStyle.Ghost, Toggle);
            UIKit.Place((RectTransform)toggle.transform, new Vector2(1f, 0f), new Vector2(-Style.Spacing, Style.Spacing), new Vector2(110f, 48f));
            toggle.Label.Size = Style.SmallSize;

            var ids = (ScreenId[])Enum.GetValues(typeof(ScreenId));
            float height = (ids.Length + 3) * (RowHeight + RowSpacing) + 70f;
            var bg = UIKit.Panel(hud, new Vector4(0f, 0f, 0f, 0f), Palette.WithAlpha(Palette.PanelOpaque, 0.97f), Palette.Amber);
            UIKit.Place(bg.rectTransform, new Vector2(1f, 0f), new Vector2(-Style.Spacing, 80f), new Vector2(PanelWidth, height));
            panel = bg.gameObject;

            var title = UIKit.Label(bg.rectTransform, "DEV: jump to screen", Style.SmallSize, Palette.Amber, true, TextAnchor.UpperCenter);
            UIKit.Stretch(title.Rect, 12f, 0f, 12f, 14f);

            var column = UIKit.Column(bg.rectTransform, RowSpacing);
            UIKit.Stretch(column, 20f, 16f, 20f, 50f);
            for (int i = 0; i < ids.Length; i++)
            {
                var id = ids[i];
                string label = ScreenFlow.DisplayName(id) + (ScreenManager.Instance != null && ScreenManager.Instance.HasScreen(id) ? "" : "  (placeholder)");
                AddRow(column, label, () => Jump(id));
            }
            AddRow(column, "Text audit (F9)", () => { Toggle(); TextFitAudit.Run(); });
            AddRow(column, "Reset GameState", () => { GameState.ResetAll(); UIKit.Toast("GameState reset."); });
            AddRow(column, "Close", Toggle);
            panel.SetActive(false);
        }

        private static void AddRow(RectTransform column, string text, Action onClick)
        {
            var b = UIKit.Button(column, text, ButtonStyle.Secondary, onClick);
            b.Label.Size = Style.SmallSize;
            UIKit.LayoutSize(b, PanelWidth - 40f, RowHeight);
        }

        private static void Toggle()
        {
            if (panel == null) return;
            panel.SetActive(!panel.activeSelf);
            if (panel.activeSelf) panel.transform.SetAsLastSibling();
        }

        private static void Jump(ScreenId id)
        {
            PrepareFor(id);
            if (panel != null) panel.SetActive(false);
            if (ScreenManager.Instance != null) ScreenManager.Instance.Show(id);
        }

        /// <summary>
        /// Fills GameState as if the player had played up to this screen with the "balanced" ship.
        /// Values after the design are rough stand-ins so each screen can be tested on its own.
        /// </summary>
        public static void PrepareFor(ScreenId id)
        {
            if (id == ScreenId.Title || id == ScreenId.DesignRoom || id == ScreenId.Sources)
            {
                GameState.ResetAll();
                return;
            }

            GameState.LoadPreset("balanced");
            if (id == ScreenId.Takeoff || id == ScreenId.Transit) return;

            // Strike: 75 percent of the journey flown at Normal speed.
            float strikeSeconds = GameRules.TransitDuration(Balance.SpeedNormal) * Balance.StrikeProgress;
            GameRules.ApplyTransitDrain(strikeSeconds, Balance.SpeedNormal);
            GameState.progress = Balance.StrikeProgress;
            if (id == ScreenId.Strike) return;

            // After the strike: a typical repair, then the rest of the journey.
            const float typicalRepairSeconds = 40f;
            const float typicalOxygenLoss = 15f;
            GameState.partsPlaced = Mathf.Min(GameState.partsNeeded, GameState.partsAvailable);
            GameState.strikeSeconds = typicalRepairSeconds;
            GameState.fuelLeft = Mathf.Max(0f, GameState.fuelLeft - GameRules.RepairFuelPenalty(typicalRepairSeconds));
            GameRules.DrainOxygen(typicalOxygenLoss);
            GameState.leakRate = GameRules.LeakRate(GameState.breachMultiplier, GameState.partsPlaced, GameState.partsNeeded);
            GameRules.ApplyTransitDrain(GameRules.TransitDuration(Balance.SpeedNormal) * (1f - Balance.StrikeProgress), Balance.SpeedNormal);
            GameState.progress = 1f;
            if (id == ScreenId.Landing) return;

            GameRules.ApplySite("jezero");
            if (id == ScreenId.Descent || id == ScreenId.Base) return;

            // Debrief: a decent base run.
            const float typicalSurfaceFood = 44f;
            const float typicalSurfaceWater = 44f;
            const float typicalSurfacePower = 22f;
            GameState.solarDeployed = true;
            GameState.baseDeployed = true;
            GameState.driven = true;
            GameState.samples = Balance.MaxSamples;
            GameState.dataSent = true;
            GameState.dataGenerated = GameRules.DataPerSample() * Balance.MaxSamples;
            GameState.dataReturned = Mathf.Min(GameState.dataGenerated, GameRules.DownlinkPerSend() * 2f);
            GameState.sendsUsed = 2;
            GameState.step = GameRules.TotalBaseSteps();
            GameState.surfaceFood = typicalSurfaceFood;
            GameState.surfaceWater = typicalSurfaceWater;
            GameState.surfacePower = typicalSurfacePower;
            GameRules.ComputeScores();
        }
    }
}
