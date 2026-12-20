using System;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Oxygen
{
    /// <summary>
    /// Same depth HUD as vanilla, but the TMP references and the parent rect are cached, and the
    /// formatted depth strings are only rebuilt at 10Hz. The depth marker / chip positions and the
    /// chip blink still update every frame.
    /// </summary>
    [HarmonyPatch(typeof(PlayerCamera), "HandleDepthLine")]
    internal static class PlayerCameraDepthHudPatch
    {
        private static PlayerCamera camera;
        private static TextMeshProUGUI depthText;
        private static TextMeshProUGUI radText;
        private static RectTransform depthParent;
        private static string lastDepthString;
        private static string lastRadString;
        private static float nextTextRefresh;

        private static void Reset(PlayerCamera cam)
        {
            camera = cam;
            depthText = cam.depthLine != null ? cam.depthLine.GetComponentInChildren<TextMeshProUGUI>() : null;
            radText = cam.radDepthLine != null ? cam.radDepthLine.GetComponentInChildren<TextMeshProUGUI>() : null;
            depthParent = cam.depthLine != null && cam.depthLine.parent != null
                ? cam.depthLine.parent.GetComponent<RectTransform>()
                : null;
            lastDepthString = null;
            lastRadString = null;
            nextTextRefresh = 0f;
        }

        [HarmonyPrefix]
        private static bool Prefix(PlayerCamera __instance)
        {
            if (__instance == null || __instance.depthLine == null) return true;

            if (!ReferenceEquals(camera, __instance))
                Reset(__instance);

            WorldGeneration world = WorldGeneration.world;
            if (world == null) return true;

            RectTransform depthLine = __instance.depthLine;
            float parentHeight = depthParent != null ? depthParent.rect.size.y : 0f;

            if (world.biomeDepth != 9)
            {
                depthLine.anchoredPosition = new Vector2(0f,
                    -(world.PlayerLayerDepthUnits() / world.height) * parentHeight);
            }
            else
            {
                float noise = Mathf.PerlinNoise(Time.time * 0.4f, Time.time * 0.5f);
                depthLine.anchoredPosition = new Vector2(0f, -noise * parentHeight);
            }

            bool radActive = RadiationLine.line != null && RadiationLine.line.active;
            if (radActive)
            {
                RectTransform radLine = __instance.radDepthLine;
                if (radLine != null)
                {
                    if (!radLine.gameObject.activeSelf) radLine.gameObject.SetActive(true);
                    radLine.anchoredPosition = new Vector2(0f,
                        -(world.RadlineLayerDepthUnits() / world.height) * parentHeight);
                }
            }
            else if (__instance.radDepthLine != null && __instance.radDepthLine.gameObject.activeSelf)
            {
                __instance.radDepthLine.gameObject.SetActive(false);
            }

            // The formatted strings change slowly; refresh at 10Hz and only touch TMP when the
            // actual text changed.
            if (Time.unscaledTime >= nextTextRefresh)
            {
                nextTextRefresh = Time.unscaledTime + 0.1f;

                string depthString = world.biomeDepth != 9 ? world.TotalDepthString() : "???";
                if (!string.Equals(depthString, lastDepthString, StringComparison.Ordinal))
                {
                    lastDepthString = depthString;
                    if (depthText != null) depthText.text = depthString;
                }

                if (radActive)
                {
                    string radString = world.RadlineTotalDepthString();
                    if (!string.Equals(radString, lastRadString, StringComparison.Ordinal))
                    {
                        lastRadString = radString;
                        if (radText != null) radText.text = radString;
                    }
                }
                else
                {
                    lastRadString = null;
                }
            }

            Image chipImage = __instance.chipIndicatorImage;
            if (chipImage != null)
            {
                chipImage.enabled = __instance.chipHeight != null && __instance.techScannerHeld;
                chipImage.color = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.PingPong(Time.unscaledTime, 0.8f) + 0.2f));
                if (__instance.chipHeight != null)
                {
                    Vector2 chip = __instance.chipHeight.Value;
                    chipImage.rectTransform.anchoredPosition = new Vector2(0f,
                        (chip.y + world.halfHeight) / world.height * parentHeight);
                    chipImage.sprite = chip.x > 0f ? __instance.chipRight : __instance.chipLeft;
                }
            }

            return false;
        }
    }
}
