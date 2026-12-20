using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Oxygen
{
    [HarmonyPatch(typeof(UIUtil), nameof(UIUtil.GetEventSystemRaycastResults))]
    internal static class UiRaycastPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Vector2? pos, ref List<RaycastResult> __result)
        {
            List<RaycastResult> cached;
            if (UiRaycastCache.TryGet(pos, out cached))
            {
                __result = cached;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(InvButton), "Update")]
    internal static class InvButtonUpdatePatch
    {
        [HarmonyPrefix]
        private static bool Prefix(InvButton __instance)
        {
            if (__instance == null) return true;

            InvButtonOptimizer optimizer = __instance.GetComponent<InvButtonOptimizer>();
            if (optimizer == null)
            {
                optimizer = __instance.gameObject.AddComponent<InvButtonOptimizer>();
                optimizer.button = __instance;
            }

            __instance.enabled = false;
            return false;
        }
    }

    [HarmonyPatch(typeof(Moodle), "Update")]
    internal static class MoodleUpdatePatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Moodle __instance)
        {
            if (__instance == null) return true;

            MoodleOptimizer optimizer = __instance.GetComponent<MoodleOptimizer>();
            if (optimizer == null)
            {
                optimizer = __instance.gameObject.AddComponent<MoodleOptimizer>();
                optimizer.owner = __instance;
            }

            __instance.enabled = false;
            return false;
        }
    }
}
