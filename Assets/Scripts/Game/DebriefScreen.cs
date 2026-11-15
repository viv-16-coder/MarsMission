// AI-assisted: Claude Code
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// Act 6, the Debrief: a count-up report card, a glowing tier banner, the final transmission, three cause-and-effect
    /// lines, lessons to keep, a mission report of every choice and its effect, and a "versus Perseverance" card.
    /// </summary>
    public sealed class DebriefScreen : GameScreen
    {
        private const float CountSeconds = 1.8f;
        private const float BannerPulseSpeed = 0.6f;
        private const float ReferenceRoverKg = 100f;

        private UILabel banner;
        private UILabel totalLabel;
        private UILabel teamLabel;
        private Image bannerGlow;
        private UIBar scienceBar, safetyBar, budgetBar, resourcesBar;
        private UITypewriter ending;
        private UILabel causes;
        private UILabel lessons;
        private UILabel report;
        private UILabel perseverance;
        private RectTransform moteLayer;
        private ParticleEmitter motes;
        private TweenHandle glowPulse;
        private float time;
        private int shownTotal;

        public override ScreenId Id => ScreenId.Debrief;

        public override void Build(RectTransform root)
        {
            moteLayer = UIKit.Stretch(UIKit.Rect("Motes", root));
            var stage = C1Layout.Stage(root);

            var glowRt = C1Layout.Region(stage, "Banner Glow", 360f, -30f, 1560f, 190f);
            bannerGlow = glowRt.gameObject.AddComponent<Image>();
            bannerGlow.sprite = ProcTex.GlowCircle;
            bannerGlow.raycastTarget = false;
            banner = UIKit.Label(stage, string.Empty, 64f, Palette.Text, true, TextAnchor.MiddleCenter);
            UIKit.Anchor(banner.Rect, C1Layout.Anchors(300f, 20f, 1620f, 120f));

            // Left: report card.
            var card = C1Layout.Glass(stage, 40f, 150f, 620f, 880f).rectTransform;
            C1Layout.Caption(card, "REPORT CARD");
            scienceBar = ScoreBar(card, "SCIENCE", 56f);
            safetyBar = ScoreBar(card, "SAFETY", 146f);
            budgetBar = ScoreBar(card, "BUDGET EFFICIENCY", 236f);
            resourcesBar = ScoreBar(card, "RESOURCES LEFT", 326f);
            var totalCaption = UIKit.Label(card, "TOTAL SCORE", Style.SmallSize, Palette.MutedText, true, TextAnchor.UpperLeft);
            C1Layout.TopLeft(totalCaption.Rect, 30f, 430f, 300f, 28f);
            totalLabel = UIKit.Label(card, "0", 96f, Palette.Text, true, TextAnchor.UpperLeft);
            C1Layout.TopLeft(totalLabel.Rect, 30f, 462f, 520f, 132f);
            teamLabel = UIKit.Label(card, string.Empty, 18f, Palette.Cyan, false, TextAnchor.UpperLeft);
            C1Layout.TopLeft(teamLabel.Rect, 30f, 596f, 520f, 120f);

            // Middle: story, causes, lessons.
            var mid = C1Layout.Glass(stage, 640f, 150f, 1260f, 880f).rectTransform;
            C1Layout.Caption(mid, "FINAL TRANSMISSION");
            ending = UIKit.TypewriterLabel(mid, 19f, Palette.Text, TextAnchor.UpperLeft);
            C1Layout.TopLeft(ending.Label.Rect, 30f, 46f, 560f, 200f);
            C1Layout.Caption(mid, "WHY IT WENT THIS WAY", Style.Padding + 10f, 262f);
            causes = UIKit.Label(mid, string.Empty, 19f, Palette.Text, false, TextAnchor.UpperLeft);
            C1Layout.TopLeft(causes.Rect, 30f, 296f, 560f, 180f);
            C1Layout.Caption(mid, "LESSONS TO KEEP", Style.Padding + 10f, 486f);
            lessons = UIKit.Label(mid, string.Empty, 19f, Palette.Amber, false, TextAnchor.UpperLeft);
            C1Layout.TopLeft(lessons.Rect, 30f, 522f, 560f, 186f);
            lessons.AutoSize();

            // Right: mission report and Perseverance card.
            var right = C1Layout.Glass(stage, 1280f, 150f, 1880f, 640f).rectTransform;
            C1Layout.Caption(right, "MISSION REPORT  ·  each choice and its effect");
            report = UIKit.Label(right, string.Empty, 17f, Palette.Text, false, TextAnchor.UpperLeft);
            UIKit.Stretch(report.Rect, 26f, 16f, 20f, 46f);
            var pers = C1Layout.Glass(stage, 1280f, 656f, 1880f, 880f).rectTransform;
            C1Layout.Caption(pers, "YOUR MISSION VS PERSEVERANCE");
            perseverance = UIKit.Label(pers, string.Empty, 17f, Palette.Text, false, TextAnchor.UpperLeft);
            UIKit.Stretch(perseverance.Rect, 26f, 14f, 20f, 46f);

            var replay = UIKit.Button(stage, "Replay with a new budget", ButtonStyle.Primary, Replay);
            UIKit.Anchor((RectTransform)replay.transform, C1Layout.Anchors(40f, 930f, 620f, 1014f));
            var moon = UIKit.Button(stage, "Next mission: the Moon (coming soon)", ButtonStyle.Ghost,
                () => UIKit.Toast("Next mission: the Moon. Coming soon."));
            UIKit.Anchor((RectTransform)moon.transform, C1Layout.Anchors(660f, 930f, 1240f, 1014f));
            var sources = UIKit.Button(stage, "Data and Sources", ButtonStyle.Secondary, () =>
            {
                SourcesScreen.ReturnTo = ScreenId.Debrief;
                Go(ScreenNames.Sources);
            });
            UIKit.Anchor((RectTransform)sources.transform, C1Layout.Anchors(1280f, 930f, 1760f, 1014f));
        }

        private static UIBar ScoreBar(RectTransform panel, string label, float y)
        {
            var bar = UIKit.Bar(panel, label, Palette.ResourceGradient());
            bar.ShowValueAndMax = true;
            bar.WarnBelow = 0f;
            C1Layout.TopLeft((RectTransform)bar.transform, 30f, y, 520f, Style.BarHeight);
            return bar;
        }

        // ---------------- Lifecycle ----------------

        public override void OnShow()
        {
            if (string.IsNullOrEmpty(GameState.rocketId)) DevMenu.PrepareFor(ScreenId.Debrief);
            GameRules.ComputeScores();
            var tier = GameRules.Tier();
            time = 0f;
            shownTotal = -1;

            Color tierColor = tier == MissionTier.Full ? Palette.Success : tier == MissionTier.Partial ? Palette.Amber : Palette.Danger;
            banner.Text = GameRules.TierTitle(tier);
            banner.Color = tierColor;
            bannerGlow.color = Palette.WithAlpha(tierColor, 0.35f);
            glowPulse = Tween.Pulse(bannerGlow, BannerPulseSpeed, 0.4f);
            var bannerRt = banner.Rect;
            Tween.To(1.5f, 1f, 0.6f, Ease.OutBack, s => bannerRt.localScale = new Vector3(s, s, 1f));

            scienceBar.SetInstant(0f, Balance.ScienceMax);
            safetyBar.SetInstant(0f, Balance.SafetyMax);
            budgetBar.SetInstant(0f, Balance.BudgetMax);
            resourcesBar.SetInstant(0f, Balance.ResourcesMax);

            ending.Play(EndingText(tier), 55f);
            causes.Text = CauseLines();
            lessons.Text = LessonLines();
            report.Text = ReportText();
            perseverance.Text = PerseveranceText();
            teamLabel.Text = TeamText();

            AudioSynth.Play(tier == MissionTier.Lost ? Sfx.Fail : Sfx.Success);
            if (tier == MissionTier.Full)
            {
                motes = Particles.StartEmitter(ParticlePreset.Glow, moteLayer, Vector2.zero, 5f);
                motes.Area = new Vector2(Style.ReferenceWidth * 0.5f, Style.ReferenceHeight * 0.5f);
            }
            var starfield = ScreenManager.Instance != null ? ScreenManager.Instance.Starfield : null;
            if (starfield != null) starfield.SetSpeed(1f);
        }

        public override void OnHide()
        {
            glowPulse?.Kill();
            glowPulse = null;
            motes?.Stop();
            motes = null;
            Particles.StopAll(moteLayer);
        }

        public override void Tick(float dt)
        {
            time += dt;
            float t = Tween.Evaluate(Ease.OutCubic, Mathf.Clamp01(time / CountSeconds));
            scienceBar.SetValue(GameState.scoreScience * t, Balance.ScienceMax);
            safetyBar.SetValue(GameState.scoreSafety * t, Balance.SafetyMax);
            budgetBar.SetValue(GameState.scoreBudget * t, Balance.BudgetMax);
            resourcesBar.SetValue(GameState.scoreResources * t, Balance.ResourcesMax);
            int total = Mathf.RoundToInt(GameState.scoreTotal * t);
            if (total == shownTotal) return;
            shownTotal = total;
            totalLabel.Text = total + "<size=40> / 100</size>";
        }

        private static void Replay()
        {
            GameState.ResetAll();
            Go(ScreenNames.DesignRoom);
        }

        // ---------------- Text ----------------

        private static string EndingText(MissionTier tier)
        {
            float delay = GameRules.SignalDelayMinutes(GameState.distanceMillionKm);
            switch (tier)
            {
                case MissionTier.Full: return GameData.Text("ending.full").Replace("{X}", delay.ToString("0.0"));
                case MissionTier.Partial: return GameData.Text("ending.partial");
                default:
                    string lost = GameData.Text("ending.lost").Replace("{N}", GameRules.SolForStep(GameState.step).ToString());
                    return GameState.missionLost && !string.IsNullOrEmpty(GameState.lostReason)
                        ? "Mission lost: " + GameState.lostReason + ". " + lost
                        : "The mission scored too low to count as a success. " + GameData.Text("ending.partial");
            }
        }

        private static string CauseLines()
        {
            var lines = new List<string>();
            lines.Add(GameData.Text(GameState.shieldingLevel >= 2 ? "cause.strongShielding" : "cause.thinShielding"));
            if (GameState.partsAvailable < GameState.partsNeeded || GameState.partsPlaced < GameState.partsNeeded)
                lines.Add(GameData.Text("cause.fewSpares"));
            else lines.Add(GameData.Text("cause.goodSpares"));
            if (GameState.coasted) lines.Add(GameData.Text("cause.slowArrival"));
            var site = GameRules.Site();
            if (site != null)
            {
                lines.Add(GameData.Text("cause.site")
                    .Replace("{site}", site.name)
                    .Replace("{more or less}", site.sunlight >= 0.9f ? "more" : "less")
                    .Replace("{easier or harder}", site.distanceToTargetKm <= 3f ? "easier" : "harder"));
            }
            if (GameState.dataGenerated > 0f)
                lines.Add(GameData.Text("cause.antenna").Replace("{more or less}", GameRules.DataFraction() >= 0.6f ? "more" : "less"));
            return Bullets(lines, 3);
        }

        private static string LessonLines()
        {
            var lines = new List<string>();
            if (GameState.missionLost || GameState.minOxygen < 80f)
                lines.Add("Margins save missions. Shielding and spare parts are insurance you pay for in mass.");
            if (GameState.dataGenerated > 0f && GameRules.DataFraction() < 0.99f)
                lines.Add("Science only counts when it gets home. Design instruments and antenna together.");
            if (GameRules.Site() != null)
                lines.Add("Mars gets about 43 percent of Earth's sunlight, so power is always a budget there.");
            lines.Add("Every kilogram must be lifted by the rocket. Mass is the first budget of any mission.");
            lines.Add("Signals took " + GameRules.SignalDelayMinutes(GameState.distanceMillionKm).ToString("0.0") +
                      " minutes one way. Far from Earth, a mission must plan ahead and act on its own.");
            lines.Add("There is rarely one perfect design. Every gain cost you something else.");
            return Bullets(lines, 3);
        }

        private static string Bullets(List<string> lines, int max)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < lines.Count && i < max; i++)
            {
                if (i > 0) sb.Append("\n\n");
                sb.Append("-  ").Append(lines[i]);
            }
            return sb.ToString();
        }

        private static string ReportText()
        {
            var sb = new StringBuilder();
            var objective = GameData.FindObjective(GameState.objectiveId);
            var rocket = GameRules.Rocket();
            var window = GameData.FindWindow(GameState.windowId);
            sb.Append("<color=#5BC8E8>Objective:</color> ").Append(objective != null ? objective.name : "none").Append('\n');
            sb.Append("<color=#5BC8E8>Rocket:</color> ").Append(rocket != null ? rocket.name : "none")
                .Append(", mass ").Append(GameState.massUsed.ToString("0")).Append(" of ").Append(GameState.capacity)
                .Append(", budget left ").Append(GameState.budgetLeft.ToString("0")).Append('\n');
            sb.Append("<color=#5BC8E8>Shielding ").Append(GameState.shieldingLevel).Append(":</color> breach x")
                .Append(GameState.breachMultiplier.ToString("0.00")).Append(", ").Append(GameState.partsNeeded).Append(" parts to seal\n");
            sb.Append("<color=#5BC8E8>Spares ").Append(GameState.sparesLevel).Append(":</color> ").Append(GameState.partsAvailable)
                .Append(" parts on board, ").Append(GameState.partsPlaced).Append(" welded in ")
                .Append(GameState.strikeSeconds.ToString("0")).Append(" s, lowest oxygen ").Append(GameState.minOxygen.ToString("0")).Append("%\n");
            sb.Append("<color=#5BC8E8>Fuel ").Append(GameState.fuelLevel).Append(":</color> ")
                .Append(GameState.coasted ? "ran dry, coasted at half speed" : "lasted the journey")
                .Append(" (").Append(GameState.transitDays.ToString("0")).Append(" days, simplified)\n");
            sb.Append("<color=#5BC8E8>Solar ").Append(GameState.solarLevel).Append(":</color> x")
                .Append(GameRules.SolarFactor().ToString("0.0")).Append(" recharge on Mars\n");
            sb.Append("<color=#5BC8E8>Antenna ").Append(GameState.antennaLevel).Append(":</color> ")
                .Append(GameRules.DownlinkPerSend().ToString("0")).Append(" data per send, ")
                .Append(GameState.dataReturned.ToString("0")).Append(" of ").Append(GameState.dataGenerated.ToString("0")).Append(" returned\n");
            sb.Append("<color=#5BC8E8>Instruments:</color> ");
            var ids = GameState.instrumentIds;
            if (ids.Count == 0) sb.Append("none");
            for (int i = 0; i < ids.Count; i++)
            {
                var inst = GameData.FindInstrument(ids[i]);
                if (i > 0) sb.Append(", ");
                sb.Append(inst != null ? inst.name : ids[i]);
            }
            sb.Append(" (").Append(GameRules.InstrumentsMatchingObjective()).Append(" match the objective)\n");
            sb.Append("<color=#5BC8E8>Window:</color> ").Append(window != null ? window.name : "none").Append(", ")
                .Append(GameState.distanceMillionKm.ToString("0")).Append(" million km, delay ")
                .Append(GameRules.SignalDelayMinutes(GameState.distanceMillionKm).ToString("0.0")).Append(" min\n");
            if (!string.IsNullOrEmpty(GameState.siteName))
            {
                sb.Append("<color=#5BC8E8>Site:</color> ").Append(GameState.siteName).Append(", landing risk ")
                    .Append(Mathf.RoundToInt(GameState.landingRisk * 100f)).Append("%\n");
                sb.Append("<color=#5BC8E8>Base:</color> ").Append(GameState.samples).Append(" samples by Sol ")
                    .Append(GameRules.SolForStep(GameState.step)).Append(GameState.stormSeen ? ", survived a dust storm" : string.Empty).Append('\n');
            }
            sb.Append("<color=#5BC8E8>Difficulty:</color> ").Append(Balance.DifficultyNames[GameRules.Difficulty()]);
            return sb.ToString();
        }

        private static string PerseveranceText()
        {
            string you = string.IsNullOrEmpty(GameState.siteName) ? "You did not reach the surface this time." : "You landed at " + GameState.siteName + ".";
            return "Perseverance landed at Jezero Crater (18.4386 N, 77.5031 E) in February 2021. NASA weighed engineering limits " +
                   "and science merit when choosing the site. " + you + " On Mars (gravity 3.71 m/s2) a " +
                   ReferenceRoverKg.ToString("0") + " kg load weighs what " + GameRules.MarsWeight(ReferenceRoverKg).ToString("0.0") + " kg does on Earth.";
        }

        private static string TeamText()
        {
            if (!GameState.teamMode) return "Solo mission. Try Team Mode on the title screen: four roles, four goals, one ship.";
            var sb = new StringBuilder();
            int met = GameRules.TeamGoalsMet();
            sb.Append("TEAM GOALS MET: ").Append(met).Append(" of ").Append(Balance.TeamRoles).Append("  (bonus +")
                .Append((met * Balance.TeamBonusPerGoal).ToString("0.#")).Append(")\n");
            for (int i = 0; i < Balance.TeamRoles; i++)
                sb.Append(GameRules.TeamGoalMet(i) ? "[met] " : "[missed] ").Append(GameRules.TeamRoleNames[i]).Append('\n');
            return sb.ToString();
        }
    }
}
