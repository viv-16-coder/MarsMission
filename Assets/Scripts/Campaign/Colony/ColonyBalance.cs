// AI-assisted: Claude Code
namespace MarsMission
{
    /// <summary>
    /// Every colony, weather and crop tuning number (brief sections 15 to 15D). All of these are GAME BALANCE values,
    /// not measured data (listed as such on the Sources screen). Real crops take far longer to grow.
    /// </summary>
    public static class ColonyBalance
    {
        public const int TotalSols = 20;
        public const int Crew = 3;
        public const float OxygenPerCrewSol = 3f;
        public const float WaterPerCrewSol = 4f;
        public const float FoodPerCrewSol = 2.5f;
        public const float HabitatEnergyPerSol = 20f;

        public const float OxygenStart = 150f, WaterStart = 120f, FoodStart = 120f, BatteryStart = 100f;
        public const float OxygenCap = 200f, WaterCap = 200f, FoodCap = 240f, BatteryCap = 100f;
        public const float IceCap = 60f, WastewaterCap = 80f, RegolithCap = 30f;
        /// <summary>Extra capacity from the Storage upgrade.</summary>
        public const float StorageBattery = 50f, StorageWater = 80f, StorageOxygen = 50f;

        public const float StartFilters = 3f, StartSeeds = 8f, StartSoil = 2f;
        public const int StartPartsBase = 4, StartPartsPerSpareLevel = 2;

        // Power
        public const int MaxPanels = 6;
        /// <summary>Output of one clean, healthy panel per sol under a normal sky.</summary>
        public const float PanelOutputPerSol = 10f;
        /// <summary>Output = base x weather x (1 - DustLoss x dust) x health.</summary>
        public const float DustLoss = 0.6f;
        public const float DustPerSol = 0.03f;
        public const float CoatingDustFactor = 0.6f;
        public const float PanelDamage = 0.5f;
        public const float CleanEnergyCost = 1f;
        public const float DayStart = 0.2f, DayEnd = 0.8f;
        public const float LifeSupportEnergy = 4f, CommsEnergy = 2f, RoverEnergy = 2f, RobotEnergy = 1f;
        /// <summary>Electrolysis: water in and oxygen out per sol while powered.</summary>
        public const float ElectrolysisWater = 2f, ElectrolysisOxygen = 6f;
        public const float ShelterFactor = 0.8f;
        public const float InsulationColdFactor = 0.5f;

        // Water chain (index = level; level 0 = not built)
        public static readonly float[] DrillIcePerSol = { 0f, 6f, 10f, 16f };
        public const float DrillEnergy = 8f;
        public static readonly float[] PurifierYield = { 0f, 0.7f, 0.8f, 0.9f };
        public const float PurifierEnergy = 4f, PurifierIcePerSol = 18f, FilterWearPerSol = 0.08f;
        /// <summary>Level 0 is the habitat's basic condensate recovery (no extra energy).</summary>
        public static readonly float[] RecyclerRecovery = { 0.35f, 0.5f, 0.7f, 0.85f, 0.92f };
        public const float RecyclerEnergy = 3f, RecyclerThroughputPerSol = 30f;
        public const float CrewWasteFraction = 0.9f, GreenhouseWasteFraction = 0.5f;

        // Crops: Microgreens, Lettuce, Potato, Soybean
        public static readonly string[] CropNames = { "Microgreens", "Lettuce", "Potato", "Soybean" };
        public static readonly string[] CropNotes = { "quick, low calories", "cold-sensitive", "high calories", "protein bonus" };
        public static readonly float[] CropGrowthSols = { 4f, 6f, 10f, 12f };
        public static readonly float[] CropWater = { 1.0f, 1.5f, 2.5f, 2.0f };
        public static readonly float[] CropEnergy = { 1.0f, 1.2f, 2.0f, 1.8f };
        public static readonly float[] CropYield = { 5f, 9f, 28f, 22f };
        public const int PlotsPerModule = 4, MaxModules = 2;
        public const float DiversityBonus = 1.1f;
        public const float SoilRegolith = 3f, SoilWater = 2f, SoilEnergy = 2f, SoilOut = 2f;

