// AI-assisted: Claude Code
using UnityEngine;

namespace MarsMission
{
    /// <summary>Martian weather conditions in the colony.</summary>
    public enum WeatherKind { Sunny, Sandstorm, DustStorm, ExtremeCold }

    /// <summary>One sol of weather (true or forecast). Severity is 0 for Sunny and 1..3 otherwise.</summary>
    public struct WeatherDay
    {
        public WeatherKind kind;
        public int severity;
        /// <summary>0..1; 1 for the true weather of a sol.</summary>
        public float confidence;
        /// <summary>The sol this entry is about.</summary>
        public int sol;
    }

    /// <summary>
    /// Seeded weather for one playthrough: a persistent state machine (calm tends to continue, storms ramp up
    /// then decay), a forecast with confidence, and the effect multipliers. All numbers are game balance.
    /// </summary>
    public sealed class WeatherSystem
    {
        private const int Days = ColonyBalance.TotalSols + 8;
        private readonly WeatherDay[] truth = new WeatherDay[Days + 1];
        private readonly int seed;
        private readonly bool scripted;

        public WeatherSystem(int seed, int difficulty, bool scripted)
        {
            this.seed = seed;
            this.scripted = scripted;
            for (int i = 0; i <= Days; i++) truth[i] = Make(WeatherKind.Sunny, 0, i);
            if (scripted) BuildScripted(); else Generate(Mathf.Clamp(difficulty, 0, 2));
        }

        private static WeatherDay Make(WeatherKind kind, int severity, int sol) =>
            new WeatherDay { kind = kind, severity = kind == WeatherKind.Sunny ? 0 : Mathf.Clamp(severity, 1, 3), confidence = 1f, sol = sol };

        private void BuildScripted()
        {
            truth[5] = Make(WeatherKind.DustStorm, 2, 5);
            truth[6] = Make(WeatherKind.DustStorm, 2, 6);
            truth[7] = Make(WeatherKind.DustStorm, 1, 7);
            truth[9] = Make(WeatherKind.Sandstorm, 1, 9);
            truth[13] = Make(WeatherKind.ExtremeCold, 2, 13);
            truth[14] = Make(WeatherKind.ExtremeCold, 2, 14);
        }

        private void Generate(int difficulty)
        {
            var rng = new System.Random(seed);
            int day = 1;
            bool first = true;
            while (day <= Days)
            {
                // Calm spell: 2 to 5 sols (longer on Easy, shorter on Hard); the first spell is at least 3 sols.
                int calm = 2 + rng.Next(0, 4) + (difficulty == 0 ? 1 : 0) - (difficulty == 2 ? 1 : 0);
                calm = Mathf.Clamp(calm, first ? 3 : 2, 6);
                first = false;
                day += calm;
                if (day > Days) break;

                int roll = rng.Next(0, 100);
                WeatherKind kind = roll < 35 ? WeatherKind.Sandstorm : roll < 70 ? WeatherKind.DustStorm : WeatherKind.ExtremeCold;
                int length = kind == WeatherKind.Sandstorm ? 1 + rng.Next(0, 2)
                    : kind == WeatherKind.DustStorm ? 3 + rng.Next(0, 4)
                    : 2 + rng.Next(0, 3);
                int peakRoll = rng.Next(0, 100);
                int peak = difficulty == 0 ? (peakRoll < 70 ? 1 : 2)
                    : difficulty == 1 ? (peakRoll < 40 ? 1 : peakRoll < 85 ? 2 : 3)
                    : (peakRoll < 20 ? 1 : peakRoll < 65 ? 2 : 3);
                for (int k = 0; k < length && day <= Days; k++, day++)
                {
                    // Ramp up to the peak in the middle, then decay.
                    int fromEdge = Mathf.Min(k, length - 1 - k);
                    int sev = Mathf.Clamp(1 + fromEdge, 1, peak);
                    if (length <= 2) sev = peak;
                    truth[day] = Make(kind, sev, day);
                }
            }
        }

        /// <summary>The real weather on a sol (1-based).</summary>
        public WeatherDay Truth(int sol) => truth[Mathf.Clamp(sol, 1, Days)];

