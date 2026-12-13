using System.Collections.Generic;
using UnityEngine;

namespace Drumset
{
    /// <summary>Something a hand keeps hold of while grip is pressed (a cymbal, the metronome weight).</summary>
    public interface IHandHold
    {
        /// <summary>Called every physics step while held, with the hand position.</summary>
        void Drag(Vector3 handPosition);

        /// <summary>Called once when grip is released.</summary>
        void Release();
    }

    /// <summary>Something a hand can grab with the grip button instead of a stick.</summary>
    public interface IGripInteractable
    {
        /// <summary>Returns true and a hold if the hand at this position can grab this thing.</summary>
        bool TryBegin(HandSide hand, Vector3 handPosition, out IHandHold hold);
    }

    /// <summary>
    /// Registry of grip interactables. Registration order is priority. The grabber asks it before
    /// trying to pick up a stick, so a hand on a cymbal chokes it instead of pulling a stick in.
    /// </summary>
    public static class GripInteractables
    {
        private static readonly List<IGripInteractable> Registered = new List<IGripInteractable>();

        public static void Register(IGripInteractable interactable)
        {
            if (interactable != null && !Registered.Contains(interactable)) Registered.Add(interactable);
        }

        public static void Unregister(IGripInteractable interactable)
        {
            Registered.Remove(interactable);
        }

        /// <summary>Removes every registration. Used by tests.</summary>
        public static void Clear()
        {
            Registered.Clear();
        }

        /// <summary>
        /// Asks each registered item in order, skipping any already in busy (held by the other hand).
        /// The first that accepts wins.
        /// </summary>
        public static bool TryBegin(
            HandSide hand,
            Vector3 handPosition,
            HashSet<IGripInteractable> busy,
            out IHandHold hold,
            out IGripInteractable owner)
        {
            for (int i = 0; i < Registered.Count; i++)
            {
                IGripInteractable item = Registered[i];
                if (busy != null && busy.Contains(item)) continue;

                if (item.TryBegin(hand, handPosition, out IHandHold candidate) && candidate != null)
                {
                    hold = candidate;
                    owner = item;
                    return true;
                }
            }

            hold = null;
            owner = null;
            return false;
        }
    }
}
