using HarmonyLib;
using UnityEngine;

namespace Oxygen
{
    /// <summary>
    /// HandleCursorIcon called Cursor.SetCursor every frame. The cursor only changes when the hovered
    /// target changes, when the window regains focus, or when the resolution changes; cache the last
    /// applied texture in those cases.
    /// </summary>
    [HarmonyPatch(typeof(PlayerCamera), "HandleCursorIcon")]
    internal static class PlayerCameraCursorPatch
    {
        private static PlayerCamera camera;
        private static int lastCursor = -1;
        private static Texture2D lastTexture;
        private static bool lastFocused;
        private static int lastWidth;
        private static int lastHeight;

        [HarmonyPrefix]
        private static bool Prefix(PlayerCamera __instance, ref int ___cursor)
        {
            if (__instance == null) return true;

            int cursor = ___cursor;
            if (Input.GetKey(KeyBinds.GetBind("iteminteract")) || Input.GetKey(KeyBinds.GetBind("attack")))
                cursor += 6;
            ___cursor = cursor;

            Texture2D texture = null;
            Texture2D[] cursors = __instance.cursors;
            if (cursors != null && cursor >= 0 && cursor < cursors.Length)
                texture = cursors[cursor];

            bool focused = Application.isFocused;
            int width = Screen.width;
            int height = Screen.height;
            bool force = !ReferenceEquals(camera, __instance) ||
                         cursor != lastCursor ||
                         !ReferenceEquals(texture, lastTexture) ||
                         focused != lastFocused ||
                         width != lastWidth ||
                         height != lastHeight;

            if (force)
            {
                camera = __instance;
                lastCursor = cursor;
                lastTexture = texture;
                lastFocused = focused;
                lastWidth = width;
                lastHeight = height;
                Cursor.SetCursor(texture, Vector2.zero, CursorMode.Auto);
            }

            return false;
        }
    }
}
