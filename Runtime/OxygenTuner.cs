using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Oxygen
{
    /// <summary>
    /// Applies frame pacing, physics, and (optional) rendering settings. A few values are
    /// reasserted in LateUpdate because the game writes fixedDeltaTime every frame and may rewrite
    /// vsync/framerate settings from its own options menu.
    /// </summary>
    public sealed class OxygenTuner : MonoBehaviour
    {
        private UniversalRenderPipelineAsset lastPipeline;
        private int lastQualityLevel = int.MinValue;
        private bool errorLogged;

        private void LateUpdate()
        {
            try
            {
                ApplyExecutionSettings();
                ApplyPhysicsSettings();
                ApplyGraphicsSettings();
            }
            catch (Exception e)
            {
                if (!errorLogged)
                {
                    errorLogged = true;
                    if (Plugin.Log != null)
                        Plugin.Log.LogWarning("[Oxygen] Performance tuner failed (further errors suppressed): " + e);
                }
            }
        }

        private static void ApplyExecutionSettings()
        {
            int vsync = OxygenConfig.VSyncOverride != null ? OxygenConfig.VSyncOverride.Value : -1;
            if (vsync >= 0 && vsync <= 4 && QualitySettings.vSyncCount != vsync)
                QualitySettings.vSyncCount = vsync;

            int cap = OxygenConfig.TargetFrameRate != null ? OxygenConfig.TargetFrameRate.Value : -1;
            if (cap >= 0)
            {
                int target = cap == 0 ? -1 : cap;
                if (Application.targetFrameRate != target)
                    Application.targetFrameRate = target;
            }

            float maxDelta = OxygenConfig.MaxDeltaTime != null ? OxygenConfig.MaxDeltaTime.Value : 0f;
            if (maxDelta > 0f)
            {
                if (maxDelta < 0.01f) maxDelta = 0.01f;
                if (maxDelta > 0.5f) maxDelta = 0.5f;
                if (Mathf.Abs(Time.maximumDeltaTime - maxDelta) > 0.0001f)
                    Time.maximumDeltaTime = maxDelta;
            }
        }

        private static void ApplyPhysicsSettings()
        {
            float fixedStep = OxygenConfig.PhysicsFixedTimestep != null
                ? OxygenConfig.PhysicsFixedTimestep.Value
                : 0f;

            if (fixedStep > 0f)
            {
                if (fixedStep < 0.005f) fixedStep = 0.005f;
                if (fixedStep > 0.1f) fixedStep = 0.1f;

                // The game uses 0.05 for its extreme slow-motion mode. Do not override that.
                if (Time.fixedDeltaTime <= 0.03f && Mathf.Abs(Time.fixedDeltaTime - fixedStep) > 0.0001f)
                    Time.fixedDeltaTime = fixedStep;
            }

            int velocity = OxygenConfig.PhysicsVelocityIterations != null
                ? OxygenConfig.PhysicsVelocityIterations.Value
                : 0;
            if (velocity > 0 && Physics2D.velocityIterations != velocity)
                Physics2D.velocityIterations = velocity;

            int position = OxygenConfig.PhysicsPositionIterations != null
                ? OxygenConfig.PhysicsPositionIterations.Value
                : 0;
            if (position > 0 && Physics2D.positionIterations != position)
                Physics2D.positionIterations = position;
        }

        private void ApplyGraphicsSettings()
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            int qualityLevel = QualitySettings.GetQualityLevel();
            if (urp == lastPipeline && qualityLevel == lastQualityLevel) return;

            lastPipeline = urp;
            lastQualityLevel = qualityLevel;

            if (OxygenConfig.ApplySafeQualityTweaks == null || OxygenConfig.ApplySafeQualityTweaks.Value)
            {
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                QualitySettings.realtimeReflectionProbes = false;
                QualitySettings.softParticles = false;
                QualitySettings.softVegetation = false;
            }

            if (OxygenConfig.DisableMsaa != null && OxygenConfig.DisableMsaa.Value)
            {
                if (QualitySettings.antiAliasing != 0)
                    QualitySettings.antiAliasing = 0;
                if (urp != null && urp.msaaSampleCount != 1)
                    urp.msaaSampleCount = 1;
            }

            if (OxygenConfig.DisableShadows != null && OxygenConfig.DisableShadows.Value)
            {
                if (QualitySettings.shadows != UnityEngine.ShadowQuality.Disable)
                    QualitySettings.shadows = UnityEngine.ShadowQuality.Disable;
                if (urp != null && urp.shadowDistance != 0f)
                    urp.shadowDistance = 0f;
            }

            float scale = OxygenConfig.UrpRenderScale != null ? OxygenConfig.UrpRenderScale.Value : 1f;
            if (urp != null && scale > 0f)
            {
                if (scale < 0.25f) scale = 0.25f;
                if (scale > 2f) scale = 2f;
                if (Mathf.Abs(urp.renderScale - scale) > 0.0001f)
                    urp.renderScale = scale;
            }

            if (Plugin.Log != null)
            {
                Plugin.Log.LogInfo(string.Format(
                    "[Oxygen] Graphics tuned: pipeline={0}, quality={1}, renderScale={2:0.##}, msaa={3}.",
                    urp != null ? urp.name : "<none>", qualityLevel,
                    urp != null ? urp.renderScale : 0f, QualitySettings.antiAliasing));
            }
        }
    }
}
