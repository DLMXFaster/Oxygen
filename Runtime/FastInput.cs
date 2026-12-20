using UnityEngine;

namespace Oxygen
{
    /// <summary>
    /// Caches the "expand description" input once per frame. Without this every inventory button
    /// would do a KeyBinds dictionary lookup + Input query every frame.
    /// </summary>
    internal static class FastInput
    {
        private static int lastFrame = -1;
        private static bool expandDescription;

        public static bool ExpandDescription
        {
            get
            {
                int frame = Time.frameCount;
                if (frame != lastFrame)
                {
                    lastFrame = frame;
                    expandDescription = Input.GetKey(KeyBinds.GetBind("expanddesc")) ||
                                        PlayerCamera.alwaysExpandDescriptions;
                }
                return expandDescription;
            }
        }
    }
}
