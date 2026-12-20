using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Oxygen
{
    /// <summary>
    /// Per-frame cache for UI raycast results. GlobalDark.HandleTooltip, PlayerCamera.Update and
    /// HandleAttacks all raycast the UI at the mouse position in the same frame; this reuses both
    /// the results and the PointerEventData. Distinct positions (e.g. the minigame hand) get
    /// separate slots so a nested call cannot invalidate an already-returned list.
    /// </summary>
    internal static class UiRaycastCache
    {
        private sealed class Entry
        {
            public int Frame = -1;
            public Vector2 Position;
            public readonly List<RaycastResult> Results = new List<RaycastResult>(32);
        }

        private const int SlotCount = 8;
        private static readonly Entry[] Entries = CreateEntries();
        private static PointerEventData pointerData;
        private static EventSystem pointerEventSystem;
        private static int nextSlot;

        private static Entry[] CreateEntries()
        {
            var entries = new Entry[SlotCount];
            for (int i = 0; i < entries.Length; i++)
                entries[i] = new Entry();
            return entries;
        }

        internal static bool TryGet(Vector2? requestedPosition, out List<RaycastResult> result)
        {
            result = null;

            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null) return false;

            int frame = Time.frameCount;
            Vector2 position = requestedPosition.HasValue ? requestedPosition.Value : (Vector2)Input.mousePosition;

            for (int i = 0; i < Entries.Length; i++)
            {
                Entry entry = Entries[i];
                if (entry.Frame == frame && entry.Position == position)
                {
                    result = entry.Results;
                    return true;
                }
            }

            Entry slot = Entries[nextSlot];
            nextSlot++;
            if (nextSlot >= Entries.Length) nextSlot = 0;

            if (pointerData == null || !ReferenceEquals(pointerEventSystem, eventSystem))
            {
                pointerEventSystem = eventSystem;
                pointerData = new PointerEventData(eventSystem);
            }

            slot.Frame = -1;
            slot.Position = position;
            slot.Results.Clear();
            pointerData.position = position;

            try
            {
                eventSystem.RaycastAll(pointerData, slot.Results);
            }
            catch
            {
                slot.Frame = -1;
                slot.Results.Clear();
                return false;
            }

            slot.Frame = frame;
            result = slot.Results;
            return true;
        }
    }
}
