using UnityEngine;

namespace Drumset
{
    /// <summary>Frame-rate independent easing toward a target.</summary>
    public static class ExpSmoothing
    {
        /// <summary>
        /// Moves current toward target. A higher rate is faster. Never overshoots.
        /// Returns current for a zero, negative or NaN time step, or a non-positive rate.
        /// </summary>
        public static float Step(float current, float target, float ratePerSecond, float dt)
        {
            if (!(dt > 0f) || !(ratePerSecond > 0f)) return current;
            float k = 1f - Mathf.Exp(-ratePerSecond * dt);
            return current + (target - current) * k;
        }
    }
}
