// AI-assisted: Claude Code
using UnityEngine;

namespace MarsMission
{
    /// <summary>Ids of the six ship parts in parts.json.</summary>
    public static class PartIds
    {
        public const string Shielding = "shielding";
        public const string Fuel = "fuel";
        public const string Food = "food";
        public const string Solar = "solar";
        public const string Antenna = "antenna";
        public const string Spares = "spares";
    }

    /// <summary>Mission result tiers.</summary>
    public enum MissionTier { Full, Partial, Lost }

    /// <summary>
    /// Every formula from SPEC section 8, shared by all screens so the numbers stay consistent.
    /// Reads and writes <see cref="GameState"/>; constants come from <see cref="Balance"/>; item data from <see cref="GameData"/>.
    /// </summary>
    public static class GameRules
    {
        private const float DefaultBreachMultiplier = 1f;
        private const float DefaultPartsNeeded = 6f;
        private const float DefaultPartsAvailable = 4f;
        private const float DefaultFuelCapacity = 80f;
        private const float DefaultFoodStart = 60f;
        private const float DefaultSolarFactor = 0.3f;
        private const float DefaultDataFactor = 0.6f;
        private const float DefaultDownlink = 12f;

        // ---------------- Design ----------------

        /// <summary>Current level of a part, by id.</summary>
        public static int Level(string partId)
        {
            switch (partId)
            {
                case PartIds.Shielding: return GameState.shieldingLevel;
                case PartIds.Fuel: return GameState.fuelLevel;
                case PartIds.Food: return GameState.foodLevel;
                case PartIds.Solar: return GameState.solarLevel;
                case PartIds.Antenna: return GameState.antennaLevel;
                case PartIds.Spares: return GameState.sparesLevel;
                default: return 0;
            }
        }

        /// <summary>Sets a part's level, clamped to the part's min and max from parts.json.</summary>
        public static void SetLevel(string partId, int level)
        {
            var part = GameData.FindPart(partId);
            if (part != null) level = Mathf.Clamp(level, part.minLevel, part.maxLevel);
            switch (partId)
            {
                case PartIds.Shielding: GameState.shieldingLevel = level; break;
                case PartIds.Fuel: GameState.fuelLevel = level; break;
                case PartIds.Food: GameState.foodLevel = level; break;
                case PartIds.Solar: GameState.solarLevel = level; break;
                case PartIds.Antenna: GameState.antennaLevel = level; break;
                case PartIds.Spares: GameState.sparesLevel = level; break;
            }
        }

        /// <summary>The chosen rocket, or null.</summary>
        public static RocketDef Rocket() => GameData.FindRocket(GameState.rocketId);

        /// <summary>Rocket capacity (0 if no rocket is chosen).</summary>
        public static int Capacity()
        {
            var r = Rocket();
            return r != null ? Mathf.RoundToInt(r.capacity) : 0;
        }

        /// <summary>totalMass = sum of part masses + instruments.</summary>
        public static float TotalMass()
        {
            float total = 0f;
            var parts = GameData.Parts;
            for (int i = 0; i < parts.Count; i++) total += parts[i].Mass(Level(parts[i].id));
            var ids = GameState.instrumentIds;
            for (int i = 0; i < ids.Count; i++)
            {
                var inst = GameData.FindInstrument(ids[i]);
                if (inst != null) total += inst.mass;
            }
            return total;
        }

        /// <summary>Rocket cost + part costs + instrument costs.</summary>
        public static float TotalCost()
        {
            var r = Rocket();
            float total = r != null ? r.cost : 0f;
            var parts = GameData.Parts;
            for (int i = 0; i < parts.Count; i++) total += parts[i].Cost(Level(parts[i].id));
            var ids = GameState.instrumentIds;
            for (int i = 0; i < ids.Count; i++)
            {
                var inst = GameData.FindInstrument(ids[i]);
                if (inst != null) total += inst.cost;
            }
            return total;
        }

        /// <summary>budgetLeft = startingBudget - rocketCost - sum of part and instrument costs.</summary>
        public static float BudgetLeft() => StartingBudget() - TotalCost();

