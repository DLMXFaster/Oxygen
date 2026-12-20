using HarmonyLib;
using UnityEngine;

namespace Oxygen
{
    [HarmonyPatch(typeof(WorldGeneration), nameof(WorldGeneration.GetRunSettingFloat))]
    internal static class RunSettingFloatPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(string name, ref float __result)
        {
            float value;
            if (!RunSettingsCache.TryGetFloat(name, out value)) return true;
            __result = value;
            return false;
        }
    }

    [HarmonyPatch(typeof(WorldGeneration), nameof(WorldGeneration.GetRunSettingBool))]
    internal static class RunSettingBoolPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(string name, ref bool __result)
        {
            bool value;
            if (!RunSettingsCache.TryGetBool(name, out value)) return true;
            __result = value;
            return false;
        }
    }

    [HarmonyPatch(typeof(WorldGeneration), nameof(WorldGeneration.GetRunSettingInt))]
    internal static class RunSettingIntPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(string name, ref int __result)
        {
            int value;
            if (!RunSettingsCache.TryGetInt(name, out value)) return true;
            __result = value;
            return false;
        }
    }

    [HarmonyPatch(typeof(Units), nameof(Units.ConvertDistance))]
    internal static class UnitsConvertDistancePatch
    {
        [HarmonyPrefix]
        private static bool Prefix(float distance, ref float __result)
        {
            __result = UnitsCache.ConvertDistance(distance);
            return false;
        }
    }

    [HarmonyPatch(typeof(Units), nameof(Units.DistanceUnit))]
    internal static class UnitsDistanceUnitPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(bool lower, ref string __result)
        {
            __result = UnitsCache.DistanceUnit(lower);
            return false;
        }
    }

    [HarmonyPatch(typeof(Units), nameof(Units.ConvertTemperature))]
    internal static class UnitsConvertTemperaturePatch
    {
        [HarmonyPrefix]
        private static bool Prefix(float temp, ref float __result)
        {
            __result = UnitsCache.ConvertTemperature(temp);
            return false;
        }
    }

    [HarmonyPatch(typeof(Units), nameof(Units.TemperatureUnit))]
    internal static class UnitsTemperatureUnitPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(bool lower, ref string __result)
        {
            __result = UnitsCache.TemperatureUnit(lower);
            return false;
        }
    }

    [HarmonyPatch(typeof(Units), nameof(Units.ConvertWeight))]
    internal static class UnitsConvertWeightPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(float weight, ref float __result)
        {
            __result = UnitsCache.ConvertWeight(weight);
            return false;
        }
    }

    [HarmonyPatch(typeof(Units), nameof(Units.WeightUnit))]
    internal static class UnitsWeightUnitPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(bool lower, ref string __result)
        {
            __result = UnitsCache.WeightUnit(lower);
            return false;
        }
    }
}
