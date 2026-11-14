// AI-assisted: Claude Code
namespace MarsMission {
  /// <summary>
  /// The only global mutable state in the game: every player choice and simulation value, act by act.
  /// Formulas that read or write these fields live in <see cref="GameRules"/>.
  /// </summary>
  public static class GameState {
    // Act 1 choices
    public static string objectiveId, rocketId; public static int capacity; public static float budgetLeft, massUsed;
    public static int shieldingLevel, fuelLevel, foodLevel, solarLevel, antennaLevel, sparesLevel;
    public static System.Collections.Generic.List<string> instrumentIds = new();
    public static string windowId; public static float distanceMillionKm = 150f;
    // Act 2 transit
    public static float fuelLeft, foodLeft, powerLeft, oxygenLeft = 100f, minOxygen = 100f, progress; public static int speedMode; // 0 eco,1 normal,2 fast
    // Act 3 strike
    public static float breachMultiplier = 1f, leakRate; public static int partsNeeded, partsAvailable, partsPlaced; public static float strikeSeconds;
    // Act 4 landing
    public static string siteId, siteName; public static float landingRisk, landingDamage, distanceToTargetKm;
    // Act 5 base
    public static float surfaceFood = 100f, surfaceWater = 100f, surfacePower = 60f; public static int step, samples; public static bool dataSent, baseDeployed, solarDeployed, driven; public static float solarEfficiency = 1f;
    // Results
    public static float scoreScience, scoreSafety, scoreBudget, scoreResources, scoreTotal; public static bool missionLost; public static string lostReason;
    public static bool judgeMode;

    /// <summary>Default distance before a launch window is chosen (the Mid window).</summary>
    public const float DefaultDistanceMillionKm = 150f;

    /// <summary>Resets every field to its starting value. Speed mode starts at Normal; part levels start at each part's minimum.</summary>
    public static void ResetAll() {
      objectiveId = null; rocketId = null; capacity = 0; budgetLeft = Balance.DefaultStartingBudget; massUsed = 0f;
      shieldingLevel = 0; fuelLevel = 1; foodLevel = 1; solarLevel = 0; antennaLevel = 1; sparesLevel = 0;
      if (instrumentIds == null) instrumentIds = new(); else instrumentIds.Clear();
      windowId = null; distanceMillionKm = DefaultDistanceMillionKm;

      fuelLeft = 0f; foodLeft = 0f; powerLeft = Balance.PowerStart; oxygenLeft = Balance.OxygenStart; minOxygen = Balance.OxygenStart;
      progress = 0f; speedMode = Balance.SpeedNormal;

      breachMultiplier = 1f; leakRate = 0f; partsNeeded = 0; partsAvailable = 0; partsPlaced = 0; strikeSeconds = 0f;

      siteId = null; siteName = null; landingRisk = 0f; landingDamage = 0f; distanceToTargetKm = 0f;

      surfaceFood = Balance.SurfaceFoodStart; surfaceWater = Balance.SurfaceWaterStart; surfacePower = Balance.SurfacePowerStart;
      step = 0; samples = 0; dataSent = false; baseDeployed = false; solarDeployed = false; driven = false; solarEfficiency = 1f;

      scoreScience = 0f; scoreSafety = 0f; scoreBudget = 0f; scoreResources = 0f; scoreTotal = 0f;
      missionLost = false; lostReason = null;
      judgeMode = false;
    }

    /// <summary>
    /// Resets everything, then applies a named ship design. "balanced" (Judge Mode): heavy rocket, objective life,
    /// shielding 2, fuel 2, food 2, solar 2, antenna 2, spares 1, instruments [drill, spec, cam], window w2.
    /// Derived values (mass, budget, fuel, parts) are computed by <see cref="GameRules.ApplyLoadout"/>.
    /// </summary>
    public static void LoadPreset(string name) {
      ResetAll();
      if (name != "balanced") {
        UnityEngine.Debug.LogWarning("[MarsMission] Unknown GameState preset '" + name + "'. Using 'balanced'.");
      }
      rocketId = "heavy"; objectiveId = "life";
      shieldingLevel = 2; fuelLevel = 2; foodLevel = 2; solarLevel = 2; antennaLevel = 2; sparesLevel = 1;
      instrumentIds.Add("drill"); instrumentIds.Add("spec"); instrumentIds.Add("cam");
      windowId = "w2";
      GameRules.ApplyLoadout();
    }
  }
}
