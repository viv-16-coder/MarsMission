// AI-assisted: Claude Code
using System;
using UnityEngine;

namespace MarsMission
{
    /// <summary>Player settings saved in PlayerPrefs: comfort, audio, controls and quality tier.</summary>
    public static class GameSettings
    {
        public const int QualityHigh = 0, QualityMedium = 1, QualityLow = 2;

        private static bool loaded;
        private static bool reduceMotion, largeText, touchControls, alertsReduced, hintsOff;
        private static float volume = 1f;
        private static int quality;

        /// <summary>Raised after any setting changes.</summary>
        public static event Action Changed;

        /// <summary>Clears cached values (Play mode without domain reload).</summary>
        public static void ResetStatics() { loaded = false; Changed = null; }

        private static void Load()
        {
            if (loaded) return;
            loaded = true;
            reduceMotion = PlayerPrefs.GetInt("mmc.reduceMotion", 0) == 1;
            largeText = PlayerPrefs.GetInt("mmc.largeText", 0) == 1;
            touchControls = PlayerPrefs.GetInt("mmc.touch", 0) == 1;
            alertsReduced = PlayerPrefs.GetInt("mmc.alertsReduced", 0) == 1;
            hintsOff = PlayerPrefs.GetInt("mmc.hintsOff", 0) == 1;
            volume = PlayerPrefs.GetFloat("mmc.volume", 1f);
            quality = PlayerPrefs.GetInt("mmc.quality", QualityHigh);
        }

        private static void Save(string key, int value) { PlayerPrefs.SetInt(key, value); PlayerPrefs.Save(); Changed?.Invoke(); }

        /// <summary>Halves shake, flashes, streaks and parallax.</summary>
        public static bool ReduceMotion { get { Load(); return reduceMotion; } set { Load(); reduceMotion = value; Save("mmc.reduceMotion", value ? 1 : 0); } }
        /// <summary>Text 20 percent larger.</summary>
        public static bool LargeText { get { Load(); return largeText; } set { Load(); largeText = value; Save("mmc.largeText", value ? 1 : 0); } }
        /// <summary>Show on-screen movement buttons.</summary>
        public static bool TouchControls { get { Load(); return touchControls; } set { Load(); touchControls = value; Save("mmc.touch", value ? 1 : 0); } }
        /// <summary>Alerts: Reduced shows criticals only.</summary>
        public static bool AlertsReduced { get { Load(); return alertsReduced; } set { Load(); alertsReduced = value; Save("mmc.alertsReduced", value ? 1 : 0); } }
        /// <summary>First-time hint cards on or off.</summary>
        public static bool HintsOff { get { Load(); return hintsOff; } set { Load(); hintsOff = value; Save("mmc.hintsOff", value ? 1 : 0); } }
        /// <summary>Master volume 0..1.</summary>
        public static float Volume { get { Load(); return volume; } set { Load(); volume = Mathf.Clamp01(value); PlayerPrefs.SetFloat("mmc.volume", volume); PlayerPrefs.Save(); Changed?.Invoke(); } }
        /// <summary>0 high, 1 medium, 2 low.</summary>
        public static int Quality { get { Load(); return quality; } set { Load(); quality = Mathf.Clamp(value, 0, 2); Save("mmc.quality", quality); } }

        /// <summary>Multiplier for motion effects: 0.5 under Reduce motion, else 1.</summary>
        public static float Motion => ReduceMotion ? 0.5f : 1f;
        /// <summary>Multiplier for particle and layer counts by quality tier (1, 0.5, 0.3).</summary>
        public static float Density => Quality == QualityHigh ? 1f : Quality == QualityMedium ? 0.5f : 0.3f;
        /// <summary>Text scale: 1.2 with Large text, else 1.</summary>
        public static float TextScale => LargeText ? 1.2f : 1f;
    }
}
