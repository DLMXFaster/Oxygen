using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Oxygen
{
    /// <summary>
    /// The vanilla held-item HUD calls GetItem several times, GetComponent&lt;SpriteRenderer&gt; and
    /// assigns both TMP texts every frame. This version keeps the same output but only touches the
    /// UI when the text, item, sprite or enabled state actually changes.
    /// </summary>
    [HarmonyPatch(typeof(PlayerCamera), "HandleCurrentlyHeldIcon")]
    internal static class PlayerCameraHeldIconPatch
    {
        private sealed class State
        {
            public PlayerCamera Camera;
            public Item HandItem;
            public SpriteRenderer HandRenderer;
            public Sprite HandSprite;
            public string HandText;
            public string SecondaryText;

            public void Reset(PlayerCamera camera)
            {
                Camera = camera;
                HandItem = null;
                HandRenderer = null;
                HandSprite = null;
                HandText = null;
                SecondaryText = null;
            }
        }

        private static readonly State Cached = new State();

        [HarmonyPrefix]
        private static bool Prefix(PlayerCamera __instance)
        {
            if (__instance == null || __instance.body == null) return true;

            State state = Cached;
            if (!ReferenceEquals(state.Camera, __instance))
                state.Reset(__instance);

            Body body = __instance.body;
            int handSlot = body.handSlot;
            Item handItem = body.GetItem(handSlot);

            string handText;
            if (handItem != null)
            {
                handText = handItem.Stats.rec.recognizable
                    ? handItem.fullName
                    : Locale.GetOther("unknownobject");
            }
            else
            {
                handText = Locale.GetOther("unarmed");
            }

            if (!string.Equals(state.HandText, handText, StringComparison.Ordinal))
            {
                __instance.holdingText.text = handText;
                state.HandText = handText;
            }

            if (handItem != null)
            {
                if (!ReferenceEquals(state.HandItem, handItem))
                {
                    state.HandItem = handItem;
                    state.HandRenderer = handItem.GetComponent<SpriteRenderer>();
                    state.HandSprite = null;
                }

                Sprite sprite = state.HandRenderer != null ? state.HandRenderer.sprite : null;
                if (!__instance.holdingImage.enabled)
                    __instance.holdingImage.enabled = true;

                if (!ReferenceEquals(sprite, state.HandSprite))
                {
                    if (sprite != null)
                    {
                        __instance.holdingImage.sprite = sprite;
                        __instance.holdingImage.rectTransform.sizeDelta =
                            PlayerCamera.ImageSizeDelta(sprite.texture, 3f, 77f);
                    }
                    state.HandSprite = sprite;
                }
            }
            else
            {
                if (__instance.holdingImage.enabled)
                    __instance.holdingImage.enabled = false;
                state.HandItem = null;
                state.HandRenderer = null;
                state.HandSprite = null;
            }

            int safeSlot = 1 - ((handSlot > 1) ? 1 : handSlot);
            Item secondaryItem = body.GetItem(safeSlot);
            string secondaryText;
            if (secondaryItem != null)
            {
                // The vanilla code reads the opposite hand here; use the safe slot for the text as
                // well so an unexpected handSlot value cannot throw a NullReferenceException.
                Item other = body.GetItem(safeSlot);
                secondaryText = other != null
                    ? (other.Stats.rec.recognizable ? other.fullName : Locale.GetOther("unknownobject"))
                    : Locale.GetOther("unknownobject");
            }
            else
            {
                secondaryText = Locale.GetOther("unarmed");
            }

            if (!string.Equals(state.SecondaryText, secondaryText, StringComparison.Ordinal))
            {
                __instance.holdingSecondaryText.text = secondaryText;
                state.SecondaryText = secondaryText;
            }

            return false;
        }
    }

    /// <summary>
    /// Only refresh the timescale text/icon colors when the value changes. The vanilla method
    /// allocated a string and wrote 8 Image colors every frame.
    /// </summary>
    [HarmonyPatch(typeof(PlayerCamera), "HandleTimescaleIcons")]
    internal static class PlayerCameraTimescalePatch
    {
        private static PlayerCamera camera;
        private static int lastRounded = int.MinValue;
        private static PlayerCamera.SpeedType lastSpeed = (PlayerCamera.SpeedType)(-1);

        [HarmonyPrefix]
        private static bool Prefix(PlayerCamera __instance)
        {
            if (__instance == null) return true;

            if (!ReferenceEquals(camera, __instance))
            {
                camera = __instance;
                lastRounded = int.MinValue;
                lastSpeed = (PlayerCamera.SpeedType)(-1);
            }

            int rounded = Mathf.RoundToInt(Time.timeScale);
            if (rounded != lastRounded)
            {
                lastRounded = rounded;
                if (__instance.timescaleText != null)
                    __instance.timescaleText.text = "x" + rounded;
            }

            if (lastSpeed != __instance.curTimeScale)
            {
                lastSpeed = __instance.curTimeScale;
                Image[] images = __instance.speedImages;
                if (images != null)
                {
                    int active = (int)__instance.curTimeScale;
                    for (int i = 0; i < images.Length; i++)
                    {
                        if (images[i] == null) continue;
                        images[i].color = i != active
                            ? new Color(0.25f, 0.25f, 0.25f)
                            : new Color(1f, 1f, 1f, 1f);
                    }
                }
            }

            return false;
        }
    }
}
