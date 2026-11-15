// AI-assisted: Claude Code
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarsMission
{
    /// <summary>One mission requirement the player can choose in the Briefing, with its verification method.</summary>
    public sealed class RequirementDef
    {
        public string id;
        public string text;
        public string verifiedBy;
        public Func<bool> check;
        public Func<string> measured;
    }

    /// <summary>
    /// Campaign rules: the eight mission requirements, the campaign score (0 to 100) and the cause-and-effect
    /// lines for the debrief. All weights here are game balance. Quick Mission scoring is untouched.
    /// </summary>
    public static class CampaignRules
    {
        public const int RequirementsToChoose = 3;
        public const float ScienceMax = 25f, SafetyMax = 15f, BudgetMax = 10f, ResourcesMax = 10f,
            SustainabilityMax = 15f, ProcessMax = 15f, SkillMax = 10f;
        private const float LostScoreCap = 49f;
        private const float DataPointsTarget = 60f;
        private const float ObservationTarget = 6f;
        private const float UpgradeTarget = 4f;
        private const int VerifyStations = 5;

        /// <summary>Suit accent colours offered in the Briefing (index stored in CampaignState.suitColor).</summary>
        public static readonly Color[] SuitColors =
        {
            Palette.MarsOrange, Palette.Cyan, Palette.Sand, Palette.Success, Palette.CoolBlue
        };

        /// <summary>Preset astronaut names (no text field is needed in the browser).</summary>
        public static readonly string[] AstronautNames = { "Alex", "Mira", "Kenji", "Zara", "Noor", "Tomas" };

        /// <summary>The player's suit accent colour.</summary>
        public static Color SuitColor => SuitColors[Mathf.Clamp(CampaignState.suitColor, 0, SuitColors.Length - 1)];

        private static RequirementDef[] all;

        /// <summary>The eight requirements (brief section 16).</summary>
        public static RequirementDef[] All
        {
            get
            {
                if (all == null) all = BuildRequirements();
                return all;
            }
        }

        /// <summary>Finds a requirement by id, or null.</summary>
        public static RequirementDef Find(string id)
        {
            var list = All;
            for (int i = 0; i < list.Length; i++) if (list[i].id == id) return list[i];
            return null;
        }

        /// <summary>Fraction of data returned, from Quick Mission data or colony data points, raised by antenna alignment.</summary>
        public static float DataReturned01()
        {
            float fromDownlink = GameRules.DataFraction();
            float fromColony = Mathf.Clamp01(CampaignState.dataPoints / DataPointsTarget);
            return Mathf.Clamp01(Mathf.Max(fromDownlink, fromColony) * (0.85f + 0.15f * CampaignState.commsQuality));
        }

        /// <summary>Landing risk after the mid-course correction (better accuracy lowers it by up to 30 percent).</summary>
        public static float EffectiveLandingRisk() =>
            Mathf.Clamp01(GameState.landingRisk * (1f - 0.3f * CampaignState.navAccuracy));

        private static RequirementDef[] BuildRequirements()
        {
            return new[]
            {
                Req("samples", "Return at least 2 samples", "counting sealed sample tubes at the base",
                    () => GameState.samples >= 2, () => GameState.samples + " samples"),
                Req("risk", "Landing risk at most 35%", "site slope and rock survey before descent",
                    () => EffectiveLandingRisk() <= 0.35f, () => Mathf.RoundToInt(EffectiveLandingRisk() * 100f) + "% risk"),
                Req("delay", "Signal delay at most 15 minutes", "distance divided by the speed of light",
                    () => GameRules.SignalDelayMinutes(GameState.distanceMillionKm) <= 15f,
                    () => GameRules.SignalDelayMinutes(GameState.distanceMillionKm).ToString("0.0") + " min"),
                Req("budget", "Budget left at least 10", "the cost sheet at design review",
                    () => GameState.budgetLeft >= 10f, () => Mathf.RoundToInt(GameState.budgetLeft) + " left"),
                Req("mass", "Mass at most 90% of capacity", "weighing the ship on the mass scale",
                    () => GameState.capacity > 0 && GameState.massUsed <= 0.9f * GameState.capacity,
                    () => (GameState.capacity > 0 ? Mathf.RoundToInt(100f * GameState.massUsed / GameState.capacity) : 0) + "% used"),
                Req("oxygen", "Oxygen never below 40%", "the cabin oxygen log, lowest reading",
                    () => GameState.minOxygen >= 40f, () => "lowest " + Mathf.RoundToInt(GameState.minOxygen) + "%"),
                Req("data", "Return at least 80% of data", "comparing data stored with data received",
                    () => DataReturned01() >= 0.8f, () => Mathf.RoundToInt(DataReturned01() * 100f) + "% returned"),
                Req("water", "Water self-sufficient by sol 20", "water produced divided by water used",
                    () => CampaignState.waterSelfSufficiency >= 1f,
                    () => Mathf.RoundToInt(CampaignState.waterSelfSufficiency * 100f) + "% of use")
            };
        }

        private static RequirementDef Req(string id, string text, string verifiedBy, Func<bool> check, Func<string> measured) =>
            new RequirementDef { id = id, text = text, verifiedBy = verifiedBy, check = check, measured = measured };

        /// <summary>Number of chosen requirements that pass.</summary>
        public static int RequirementsMet()
        {
            int met = 0;
            var ids = CampaignState.requirementIds;
            for (int i = 0; i < ids.Count; i++)
            {
                var r = Find(ids[i]);
                if (r != null && r.check()) met++;
            }
            return met;
        }

        /// <summary>
        /// Campaign score: Science 25, Safety 15, Budget 10, Resources 10, Sustainability 15, Process 15, Skill 10.
        /// Runs the Quick Mission formulas first and rescales the parts it reuses.
        /// </summary>
        public static void ComputeScores()
        {
            GameRules.ComputeScores();

            var site = GameRules.Site();
            float siteScience = site != null ? site.science : 0.6f;
            float samples01 = Mathf.Clamp01((float)GameState.samples / Balance.MaxSamples);
            float obs01 = Mathf.Clamp01(CampaignState.observationPoints / ObservationTarget);
            float match01 = Mathf.Clamp01(GameRules.ObjectiveMatch()) * Mathf.Clamp01(0.5f + 0.5f * siteScience);
            GameState.scoreScience = ScienceMax * (0.3f * samples01 + 0.25f * match01 + 0.3f * DataReturned01() + 0.15f * obs01);

            GameState.scoreSafety = SafetyMax * (
                0.4f * Mathf.Clamp01(GameState.minOxygen / Balance.OxygenStart) +
                0.3f * (1f - EffectiveLandingRisk()) +
                0.3f * Mathf.Clamp01(CampaignState.crewHealth / 100f));

            GameState.scoreBudget = BudgetMax * Mathf.Clamp01(GameState.scoreBudget / Balance.BudgetMax);

            float leftover = (CampaignState.endOxygenFrac + CampaignState.endWaterFrac +
                              CampaignState.endFoodFrac + CampaignState.endBatteryFrac) / 4f;
            GameState.scoreResources = ResourcesMax * Mathf.Clamp01(leftover / 0.6f);

            float prepared = CampaignState.stormsSeen > 0
                ? Mathf.Clamp01((float)CampaignState.stormsPrepared / CampaignState.stormsSeen) : 0.5f;
            CampaignState.scoreSustainability = SustainabilityMax * (
                0.3f * Mathf.Clamp01(CampaignState.foodSelfSufficiency) +
                0.3f * Mathf.Clamp01(CampaignState.waterSelfSufficiency) +
                0.15f * Mathf.Clamp01(CampaignState.recyclingEfficiency) +
                0.1f * Mathf.Clamp01(CampaignState.upgradesBuilt / UpgradeTarget) +
                0.15f * prepared);

            int chosen = Mathf.Max(1, CampaignState.requirementIds.Count);
            float reqs01 = (float)RequirementsMet() / chosen;
            float verify01 = Mathf.Clamp01((CampaignState.verifyPassed - 0.5f * CampaignState.risksAccepted) / VerifyStations);
            CampaignState.scoreProcess = ProcessMax * (0.6f * reqs01 + 0.4f * verify01);

            float tasks01 = CampaignState.tasksScored > 0 ? CampaignState.taskAccuracySum / CampaignState.tasksScored : 0f;
            CampaignState.scoreSkill = SkillMax * (0.5f * Mathf.Clamp01(CampaignState.landingQuality) + 0.5f * Mathf.Clamp01(tasks01));

            float total = GameState.scoreScience + GameState.scoreSafety + GameState.scoreBudget + GameState.scoreResources +
                          CampaignState.scoreSustainability + CampaignState.scoreProcess + CampaignState.scoreSkill;
            if (GameState.missionLost) total = Mathf.Min(total, LostScoreCap);
            GameState.scoreTotal = Mathf.Clamp(total, 0f, Balance.ScoreMax);
        }

        /// <summary>Cause-and-effect lines for the debrief: every choice visibly shaped the result.</summary>
        public static List<string> Causes()
        {
            var list = new List<string>();
            if (GameState.missionLost && !string.IsNullOrEmpty(GameState.lostReason))
                list.Add("Mission lost: *" + GameState.lostReason + "*.");

            list.Add(GameState.shieldingLevel >= 2
                ? "*Strong shielding* kept the hull breach small."
                : "*Thin shielding* made the hull breach larger.");
            if (GameState.partsNeeded > 0)
                list.Add(GameState.partsPlaced >= GameState.partsNeeded
                    ? "Spare parts let you *seal the hull* in time."
                    : "Too few spare parts left the hull *leaking*.");
            if (GameState.coasted) list.Add("Your fuel plan forced a *slow arrival*.");
            if (CampaignState.navAccuracy > 0f)
                list.Add("Your course correction was *" + Mathf.RoundToInt(CampaignState.navAccuracy * 100f) +
                         "%* accurate, which cut landing risk.");
            if (CampaignState.eventIndex >= 4)
                list.Add(CampaignState.stormSheltered
                    ? "You reached the *storm shelter* in time, so the crew stayed healthy."
                    : "The solar storm caught the crew *outside the shelter*.");

            switch (CampaignState.landingOutcome)
            {
                case 1:
                    list.Add("A *soft touchdown* at " + CampaignState.landingVSpeed.ToString("0.0") + " m/s kept every system intact.");
                    break;
                case 2:
                    list.Add("A *hard landing* at " + CampaignState.landingVSpeed.ToString("0.0") + " m/s cut surface power by 15%.");
                    break;
                case 3:
                    list.Add("The lander hit the ground at " + CampaignState.landingVSpeed.ToString("0.0") + " m/s: a *crash*.");
                    break;
            }
            if (!string.IsNullOrEmpty(GameState.siteName))
                list.Add("You landed at *" + GameState.siteName + "*, which set your sunlight, ice and driving distance.");

            if (CampaignState.stormsSeen > 0)
                list.Add(CampaignState.stormsPrepared >= CampaignState.stormsSeen
                    ? "The forecast gave warning, and your *batteries were full* when each storm hit."
                    : "You were ready for *" + CampaignState.stormsPrepared + " of " + CampaignState.stormsSeen +
                      "* storms. Charge batteries when the forecast warns.");
            if (CampaignState.worstDustLoss > 0.15f)
                list.Add("Dust built up on your panels, and output fell *" + Mathf.RoundToInt(CampaignState.worstDustLoss * 100f) +
                         "%* before you cleaned them.");
            if (CampaignState.solsCompleted > 0)
            {
                list.Add(CampaignState.waterSelfSufficiency >= 1f
                    ? "Ice drilling and recycling made the colony *water self-sufficient*."
                    : "The colony made *" + Mathf.RoundToInt(CampaignState.waterSelfSufficiency * 100f) + "%* of the water it used.");
                list.Add(CampaignState.harvests > 0
                    ? "Your greenhouse gave *" + CampaignState.harvests + "* harvests: *" +
                      Mathf.RoundToInt(CampaignState.foodSelfSufficiency * 100f) + "%* of the food eaten."
                    : "No crop was harvested, so the crew lived on *stored food* alone.");
            }
            return list;
        }
    }
}
