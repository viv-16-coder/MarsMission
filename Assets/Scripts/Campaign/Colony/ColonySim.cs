// AI-assisted: Claude Code
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarsMission
{
    /// <summary>Things the colony can build or upgrade.</summary>
    public enum ColonyBuilding { Drill, Purifier, Recycler, Greenhouse, Insulation, Coating, Robot, Storage }

    /// <summary>Power consumers (the order is the priority when the battery runs dry).</summary>
    public enum ColonyLoad { Habitat, LifeSupport, Drill, Purifier, Recycler, Greenhouse, Comms, Rover, Robot }

    /// <summary>The four survival stocks.</summary>
    public enum ColonyResource { Oxygen, Water, Food, Power }

    /// <summary>One solar panel slot.</summary>
    public sealed class ColonyPanel
    {
        public bool placed;
        /// <summary>0 clean .. 1 fully coated.</summary>
        public float dust;
        /// <summary>0 broken .. 1 healthy.</summary>
        public float health = 1f;
    }

    /// <summary>A candidate ice deposit from the survey.</summary>
    public sealed class ColonySurveySite
    {
        public string name;
        /// <summary>True richness 0..100 (hidden until chosen) and the surveyed estimate.</summary>
        public float richness, shownRichness;
        public float depthM, distanceKm;
        /// <summary>0..1 confidence in the estimate.</summary>
        public float confidence;
    }

    /// <summary>One greenhouse plot.</summary>
    public sealed class ColonyPlot
    {
        /// <summary>Crop index into ColonyBalance.CropNames, or -1 when empty.</summary>
        public int crop = -1;
        public float growth, health = 1f;
        public float fWater = 1f, fEnergy = 1f, fLight = 1f, fTemp = 1f, fSoil = 1f;

        public bool Planted => crop >= 0;
        public bool Ready => crop >= 0 && growth >= 1f;
        public float MinFactor => Mathf.Min(Mathf.Min(fWater, fEnergy), Mathf.Min(Mathf.Min(fLight, fTemp), fSoil));

        /// <summary>0 seed, 1 sprout, 2 leafy, 3 mature, 4 harvest-ready.</summary>
        public int Stage => growth >= 1f ? 4 : growth >= 0.7f ? 3 : growth >= 0.3f ? 2 : growth >= 0.05f ? 1 : 0;
        /// <summary>0 thriving, 1 ok, 2 struggling, 3 failing.</summary>
        public int Stress { get { float m = MinFactor; return m >= 0.8f ? 0 : m >= 0.6f ? 1 : m >= 0.35f ? 2 : 3; } }
    }

    /// <summary>
    /// The 20-sol Mars colony economy: power, oxygen, water, food, materials, data, weather, dust and crops.
    /// Pure logic; the Colony screen calls Advance and the action methods, the dashboard reads the accessors.
    /// All numbers are game balance (ColonyBalance).
    /// </summary>
    public sealed class ColonySim
    {
        private const float Step = 1f / 24f;
        private const int MaxAlerts = 5;
        public static readonly string[] StageNames = { "Seed", "Sprout", "Leafy", "Mature", "Harvest-ready" };
        public static readonly string[] StressNames = { "Thriving", "OK", "Struggling", "Failing" };

        /// <summary>The colony of the current campaign run (null before landing).</summary>
        public static ColonySim Current;

        // Time
        public int sol = 1;
        public float solFraction = 0.25f;
        public bool finished, lost;
        public string lostReason;

        // Stocks
        public float oxygen, water, ice, wastewater, food, battery, regolith, parts, filters, seeds, soil, dataPoints;
        public float filterWear;

        // World
        public readonly ColonyPanel[] panels = new ColonyPanel[ColonyBalance.MaxPanels];
        public int panelsAvailable;
        public readonly ColonyPlot[] plots = new ColonyPlot[ColonyBalance.PlotsPerModule * ColonyBalance.MaxModules];
        public ColonySurveySite[] sites;
        public bool surveyDone;
        public int chosenSite = -1;
        public float dishQuality;
        public bool shelter;
        public readonly bool[] shed = new bool[9];
        public readonly bool[] loadOn = new bool[9];
        public WeatherSystem weather;

        /// <summary>The last few alerts (newest last) and their priorities, for the dashboard.</summary>
        public readonly List<string> RecentAlerts = new List<string>(MaxAlerts + 1);
        public readonly List<int> RecentAlertPriorities = new List<int>(MaxAlerts + 1);

        /// <summary>Why the last action returned false.</summary>
        public string LastError = string.Empty;

        /// <summary>(text, priority): 0 info, 1 warning, 2 critical.</summary>
        public Action<string, int> Alert;
        public Action<int> SolStarted;
        public Action<string> Milestone;

        private readonly int[] levels = new int[8];
        private readonly float[] buildRemaining = new float[8];
        private readonly float[] zeroTime = new float[4];
        private readonly bool[] zeroWarned = new bool[4];
        private readonly WeatherDay[] forecastBuffer = new WeatherDay[8];
        private System.Random rng;
        private float accumulator;
        private float waterProduced, waterConsumed, foodProduced, foodConsumed;
        private float worstDustLoss;
        private int harvests, upgrades;
        private int cropTypesHarvested;
        private bool msWater, msHarvest, msLoop, msFood, msWaterSelf;

        /// <summary>Starts the colony for this campaign run and makes it Current.</summary>
        public static ColonySim StartNew()
        {
            var s = new ColonySim();
            s.Init();
            Current = s;
            return s;
        }

        private void Init()
        {
            int difficulty = Mathf.Clamp(GameState.difficulty, 0, 2);
            int seed = CampaignState.weatherSeed != 0 ? CampaignState.weatherSeed : 12345;
            rng = new System.Random(seed + 17);
            weather = new WeatherSystem(seed, difficulty, CampaignState.showcase);
            float supply = Balance.SupplyMultiplier[difficulty];
            oxygen = ColonyBalance.OxygenStart * supply;
            water = ColonyBalance.WaterStart * supply;
            food = ColonyBalance.FoodStart * supply;
            battery = ColonyBalance.BatteryStart;
            parts = ColonyBalance.StartPartsBase + ColonyBalance.StartPartsPerSpareLevel * Mathf.Max(0, GameState.sparesLevel);
            filters = ColonyBalance.StartFilters;
            seeds = ColonyBalance.StartSeeds;
            soil = ColonyBalance.StartSoil;
            dataPoints = CampaignState.observationPoints;
            panelsAvailable = Mathf.Clamp(2 + 2 * GameState.solarLevel, 2, ColonyBalance.MaxPanels);
            for (int i = 0; i < panels.Length; i++) panels[i] = new ColonyPanel();
            for (int i = 0; i < plots.Length; i++) plots[i] = new ColonyPlot();
            BuildSurvey();
        }

        private void BuildSurvey()
        {
            bool radar = HasInstrument("radar"), spec = HasInstrument("spec");
            float confLow = radar ? 0.85f : spec ? 0.60f : 0.35f;
            float confHigh = radar ? 0.95f : spec ? 0.75f : 0.50f;
            string[] names = { "North Scarp", "Crater Floor", "Buried Glacier", "Polygon Field" };
            sites = new ColonySurveySite[names.Length];
            float siteIce = 0.5f;
            var site = string.IsNullOrEmpty(GameState.siteId) ? null : GameData.FindSite(GameState.siteId);
            if (site != null) siteIce = Mathf.Clamp01(site.iceAccess > 1f ? site.iceAccess / 100f : site.iceAccess);
            for (int i = 0; i < sites.Length; i++)
            {
                var s = new ColonySurveySite { name = names[i] };
                s.richness = Mathf.Clamp(35f + 45f * (float)rng.NextDouble() + 20f * siteIce, 20f, 100f);
                s.depthM = Mathf.Round(1f + 7f * (float)rng.NextDouble());
                s.distanceKm = Mathf.Round((0.3f + 2.2f * (float)rng.NextDouble()) * 10f) / 10f;
                s.confidence = Mathf.Lerp(confLow, confHigh, (float)rng.NextDouble());
                float error = (1f - s.confidence) * 60f * ((float)rng.NextDouble() * 2f - 1f);
                s.shownRichness = Mathf.Clamp(s.richness + error, 5f, 100f);
                sites[i] = s;
            }
        }

        private static bool HasInstrument(string id) => GameState.instrumentIds != null && GameState.instrumentIds.Contains(id);

        // ---------------- Accessors ----------------

        public WeatherDay Today => weather.Truth(sol);
        public bool IsDay => solFraction >= ColonyBalance.DayStart && solFraction < ColonyBalance.DayEnd;
        public float Visibility => WeatherSystem.Visibility(Today);
        public bool OutdoorBlocked => shelter;
        public int Level(ColonyBuilding b) => levels[(int)b];
        public bool IsBuilding(ColonyBuilding b) => buildRemaining[(int)b] > 0f;
        public float BuildSolsLeft(ColonyBuilding b) => buildRemaining[(int)b];
        public int PlotsAvailable => levels[(int)ColonyBuilding.Greenhouse] * ColonyBalance.PlotsPerModule;
        public bool RoverAvailable => !shed[(int)ColonyLoad.Rover] && !shelter;
        public int Harvests => harvests;

        /// <summary>How many sols the forecast shows: 5 normally, 6 with the Weather Station, 3 with a weak antenna.</summary>
        public int ForecastDays => HasInstrument("weather") ? 6 : GameState.antennaLevel <= 1 ? 3 : 5;

        /// <summary>Fills buffer with the forecast for the coming sols. Returns the count.</summary>
        public int Forecast(WeatherDay[] buffer) => weather.Forecast(sol, buffer, Mathf.Min(ForecastDays, buffer.Length));

        public float OxygenCap => ColonyBalance.OxygenCap + (levels[(int)ColonyBuilding.Storage] > 0 ? ColonyBalance.StorageOxygen : 0f);
        public float WaterCap => ColonyBalance.WaterCap + (levels[(int)ColonyBuilding.Storage] > 0 ? ColonyBalance.StorageWater : 0f);
        public float FoodCap => ColonyBalance.FoodCap;
        public float BatteryCap => (ColonyBalance.BatteryCap + (levels[(int)ColonyBuilding.Storage] > 0 ? ColonyBalance.StorageBattery : 0f))
                                   * WeatherSystem.BatteryCapacity(Today);

        public float Stock(ColonyResource r)
        {
            switch (r)
            {
                case ColonyResource.Oxygen: return oxygen;
                case ColonyResource.Water: return water;
                case ColonyResource.Food: return food;
                default: return battery;
            }
        }

        public float Cap(ColonyResource r)
        {
            switch (r)
            {
                case ColonyResource.Oxygen: return OxygenCap;
                case ColonyResource.Water: return WaterCap;
                case ColonyResource.Food: return FoodCap;
                default: return BatteryCap;
            }
        }

        public int PanelsPlaced
        {
            get { int n = 0; for (int i = 0; i < panels.Length; i++) if (panels[i].placed) n++; return n; }
        }

        /// <summary>Average dust (0..1) over the placed panels.</summary>
        public float AverageDust
        {
            get
            {
                float sum = 0f; int n = 0;
                for (int i = 0; i < panels.Length; i++) if (panels[i].placed) { sum += panels[i].dust; n++; }
                return n > 0 ? sum / n : 0f;
            }
        }

        /// <summary>Output of one panel per sol under today's weather.</summary>
        public float PanelOutput(int i)
        {
            var p = panels[i];
            if (!p.placed) return 0f;
            float landing = Mathf.Clamp(GameState.solarEfficiency, 0.5f, 1.2f);
            return ColonyBalance.PanelOutputPerSol * WeatherSystem.Solar(Today) * (1f - ColonyBalance.DustLoss * p.dust) * p.health * landing;
        }

        /// <summary>Total solar production per sol under today's weather, dust and panel health.</summary>
        public float SolarOutputPerSol
        {
            get { float sum = 0f; for (int i = 0; i < panels.Length; i++) sum += PanelOutput(i); return sum; }
        }

        private float ShelterMult => shelter ? ColonyBalance.ShelterFactor : 1f;
        private float RecyclerEfficiency
        {
            get
            {
                int lvl = levels[(int)ColonyBuilding.Recycler];
                if (lvl > 0 && !loadOn[(int)ColonyLoad.Recycler]) lvl = 0;
                return ColonyBalance.RecyclerRecovery[lvl];
            }
        }
        /// <summary>The recycler's rated recovery at its current level (0.35 baseline without one).</summary>
        public float RecyclerRated => ColonyBalance.RecyclerRecovery[levels[(int)ColonyBuilding.Recycler]];

        private float SiteFactor => chosenSite >= 0 ? 0.6f + 0.6f * sites[chosenSite].richness / 100f : 0f;
        /// <summary>Ice extracted per sol right now.</summary>
        public float DrillRate => levels[(int)ColonyBuilding.Drill] > 0 && loadOn[(int)ColonyLoad.Drill]
            ? ColonyBalance.DrillIcePerSol[levels[(int)ColonyBuilding.Drill]] * SiteFactor * WeatherSystem.IceExtraction(Today) : 0f;
        public float PurifierYield => ColonyBalance.PurifierYield[levels[(int)ColonyBuilding.Purifier]] * (filters > 0f || filterWear < 1f ? 1f : 0.5f);

        private float GreenhouseWater
        {
            get
            {
                float sum = 0f;
                for (int i = 0; i < plots.Length; i++) if (plots[i].Planted && !plots[i].Ready) sum += ColonyBalance.CropWater[plots[i].crop];
                return sum;
            }
        }

        /// <summary>Energy a consumer wants per sol right now (0 when shed or not built).</summary>
        public float LoadDemand(ColonyLoad load)
        {
            if (load != ColonyLoad.Habitat && shed[(int)load]) return 0f;
            switch (load)
            {
                case ColonyLoad.Habitat:
                {
                    float extra = WeatherSystem.EnergyUse(Today) - 1f;
                    if (Today.kind == WeatherKind.ExtremeCold && levels[(int)ColonyBuilding.Insulation] > 0) extra *= ColonyBalance.InsulationColdFactor;
                    return ColonyBalance.HabitatEnergyPerSol * (1f + extra) * ShelterMult;
                }
                case ColonyLoad.LifeSupport: return ColonyBalance.LifeSupportEnergy;
                case ColonyLoad.Drill: return levels[(int)ColonyBuilding.Drill] > 0 && chosenSite >= 0 ? ColonyBalance.DrillEnergy : 0f;
                case ColonyLoad.Purifier: return levels[(int)ColonyBuilding.Purifier] > 0 ? ColonyBalance.PurifierEnergy : 0f;
                case ColonyLoad.Recycler: return levels[(int)ColonyBuilding.Recycler] > 0 ? ColonyBalance.RecyclerEnergy : 0f;
                case ColonyLoad.Greenhouse:
                {
                    float sum = 0f;
                    for (int i = 0; i < plots.Length; i++) if (plots[i].Planted && !plots[i].Ready) sum += ColonyBalance.CropEnergy[plots[i].crop];
                    return sum;
                }
                case ColonyLoad.Comms: return ColonyBalance.CommsEnergy;
                case ColonyLoad.Rover: return ColonyBalance.RoverEnergy;
                default: return levels[(int)ColonyBuilding.Robot] > 0 ? ColonyBalance.RobotEnergy : 0f;
            }
        }

        public bool CanShed(ColonyLoad load) => load != ColonyLoad.Habitat;

        /// <summary>Switches a non-essential consumer off or on (load shedding). Takes effect at once.</summary>
        public void SetShed(ColonyLoad load, bool off)
        {
            if (!CanShed(load)) return;
            shed[(int)load] = off;
        }

        /// <summary>Production per sol under current conditions.</summary>
        public float Production(ColonyResource r)
        {
            switch (r)
            {
                case ColonyResource.Oxygen:
                    return loadOn[(int)ColonyLoad.LifeSupport] && water > 5f ? ColonyBalance.ElectrolysisOxygen : 0f;
                case ColonyResource.Water:
                {
                    float fromIce = 0f;
                    if (levels[(int)ColonyBuilding.Purifier] > 0 && loadOn[(int)ColonyLoad.Purifier])
                        fromIce = Mathf.Min(DrillRate + (ice > 1f ? ColonyBalance.PurifierIcePerSol : 0f), ColonyBalance.PurifierIcePerSol) * PurifierYield;
                    float waste = ColonyBalance.Crew * ColonyBalance.WaterPerCrewSol * ShelterMult * ColonyBalance.CrewWasteFraction
                                  + GreenhouseWater * ColonyBalance.GreenhouseWasteFraction;
                    return fromIce + waste * RecyclerEfficiency;
                }
                case ColonyResource.Food:
                {
                    float sum = 0f;
                    for (int i = 0; i < plots.Length; i++)
                    {
                        var p = plots[i];
                        if (p.Planted) sum += ColonyBalance.CropYield[p.crop] * p.health / ColonyBalance.CropGrowthSols[p.crop];
                    }
                    return sum;
                }
                default: return SolarOutputPerSol;
            }
        }

        /// <summary>Consumption per sol under current conditions.</summary>
        public float Consumption(ColonyResource r)
        {
            switch (r)
            {
                case ColonyResource.Oxygen:
                    return ColonyBalance.Crew * ColonyBalance.OxygenPerCrewSol * WeatherSystem.OxygenUse(Today) * ShelterMult;
                case ColonyResource.Water:
                    return ColonyBalance.Crew * ColonyBalance.WaterPerCrewSol * ShelterMult
                           + (loadOn[(int)ColonyLoad.LifeSupport] ? ColonyBalance.ElectrolysisWater : 0f) + GreenhouseWater;
                case ColonyResource.Food:
                    return ColonyBalance.Crew * ColonyBalance.FoodPerCrewSol;
                default:
                {
                    float sum = 0f;
                    for (int i = 0; i < 9; i++) sum += LoadDemand((ColonyLoad)i);
                    return sum;
                }
            }
        }

        public float Net(ColonyResource r) => Production(r) - Consumption(r);

        /// <summary>Sols until the stock runs out at the current net rate (99 when it is not falling).</summary>
        public float DaysOfSupply(ColonyResource r)
        {
            float net = Net(r);
            return net >= -0.01f ? 99f : Mathf.Min(99f, Stock(r) / -net);
        }

        /// <summary>Produced divided by consumed at current rates, 0..1 (food or water).</summary>
        public float SelfSufficiency(ColonyResource r)
        {
            float c = Consumption(r);
            return c <= 0.01f ? 1f : Mathf.Clamp01(Production(r) / c);
        }

        public int NextHarvestPlot
        {
            get
            {
                int best = -1; float bestSols = 999f;
                for (int i = 0; i < plots.Length; i++)
                {
                    if (!plots[i].Planted) continue;
                    float s = SolsToHarvest(i);
                    if (s < bestSols) { bestSols = s; best = i; }
                }
                return best;
            }
        }

        /// <summary>Sols until a plot is harvest-ready at its current growth rate.</summary>
        public float SolsToHarvest(int plot)
        {
            var p = plots[plot];
            if (!p.Planted) return 999f;
            if (p.Ready) return 0f;
            float rate = (0.25f + 0.75f * p.MinFactor) / ColonyBalance.CropGrowthSols[p.crop];
            return (1f - p.growth) / Mathf.Max(0.001f, rate);
        }

        /// <summary>Number of different crop types growing or harvested (2 or more gives the diversity bonus).</summary>
        public int CropDiversity
        {
            get
            {
                int mask = cropTypesHarvested;
                for (int i = 0; i < plots.Length; i++) if (plots[i].Planted) mask |= 1 << plots[i].crop;
                int n = 0;
                for (int b = 0; b < 4; b++) if ((mask & (1 << b)) != 0) n++;
                return n;
            }
        }

        // ---------------- Time ----------------

        /// <summary>Advances the colony by a fraction of a sol (call every frame with scaled time).</summary>
        public void Advance(float solDelta)
        {
            if (lost || finished || solDelta <= 0f) return;
            accumulator += solDelta;
            int guard = 0;
            while (accumulator >= Step && guard++ < 48 && !lost && !finished)
            {
                accumulator -= Step;
                StepOnce(Step);
            }
        }

        private void StepOnce(float dt)
        {
            var today = Today;

            // Power: solar in by day, loads in priority order; a dry battery switches the later loads off.
            float available = battery + (IsDay ? SolarOutputPerSol / (ColonyBalance.DayEnd - ColonyBalance.DayStart) * dt : 0f);
            for (int i = 0; i < 9; i++)
            {
                float d = LoadDemand((ColonyLoad)i) * dt;
                bool wanted = i == 0 || !shed[i];
                if (wanted && available >= d && (d > 0f || i == (int)ColonyLoad.Comms || i == (int)ColonyLoad.Rover))
                {
                    loadOn[i] = true;
                    available -= d;
                }
                else
                {
                    loadOn[i] = wanted && d <= 0f && available > 0f;
                    if (i == 0) available = 0f;
                }
            }
            battery = Mathf.Clamp(available, 0f, BatteryCap);

            // Oxygen
            oxygen -= ColonyBalance.Crew * ColonyBalance.OxygenPerCrewSol * WeatherSystem.OxygenUse(today) * ShelterMult * dt;
            if (loadOn[(int)ColonyLoad.LifeSupport] && water > 5f && oxygen < OxygenCap)
            {
                water -= ColonyBalance.ElectrolysisWater * dt;
                waterConsumed += ColonyBalance.ElectrolysisWater * dt;
                oxygen += ColonyBalance.ElectrolysisOxygen * dt;
            }

            // Water: crew use, ice chain, recycling
            float crewWater = Mathf.Min(water, ColonyBalance.Crew * ColonyBalance.WaterPerCrewSol * ShelterMult * dt);
            water -= crewWater;
            waterConsumed += crewWater;
            wastewater += crewWater * ColonyBalance.CrewWasteFraction;

            ice = Mathf.Min(ColonyBalance.IceCap, ice + DrillRate * dt);
            if (levels[(int)ColonyBuilding.Purifier] > 0 && loadOn[(int)ColonyLoad.Purifier] && ice > 0f)
            {
                float take = Mathf.Min(ice, ColonyBalance.PurifierIcePerSol * dt);
                ice -= take;
                float gain = take * PurifierYield;
                water += gain;
                waterProduced += gain;
                filterWear += ColonyBalance.FilterWearPerSol * dt * (take / (ColonyBalance.PurifierIcePerSol * dt));
                if (filterWear >= 1f)
                {
                    if (filters >= 1f)
                    {
                        filters -= 1f; filterWear = 0f;
                        Raise("Purifier filter replaced. Filters left: " + Mathf.RoundToInt(filters) + ".", 0);
                    }
                    else if (filterWear < 1.5f)
                    {
                        filterWear = 2f;
                        Raise("Purifier filter worn out and no spares: yield is *halved*.", 1);
                    }
                }
            }

            // Crops
            bool lamps = loadOn[(int)ColonyLoad.Greenhouse];
            bool climate = levels[(int)ColonyBuilding.Greenhouse] >= 2;
            float sky = today.kind == WeatherKind.DustStorm ? WeatherSystem.GreenhouseGrowth(today) : 1f;
            float cold = today.kind == WeatherKind.ExtremeCold && !climate ? WeatherSystem.GreenhouseGrowth(today) : 1f;
            if (!loadOn[(int)ColonyLoad.Habitat]) cold *= 0.5f;
            float bonus = today.kind == WeatherKind.Sunny ? ColonyBalance.SunnyGrowth : 1f;
            for (int i = 0; i < plots.Length; i++)
            {
                var p = plots[i];
                if (!p.Planted || p.Ready) continue;
                float need = ColonyBalance.CropWater[p.crop] * dt;
                if (water >= need)
                {
                    water -= need; waterConsumed += need;
                    wastewater += need * ColonyBalance.GreenhouseWasteFraction;
                    p.fWater = 1f;
                }
                else p.fWater = 0.2f;
                p.fEnergy = lamps ? 1f : 0.3f;
                p.fLight = Mathf.Clamp01(sky * (lamps ? 1f : 0.6f));
                p.fTemp = Mathf.Clamp01(cold * (p.crop == 1 && cold < 1f ? 0.85f : 1f));
                float min = p.MinFactor;
                p.growth = Mathf.Min(1f, p.growth + dt / ColonyBalance.CropGrowthSols[p.crop] * (0.25f + 0.75f * min) * bonus);
                if (min < 0.6f) p.health = Mathf.Max(0.2f, p.health - 0.5f * (0.6f - min) * dt);
                if (p.Ready) Raise(ColonyBalance.CropNames[p.crop] + " in plot " + (i + 1) + " is *harvest-ready*.", 0);
            }

            // Recycler (after crops so their wastewater counts)
            if (wastewater > 0f)
            {
                float take = Mathf.Min(wastewater, ColonyBalance.RecyclerThroughputPerSol * dt);
                wastewater -= take;
                float back = take * RecyclerEfficiency;
                water += back;
                waterProduced += back;
            }
            wastewater = Mathf.Min(wastewater, ColonyBalance.WastewaterCap);

            // Food
            float eat = Mathf.Min(food, ColonyBalance.Crew * ColonyBalance.FoodPerCrewSol * dt);
            food -= eat;
            foodConsumed += eat;

            oxygen = Mathf.Clamp(oxygen, 0f, OxygenCap);
            water = Mathf.Clamp(water, 0f, WaterCap);
            food = Mathf.Clamp(food, 0f, FoodCap);

            // Builds
            for (int i = 0; i < buildRemaining.Length; i++)
            {
                if (buildRemaining[i] <= 0f) continue;
                buildRemaining[i] -= dt;
                if (buildRemaining[i] <= 0f) CompleteBuild(i);
            }

            CheckZero(0, oxygen, "Oxygen", dt);
            CheckZero(1, water, "Water", dt);
            CheckZero(2, food, "Food", dt);
            CheckZero(3, battery + (IsDay ? SolarOutputPerSol : 0f), "Power", dt);
            CheckMilestones();

            float dustLoss = ColonyBalance.DustLoss * AverageDust;
            if (dustLoss > worstDustLoss) worstDustLoss = dustLoss;

            solFraction += dt;
            if (solFraction >= 1f)
            {
                solFraction -= 1f;
                Rollover();
            }
        }

        private void CheckZero(int index, float stock, string name, float dt)
        {
            if (stock > 0.01f)
            {
                zeroTime[index] = 0f;
                zeroWarned[index] = false;
                return;
            }
            zeroTime[index] += dt;
            CampaignState.crewHealth = Mathf.Max(0f, CampaignState.crewHealth - 15f * dt);
            if (!zeroWarned[index])
            {
                zeroWarned[index] = true;
                Raise("CRITICAL: " + name + " is at *zero*. You have one sol to fix it.", 2);
            }
            if (zeroTime[index] >= 1f)
            {
                lost = true;
                lostReason = name.ToLowerInvariant() + " ran out at the colony";
                GameState.missionLost = true;
                GameState.lostReason = lostReason;
            }
        }

        private void Rollover()
        {
            var yesterday = Today;
            if (sol >= ColonyBalance.TotalSols)
            {
                finished = true;
                Raise("Sol " + ColonyBalance.TotalSols + " complete. The colony stands.", 0);
                return;
            }
            sol++;
            var today = Today;

            // Dust, damage and the cleaning robot
            float dustMult = WeatherSystem.DustBuildUp(today) * (levels[(int)ColonyBuilding.Coating] > 0 ? ColonyBalance.CoatingDustFactor : 1f);
            float damage = WeatherSystem.PanelDamageChance(today);
            int dirtiest = -1;
            for (int i = 0; i < panels.Length; i++)
            {
                var p = panels[i];
                if (!p.placed) continue;
                p.dust = Mathf.Clamp01(p.dust + ColonyBalance.DustPerSol * dustMult);
                if (damage > 0f && p.health > 0f && rng.NextDouble() < damage)
                {
                    p.health = Mathf.Max(0f, p.health - ColonyBalance.PanelDamage);
                    Raise("Storm damage: solar panel " + (i + 1) + " needs a *spare part*.", 1);
                }
                if (dirtiest < 0 || p.dust > panels[dirtiest].dust) dirtiest = i;
            }
            if (levels[(int)ColonyBuilding.Robot] > 0 && loadOn[(int)ColonyLoad.Robot] && dirtiest >= 0 && panels[dirtiest].dust > 0.05f)
                panels[dirtiest].dust = 0f;

            // Weather readings are science too.
            dataPoints += HasInstrument("weather") ? 3f : 1f;

            if (today.kind != yesterday.kind || today.severity != yesterday.severity)
            {
                if (today.kind == WeatherKind.Sunny) Raise("The sky has cleared. " + WeatherSystem.Advice(today, 0), 0);
                else Raise(WeatherSystem.Describe(today) + " has arrived.", today.severity >= 2 ? 2 : 1);
                if (WeatherSystem.IsSevere(today) && !WeatherSystem.IsSevere(yesterday))
                {
                    CampaignState.stormsSeen++;
                    if (battery >= 0.8f * BatteryCap) CampaignState.stormsPrepared++;
                }
            }

            // Forecast warning: the nearest bad day within two sols.
            int n = weather.Forecast(sol, forecastBuffer, 2);
            for (int k = 0; k < n; k++)
            {
                if (forecastBuffer[k].kind == WeatherKind.Sunny || today.kind == forecastBuffer[k].kind) continue;
                Raise("FORECAST: " + WeatherSystem.Advice(forecastBuffer[k], k + 1), 1);
                break;
            }
            SolStarted?.Invoke(sol);
        }

        private void CheckMilestones()
        {
            if (!msLoop && levels[(int)ColonyBuilding.Recycler] > 0 && RecyclerRated >= 0.9f) { msLoop = true; Award("Closed-loop water 90%"); }
            if (!msFood && SelfSufficiency(ColonyResource.Food) >= 1f) { msFood = true; Award("Food self-sufficient"); }
            if (!msWaterSelf && levels[(int)ColonyBuilding.Drill] > 0 && SelfSufficiency(ColonyResource.Water) >= 1f) { msWaterSelf = true; Award("Water self-sufficient"); }
        }

        private void Award(string name)
        {
            if (!CampaignState.milestones.Contains(name)) CampaignState.milestones.Add(name);
            Milestone?.Invoke(name);
        }

        private void Raise(string text, int priority)
        {
            RecentAlerts.Add(text);
            RecentAlertPriorities.Add(priority);
            if (RecentAlerts.Count > MaxAlerts) { RecentAlerts.RemoveAt(0); RecentAlertPriorities.RemoveAt(0); }
            Alert?.Invoke(text, priority);
        }

        private bool Fail(string why)
        {
            LastError = why;
            return false;
        }

        // ---------------- Actions ----------------

        /// <summary>Deploys a solar panel into a slot.</summary>
        public bool PlacePanel(int i)
        {
            if (i < 0 || i >= panels.Length) return Fail("No such slot.");
            if (panels[i].placed) return Fail("That slot already has a panel.");
            if (PanelsPlaced >= panelsAvailable) return Fail("No more panels: your design carried " + panelsAvailable + ".");
            panels[i].placed = true; panels[i].dust = 0f; panels[i].health = 1f;
            return true;
        }

        /// <summary>Brushes one panel clean (costs a little energy).</summary>
        public bool CleanPanel(int i)
        {
            if (i < 0 || i >= panels.Length || !panels[i].placed) return Fail("No panel there.");
            if (battery < ColonyBalance.CleanEnergyCost) return Fail("Not enough battery to run the brush.");
            battery -= ColonyBalance.CleanEnergyCost;
            panels[i].dust = 0f;
            CampaignState.panelsCleaned++;
            return true;
        }

        /// <summary>Repairs a damaged panel with one spare part.</summary>
        public bool ReplacePanel(int i)
        {
            if (i < 0 || i >= panels.Length || !panels[i].placed) return Fail("No panel there.");
            if (panels[i].health >= 1f) return Fail("That panel is healthy.");
            if (parts < 1f) return Fail("No spare parts left.");
            parts -= 1f;
            panels[i].health = 1f;
            return true;
        }

        /// <summary>Picks the ice deposit to drill. Earns data points; better instruments earn more.</summary>
        public bool ChooseIceSite(int i)
        {
            if (surveyDone) return Fail("The survey is already done.");
            if (sites == null || i < 0 || i >= sites.Length) return Fail("No such site.");
            surveyDone = true;
            chosenSite = i;
            dataPoints += HasInstrument("radar") ? 10f : HasInstrument("spec") ? 6f : 3f;
            if (!msWater) { msWater = true; Award("Water found"); }
            Raise("Ice site chosen: " + sites[i].name + ". True richness " + Mathf.RoundToInt(sites[i].richness) + ".", 0);
            return true;
        }

        private static int[][] CostTable(ColonyBuilding b)
        {
            switch (b)
            {
                case ColonyBuilding.Drill: return ColonyBalance.DrillCost;
                case ColonyBuilding.Purifier: return ColonyBalance.PurifierCost;
                case ColonyBuilding.Recycler: return ColonyBalance.RecyclerCost;
                case ColonyBuilding.Greenhouse: return ColonyBalance.GreenhouseCost;
                case ColonyBuilding.Insulation: return ColonyBalance.InsulationCost;
                case ColonyBuilding.Coating: return ColonyBalance.CoatingCost;
                case ColonyBuilding.Robot: return ColonyBalance.RobotCost;
                default: return ColonyBalance.StorageCost;
            }
        }

        public int MaxLevel(ColonyBuilding b) => CostTable(b).Length;

        private int[] NextCost(ColonyBuilding b)
        {
            int lvl = levels[(int)b];
            var table = CostTable(b);
            return lvl < table.Length ? table[lvl] : null;
        }

        /// <summary>True if the next level of a building can be started now.</summary>
        public bool CanAfford(ColonyBuilding b)
        {
            var c = NextCost(b);
            if (c == null) return Fail("Already at the top level.");
            if (IsBuilding(b)) return Fail("Already under construction.");
            if (b == ColonyBuilding.Drill && !surveyDone) return Fail("Survey for ice first.");
            if (parts < c[0]) return Fail("Needs " + c[0] + " spare parts.");
            if (regolith < c[1]) return Fail("Needs " + c[1] + " regolith.");
            if (dataPoints < c[2]) return Fail("Needs " + c[2] + " data points.");
            if (battery < c[3]) return Fail("Needs " + c[3] + " energy in the battery.");
            return true;
        }

        /// <summary>"1 part, 4 regolith, 15 data, 10 energy, 1.0 sol" for the next level (or "Top level").</summary>
        public string CostText(ColonyBuilding b)
        {
            var c = NextCost(b);
            if (c == null) return "Top level";
            var sb = new System.Text.StringBuilder(64);
            if (c[0] > 0) sb.Append(c[0]).Append(c[0] == 1 ? " part, " : " parts, ");
            if (c[1] > 0) sb.Append(c[1]).Append(" regolith, ");
            if (c[2] > 0) sb.Append(c[2]).Append(" data, ");
            sb.Append(c[3]).Append(" energy, ").Append((c[4] / 10f).ToString("0.0")).Append(" sol");
            return sb.ToString();
        }

        /// <summary>Starts building (or upgrading to) the next level. It completes after its build time.</summary>
        public bool Build(ColonyBuilding b)
        {
            if (!CanAfford(b)) return false;
            var c = NextCost(b);
            parts -= c[0]; regolith -= c[1]; dataPoints -= c[2]; battery -= c[3];
            float sols = c[4] / 10f;
            if (b == ColonyBuilding.Drill && levels[(int)b] == 0 && !HasInstrument("radar")) sols += HasInstrument("spec") ? 0.5f : 1f;
            buildRemaining[(int)b] = CampaignState.showcase ? Mathf.Min(sols, 0.3f) : sols;
            return true;
        }

        /// <summary>Same as Build (the next level of something already built).</summary>
        public bool Upgrade(ColonyBuilding b) => Build(b);

        private void CompleteBuild(int index)
        {
            buildRemaining[index] = 0f;
            levels[index]++;
            if (levels[index] > 1 || index >= (int)ColonyBuilding.Insulation) upgrades++;
            Raise(ColonyBalance.BuildingNames[index] + " is ready (level " + levels[index] + ").", 0);
        }

        /// <summary>Adds gathered regolith (up to the store's limit). Returns the amount stored.</summary>
        public float CollectRegolith(float amount)
        {
            float before = regolith;
            regolith = Mathf.Min(ColonyBalance.RegolithCap, regolith + Mathf.Max(0f, amount));
            return regolith - before;
        }

        /// <summary>Turns regolith, water and energy into growth substrate.</summary>
        public bool ProcessSoil()
        {
            if (regolith < ColonyBalance.SoilRegolith) return Fail("Needs " + ColonyBalance.SoilRegolith + " regolith.");
            if (water < ColonyBalance.SoilWater + 5f) return Fail("Not enough water to spare.");
            if (battery < ColonyBalance.SoilEnergy) return Fail("Not enough battery.");
            regolith -= ColonyBalance.SoilRegolith; water -= ColonyBalance.SoilWater; battery -= ColonyBalance.SoilEnergy;
            waterConsumed += ColonyBalance.SoilWater;
            soil += ColonyBalance.SoilOut;
            return true;
        }

        /// <summary>Plants a crop (0 Microgreens, 1 Lettuce, 2 Potato, 3 Soybean) in a plot.</summary>
        public bool Plant(int plot, int cropIndex)
        {
            if (plot < 0 || plot >= PlotsAvailable) return Fail("Build a greenhouse module first.");
            if (cropIndex < 0 || cropIndex >= ColonyBalance.CropNames.Length) return Fail("Unknown crop.");
            if (plots[plot].Planted) return Fail("That plot is in use.");
            if (seeds < 1f) return Fail("No seeds left.");
            if (soil < 1f) return Fail("No soil: process regolith first.");
            seeds -= 1f; soil -= 1f;
            var p = plots[plot];
            p.crop = cropIndex; p.growth = 0f; p.health = 1f;
            p.fWater = p.fEnergy = p.fLight = p.fTemp = p.fSoil = 1f;
            return true;
        }

        /// <summary>Harvests every ready plot. Returns the food gained (0 if nothing was ready).</summary>
        public float HarvestReady()
        {
            float gained = 0f;
            for (int i = 0; i < plots.Length; i++)
            {
                var p = plots[i];
                if (!p.Ready) continue;
                cropTypesHarvested |= 1 << p.crop;
                gained += ColonyBalance.CropYield[p.crop] * p.health;
                p.crop = -1; p.growth = 0f; p.health = 1f;
                seeds += 1f; // every harvest returns seed stock
                harvests++;
            }
            if (gained <= 0f) { LastError = "Nothing is ready to harvest."; return 0f; }
            if (CropDiversity >= 2) gained *= ColonyBalance.DiversityBonus;
            food = Mathf.Min(FoodCap, food + gained);
            foodProduced += gained;
            CampaignState.harvests = harvests;
            if (!msHarvest) { msHarvest = true; Award("First harvest"); }
            return gained;
        }

        /// <summary>Records how well the dish is pointed (0..1).</summary>
        public void AlignDish(float quality) => dishQuality = Mathf.Clamp01(quality);

        /// <summary>Sends waiting data to Earth. Returns the amount sent (0 with LastError when it cannot).</summary>
        public float SendData()
        {
            if (dishQuality <= 0f) { LastError = "Align the dish first."; return 0f; }
            if (shed[(int)ColonyLoad.Comms]) { LastError = "Comms are switched off (load shedding)."; return 0f; }
            if (battery < 3f) { LastError = "Not enough battery to transmit."; return 0f; }
            float waiting = GameRules.DataWaiting();
            if (waiting <= 0.01f) { LastError = "No new data to send."; return 0f; }
            float link = GameRules.DownlinkPerSend() * (0.6f + 0.4f * dishQuality) * (1f + 0.2f * CampaignState.commsQuality);
            float sent = Mathf.Min(waiting, link);
            battery -= 3f;
            GameState.dataReturned += sent;
            GameState.dataSent = true;
            GameState.sendsUsed++;
            dataPoints += sent * 0.2f;
            return sent;
        }

        /// <summary>Banks a sample (quality 0..1). False once every sample container is full.</summary>
        public bool AddSample(float quality)
        {
            if (GameState.samples >= Balance.MaxSamples) return Fail("All sample tubes are full.");
            quality = Mathf.Clamp01(quality);
            GameState.samples++;
            GameState.dataGenerated += GameRules.DataPerSample() * Mathf.Lerp(0.6f, 1f, quality);
            dataPoints += 4f + 8f * quality;
            return true;
        }

        /// <summary>Adds data points from science work (lab analysis, photos, readings).</summary>
        public void AddData(float points) => dataPoints += Mathf.Max(0f, points);

        /// <summary>Copies the end state into CampaignState and GameState for scoring and the debrief.</summary>
        public void WriteSummary()
        {
            CampaignState.solsCompleted = finished ? ColonyBalance.TotalSols : Mathf.Max(0, sol - 1);
            CampaignState.upgradesBuilt = upgrades;
            CampaignState.harvests = harvests;
            float foodCum = foodConsumed > 0.01f ? foodProduced / foodConsumed : 0f;
            float waterCum = waterConsumed > 0.01f ? waterProduced / waterConsumed : 0f;
            CampaignState.foodSelfSufficiency = Mathf.Clamp01(Mathf.Max(foodCum, SelfSufficiency(ColonyResource.Food)));
            CampaignState.waterSelfSufficiency = Mathf.Clamp01(Mathf.Max(waterCum, SelfSufficiency(ColonyResource.Water)));
            CampaignState.recyclingEfficiency = RecyclerRated;
            CampaignState.endOxygenFrac = Mathf.Clamp01(oxygen / OxygenCap);
            CampaignState.endWaterFrac = Mathf.Clamp01(water / WaterCap);
            CampaignState.endFoodFrac = Mathf.Clamp01(food / FoodCap);
            CampaignState.endBatteryFrac = Mathf.Clamp01(battery / Mathf.Max(1f, BatteryCap));
            CampaignState.dataPoints = dataPoints;
            CampaignState.worstDustLoss = worstDustLoss;
            GameState.surfaceFood = CampaignState.endFoodFrac * 100f;
            GameState.surfaceWater = CampaignState.endWaterFrac * 100f;
            GameState.surfacePower = CampaignState.endBatteryFrac * 100f;
        }
    }
}