        /// <summary>Starting budget for the chosen difficulty (Easy 120, Normal from rockets.json, Hard 85).</summary>
        public static float StartingBudget()
        {
            int d = Difficulty();
            return d == Balance.DifficultyNormal ? GameData.StartingBudget : Balance.StartingBudgetByDifficulty[d];
        }

        /// <summary>Difficulty index clamped to 0..2.</summary>
        public static int Difficulty() => Mathf.Clamp(GameState.difficulty, Balance.DifficultyEasy, Balance.DifficultyHard);

        /// <summary>
        /// Checks the design. Returns false with a player-facing reason if the Launch button must stay disabled.
        /// </summary>
        public static bool ValidateDesign(out string reason)
        {
            if (string.IsNullOrEmpty(GameState.objectiveId)) { reason = "Choose a mission objective."; return false; }
            if (Rocket() == null) { reason = "Choose a rocket."; return false; }
            if (GameData.FindWindow(GameState.windowId) == null) { reason = "Choose a launch window."; return false; }
            float mass = TotalMass();
            int capacity = Capacity();
            if (mass > capacity)
            {
                reason = "Too heavy: " + mass.ToString("0") + " / " + capacity + " mass. Remove parts or pick a bigger rocket.";
                return false;
            }
            float budget = BudgetLeft();
            if (budget < 0f)
            {
                reason = "Over budget by " + (-budget).ToString("0") + ". Downgrade parts or pick a cheaper rocket.";
                return false;
            }
            reason = "Ready for launch.";
            return true;
        }

        /// <summary>
        /// Copies the design into GameState: capacity, massUsed, budgetLeft, distance, breach and parts values,
        /// starting fuel/food/power/oxygen, and resets transit progress. Call when the player presses Launch.
        /// </summary>
        public static void ApplyLoadout()
        {
            GameState.capacity = Capacity();
            GameState.massUsed = TotalMass();
            GameState.budgetLeft = BudgetLeft();
            var window = GameData.FindWindow(GameState.windowId);
            if (window != null) GameState.distanceMillionKm = window.distanceMillionKm;

            GameState.breachMultiplier = BreachMultiplier();
            GameState.partsNeeded = PartsNeeded();
            GameState.partsAvailable = PartsAvailable();
            GameState.partsPlaced = 0;

            GameState.fuelLeft = FuelCapacity();
            GameState.foodLeft = FoodStart();
            GameState.powerLeft = Balance.PowerStart;
            GameState.oxygenLeft = Balance.OxygenStart;
            GameState.minOxygen = Balance.OxygenStart;
            GameState.progress = 0f;
        }

        // ---------------- Part effects at current levels ----------------

        public static float BreachMultiplier() => PartValue(PartIds.Shielding, Effect.Breach, DefaultBreachMultiplier);
        public static int PartsNeeded() => Mathf.RoundToInt(PartValue(PartIds.Shielding, Effect.PartsNeeded, DefaultPartsNeeded));
        public static int PartsAvailable() => Mathf.RoundToInt(PartValue(PartIds.Spares, Effect.PartsAvailable, DefaultPartsAvailable));
        public static float FuelCapacity() => PartValue(PartIds.Fuel, Effect.FuelCapacity, DefaultFuelCapacity);
        public static float FoodStart() => PartValue(PartIds.Food, Effect.FoodStart, DefaultFoodStart);
        public static float SolarTransitGeneration() => PartValue(PartIds.Solar, Effect.TransitGeneration, 0f);
        public static float SolarFactor() => PartValue(PartIds.Solar, Effect.SolarFactor, DefaultSolarFactor);
        public static float DataFactor() => PartValue(PartIds.Antenna, Effect.DataFactor, DefaultDataFactor);

        private enum Effect { Breach, PartsNeeded, PartsAvailable, FuelCapacity, FoodStart, TransitGeneration, SolarFactor, DataFactor }

