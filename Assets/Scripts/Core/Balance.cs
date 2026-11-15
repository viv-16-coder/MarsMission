// AI-assisted: Claude Code
namespace MarsMission
{
    /// <summary>
    /// Every gameplay tuning constant and formula coefficient from SPEC section 8, in one place.
    /// Data that designers tune per item (masses, costs, site values) lives in Resources/Data/*.json instead.
    /// </summary>
    public static class Balance
    {
        /// <summary>Master switch for the Full Campaign. Quick Mission never depends on it.</summary>
        public static readonly bool CampaignEnabled = true;
        /// <summary>Shows the DEV button (screen jumps). Off for the submitted build; the F9 text audit still works in the Editor.</summary>
        public static readonly bool DevMenuEnabled = false;

        // ---------- Design room ----------
        /// <summary>Starting budget used when rockets.json is missing or has no startingBudget.</summary>
        public const float DefaultStartingBudget = 100f;
        /// <summary>Maximum number of instruments the ship can carry.</summary>
        public const int MaxInstruments = 3;

        // ---------- Transit (index = speed mode: 0 eco, 1 normal, 2 fast) ----------
        public const int SpeedEco = 0;
        public const int SpeedNormal = 1;
        public const int SpeedFast = 2;
        /// <summary>Base transit duration at Normal speed, in real seconds.</summary>
        public const float TransitBaseSeconds = 120f;
        /// <summary>Speed multiplier per mode (Eco x0.8, Normal x1.0, Fast x1.3).</summary>
        public static readonly float[] SpeedMultiplier = { 0.8f, 1.0f, 1.3f };
        /// <summary>Transit duration in real seconds per mode (150 / 120 / 92).</summary>
        public static readonly float[] TransitSeconds = { 150f, 120f, 92f };
        /// <summary>Fuel use multiplier per mode (x0.7 / x1.0 / x1.6).</summary>
        public static readonly float[] FuelUseMultiplier = { 0.7f, 1.0f, 1.6f };
        /// <summary>Base fuel use in units per second.</summary>
        public const float FuelUseBasePerSecond = 0.8f;
        /// <summary>Speed factor when the ship runs out of fuel and coasts.</summary>
        public const float CoastSpeedFactor = 0.5f;
        /// <summary>Food drain in units per second during transit.</summary>
        public const float FoodDrainPerSecond = 0.35f;
        /// <summary>Ship power at launch.</summary>
        public const float PowerStart = 100f;
        /// <summary>Power drain per second before solar generation is subtracted.</summary>
        public const float PowerDrainPerSecond = 0.20f;
        /// <summary>Oxygen at launch (percent).</summary>
        public const float OxygenStart = 100f;
        /// <summary>Baseline oxygen drain per second.</summary>
        public const float OxygenDrainPerSecond = 0.05f;

        // ---------- Strike ----------
        /// <summary>Transit progress (0..1) at which the micrometeoroid strike happens.</summary>
        public const float StrikeProgress = 0.75f;
        /// <summary>Base leak rate in oxygen percent per second, before shielding and repairs.</summary>
        public const float LeakBasePerSecond = 1.6f;
        /// <summary>Fuel lost per real second spent repairing.</summary>
        public const float RepairFuelPenaltyPerSecond = 0.1f;
        /// <summary>Approximate real-time budget for the repair, in seconds.</summary>
        public const float RepairRealSecondsBudget = 90f;
        /// <summary>In-game minutes shown for the full real-time repair budget.</summary>
        public const float RepairInGameMinutes = 15f;
        /// <summary>Number of decoy items hidden in the ship during the strike.</summary>
        public const int StrikeDecoyCount = 3;
        /// <summary>Seconds a room search takes.</summary>
        public const float RoomSearchSeconds = 1f;

        // ---------- Landing ----------
        /// <summary>Slope (degrees) at which slope risk reaches its maximum.</summary>
        public const float SlopeRiskMaxDeg = 10f;
        /// <summary>Rock cover (percent) at which rock risk reaches its maximum.</summary>
        public const float RockRiskMaxPct = 25f;
        public const float SlopeRiskWeight = 0.5f;
        public const float RockRiskWeight = 0.5f;
        /// <summary>landingDamage = landingRisk x this (reduces surface power efficiency).</summary>
        public const float LandingDamagePerRisk = 0.30f;