        /// <summary>
        /// Fills buffer with the forecast for the n sols after issueSol. Confidence starts near 90 percent and drops
        /// about 12 points per further sol; an entry differs from the truth with probability 1 - confidence
        /// (stable for a given issue sol, so it never flickers). Returns the number of entries written.
        /// </summary>
        public int Forecast(int issueSol, WeatherDay[] buffer, int n)
        {
            n = Mathf.Min(n, buffer.Length);
            for (int k = 1; k <= n; k++)
            {
                int target = issueSol + k;
                float conf = Mathf.Max(ColonyBalance.ForecastConfidenceFloor,
                    ColonyBalance.ForecastConfidenceFirst - ColonyBalance.ForecastConfidenceDrop * (k - 1));
                var day = Truth(target);
                if (!scripted)
                {
                    float r = Hash(seed, issueSol, target);
                    if (r > conf)
                    {
                        float r2 = Hash(seed + 77, issueSol, target);
                        if (r2 < 0.5f)
                        {
                            // Timing shifts by one sol.
                            day = Truth(target + (r2 < 0.25f ? 1 : -1));
                        }
                        else if (day.kind != WeatherKind.Sunny)
                        {
                            // Severity is off by one.
                            day.severity = Mathf.Clamp(day.severity + (r2 < 0.75f ? 1 : -1), 1, 3);
                        }
                    }
                }
                day.sol = target;
                day.confidence = conf;
                buffer[k - 1] = day;
            }
            return n;
        }

        private static float Hash(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ (uint)(c * 83492791);
                h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }

        /// <summary>Wind multiplier for the thruster landing (0.7 to 1.6), from the seed and difficulty.</summary>
        public static float LandingWind(int seed, int difficulty) =>
            Mathf.Clamp(0.7f + Hash(seed, 3, 9) * 0.5f + 0.2f * Mathf.Clamp(difficulty, 0, 2), 0.7f, 1.6f);

        // ---------------- Effects ----------------

        private static float Cap(float v) => Mathf.Clamp(v, ColonyBalance.MultiplierMin, ColonyBalance.MultiplierMax);
        private static int S(WeatherDay d) => Mathf.Clamp(d.severity, 0, 3);

        public static float Solar(WeatherDay d)
        {
            switch (d.kind)
            {
                case WeatherKind.Sunny: return Cap(ColonyBalance.SunnyRow[0]);
                case WeatherKind.Sandstorm: return Cap(ColonyBalance.SandSolar[S(d)]);
                case WeatherKind.DustStorm: return Cap(ColonyBalance.DustSolar[S(d)]);
                default: return 1f;
            }
        }

        public static float OxygenUse(WeatherDay d)
        {
            switch (d.kind)
            {
                case WeatherKind.Sandstorm: return Cap(ColonyBalance.SandOxygen[S(d)]);
                case WeatherKind.DustStorm: return Cap(ColonyBalance.DustOxygen[S(d)]);
                default: return 1f;
            }
        }

        /// <summary>Energy use multiplier (1.0 = normal; cold snaps add habitat heating).</summary>
        public static float EnergyUse(WeatherDay d)
        {
            switch (d.kind)
            {
                case WeatherKind.Sandstorm: return Cap(1f + ColonyBalance.SandEnergy[S(d)]);
                case WeatherKind.DustStorm: return Cap(1f + ColonyBalance.DustEnergy[S(d)]);
                case WeatherKind.ExtremeCold: return Cap(1f + ColonyBalance.ColdEnergy[S(d)]);
                default: return 1f;
            }
        }

        /// <summary>Visibility 0.2..1 (shrinks the visible area and the minimap).</summary>
        public static float Visibility(WeatherDay d)
        {
            switch (d.kind)
            {
                case WeatherKind.Sandstorm: return Cap(ColonyBalance.SandVisibility[S(d)]);
                case WeatherKind.DustStorm: return Cap(ColonyBalance.DustVisibility[S(d)]);
                default: return 1f;
            }
        }

        /// <summary>Dust build-up multiplier (not capped at 1.5: the table goes to x4).</summary>
        public static float DustBuildUp(WeatherDay d)
        {
            switch (d.kind)
            {
                case WeatherKind.Sunny: return ColonyBalance.SunnyRow[4];
                case WeatherKind.Sandstorm: return ColonyBalance.SandDust[S(d)];
                case WeatherKind.DustStorm: return ColonyBalance.DustDust[S(d)];
                default: return 1f;
            }
        }

        /// <summary>Chance per sol that each panel is damaged.</summary>
        public static float PanelDamageChance(WeatherDay d)
        {
            switch (d.kind)
            {
                case WeatherKind.Sandstorm: return ColonyBalance.SandDamage[S(d)];
                case WeatherKind.DustStorm: return ColonyBalance.DustDamage[S(d)];
                default: return 0f;
            }
        }

        public static float RoverSpeed(WeatherDay d) => d.kind == WeatherKind.Sandstorm ? Cap(ColonyBalance.SandRover[S(d)]) : 1f;
        public static float SuitOxygen(WeatherDay d) => d.kind == WeatherKind.Sandstorm ? Cap(ColonyBalance.SandSuitOxygen[S(d)]) : 1f;