        // Weather effects. Index 0 = Sunny; 1..3 = severity for the storm kinds.
        public static readonly float[] SunnyRow = { 1.15f, 1.0f, 0f, 1.0f, 0.8f };
        public static readonly float[] SandSolar = { 1f, 0.9f, 0.8f, 0.7f };
        public static readonly float[] SandOxygen = { 1f, 1.15f, 1.30f, 1.50f };
        public static readonly float[] SandEnergy = { 0f, 0.05f, 0.10f, 0.15f };
        public static readonly float[] SandVisibility = { 1f, 0.80f, 0.55f, 0.30f };
        public static readonly float[] SandDust = { 1f, 2f, 3f, 4f };
        public static readonly float[] SandDamage = { 0f, 0f, 0.10f, 0.25f };
        public static readonly float[] SandRover = { 1f, 0.9f, 0.7f, 0.5f };
        public static readonly float[] SandSuitOxygen = { 1f, 1.1f, 1.2f, 1.4f };
        public static readonly float[] DustSolar = { 1f, 0.7f, 0.5f, 0.3f };
        public static readonly float[] DustOxygen = { 1f, 1.05f, 1.10f, 1.20f };
        public static readonly float[] DustEnergy = { 0f, 0.05f, 0.10f, 0.15f };
        public static readonly float[] DustVisibility = { 1f, 0.85f, 0.65f, 0.45f };
        public static readonly float[] DustDust = { 1f, 2f, 3f, 3f };
        public static readonly float[] DustDamage = { 0f, 0f, 0.05f, 0.10f };
        public static readonly float[] DustGrowth = { 1f, 0.9f, 0.8f, 0.6f };
        public static readonly float[] ColdEnergy = { 0f, 0.20f, 0.35f, 0.55f };
        public static readonly float[] ColdBattery = { 1f, 0.95f, 0.9f, 0.8f };
        public static readonly float[] ColdGrowth = { 1f, 0.9f, 0.7f, 0.5f };
        public static readonly float[] ColdIce = { 1f, 0.9f, 0.8f, 0.6f };
        public const float SunnyGrowth = 1.10f;
        public const float MultiplierMin = 0.2f, MultiplierMax = 1.5f;

        // Forecast
        public const float ForecastConfidenceFirst = 0.90f, ForecastConfidenceDrop = 0.12f, ForecastConfidenceFloor = 0.30f;

        // Build and upgrade costs: { parts, regolith, data points, energy, build sols x 10 }. Row = target level - 1.
        public static readonly int[][] DrillCost = { new[] { 1, 0, 0, 8, 5 }, new[] { 1, 4, 15, 10, 10 }, new[] { 2, 6, 35, 12, 15 } };
        public static readonly int[][] PurifierCost = { new[] { 1, 0, 0, 6, 5 }, new[] { 1, 3, 15, 8, 10 }, new[] { 1, 5, 30, 10, 15 } };
        public static readonly int[][] RecyclerCost = { new[] { 1, 2, 5, 6, 5 }, new[] { 1, 3, 15, 8, 10 }, new[] { 1, 5, 30, 10, 15 }, new[] { 2, 6, 50, 12, 20 } };
        public static readonly int[][] GreenhouseCost = { new[] { 1, 3, 0, 10, 5 }, new[] { 1, 5, 20, 12, 15 } };
        public static readonly int[][] InsulationCost = { new[] { 0, 6, 10, 6, 10 } };
        public static readonly int[][] CoatingCost = { new[] { 0, 4, 15, 4, 10 } };
        public static readonly int[][] RobotCost = { new[] { 2, 2, 25, 8, 15 } };
        public static readonly int[][] StorageCost = { new[] { 1, 5, 10, 6, 10 } };

        public static readonly string[] BuildingNames = { "Ice drill", "Purifier", "Water recycler", "Greenhouse", "Insulation", "Dust coating", "Cleaning robot", "Storage" };
        public static readonly string[] BuildingNotes =
        {
            "Extracts ice at the surveyed site.", "Melts and filters ice into water.", "Reuses wastewater.",
            "4 crop plots per module; module 2 adds climate control.", "Halves the extra heating cost in cold snaps.",
            "Dust builds up 40% slower.", "Cleans the dustiest panel each sol.", "Bigger battery, water and oxygen stores."
        };
        public static readonly string[] LoadNames = { "Habitat heat and light", "Life support (oxygen)", "Ice drill", "Purifier", "Water recycler", "Greenhouse lamps", "Comms dish", "Rover charging", "Cleaning robot" };
    }
}