        // ---------- Mars base ----------
        /// <summary>Number of base steps in a normal run (ends at Sol 28).</summary>
        public const int BaseSteps = 14;
        /// <summary>Sols per base step.</summary>
        public const int SolsPerStep = 2;
        public const float SurfaceFoodStart = 100f;
        public const float SurfaceWaterStart = 100f;
        public const float SurfacePowerStart = 60f;
        public const float FoodPerStep = 4f;
        public const float WaterPerStep = 4f;
        public const float PowerPerStep = 1f;
        public const float DeploySolarPower = 4f;
        public const float SetUpHabitatPower = 6f;
        public const float DriveBasePower = 2f;
        public const float DrivePowerPerKm = 0.4f;
        public const float SampleBasePower = 6f;
        public const int MaxSamples = 3;
        public const float RechargeBase = 20f;
        public const float SendDataPower = 3f;
        /// <summary>Fraction of Earth's sunlight that reaches Mars (1 / 1.52 squared).</summary>
        public const float MarsSunlightFraction = 0.43f;
        public const int DustStormFirstStep = 7;
        public const int DustStormLastStep = 9;
        public const float DustStormSolarEfficiency = 0.4f;

        // ---------- Signal ----------
        /// <summary>Speed of light in km per second.</summary>
        public const float SpeedOfLightKmPerSecond = 299792f;
        public const float SecondsPerMinute = 60f;
        public const float KmPerMillionKm = 1e6f;
        /// <summary>Real seconds of waiting shown per minute of signal delay (compressed display).</summary>
        public const float CompressedSecondsPerDelayMinute = 0.25f;

        // ---------- Scoring ----------
        public const float ScienceMax = 40f;
        public const float ScienceSampleWeight = 0.40f;
        public const float ScienceInstrumentWeight = 0.25f;
        public const float ScienceInstrumentDivisor = 30f;
        public const float ScienceObjectiveWeight = 0.15f;
        public const float ScienceDataWeight = 0.20f;
        public const float DataFactorMax = 1.4f;
        public const float ObjectiveMatchFull = 1f;
        public const float ObjectiveMatchHalf = 0.5f;
        public const int ObjectiveFullInstrumentCount = 2;

        public const float SafetyMax = 20f;
        public const float SafetyOxygenWeight = 0.6f;
        public const float SafetyLandingWeight = 0.4f;

        public const float BudgetMax = 20f;
        public const float BudgetLeftWeight = 0.5f;
        public const float BudgetLeftTarget = 20f;
        public const float MassUseWeight = 0.5f;
        public const float MassUseTarget = 0.9f;

        public const float ResourcesMax = 20f;
        public const float ResourcesLeftoverTarget = 0.5f;

        public const float TierFullThreshold = 75f;
        public const float TierPartialThreshold = 50f;

        // ---------- Judge Mode ----------
        public const float JudgeTransitSeconds = 15f;
        public const int JudgeBaseSteps = 8;

        // ---------- Difficulty (index 0 Easy, 1 Normal, 2 Hard) ----------
        public const int DifficultyEasy = 0;
        public const int DifficultyNormal = 1;
        public const int DifficultyHard = 2;
        public static readonly string[] DifficultyNames = { "Easy", "Normal", "Hard" };
        public static readonly float[] StartingBudgetByDifficulty = { 120f, 100f, 85f };
        public static readonly float[] LeakMultiplier = { 0.8f, 1f, 1.25f };
        public static readonly float[] SupplyMultiplier = { 1.2f, 1f, 0.85f };
        /// <summary>First dust-storm step per difficulty (-1 = no storm).</summary>
        public static readonly int[] DustStormStepByDifficulty = { -1, 7, 5 };
        public static readonly float[] DustStormEfficiencyByDifficulty = { 1f, 0.4f, 0.3f };
        public const int DustStormLengthSteps = 3;
        /// <summary>Dust storm step in Judge Mode (so the short demo still shows it).</summary>
        public const int JudgeDustStormStep = 5;

        // ---------- Data and time ----------
        public const int MaxDataSends = 3;
        /// <summary>Transfer time in days per speed mode (simplified game scale).</summary>
        public static readonly float[] TransitDays = { 240f, 210f, 170f };
        public const float MaxEarthMarsMillionKm = 401.3f;
        public const float MinEarthMarsMillionKm = 55.7f;

        // ---------- Team Mode ----------
        public const int TeamRoles = 4;
        public const float TeamBonusPerGoal = 2.5f;
        public const float ScoreMax = 100f;
        public const float TeamMassFraction = 0.9f;
        public const float TeamMaxDelayMinutes = 15f;
        public const int TeamMinShielding = 2;
        public const int TeamMinSpares = 1;
        public const int TeamMinMatchingInstruments = 2;
        public const float TeamMinBudgetLeft = 15f;
        public const int TeamMinFoodLevel = 2;

        // ---------- Real physics (SPEC section 13) ----------
        /// <summary>Mars surface gravity, m/s2 (NASA Mars Fact Sheet).</summary>
        public const float MarsGravity = 3.71f;
        /// <summary>Earth surface gravity, m/s2.</summary>
        public const float EarthGravity = 9.81f;
    }
}
