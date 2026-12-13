using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// Grip, trigger and pedal values coming from a connected phone, per hand. The getters return null
    /// when no phone is driving that hand, so callers fall back to their normal input. Main thread only.
    /// </summary>
    public static class PhoneHandInput
    {
        private struct Slot
        {
            public bool Active;
            public float Grip;
            public float Trigger;
            public bool Pedal;
        }

        private static Slot _left;
        private static Slot _right;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad()
        {
            Clear();
        }

        public static void Set(HandSide hand, float grip, float trigger, bool pedal)
        {
            if (hand == HandSide.None) return;

            var slot = new Slot
            {
                Active = true,
                Grip = Clamp01(grip),
                Trigger = Clamp01(trigger),
                Pedal = pedal
            };
            if (hand == HandSide.Left) _left = slot;
            else _right = slot;
        }

        public static void Clear(HandSide hand)
        {
            if (hand == HandSide.Left) _left = default;
            else if (hand == HandSide.Right) _right = default;
        }

        public static void Clear()
        {
            _left = default;
            _right = default;
        }

        public static float? Grip(HandSide hand)
        {
            return TryGet(hand, out Slot slot) ? slot.Grip : (float?)null;
        }

        public static float? Trigger(HandSide hand)
        {
            return TryGet(hand, out Slot slot) ? slot.Trigger : (float?)null;
        }

        public static bool? Pedal(HandSide hand)
        {
            return TryGet(hand, out Slot slot) ? slot.Pedal : (bool?)null;
        }

        private static bool TryGet(HandSide hand, out Slot slot)
        {
            slot = hand == HandSide.Left ? _left : hand == HandSide.Right ? _right : default;
            return slot.Active;
        }

        private static float Clamp01(float value)
        {
            if (float.IsNaN(value)) return 0f;
            return Mathf.Clamp01(value);
        }
    }
}
