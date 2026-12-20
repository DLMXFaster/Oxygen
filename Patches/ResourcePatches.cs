using System;
using HarmonyLib;
using UnityEngine;

namespace Oxygen
{
    /// <summary>
    /// All Resources.Load overloads eventually call Load(string, Type); caching there covers the
    /// generic Load&lt;T&gt; calls too (which is where most of the game's resource lookups live).
    /// </summary>
    [HarmonyPatch(typeof(Resources), nameof(Resources.Load), new[] { typeof(string), typeof(Type) })]
    internal static class ResourcesLoadPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(string path, Type systemTypeInstance, ref UnityEngine.Object __result)
        {
            UnityEngine.Object cached;
            if (OxygenResources.TryGet(path, systemTypeInstance, out cached))
            {
                __result = cached;
                return false;
            }
            return true;
        }

        [HarmonyPostfix]
        private static void Postfix(string path, Type systemTypeInstance, UnityEngine.Object __result)
        {
            OxygenResources.Store(path, systemTypeInstance, __result);
        }
    }
}
