// AI-assisted: Claude Code
using System.Collections.Generic;

namespace MarsMission
{
    /// <summary>
    /// Shared state for the Full Campaign (Quick Mission never reads it). Cleared by GameState.ResetAll().
    /// The colony simulation itself lives in ColonySim; its end-of-run summary is copied here for scoring.
    /// </summary>
    public static class CampaignState
    {
        /// <summary>True while a Full Campaign run is in progress. Routes screen flow to the campaign screens.</summary>
        public static bool active;
        /// <summary>True for the scripted Campaign Showcase (short timers, scripted weather).</summary>
        public static bool showcase;
        public static string astronautName = "Alex";
        /// <summary>Index into CampaignLook.SuitColors.</summary>
        public static int suitColor;

        // S0 briefing
        public static List<string> requirementIds = new List<string>();
        // S2 build and verify
        public static bool verifyDone; public static int verifyPassed, verifyFailed, risksAccepted;
        // S4 transit
        public static int eventIndex; public static float crewHealth = 100f;
        /// <summary>0..1 accuracy of the mid-course correction (lowers landing risk).</summary>
        public static float navAccuracy;
        /// <summary>0..1 quality of the antenna alignment (raises data returned).</summary>
        public static float commsQuality;
        public static bool stormSheltered, foodRotated, powerBalanced, evaDone, strikeDone;
        public static int observationPoints, photos;
        /// <summary>Sum of task accuracies (0..1 each) and number of scored tasks, for the Skill score.</summary>
        public static float taskAccuracySum; public static int tasksScored;
        // S6 landing: outcome 0 none, 1 safe, 2 hard, 3 crash
        public static int landingOutcome; public static float landingVSpeed, landingHSpeed, landingQuality;
        // S7 colony summary (written by the Colony screen from ColonySim)
        public static int solsCompleted, upgradesBuilt, stormsSeen, stormsPrepared, harvests, panelsCleaned;
        public static float foodSelfSufficiency, waterSelfSufficiency, recyclingEfficiency;
        public static float endOxygenFrac, endWaterFrac, endFoodFrac, endBatteryFrac, dataPoints, worstDustLoss;
        public static List<string> milestones = new List<string>();
        /// <summary>Seed for this run's weather; wind multiplier for the thruster landing (from the forecast at the site).</summary>
        public static int weatherSeed; public static float landingWindScale = 1f;
        // S8 scores (0..max of each category; total goes to GameState.scoreTotal)
        public static float scoreSustainability, scoreProcess, scoreSkill;

        /// <summary>Clears the whole campaign (also ends campaign routing).</summary>
        public static void Reset()
        {
            active = false; showcase = false;
            requirementIds.Clear();
            verifyDone = false; verifyPassed = 0; verifyFailed = 0; risksAccepted = 0;
            eventIndex = 0; crewHealth = 100f; navAccuracy = 0f; commsQuality = 0f;
            stormSheltered = false; foodRotated = false; powerBalanced = false; evaDone = false; strikeDone = false;
            observationPoints = 0; photos = 0; taskAccuracySum = 0f; tasksScored = 0;
            landingOutcome = 0; landingVSpeed = 0f; landingHSpeed = 0f; landingQuality = 0f;
            solsCompleted = 0; upgradesBuilt = 0; stormsSeen = 0; stormsPrepared = 0; harvests = 0; panelsCleaned = 0;
            foodSelfSufficiency = 0f; waterSelfSufficiency = 0f; recyclingEfficiency = 0f;
            endOxygenFrac = 0f; endWaterFrac = 0f; endFoodFrac = 0f; endBatteryFrac = 0f; dataPoints = 0f; worstDustLoss = 0f;
            milestones.Clear();
            weatherSeed = 0; landingWindScale = 1f;
            scoreSustainability = 0f; scoreProcess = 0f; scoreSkill = 0f;
        }

        /// <summary>Starts a fresh Full Campaign at the Mission Briefing.</summary>
        public static void StartCampaign()
        {
            GameState.ResetAll();
            active = true;
            weatherSeed = UnityEngine.Random.Range(1, 999999);
            if (ScreenManager.Instance != null) ScreenManager.Instance.Show(ScreenId.Briefing);
        }

        /// <summary>
        /// Starts the Campaign Showcase (about 5 minutes): the balanced ship, straight into the strike, then the
        /// thruster landing, a scripted colony (forecast dust storm, first harvest) and the debrief.
        /// </summary>
        public static void StartShowcase()
        {
            GameState.LoadPreset("balanced");
            active = true; showcase = true; verifyDone = true; verifyPassed = 5;
            requirementIds.Add("samples"); requirementIds.Add("oxygen"); requirementIds.Add("water");
            weatherSeed = 2026;
            if (ScreenManager.Instance != null) ScreenManager.Instance.Show(ScreenId.Ship);
        }

        /// <summary>Records one scored task (accuracy 0..1) for the Skill score.</summary>
        public static void ScoreTask(float accuracy)
        {
            taskAccuracySum += UnityEngine.Mathf.Clamp01(accuracy);
            tasksScored++;
        }

        /// <summary>
        /// Campaign routing: while a campaign is active, the Quick Mission screens' own navigation is redirected
        /// to the campaign versions, so no Quick Mission screen needs to know the campaign exists.
        /// </summary>
        public static ScreenId Route(ScreenId id)
        {
            if (!active || !Balance.CampaignEnabled) return id;
            switch (id)
            {
                case ScreenId.Takeoff: return verifyDone ? id : ScreenId.Verify;
                case ScreenId.Transit: return ScreenId.Ship;
                case ScreenId.Strike: return ScreenId.Ship;
                case ScreenId.Descent: return ScreenId.LanderGame;
                case ScreenId.Base: return ScreenId.Colony;
                case ScreenId.Debrief: return ScreenId.CampaignDebrief;
                default: return id;
            }
        }
    }
}
