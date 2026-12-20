using System.Collections.Generic;
using UnityEngine;

namespace Oxygen
{
    /// <summary>
    /// Caches the "units" dropdown value. Units.* used to call Settings.Get every time, which runs a
    /// lambda closure + List.Find over all settings; the HUD depth/weight/temperature labels call
    /// these every frame.
    /// </summary>
    internal static class UnitsCache
    {
        private static int units;
        private static float nextRefresh;
        private static bool initialized;

        private static void Refresh()
        {
            if (initialized && Time.unscaledTime < nextRefresh) return;
            initialized = true;
            nextRefresh = Time.unscaledTime + 0.25f;

            try
            {
                List<Setting> settings = Settings.GetAllSettings();
                if (settings == null) return;
                for (int i = 0; i < settings.Count; i++)
                {
                    Setting setting = settings[i];
                    if (setting == null || setting.name != "units") continue;
                    var dropdown = setting as SettingDropdown;
                    if (dropdown != null) units = dropdown.value;
                    break;
                }
            }
            catch
            {
                // Keep the last known value; settings may not exist yet during early startup.
            }
        }

        internal static float ConvertDistance(float distance)
        {
            Refresh();
            switch (units)
            {
                case 1: return distance * 3.281f;
                case 2: return distance / 0.0508f;
                default: return distance;
            }
        }

        internal static float ConvertTemperature(float temp)
        {
            Refresh();
            switch (units)
            {
                case 1: return temp * 1.8f + 32f;
                case 2: return temp * 1.8f + 491.67f;
                default: return temp;
            }
        }

        internal static float ConvertWeight(float weight)
        {
            Refresh();
            switch (units)
            {
                case 1: return weight * 2.2046f;
                case 2: return weight / 0.15f;
                default: return weight;
            }
        }

        internal static string DistanceUnit(bool lower)
        {
            Refresh();
            switch (units)
            {
                case 1: return "'";
                case 2: return "brg";
                default: return "m";
            }
        }

        internal static string TemperatureUnit(bool lower)
        {
            Refresh();
            switch (units)
            {
                case 1: return lower ? "'f" : "'F";
                case 2: return lower ? "'r" : "'R";
                default: return lower ? "'c" : "'C";
            }
        }

        internal static string WeightUnit(bool lower)
        {
            Refresh();
            switch (units)
            {
                case 1: return "lb";
                case 2: return "brg";
                default: return "kg";
            }
        }
    }
}
