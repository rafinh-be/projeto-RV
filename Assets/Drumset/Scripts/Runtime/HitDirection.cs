using UnityEngine;

namespace Drumset
{
    /// <summary>Pure check of which way a tip is moving when it enters a pad.</summary>
    public static class HitDirection
    {
        /// <summary>
        /// True when the movement from one position to the next points downward: within
        /// maxAngleDegrees of straight down. A zero-length or NaN movement is never downward.
        /// </summary>
        public static bool IsDownward(Vector3 from, Vector3 to, float maxAngleDegrees = 60f)
        {
            Vector3 delta = to - from;
            if (float.IsNaN(delta.x) || float.IsNaN(delta.y) || float.IsNaN(delta.z)) return false;
            if (float.IsNaN(maxAngleDegrees)) return false;
            if (delta.magnitude < 1e-6f) return false;

            return Vector3.Angle(delta, Vector3.down) <= maxAngleDegrees;
        }
    }
}
