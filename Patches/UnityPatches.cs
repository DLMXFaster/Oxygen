using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace Oxygen
{
    /// <summary>
    /// Unity's Material.SetFloat(string, float) resolves a shader property id and then performs a
    /// native call. The game writes dozens of mostly-unchanging material properties every frame from
    /// Limb.Update and PlayerCamera.HandleScreenShaders; skipping identical values removes most of
    /// those native calls.
    /// </summary>
    [HarmonyPatch(typeof(Material), nameof(Material.SetFloat), new[] { typeof(string), typeof(float) })]
    internal static class MaterialSetFloatPatch
    {
        private sealed class Cache
        {
            public readonly Dictionary<string, float> Values = new Dictionary<string, float>(16);

            // ConditionalWeakTable.GetOrCreateValue needs a public parameterless constructor.
            public Cache()
            {
            }
        }

        private static readonly ConditionalWeakTable<Material, Cache> Caches =
            new ConditionalWeakTable<Material, Cache>();

        private static readonly ConditionalWeakTable<Material, Cache>.CreateValueCallback CreateCache =
            key => new Cache();

        [HarmonyPrefix]
        private static bool Prefix(Material __instance, string name, float value)
        {
            if (__instance == null || name == null) return true;

            Cache cache = Caches.GetValue(__instance, CreateCache);
            float last;
            if (cache.Values.TryGetValue(name, out last))
            {
                if (last == value || (float.IsNaN(last) && float.IsNaN(value)))
                    return false;
                cache.Values[name] = value;
                return true;
            }

            cache.Values[name] = value;
            return true;
        }
    }
}