        public static float GreenhouseGrowth(WeatherDay d)
        {
            switch (d.kind)
            {
                case WeatherKind.Sunny: return ColonyBalance.SunnyGrowth;
                case WeatherKind.DustStorm: return Cap(ColonyBalance.DustGrowth[S(d)]);
                case WeatherKind.ExtremeCold: return Cap(ColonyBalance.ColdGrowth[S(d)]);
                default: return 1f;
            }
        }

        public static float BatteryCapacity(WeatherDay d) => d.kind == WeatherKind.ExtremeCold ? Cap(ColonyBalance.ColdBattery[S(d)]) : 1f;
        public static float IceExtraction(WeatherDay d) => d.kind == WeatherKind.ExtremeCold ? Cap(ColonyBalance.ColdIce[S(d)]) : 1f;

        /// <summary>True for a storm or cold snap of severity 2 or more.</summary>
        public static bool IsSevere(WeatherDay d) => d.kind != WeatherKind.Sunny && d.severity >= 2;

        // ---------------- Words ----------------

        public static string Name(WeatherKind kind)
        {
            switch (kind)
            {
                case WeatherKind.Sandstorm: return "Sandstorm";
                case WeatherKind.DustStorm: return "Dust storm";
                case WeatherKind.ExtremeCold: return "Extreme cold";
                default: return "Sunny";
            }
        }

        /// <summary>A short code so meaning never depends on colour alone.</summary>
        public static string Code(WeatherKind kind)
        {
            switch (kind)
            {
                case WeatherKind.Sandstorm: return "SAND";
                case WeatherKind.DustStorm: return "DUST";
                case WeatherKind.ExtremeCold: return "COLD";
                default: return "SUN";
            }
        }

        public static Color Tint(WeatherKind kind)
        {
            switch (kind)
            {
                case WeatherKind.Sandstorm: return Palette.MarsOrange;
                case WeatherKind.DustStorm: return Palette.Sand;
                case WeatherKind.ExtremeCold: return Palette.CoolBlue;
                default: return Palette.Amber;
            }
        }

        /// <summary>"Dust storm, severity 2".</summary>
        public static string Describe(WeatherDay d) =>
            d.kind == WeatherKind.Sunny ? "Sunny" : Name(d.kind) + ", severity " + d.severity;

        /// <summary>Plain preparation advice for a forecast day that is solsAway sols ahead (0 = today).</summary>
        public static string Advice(WeatherDay d, int solsAway)
        {
            string when = solsAway <= 0 ? " now" : solsAway == 1 ? " tomorrow" : " in " + solsAway + " sols";
            switch (d.kind)
            {
                case WeatherKind.Sandstorm:
                    return "Sandstorm" + when + ". Store *oxygen*, clean panels afterwards and keep a spare part ready.";
                case WeatherKind.DustStorm:
                    return "Dust storm" + when + ". Charge batteries to *90%* and store oxygen.";
                case WeatherKind.ExtremeCold:
                    return "Cold snap" + when + ". Heating will cost more: charge batteries and *shed* spare loads.";
                default:
                    return "Clear skies" + when + ". A good time to *clean* panels and work outside.";
            }
        }

        /// <summary>The effect multipliers of a day in plain words (one per line).</summary>
        public static string EffectsText(WeatherDay d)
        {
            var sb = new System.Text.StringBuilder(220);
            sb.Append("Solar output  x").Append(Solar(d).ToString("0.00")).Append('\n');
            sb.Append("Oxygen use    x").Append(OxygenUse(d).ToString("0.00")).Append('\n');
            sb.Append("Energy use    x").Append(EnergyUse(d).ToString("0.00")).Append('\n');
            sb.Append("Visibility    ").Append(Mathf.RoundToInt(Visibility(d) * 100f)).Append("%\n");
            sb.Append("Dust build-up x").Append(DustBuildUp(d).ToString("0.0")).Append('\n');
            sb.Append("Crop growth   x").Append(GreenhouseGrowth(d).ToString("0.00")).Append('\n');
            sb.Append("Panel damage  ").Append(Mathf.RoundToInt(PanelDamageChance(d) * 100f)).Append("% per sol");
            if (d.kind == WeatherKind.ExtremeCold)
            {
                sb.Append("\nBattery size  x").Append(BatteryCapacity(d).ToString("0.00"));
                sb.Append("\nIce drilling  x").Append(IceExtraction(d).ToString("0.00"));
            }
            return sb.ToString();
        }
    }
}