        private static float PartValue(string partId, Effect effect, float fallback)
        {
            var p = GameData.FindPart(partId);
            if (p == null) return fallback;
            int level = Level(partId);
            switch (effect)
            {
                case Effect.Breach: return p.Get(p.breachMultiplier, level, fallback);
                case Effect.PartsNeeded: return p.Get(p.partsNeeded, level, fallback);
                case Effect.PartsAvailable: return p.Get(p.partsAvailable, level, fallback);
                case Effect.FuelCapacity: return p.Get(p.fuelCapacity, level, fallback);
                case Effect.FoodStart: return p.Get(p.foodStart, level, fallback);
                case Effect.TransitGeneration: return p.Get(p.transitGenerationPerSecond, level, fallback);
                case Effect.SolarFactor: return p.Get(p.solarFactor, level, fallback);
                case Effect.DataFactor: return p.Get(p.dataFactor, level, fallback);
                default: return fallback;
            }
        }

        // ---------------- Instruments ----------------

        /// <summary>Sum of science values of the chosen instruments.</summary>
        public static float SumInstrumentScience()
        {
            float sum = 0f;
            var ids = GameState.instrumentIds;
            for (int i = 0; i < ids.Count; i++)
            {
                var inst = GameData.FindInstrument(ids[i]);
                if (inst != null) sum += inst.science;
            }
            return sum;
        }

        /// <summary>Mean power draw of the chosen instruments (0 if none).</summary>
        public static float MeanInstrumentPowerDraw()
        {
            float sum = 0f;
            int count = 0;
            var ids = GameState.instrumentIds;
            for (int i = 0; i < ids.Count; i++)
            {
                var inst = GameData.FindInstrument(ids[i]);
                if (inst == null) continue;
                sum += inst.powerDraw;
                count++;
            }
            return count > 0 ? sum / count : 0f;
        }

        /// <summary>Number of chosen instruments carrying the objective's tag.</summary>
        public static int InstrumentsMatchingObjective()
        {
            int count = 0;
            var ids = GameState.instrumentIds;
            for (int i = 0; i < ids.Count; i++)
            {
                var inst = GameData.FindInstrument(ids[i]);
                if (inst != null && inst.HasTag(GameState.objectiveId)) count++;
            }
            return count;
        }

        /// <summary>objectiveMatch = 1 if 2+ instruments carry the objective tag, 0.5 if 1, else 0.</summary>
        public static float ObjectiveMatch()
        {
            int n = InstrumentsMatchingObjective();
            if (n >= Balance.ObjectiveFullInstrumentCount) return Balance.ObjectiveMatchFull;
            return n == 1 ? Balance.ObjectiveMatchHalf : 0f;
        }

        // ---------------- Transit ----------------

        /// <summary>Real seconds the transit takes at a speed mode (Judge Mode scales everything to 15 s at Normal).</summary>
        public static float TransitDuration(int speedMode)
        {
            int m = ClampSpeed(speedMode);
            float seconds = Balance.TransitSeconds[m];
            if (GameState.judgeMode) seconds *= Balance.JudgeTransitSeconds / Balance.TransitSeconds[Balance.SpeedNormal];
            return seconds;
        }

        /// <summary>Fuel units used per real second at a speed mode (base 0.8 x mode multiplier).</summary>
        public static float FuelUsePerSecond(int speedMode) => Balance.FuelUseBasePerSecond * Balance.FuelUseMultiplier[ClampSpeed(speedMode)];

        /// <summary>Net power change per second in transit: solar generation minus 0.20.</summary>
        public static float TransitPowerNetPerSecond() => SolarTransitGeneration() - Balance.PowerDrainPerSecond;

        /// <summary>
        /// Applies the baseline transit drains for a number of seconds (fuel, food, power, oxygen), clamped at 0.
        /// Does not move progress and does not include the hull leak.
        /// </summary>
        public static void ApplyTransitDrain(float seconds, int speedMode)
        {
            GameState.fuelLeft = Mathf.Max(0f, GameState.fuelLeft - FuelUsePerSecond(speedMode) * seconds);
            GameState.foodLeft = Mathf.Max(0f, GameState.foodLeft - Balance.FoodDrainPerSecond * seconds);
            GameState.powerLeft = Mathf.Clamp(GameState.powerLeft + TransitPowerNetPerSecond() * seconds, 0f, Balance.PowerStart);
            DrainOxygen(Balance.OxygenDrainPerSecond * seconds);
        }

