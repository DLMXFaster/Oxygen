using UnityEngine;

namespace Oxygen
{
    /// <summary>
    /// Replacement update loop for InvButton. The vanilla Update rebuilt the full tooltip text and
    /// sprites every frame for every inventory slot; this keeps the hover animation per-frame but
    /// only calls UpdateGraphic when something visible changed or the throttle interval elapsed.
    /// </summary>
    public sealed class InvButtonOptimizer : MonoBehaviour
    {
        internal InvButton button;

        private bool initialized;
        private bool warned;
        private Item lastItem;
        private Item lastDragItem;
        private bool lastItemNull;
        private bool lastDragPresent;
        private bool lastHovered;
        private bool lastMiniHovered;
        private bool lastWoundView;
        private bool lastExpand;
        private float nextUpdate;

        private void Update()
        {
            if (button == null)
            {
                Destroy(this);
                return;
            }

            PlayerCamera cam = PlayerCamera.main;
            if (cam == null)
            {
                button.hovered = false;
                button.miniHovered = false;
                return;
            }

            bool hovered = button.hovered;
            button.transform.localScale = Vector3.Lerp(
                button.transform.localScale,
                hovered ? Vector3.one * 0.85f : Vector3.one,
                Time.deltaTime * 7.5f);

            Item item = button.GetItem();
            bool miniHovered = button.miniHovered;
            bool expand = FastInput.ExpandDescription;
            Item dragItem = cam.dragItem;
            bool itemNull = item == null;
            bool dragPresent = dragItem != null;
            bool woundView = button.woundView;

            bool changed = !initialized ||
                           !ReferenceEquals(item, lastItem) ||
                           itemNull != lastItemNull ||
                           !ReferenceEquals(dragItem, lastDragItem) ||
                           dragPresent != lastDragPresent ||
                           hovered != lastHovered ||
                           miniHovered != lastMiniHovered ||
                           woundView != lastWoundView ||
                           expand != lastExpand;

            float now = Time.unscaledTime;
            if (changed || now >= nextUpdate)
            {
                try
                {
                    button.UpdateGraphic();
                }
                catch (System.Exception e)
                {
                    if (!warned)
                    {
                        warned = true;
                        Plugin.Log.LogWarning("[Oxygen] InvButton fast update failed once: " + e.Message);
                    }
                }

                float interval = OxygenConfig.InvButtonThrottle != null
                    ? OxygenConfig.InvButtonThrottle.Value
                    : 0.1f;
                if (interval < 0.01f) interval = 0.01f;

                // While the slot is not under the pointer / being dragged, only the slow-changing
                // visuals (condition fill, weight, ...) need refreshing; the tooltip text is only
                // read when the pointer actually hits the slot.
                bool interactive = hovered || miniHovered || dragPresent || expand;
                if (!interactive && interval < 0.5f) interval = 0.5f;
                nextUpdate = now + interval;

                initialized = true;
                lastItem = item;
                lastItemNull = itemNull;
                lastDragItem = dragItem;
                lastDragPresent = dragPresent;
                lastHovered = hovered;
                lastMiniHovered = miniHovered;
                lastWoundView = woundView;
                lastExpand = expand;
            }

            // Same contract as the vanilla update: the hover flags are consumed every frame.
            button.hovered = false;
            button.miniHovered = false;
        }
    }
}
