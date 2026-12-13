using UnityEngine;

namespace Drumset
{
    /// <summary>Pure math that turns tip motion into a hit strength.</summary>
    public static class HitMath
    {
        /// <summary>Strength given to a hit exactly at the minimum speed.</summary>
        public const float MinStrength = 0.1f;

        /// <summary>Speed in units per second. Returns 0 for a bad time step or a non-finite result.</summary>
        public static float Speed(Vector3 from, Vector3 to, float dt)
        {
            if (!(dt > 0f)) return 0f;
            float speed = (to - from).magnitude / dt;
            if (float.IsNaN(speed) || float.IsInfinity(speed)) return 0f;
            return speed;
        }

        /// <summary>
        /// Maps speed to 0 (no hit, below minSpeed or NaN) or MinStrength..1 between minSpeed and maxSpeed.
        /// </summary>
        public static float Strength(float speed, float minSpeed, float maxSpeed)
        {
            if (float.IsNaN(speed) || speed < minSpeed) return 0f;
            float t = maxSpeed > minSpeed ? Mathf.InverseLerp(minSpeed, maxSpeed, speed) : 1f;
            return Mathf.Lerp(MinStrength, 1f, t);
        }
    }
}