        /// <summary>Removes oxygen and tracks the minimum reached.</summary>
        public static void DrainOxygen(float amount)
        {
            GameState.oxygenLeft = Mathf.Max(0f, GameState.oxygenLeft - amount);
            if (GameState.oxygenLeft < GameState.minOxygen) GameState.minOxygen = GameState.oxygenLeft;
        }

        private static int ClampSpeed(int speedMode) => Mathf.Clamp(speedMode, Balance.SpeedEco, Balance.SpeedFast);

        // ---------------- Strike ----------------

        /// <summary>leakRate = 1.6 x breachMultiplier x (1 - partsPlaced/partsNeeded), oxygen percent per second.</summary>
        public static float LeakRate(float breachMultiplier, int partsPlaced, int partsNeeded)
        {
            float sealed01 = partsNeeded > 0 ? Mathf.Clamp01((float)partsPlaced / partsNeeded) : 1f;
            return Balance.LeakBasePerSecond * breachMultiplier * Balance.LeakMultiplier[Difficulty()] * (1f - sealed01);
        }

        /// <summary>In-game minutes to show for the real seconds left before oxygen hits 0 (secondsToZero / 90 x 15).</summary>
        public static float InGameMinutesRemaining(float secondsToZero) =>
            secondsToZero / Balance.RepairRealSecondsBudget * Balance.RepairInGameMinutes;

        /// <summary>Fuel lost for time spent repairing (0.1 x seconds).</summary>
        public static float RepairFuelPenalty(float repairSeconds) => Balance.RepairFuelPenaltyPerSecond * repairSeconds;

        // ---------------- Landing ----------------

        /// <summary>landingRisk = 0.5 x clamp01(slopeDeg/10) + 0.5 x clamp01(rockPct/25).</summary>
        public static float LandingRisk(float slopeDeg, float rockPct) =>
            Balance.SlopeRiskWeight * Mathf.Clamp01(slopeDeg / Balance.SlopeRiskMaxDeg) +
            Balance.RockRiskWeight * Mathf.Clamp01(rockPct / Balance.RockRiskMaxPct);

        /// <summary>landingDamage = landingRisk x 0.30.</summary>
        public static float LandingDamage(float landingRisk) => landingRisk * Balance.LandingDamagePerRisk;

        /// <summary>Copies a site into GameState and computes landing risk and damage.</summary>
        public static void ApplySite(string siteId)
        {
            var site = GameData.FindSite(siteId);
            if (site == null)
            {
                Debug.LogError("[MarsMission] Unknown landing site '" + siteId + "'.");
                return;
            }
            GameState.siteId = site.id;
            GameState.siteName = site.name;
            GameState.distanceToTargetKm = site.distanceToTargetKm;
            GameState.landingRisk = LandingRisk(site.slopeDeg, site.rockPct);
            GameState.landingDamage = LandingDamage(GameState.landingRisk);
        }

        /// <summary>The chosen landing site, or null.</summary>
        public static SiteDef Site() => GameData.FindSite(GameState.siteId);

        // ---------------- Mars base ----------------

        /// <summary>Total base steps: 14 (Sol 28), or 8 in Judge Mode.</summary>
        public static int TotalBaseSteps() => GameState.judgeMode ? Balance.JudgeBaseSteps : Balance.BaseSteps;

        /// <summary>Sol number for a step (each step = 2 sols).</summary>
        public static int SolForStep(int step) => step * Balance.SolsPerStep;

        /// <summary>Power cost of DriveToTarget: 2 + 0.4 x distanceToTargetKm.</summary>
        public static float DrivePowerCost() => Balance.DriveBasePower + Balance.DrivePowerPerKm * GameState.distanceToTargetKm;

        /// <summary>Power cost of CollectSample: 6 + mean instrument powerDraw.</summary>
        public static float SamplePowerCost() => Balance.SampleBasePower + MeanInstrumentPowerDraw();

