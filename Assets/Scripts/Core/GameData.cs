// AI-assisted: Claude Code
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarsMission
{
    /// <summary>A launch vehicle (generic and fictional).</summary>
    [Serializable]
    public class RocketDef
    {
        public string id;
        public string name;
        public float capacity;
        public float cost;
        public string note;
    }

    /// <summary>An upgradeable ship part. Arrays are indexed by (level - minLevel); unused effect arrays stay empty.</summary>
    [Serializable]
    public class PartDef
    {
        public string id;
        public string name;
        public int minLevel;
        public int maxLevel;
        public float[] mass;
        public float[] cost;
        public float[] breachMultiplier;
        public float[] partsNeeded;
        public float[] fuelCapacity;
        public float[] foodStart;
        public float[] transitGenerationPerSecond;
        public float[] solarFactor;
        public float[] dataFactor;
        public float[] partsAvailable;
        public float[] downlinkPerSend;
        public string why;

        /// <summary>Reads an effect array at a level, clamped to the valid range, or the fallback if the array is empty.</summary>
        public float Get(float[] values, int level, float fallback)
        {
            if (values == null || values.Length == 0) return fallback;
            int index = Mathf.Clamp(level - minLevel, 0, values.Length - 1);
            return values[index];
        }

        /// <summary>Mass at a level.</summary>
        public float Mass(int level) => Get(mass, level, 0f);

        /// <summary>Cost at a level.</summary>
        public float Cost(int level) => Get(cost, level, 0f);
    }

    /// <summary>A science instrument.</summary>
    [Serializable]
    public class InstrumentDef
    {
        public string id;
        public string name;
        public float mass;
        public float cost;
        public float powerDraw;
        public float science;
        /// <summary>Data units generated each time a sample is collected with this instrument.</summary>
        public float dataVolume;
        public string[] tags;
        public string why;

        /// <summary>True if this instrument carries the given objective tag.</summary>
        public bool HasTag(string tag)
        {
            if (tags == null || string.IsNullOrEmpty(tag)) return false;
            for (int i = 0; i < tags.Length; i++)
            {
                if (tags[i] == tag) return true;
            }
            return false;
        }
    }

    /// <summary>A mission objective. Its id doubles as the instrument tag it matches.</summary>
    [Serializable]
    public class ObjectiveDef
    {
        public string id;
        public string name;
    }

    /// <summary>A landing site. Only Jezero's coordinates are real; other values are game balance (TODO).</summary>
    [Serializable]
    public class SiteDef
    {
        public string id;
        public string name;
        public bool hasCoordinates;
        public float lat;
        public float lon;
        public float slopeDeg;
        public float rockPct;
        public float sunlight;
        public float iceAccess;
        public float science;
        public float distanceToTargetKm;
        /// <summary>Marker position on the landing map, 0..1 (layout value).</summary>
        public float mapX;
        public float mapY;
        public string text;
        public string todo;
    }

    /// <summary>A launch window. Distances are placeholders (TODO: JPL Horizons).</summary>
    [Serializable]
    public class WindowDef
    {
        public string id;
        public string name;
        public float distanceMillionKm;
    }

    /// <summary>A keyed story or UI string.</summary>
    [Serializable]
    public class TextEntry
    {
        public string key;
        public string text;
    }

    /// <summary>One data source shown on the Data and Sources screen.</summary>
    [Serializable]
    public class SourceEntry
    {
        public string title;
        public string detail;
    }

    [Serializable] internal class RocketsFile { public float startingBudget = Balance.DefaultStartingBudget; public RocketDef[] rockets; }
    [Serializable] internal class PartsFile { public PartDef[] parts; }
    [Serializable] internal class InstrumentsFile { public InstrumentDef[] instruments; }
    [Serializable] internal class ObjectivesFile { public ObjectiveDef[] objectives; }
    [Serializable] internal class SitesFile { public string note; public SiteDef[] sites; }
    [Serializable] internal class WindowsFile { public string note; public WindowDef[] windows; }
    [Serializable] internal class TextsFile { public TextEntry[] entries; public SourceEntry[] sources; }

    /// <summary>
    /// Loads every JSON file in Resources/Data once and exposes typed lists.
    /// A missing or broken file logs a clear error and falls back to the built-in defaults in <see cref="DefaultData"/>.
    /// </summary>
    public static class GameData
    {
        private const string DataFolder = "Data/";

        private static bool loaded;
        private static RocketDef[] rockets;
        private static PartDef[] parts;
        private static InstrumentDef[] instruments;
        private static ObjectiveDef[] objectives;
        private static SiteDef[] sites;
        private static WindowDef[] windows;
        private static SourceEntry[] sources;
        private static float startingBudget;
        private static readonly Dictionary<string, string> texts = new Dictionary<string, string>();
        private static readonly HashSet<string> warnedKeys = new HashSet<string>();

        /// <summary>Budget the player starts with in the Design Room.</summary>
        public static float StartingBudget { get { EnsureLoaded(); return startingBudget; } }
        public static IReadOnlyList<RocketDef> Rockets { get { EnsureLoaded(); return rockets; } }
        public static IReadOnlyList<PartDef> Parts { get { EnsureLoaded(); return parts; } }
        public static IReadOnlyList<InstrumentDef> Instruments { get { EnsureLoaded(); return instruments; } }
        public static IReadOnlyList<ObjectiveDef> Objectives { get { EnsureLoaded(); return objectives; } }
        public static IReadOnlyList<SiteDef> Sites { get { EnsureLoaded(); return sites; } }
        public static IReadOnlyList<WindowDef> Windows { get { EnsureLoaded(); return windows; } }
        public static IReadOnlyList<SourceEntry> Sources { get { EnsureLoaded(); return sources; } }

        /// <summary>Clears the cache so data reloads on next access (used when entering Play mode without a domain reload).</summary>
        public static void Reset()
        {
            loaded = false;
            texts.Clear();
            warnedKeys.Clear();
        }

        /// <summary>Loads all data files if they are not loaded yet.</summary>
        public static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;

            var rocketsFile = Load<RocketsFile>("rockets", DefaultData.Rockets, f => f.rockets);
            rockets = rocketsFile.rockets;
            startingBudget = rocketsFile.startingBudget > 0f ? rocketsFile.startingBudget : Balance.DefaultStartingBudget;
            parts = Load<PartsFile>("parts", DefaultData.Parts, f => f.parts).parts;
            instruments = Load<InstrumentsFile>("instruments", DefaultData.Instruments, f => f.instruments).instruments;
            objectives = Load<ObjectivesFile>("objectives", DefaultData.Objectives, f => f.objectives).objectives;
            sites = Load<SitesFile>("sites", DefaultData.Sites, f => f.sites).sites;
            windows = Load<WindowsFile>("windows", DefaultData.Windows, f => f.windows).windows;

            var textsFile = Load<TextsFile>("texts", DefaultData.Texts, f => f.entries);
            sources = textsFile.sources ?? new SourceEntry[0];
            texts.Clear();
            for (int i = 0; i < textsFile.entries.Length; i++)
            {
                var e = textsFile.entries[i];
                if (e != null && !string.IsNullOrEmpty(e.key)) texts[e.key] = e.text ?? string.Empty;
            }
        }

        /// <summary>Returns the story or UI string for a key, or the key in brackets if it is missing.</summary>
        public static string Text(string key)
        {
            EnsureLoaded();
            if (key != null && texts.TryGetValue(key, out var value)) return value;
            if (key != null && warnedKeys.Add(key)) Debug.LogWarning("[MarsMission] Missing text key '" + key + "' in texts.json.");
            return "[" + key + "]";
        }

        public static RocketDef FindRocket(string id) => Find(Rockets, id, r => r.id);
        public static PartDef FindPart(string id) => Find(Parts, id, p => p.id);
        public static InstrumentDef FindInstrument(string id) => Find(Instruments, id, i => i.id);
        public static ObjectiveDef FindObjective(string id) => Find(Objectives, id, o => o.id);
        public static SiteDef FindSite(string id) => Find(Sites, id, s => s.id);
        public static WindowDef FindWindow(string id) => Find(Windows, id, w => w.id);

        private static T Find<T>(IReadOnlyList<T> list, string id, Func<T, string> idOf) where T : class
        {
            if (list == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && idOf(list[i]) == id) return list[i];
            }
            return null;
        }

        /// <summary>Loads Resources/Data/{name}.json; falls back to the embedded default if missing, unreadable or empty.</summary>
        private static T Load<T>(string name, string fallbackJson, Func<T, Array> mainArray) where T : class
        {
            var asset = Resources.Load<TextAsset>(DataFolder + name);
            if (asset == null)
            {
                Debug.LogError("[MarsMission] Missing data file Assets/Resources/Data/" + name + ".json. Using built-in defaults.");
            }
            else
            {
                try
                {
                    var parsed = JsonUtility.FromJson<T>(asset.text);
                    if (parsed != null && mainArray(parsed) != null && mainArray(parsed).Length > 0) return parsed;
                    Debug.LogError("[MarsMission] Data file " + name + ".json is empty or has the wrong shape. Using built-in defaults.");
                }
                catch (Exception e)
                {
                    Debug.LogError("[MarsMission] Could not parse " + name + ".json (" + e.Message + "). Using built-in defaults.");
                }
            }
            return JsonUtility.FromJson<T>(fallbackJson);
        }
    }
}
