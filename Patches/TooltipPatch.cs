using System;
using HarmonyLib;
using UnityEngine;

namespace Oxygen
{
    /// <summary>
    /// GlobalDark.HandleTooltip used to assign both TMP strings and query preferredWidth/Height
    /// every frame while a tooltip was visible. With the text unchanged this still forces TMP to
    /// lay out the text; here the text and background sizes are only refreshed when the tooltip
    /// text or the screen resolution changes. Positioning/scale animation stay per-frame, and the
    /// distortion effect still evaluates exactly like vanilla.
    /// </summary>
    [HarmonyPatch(typeof(GlobalDark), nameof(GlobalDark.HandleTooltip))]
    internal static class GlobalDarkTooltipPatch
    {
        private static GlobalDark instance;
        private static string lastName;
        private static string lastDescription;
        private static int lastWidth;
        private static int lastHeight;
        private static bool initialized;

        private static void Reset(GlobalDark newInstance)
        {
            instance = newInstance;
            lastName = null;
            lastDescription = null;
            lastWidth = -1;
            lastHeight = -1;
            initialized = false;
        }

        [HarmonyPrefix]
        private static bool Prefix(GlobalDark __instance)
        {
            if (__instance == null || __instance.tooltipRect == null) return true;

            if (!ReferenceEquals(instance, __instance))
                Reset(__instance);

            __instance.tooltipRect.anchoredPosition = Input.mousePosition;

            ValueTuple<string, string> uiTooltip =
                UIUtil.GetUITooltip(UIUtil.GetEventSystemRaycastResults(null));
            if (!string.IsNullOrEmpty(uiTooltip.Item1))
                __instance.tooltipText = uiTooltip;

            bool show = __instance.showTooltip;
            GameObject tooltipObject = __instance.tooltipRect.gameObject;
            if (tooltipObject.activeSelf != show)
                tooltipObject.SetActive(show);

            if (show)
            {
                __instance.tooltipRect.localScale = Vector3.Lerp(
                    __instance.tooltipRect.localScale,
                    Vector3.one * ((float)Screen.height / 1080f),
                    Time.unscaledDeltaTime * 24f);

                string name = __instance.tooltipText.Item1;
                string description = __instance.tooltipText.Item2;

                if (__instance.distortionAmount > 0f)
                {
                    name = __instance.DistortStr(name);
                    description = __instance.DistortStr(description);
                }

                int screenWidth = Screen.width;
                int screenHeight = Screen.height;
                bool changed = !initialized ||
                               !string.Equals(name, lastName, StringComparison.Ordinal) ||
                               !string.Equals(description, lastDescription, StringComparison.Ordinal) ||
                               screenWidth != lastWidth ||
                               screenHeight != lastHeight;

                if (changed)
                {
                    initialized = true;
                    lastName = name;
                    lastDescription = description;
                    lastWidth = screenWidth;
                    lastHeight = screenHeight;

                    __instance.tooltipNameObj.text = name;
                    __instance.tooltipDescObj.text = description;
                    __instance.hoverNameBackground.sizeDelta = new Vector2(
                        __instance.tooltipNameObj.preferredWidth,
                        __instance.hoverNameBackground.sizeDelta.y);
                    __instance.hoverDescriptionBackground.sizeDelta = new Vector2(
                        Mathf.Min(__instance.tooltipDescObj.preferredWidth,
                            __instance.tooltipDescObj.rectTransform.sizeDelta.x),
                        __instance.tooltipDescObj.preferredHeight);
                }

                Vector2 desired = new Vector2(
                    Mathf.Max(
                        __instance.hoverNameBackground.position.x +
                        __instance.hoverNameBackground.sizeDelta.x * __instance.uiScale,
                        __instance.hoverDescriptionBackground.position.x +
                        __instance.hoverDescriptionBackground.sizeDelta.x * __instance.uiScale),
                    Mathf.Min(
                        __instance.hoverDescriptionBackground.position.y,
                        __instance.hoverNameBackground.position.y -
                        __instance.hoverNameBackground.sizeDelta.y * __instance.uiScale));
                Vector2 clamped = new Vector2(
                    Mathf.Clamp(desired.x, 30f * __instance.uiScale,
                        (float)Screen.width - 30f * __instance.uiScale),
                    Mathf.Clamp(desired.y, 30f * __instance.uiScale,
                        (float)Screen.height - 30f * __instance.uiScale));

                if (desired != clamped)
                {
                    Vector2 delta = clamped - desired;
                    Vector3 position = __instance.tooltipRect.position;
                    position.x += delta.x;
                    position.y += delta.y;
                    __instance.tooltipRect.position = position;
                }
            }
            else
            {
                __instance.tooltipRect.localScale = new Vector3(0.1f, 0.1f, 1f);
            }

            return false;
        }
    }
}