        /// <summary>Recharge = 20 x solarFactor x 0.43 x siteSunlight x solarEfficiency x (1 - landingDamage).</summary>
        public static float RechargeAmount()
        {
            var site = Site();
            float sunlight = site != null ? site.sunlight : 1f;
            return Balance.RechargeBase * SolarFactor() * Balance.MarsSunlightFraction * sunlight *
                   GameState.solarEfficiency * (1f - GameState.landingDamage);
        }

        /// <summary>True during the optional dust storm (steps 7 to 9).</summary>
        public static bool IsDustStormStep(int step)
        {
            int first = DustStormFirstStep();
            return first >= 0 && step >= first && step < first + Balance.DustStormLengthSteps;
        }

        /// <summary>First storm step for the difficulty (-1 = none). Judge Mode moves it earlier so the demo shows it.</summary>
        public static int DustStormFirstStep()
        {
            int first = Balance.DustStormStepByDifficulty[Difficulty()];
            return first >= 0 && GameState.judgeMode ? Balance.JudgeDustStormStep : first;
        }

        /// <summary>Solar efficiency during the dust storm for the difficulty.</summary>
        public static float DustStormEfficiency() => Balance.DustStormEfficiencyByDifficulty[Difficulty()];

        // ---------------- Data ----------------

        /// <summary>Data units one sample generates: the sum of the chosen instruments' data volumes.</summary>
        public static float DataPerSample()
        {
            float sum = 0f;
            var ids = GameState.instrumentIds;
            for (int i = 0; i < ids.Count; i++)
            {
                var inst = GameData.FindInstrument(ids[i]);
                if (inst != null) sum += inst.dataVolume;
            }
            return sum;
        }

        /// <summary>Data units the antenna returns per Send (12 / 20 / 28).</summary>
        public static float DownlinkPerSend()
        {
            var p = GameData.FindPart(PartIds.Antenna);
            return p != null ? p.Get(p.downlinkPerSend, GameState.antennaLevel, DefaultDownlink) : DefaultDownlink;
        }

        /// <summary>Data generated but not yet returned to Earth.</summary>
        public static float DataWaiting() => Mathf.Max(0f, GameState.dataGenerated - GameState.dataReturned);

        /// <summary>Fraction of generated data returned to Earth (0 if none was generated).</summary>
        public static float DataFraction() =>
            GameState.dataGenerated > 0f ? Mathf.Clamp01(GameState.dataReturned / GameState.dataGenerated) : 0f;

        // ---------------- Team Mode ----------------

        /// <summary>Role names for the four Team Mode seats.</summary>
        public static readonly string[] TeamRoleNames = { "MISSION PLANNER", "SPACECRAFT ENGINEER", "SCIENCE LEAD", "RESOURCE MANAGER" };

        /// <summary>Goal text for each Team Mode role.</summary>
        public static readonly string[] TeamGoalTexts =
        {
            "Mass at most 90% of capacity and signal delay at most 15 min.",
            "Shielding at least 2 and spares at least 1.",
            "At least two instruments matching the objective.",
            "Budget left at least 15 and food level at least 2."
        };

        /// <summary>True if a Team Mode role's goal is currently met.</summary>
        public static bool TeamGoalMet(int role)
        {
            switch (role)
            {
                case 0:
                    int cap = Capacity();
                    return cap > 0 && TotalMass() <= cap * Balance.TeamMassFraction &&
                           SignalDelayMinutes(GameState.distanceMillionKm) <= Balance.TeamMaxDelayMinutes &&
                           GameData.FindWindow(GameState.windowId) != null;
                case 1: return GameState.shieldingLevel >= Balance.TeamMinShielding && GameState.sparesLevel >= Balance.TeamMinSpares;
                case 2: return InstrumentsMatchingObjective() >= Balance.TeamMinMatchingInstruments;
                default: return Rocket() != null && BudgetLeft() >= Balance.TeamMinBudgetLeft && GameState.foodLevel >= Balance.TeamMinFoodLevel;
            }
        }

        /// <summary>Number of Team Mode goals met.</summary>
        public static int TeamGoalsMet()
        {
            int n = 0;
            for (int i = 0; i < Balance.TeamRoles; i++) if (TeamGoalMet(i)) n++;
            return n;
        }

