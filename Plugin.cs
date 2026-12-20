using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace Oxygen
{
    /// <summary>
    /// Oxygen — performance/optimization mod for Casualties: Unknown.
    /// Most optimization patches are selected at startup from the config file; the FPS overlay and
    /// frame-rate/physics tuning stay active for the whole session.
    /// </summary>
    [BepInPlugin(Guid, "Oxygen", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "oxygen.performance";
        public const string Version = "1.0.0";

        internal static Plugin Instance;
        internal static ManualLogSource Log;

        private Harmony harmony;

        private void Awake()
        {
            Instance = this;
            Log = Logger;

            OxygenConfig.Bind(Config);
            Log.LogInfo("[Oxygen] Oxygen " + Version + " loading...");

            try
            {
                ApplyPatches();
            }
            catch (Exception e)
            {
                Log.LogError("[Oxygen] Failed to apply patches: " + e);
            }

            CreateRuntimeObjects();

            Log.LogInfo(string.Format(
                "[Oxygen] Ready. HUD {0}, FPS toggle {1}. Live tuning and the separate Oxygen settings tab are available in the game Settings menu.",
                OxygenConfig.ShowFps.Value ? "on" : "off", OxygenConfig.ToggleKey.Value));
        }

        private void ApplyPatches()
        {
            harmony = new Harmony(Guid);
            var types = new List<Type>();

            if (OxygenConfig.CacheResources.Value) types.Add(typeof(ResourcesLoadPatch));
            if (OxygenConfig.CacheRunSettings.Value)
            {
                types.Add(typeof(RunSettingFloatPatch));
                types.Add(typeof(RunSettingBoolPatch));
                types.Add(typeof(RunSettingIntPatch));
            }
            if (OxygenConfig.CacheUnits.Value)
            {
                types.Add(typeof(UnitsConvertDistancePatch));
                types.Add(typeof(UnitsDistanceUnitPatch));
                types.Add(typeof(UnitsConvertTemperaturePatch));
                types.Add(typeof(UnitsTemperatureUnitPatch));
                types.Add(typeof(UnitsConvertWeightPatch));
                types.Add(typeof(UnitsWeightUnitPatch));
            }
            if (OxygenConfig.CacheUiRaycasts.Value) types.Add(typeof(UiRaycastPatch));
            if (OxygenConfig.OptimizeLinecast.Value) types.Add(typeof(WorldGenerationLinecastPatch));
            if (OxygenConfig.OptimizeVisionMask.Value) types.Add(typeof(VisionMaskUpdatePatch));
            if (OxygenConfig.OptimizeLineOfSight.Value) types.Add(typeof(PlayerCameraLineOfSightPatch));
            if (OxygenConfig.FastMoodles.Value) types.Add(typeof(MoodleUpdatePatch));
            if (OxygenConfig.InvButtonThrottle.Value > 0f) types.Add(typeof(InvButtonUpdatePatch));
            if (OxygenConfig.FastHeldItemHud.Value) types.Add(typeof(PlayerCameraHeldIconPatch));
            if (OxygenConfig.FastTimescaleHud.Value) types.Add(typeof(PlayerCameraTimescalePatch));
            if (OxygenConfig.PoolAudio.Value) types.Add(typeof(SoundPlayClipPatch));
            if (OxygenConfig.PoolAudio.Value || OxygenConfig.CacheSoundClips.Value)
                types.Add(typeof(SoundPlayStringPatch));
            if (OxygenConfig.DeduplicateMaterialFloats.Value)
                types.Add(typeof(MaterialSetFloatPatch));
            if (OxygenConfig.FastTooltip.Value)
                types.Add(typeof(GlobalDarkTooltipPatch));
            if (OxygenConfig.FastDepthHud.Value)
                types.Add(typeof(PlayerCameraDepthHudPatch));
            if (OxygenConfig.FastCursor.Value)
                types.Add(typeof(PlayerCameraCursorPatch));

            int ok = 0;
            int failed = 0;
            foreach (Type type in types)
            {
                try
                {
                    harmony.CreateClassProcessor(type).Patch();
                    ok++;
                }
                catch (Exception e)
                {
                    failed++;
                    Log.LogWarning("[Oxygen] Patch " + type.Name + " failed: " + e.Message);
                }
            }

            try
            {
                OxygenSettingsTab.Apply(harmony);
                ok++;
            }
            catch (Exception e)
            {
                failed++;
                Log.LogWarning("[Oxygen] Patch OxygenSettingsTab failed: " + e.Message);
            }

            Log.LogInfo(string.Format("[Oxygen] Harmony setup done: {0} patch groups applied, {1} failed.", ok, failed));
        }

        private void CreateRuntimeObjects()
        {
            // Attach to BepInEx's persistent plugin object instead of creating another root object.
            // This guarantees the Update/OnGUI/lifecycle messages keep running across scene loads.
            if (GetComponent<OxygenTuner>() == null)
                gameObject.AddComponent<OxygenTuner>();
            if (GetComponent<OxygenHud>() == null)
                gameObject.AddComponent<OxygenHud>();

            Log.LogInfo(string.Format(
                "[Oxygen] Runtime components attached to '{0}' (activeInHierarchy={1}, scene='{2}').",
                gameObject.name, gameObject.activeInHierarchy, gameObject.scene.name));
        }
    }
}
