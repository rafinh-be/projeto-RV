using UnityEngine;

namespace Drumset
{
    /// <summary>Pure math for how grip pressure maps to stick stiffness.</summary>
    public static class GripMath
    {
        /// <summary>0 at or below the engage threshold, 1 at full squeeze.</summary>
        public static float Amount(float grip, float engage)
        {
            if (float.IsNaN(grip)) return 0f;
            if (engage >= 1f) return grip >= 1f ? 1f : 0f;
            return Mathf.Clamp01(Mathf.InverseLerp(engage, 1f, grip));
        }

        /// <summary>Lerps from loose (at the engage threshold) to full (at full squeeze).</summary>
        public static float Scale(float grip, float engage, float loose, float full)
        {
            return Mathf.Lerp(loose, full, Amount(grip, engage));
        }

        /// <summary>True once the squeeze is firm enough that a held stick should lock to the wrist.</summary>
        public static bool IsLocked(float grip, float engage, float lockAmount = 0.95f)
        {
            return Amount(grip, engage) >= lockAmount;
        }

        /// <summary>Moves a fake grip value up or down (direction is +1, -1 or 0), clamped to 0..1.</summary>
        public static float Step(float current, int direction, float dt, float ratePerSecond)
        {
            return Mathf.Clamp01(current + direction * dt * ratePerSecond);
        }
    }
}
