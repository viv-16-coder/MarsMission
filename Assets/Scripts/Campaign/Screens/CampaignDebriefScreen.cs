// AI-assisted: Claude Code
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// S8 campaign debrief: the seven-part score, a Concept of Operations report built from NASA's outline,
    /// the verification matrix for the chosen requirements, and cause-and-effect lines for every key choice.
    /// </summary>
    public sealed class CampaignDebriefScreen : GameScreen
    {
        private const int Categories = 7;
        private const float RowHeight = 62f;
        private const float TrackWidth = 500f;
        private const float CountSeconds = 1.4f;
        private const int CausesPerPage = 3;
        private const int ConOpsPages = 3;
        private const int MatrixRows = CampaignRules.RequirementsToChoose;

        private static readonly string[] CategoryNames =
            { "Science", "Safety", "Budget", "Resources", "Sustainability", "Engineering process", "Skill" };
        private static readonly float[] CategoryMax =
        {
            CampaignRules.ScienceMax, CampaignRules.SafetyMax, CampaignRules.BudgetMax, CampaignRules.ResourcesMax,
            CampaignRules.SustainabilityMax, CampaignRules.ProcessMax, CampaignRules.SkillMax
        };
        private static readonly Color GoldTint = new Color(0.85f, 0.62f, 0.3f);
        private static readonly Color SlateTint = new Color(0.2f, 0.24f, 0.32f);

        private Image grade;
        private UILabel banner, totalLine, totalBig, segments, conOps, conOpsPager, causesLabel;
        private readonly UILabel[] values = new UILabel[Categories];
        private readonly RectTransform[] fills = new RectTransform[Categories];
        private readonly float[] scores = new float[Categories];
        private readonly UILabel[] matrixText = new UILabel[MatrixRows];
        private readonly UILabel[] matrixResult = new UILabel[MatrixRows];
        private KitButton causesButton;
        private readonly string[] conOpsText = new string[ConOpsPages];
        private List<string> causes = new List<string>();
        private int conOpsPage, causesPage;
        private TweenHandle countUp;

        public override ScreenId Id => ScreenId.CampaignDebrief;

        public override void Build(RectTransform root)
        {
            grade = UIKit.AddImage(root, "Colour Grade", null, Palette.WithAlpha(GoldTint, 0.1f));
            UIKit.Vignette(root, Palette.WithAlpha(Palette.NightNavy, 0.7f));
            var stage = C1Layout.Stage(root);

            banner = UIKit.Label(stage, string.Empty, 34f, Palette.Text, true, TextAnchor.MiddleLeft);
            UIKit.Anchor(banner.Rect, C1Layout.Anchors(40f, 20f, 530f, 76f));
            totalLine = UIKit.Label(stage, string.Empty, Style.SmallSize, Palette.Beige, false, TextAnchor.MiddleLeft);
            UIKit.Anchor(totalLine.Rect, C1Layout.Anchors(40f, 78f, 530f, 112f));
            var stepper = ProcessStepper.Build(stage, ProcessStepper.Steps.Length);
            C1Layout.TopLeft(stepper, 540f, 24f, ProcessStepper.Width, ProcessStepper.Height);
            stepper.localScale = new Vector3(0.9f, 0.9f, 1f);

            BuildScores(stage);
            BuildConOps(stage);
            BuildMatrix(stage);

            var again = UIKit.Button(stage, "New campaign", ButtonStyle.Primary, CampaignState.StartCampaign);
            UIKit.Anchor((RectTransform)again.transform, C1Layout.Anchors(40f, 966f, 440f, 1042f));
            var title = UIKit.Button(stage, "Title", ButtonStyle.Secondary, () => { GameState.ResetAll(); Go(ScreenId.Title); });
            UIKit.Anchor((RectTransform)title.transform, C1Layout.Anchors(460f, 966f, 760f, 1042f));
            var library = UIKit.Button(stage, "Mission Library", ButtonStyle.Secondary, () =>
            {
                LibraryScreen.ReturnTo = ScreenId.CampaignDebrief;
                Go(ScreenId.Library);
            });
            UIKit.Anchor((RectTransform)library.transform, C1Layout.Anchors(780f, 966f, 1180f, 1042f));
            var sources = UIKit.Button(stage, "Data and Sources", ButtonStyle.Secondary, () =>
            {
                SourcesScreen.ReturnTo = ScreenId.CampaignDebrief;
                Go(ScreenId.Sources);
            });
            UIKit.Anchor((RectTransform)sources.transform, C1Layout.Anchors(1200f, 966f, 1620f, 1042f));
        }

        private void BuildScores(RectTransform stage)
        {
            var panel = C1Layout.Glass(stage, 40f, 136f, 600f, 950f).rectTransform;
            C1Layout.Caption(panel, "REPORT CARD");
            for (int i = 0; i < Categories; i++)
            {
                float y = 48f + i * RowHeight;
                var name = UIKit.Label(panel, CategoryNames[i], Style.SmallSize, Palette.Text, false, TextAnchor.MiddleLeft);
                C1Layout.TopLeft(name.Rect, 30f, y, 320f, 30f);
                values[i] = UIKit.Label(panel, string.Empty, Style.SmallSize, Palette.Beige, true, TextAnchor.MiddleRight);
                C1Layout.TopLeft(values[i].Rect, 350f, y, 180f, 30f);

                var track = UIKit.Rect("Track", panel);
                C1Layout.TopLeft(track, 30f, y + 34f, TrackWidth, 12f);
                var trackImg = track.gameObject.AddComponent<Image>();
                trackImg.color = Palette.BarTrack;
                trackImg.raycastTarget = false;
                UIKit.MakeRounded(trackImg, ProcTex.RoundedFill, 6f);
                fills[i] = UIKit.Rect("Fill", track);
                fills[i].anchorMin = Vector2.zero;
                fills[i].anchorMax = new Vector2(0f, 1f);
                fills[i].pivot = new Vector2(0f, 0.5f);
                fills[i].offsetMin = fills[i].offsetMax = Vector2.zero;
                var fillImg = fills[i].gameObject.AddComponent<Image>();
                fillImg.color = i == 4 ? Palette.Success : i < 2 ? Palette.Cyan : Palette.CoolBlue;
                fillImg.raycastTarget = false;
                UIKit.MakeRounded(fillImg, ProcTex.RoundedFill, 6f);
            }

            float totalY = 48f + Categories * RowHeight + 6f;
            var totalName = UIKit.Label(panel, "TOTAL", Style.Heading2Size, Palette.Beige, true, TextAnchor.MiddleLeft);
            C1Layout.TopLeft(totalName.Rect, 30f, totalY, 200f, 50f);
            totalBig = UIKit.Label(panel, string.Empty, Style.HeadingSize, Palette.MarsOrange, true, TextAnchor.MiddleRight);
            C1Layout.TopLeft(totalBig.Rect, 230f, totalY - 4f, 300f, 58f);

            C1Layout.Caption(panel, "FOUR MISSION SEGMENTS", 30f, totalY + 70f);
            segments = UIKit.Label(panel, string.Empty, Style.MinSize, Palette.Text, false, TextAnchor.UpperLeft);
            C1Layout.TopLeft(segments.Rect, 30f, totalY + 104f, 500f, 200f);
        }

        private void BuildConOps(RectTransform stage)
        {
            var panel = C1Layout.Glass(stage, 620f, 136f, 1260f, 950f).rectTransform;
            C1Layout.Caption(panel, "CONCEPT OF OPERATIONS");
            conOps = UIKit.Label(panel, string.Empty, Style.SmallSize, Palette.Text, false, TextAnchor.UpperLeft);
            C1Layout.TopLeft(conOps.Rect, 30f, 48f, 580f, 670f);

            var prev = UIKit.Button(panel, "Back", ButtonStyle.Ghost, () => TurnConOps(-1));
            UIKit.Place((RectTransform)prev.transform, new Vector2(0f, 0f), new Vector2(30f, 20f), new Vector2(160f, 56f));
            prev.Label.Size = Style.SmallSize;
            var next = UIKit.Button(panel, "Next", ButtonStyle.Secondary, () => TurnConOps(1));
            UIKit.Place((RectTransform)next.transform, new Vector2(1f, 0f), new Vector2(-30f, 20f), new Vector2(160f, 56f));
            next.Label.Size = Style.SmallSize;
            conOpsPager = UIKit.Label(panel, string.Empty, Style.SmallSize, Palette.MutedText, true, TextAnchor.MiddleCenter);
            UIKit.Place(conOpsPager.Rect, new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(200f, 56f));
        }

        private void BuildMatrix(RectTransform stage)
        {
            var panel = C1Layout.Glass(stage, 1280f, 136f, 1880f, 950f).rectTransform;
            C1Layout.Caption(panel, "VERIFICATION MATRIX");
            for (int i = 0; i < MatrixRows; i++)
            {
                float y = 46f + i * 108f;
                matrixText[i] = UIKit.Label(panel, string.Empty, Style.MinSize, Palette.Text, false, TextAnchor.UpperLeft);
                C1Layout.TopLeft(matrixText[i].Rect, 30f, y, 430f, 100f);
                matrixResult[i] = UIKit.Label(panel, string.Empty, Style.SmallSize, Palette.Success, true, TextAnchor.UpperRight);
                C1Layout.TopLeft(matrixResult[i].Rect, 460f, y, 110f, 30f);
            }

            C1Layout.Caption(panel, "CAUSE AND EFFECT", 30f, 380f);
            causesLabel = UIKit.Label(panel, string.Empty, Style.MinSize, Palette.Text, false, TextAnchor.UpperLeft);
            C1Layout.TopLeft(causesLabel.Rect, 30f, 414f, 540f, 310f);
            causesButton = UIKit.Button(panel, string.Empty, ButtonStyle.Secondary, TurnCauses);
            UIKit.Place((RectTransform)causesButton.transform, new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(420f, 56f));
            causesButton.Label.Size = Style.SmallSize;
        }

        public override void OnShow()
        {
            CampaignRules.ComputeScores();
            var tier = GameRules.Tier();
            bool lost = tier == MissionTier.Lost;
            grade.color = Palette.WithAlpha(lost ? SlateTint : GoldTint, lost ? 0.22f : 0.1f);
            banner.Text = GameRules.TierTitle(tier);
            banner.Color = tier == MissionTier.Full ? Palette.Sand : lost ? Palette.Danger : Palette.Beige;
            totalLine.Text = CampaignState.astronautName + "'s campaign, " + Balance.DifficultyNames[GameRules.Difficulty()] +
                             (GameState.missionLost && !string.IsNullOrEmpty(GameState.lostReason) ? ": " + GameState.lostReason : string.Empty);

            scores[0] = GameState.scoreScience; scores[1] = GameState.scoreSafety; scores[2] = GameState.scoreBudget;
            scores[3] = GameState.scoreResources; scores[4] = CampaignState.scoreSustainability;
            scores[5] = CampaignState.scoreProcess; scores[6] = CampaignState.scoreSkill;
            float total = GameState.scoreTotal;
            countUp?.Kill();
            countUp = Tween.To(0f, 1f, CountSeconds, Ease.OutCubic, t =>
            {
                if (totalBig == null) return;
                for (int i = 0; i < Categories; i++)
                {
                    float v = scores[i] * t;
                    values[i].Text = v.ToString("0.0") + " / " + CategoryMax[i].ToString("0");
                    fills[i].anchorMax = new Vector2(Mathf.Clamp01(v / CategoryMax[i]), 1f);
                }
                totalBig.Text = Mathf.RoundToInt(total * t) + " / 100";
            });
            AudioSynth.Play(lost ? Sfx.Fail : Sfx.Success, 0.8f);

            BuildSegmentsText();
            BuildConOpsText();
            conOpsPage = 0;
            ShowConOps();

            var ids = CampaignState.requirementIds;
            for (int i = 0; i < MatrixRows; i++)
            {
                var def = i < ids.Count ? CampaignRules.Find(ids[i]) : null;
                if (def == null)
                {
                    matrixText[i].Text = i == 0 && ids.Count == 0 ? "No requirements were chosen." : string.Empty;
                    matrixResult[i].Text = string.Empty;
                    continue;
                }
                bool pass = def.check();
                matrixText[i].Text = "<b>" + def.text + "</b>\nVerified by: " + def.verifiedBy + "\nMeasured: " + def.measured();
                matrixResult[i].Text = pass ? "PASS" : "FAIL";
                matrixResult[i].Color = pass ? Palette.Success : Palette.Danger;
            }

            causes = CampaignRules.Causes();
            causesPage = 0;
            ShowCauses();
        }

        public override void OnHide()
        {
            countUp?.Kill();
            countUp = null;
        }

        private void BuildSegmentsText()
        {
            var rocket = GameRules.Rocket();
            float delay = GameRules.SignalDelayMinutes(GameState.distanceMillionKm);
            segments.Text =
                "Launch: " + (rocket != null ? rocket.name : "rocket") + "\n" +
                "Space: your ship, " + GameState.instrumentIds.Count + " instruments\n" +
                "Ground: Mission Control, " + delay.ToString("0.0") + " min delay\n" +
                "User: the *scientists* who study the data\n\n" +
                "*Who uses your data?* Begin with the end in mind.";
        }

        private void BuildConOpsText()
        {
            var objective = GameData.FindObjective(GameState.objectiveId);
            var rocket = GameRules.Rocket();
            var sb = new StringBuilder(600);

            sb.Append("<b>1. MISSION GOALS</b>\n");
            sb.Append(objective != null ? objective.name : "Explore Mars").Append(".\n");
            var ids = CampaignState.requirementIds;
            for (int i = 0; i < ids.Count; i++)
            {
                var def = CampaignRules.Find(ids[i]);
                if (def != null) sb.Append("- ").Append(def.text).Append('\n');
            }
            sb.Append("\n<b>2. SYSTEM AND KEY ELEMENTS</b>\n");
            sb.Append("Rocket: ").Append(rocket != null ? rocket.name : "none").Append(", ")
              .Append(Mathf.RoundToInt(GameState.massUsed)).Append(" of ").Append(GameState.capacity).Append(" mass used.\n");
            sb.Append("Shielding ").Append(GameState.shieldingLevel).Append(", fuel ").Append(GameState.fuelLevel)
              .Append(", solar ").Append(GameState.solarLevel).Append(", antenna ").Append(GameState.antennaLevel)
              .Append(", spares ").Append(GameState.sparesLevel).Append(".\n");
            sb.Append("Instruments: ");
            for (int i = 0; i < GameState.instrumentIds.Count; i++)
            {
                var inst = GameData.FindInstrument(GameState.instrumentIds[i]);
                if (i > 0) sb.Append(", ");
                sb.Append(inst != null ? inst.name : GameState.instrumentIds[i]);
            }
            if (GameState.instrumentIds.Count == 0) sb.Append("none");
            sb.Append(".\nBuild and Verify: ").Append(CampaignState.verifyPassed).Append(" checks passed, ")
              .Append(CampaignState.risksAccepted).Append(" risks accepted.");
            conOpsText[0] = sb.ToString();

            sb.Length = 0;
            sb.Append("<b>3. NOMINAL SCENARIO TIMELINE</b>\n");
            sb.Append("Launch, then a transit of about ").Append(Mathf.RoundToInt(GameState.transitDays)).Append(" days.\n");
            sb.Append("Mission-day events completed: ").Append(CampaignState.eventIndex).Append(" of 9.\n");
            sb.Append("Landing at ").Append(string.IsNullOrEmpty(GameState.siteName) ? "no site" : GameState.siteName).Append(": ")
              .Append(LandingWord()).Append(".\n");
            sb.Append("Surface operations: ").Append(CampaignState.solsCompleted).Append(" sols, ")
              .Append(GameState.samples).Append(" samples, ").Append(CampaignState.harvests).Append(" harvests.\n");
            sb.Append("\n<b>4. OFF-NOMINAL SCENARIOS</b>\n");
            sb.Append("Hull strike: ").Append(GameState.partsPlaced).Append(" of ").Append(GameState.partsNeeded)
              .Append(" parts placed, lowest oxygen *").Append(Mathf.RoundToInt(GameState.minOxygen)).Append("%*.\n");
            sb.Append("Solar storm: ").Append(CampaignState.stormSheltered ? "crew sheltered in time" : "crew not sheltered").Append(".\n");
            sb.Append("Mars weather: ").Append(CampaignState.stormsSeen).Append(" storms, prepared for ")
              .Append(CampaignState.stormsPrepared).Append(".\n");
            sb.Append("Dust on panels: worst loss ").Append(Mathf.RoundToInt(CampaignState.worstDustLoss * 100f)).Append("%, ")
              .Append(CampaignState.panelsCleaned).Append(" cleanings.");
            conOpsText[1] = sb.ToString();

            sb.Length = 0;
            sb.Append("<b>5. RISKS</b>\n");
            sb.Append("Landing risk at the site: ").Append(Mathf.RoundToInt(CampaignRules.EffectiveLandingRisk() * 100f)).Append("%.\n");
            sb.Append("Crew health at the end: ").Append(Mathf.RoundToInt(CampaignState.crewHealth)).Append("%.\n");
            sb.Append("Supplies at the end: oxygen ").Append(Pct(CampaignState.endOxygenFrac)).Append(", water ")
              .Append(Pct(CampaignState.endWaterFrac)).Append(", food ").Append(Pct(CampaignState.endFoodFrac))
              .Append(", battery ").Append(Pct(CampaignState.endBatteryFrac)).Append(".\n");
            sb.Append("\n<b>6. SCIENTIFIC IMPACT</b>\n");
            sb.Append("Data returned: *").Append(Mathf.RoundToInt(CampaignRules.DataReturned01() * 100f)).Append("%*. Data points: ")
              .Append(Mathf.RoundToInt(CampaignState.dataPoints)).Append(".\n");
            sb.Append("Observation points: ").Append(CampaignState.observationPoints).Append(" from ")
              .Append(CampaignState.photos).Append(" photos.\n");
            sb.Append("Self-sufficiency: water ").Append(Pct(CampaignState.waterSelfSufficiency)).Append(", food ")
              .Append(Pct(CampaignState.foodSelfSufficiency)).Append(".\n");
            sb.Append("\n<b>MILESTONES</b>\n");
            var milestones = CampaignState.milestones;
            if (milestones.Count == 0) sb.Append("None reached this time.");
            for (int i = 0; i < milestones.Count && i < 6; i++) sb.Append("- ").Append(milestones[i]).Append('\n');
            conOpsText[2] = sb.ToString();
        }

        private static string Pct(float fraction) => Mathf.RoundToInt(Mathf.Clamp(fraction, 0f, 9.99f) * 100f) + "%";

        private static string LandingWord()
        {
            switch (CampaignState.landingOutcome)
            {
                case 1: return "soft touchdown";
                case 2: return "hard landing";
                case 3: return "crash";
                default: return "not reached";
            }
        }

        private void TurnConOps(int delta)
        {
            conOpsPage = (conOpsPage + delta + ConOpsPages) % ConOpsPages;
            ShowConOps();
        }

        private void ShowConOps()
        {
            conOps.Text = conOpsText[conOpsPage];
            conOpsPager.Text = (conOpsPage + 1) + " of " + ConOpsPages;
        }

        private void TurnCauses()
        {
            int pages = Mathf.Max(1, Mathf.CeilToInt(causes.Count / (float)CausesPerPage));
            causesPage = (causesPage + 1) % pages;
            ShowCauses();
        }

        private void ShowCauses()
        {
            int pages = Mathf.Max(1, Mathf.CeilToInt(causes.Count / (float)CausesPerPage));
            var sb = new StringBuilder(400);
            int start = causesPage * CausesPerPage;
            for (int i = start; i < causes.Count && i < start + CausesPerPage; i++)
            {
                if (i > start) sb.Append("\n\n");
                sb.Append(causes[i]);
            }
            causesLabel.Text = sb.ToString();
            causesButton.Text = "More causes (" + (causesPage + 1) + " of " + pages + ")";
            causesButton.Interactable = pages > 1;
        }
    }
}