        // ---------------- Signal ----------------

        /// <summary>One-way signal delay in minutes: distanceMillionKm x 1e6 / 299792 / 60.</summary>
        public static float SignalDelayMinutes(float distanceMillionKm) =>
            distanceMillionKm * Balance.KmPerMillionKm / Balance.SpeedOfLightKmPerSecond / Balance.SecondsPerMinute;

        /// <summary>Real seconds to wait for a reply, compressed for display.</summary>
        public static float CompressedDelaySeconds(float delayMinutes) => delayMinutes * Balance.CompressedSecondsPerDelayMinute;

        // ---------------- Physics ----------------

        /// <summary>Weight on Mars = weight x 3.71 / 9.81.</summary>
        public static float MarsWeight(float earthWeight) => earthWeight * Balance.MarsGravity / Balance.EarthGravity;

        // ---------------- Scoring ----------------

        /// <summary>Computes Science, Safety, Budget, Resources and Total (0-100) into GameState.</summary>
        public static void ComputeScores()
        {
            var site = Site();
            float siteScience = site != null ? site.science : 0f;
            float samples01 = Mathf.Clamp01((float)GameState.samples / Balance.MaxSamples);
            float instruments01 = Mathf.Clamp01(SumInstrumentScience() * siteScience / Balance.ScienceInstrumentDivisor);
            float data01 = DataFraction();
            GameState.scoreScience = Balance.ScienceMax * (
                Balance.ScienceSampleWeight * samples01 +
                Balance.ScienceInstrumentWeight * instruments01 +
                Balance.ScienceObjectiveWeight * ObjectiveMatch() +
                Balance.ScienceDataWeight * data01);

            GameState.scoreSafety = Balance.SafetyMax * (
                Balance.SafetyOxygenWeight * Mathf.Clamp01(GameState.minOxygen / Balance.OxygenStart) +
                Balance.SafetyLandingWeight * (1f - GameState.landingRisk));

            float massRatio = GameState.capacity > 0 ? GameState.massUsed / GameState.capacity : 0f;
            GameState.scoreBudget = Balance.BudgetMax * (
                Balance.BudgetLeftWeight * Mathf.Clamp01(GameState.budgetLeft / Balance.BudgetLeftTarget) +
                Balance.MassUseWeight * Mathf.Clamp01(massRatio / Balance.MassUseTarget));

            float leftover = (Mathf.Max(0f, GameState.surfaceFood) / Balance.SurfaceFoodStart +
                              Mathf.Max(0f, GameState.surfaceWater) / Balance.SurfaceWaterStart +
                              Mathf.Max(0f, GameState.surfacePower) / Balance.SurfacePowerStart) / 3f;
            GameState.scoreResources = Balance.ResourcesMax * Mathf.Clamp01(leftover / Balance.ResourcesLeftoverTarget);

            GameState.scoreTotal = GameState.scoreScience + GameState.scoreSafety + GameState.scoreBudget + GameState.scoreResources;
            if (GameState.teamMode) GameState.scoreTotal = Mathf.Min(Balance.ScoreMax, GameState.scoreTotal + Balance.TeamBonusPerGoal * TeamGoalsMet());
        }

        /// <summary>FULL at 75+, PARTIAL at 50-74, LOST below 50 or if the mission was lost.</summary>
        public static MissionTier Tier()
        {
            if (GameState.missionLost || GameState.scoreTotal < Balance.TierPartialThreshold) return MissionTier.Lost;
            return GameState.scoreTotal >= Balance.TierFullThreshold ? MissionTier.Full : MissionTier.Partial;
        }

        /// <summary>Banner text for a tier.</summary>
        public static string TierTitle(MissionTier tier)
        {
            switch (tier)
            {
                case MissionTier.Full: return "FULL MISSION SUCCESS";
                case MissionTier.Partial: return "PARTIAL SUCCESS";
                default: return "MISSION LOST";
            }
        }

        /// <summary>Marks the mission as lost with a reason (for example "hull breach unrecoverable").</summary>
        public static void LoseMission(string reason)
        {
            GameState.missionLost = true;
            GameState.lostReason = reason;
        }
    }
}
