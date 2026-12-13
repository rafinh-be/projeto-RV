using UnityEngine;

namespace Drumset
{
    /// <summary>Detects a stick that has fallen out of the world or gone invalid.</summary>
    public static class StickBounds
    {
        public static bool IsLost(Vector3 position, Vector3 home, float maxDistance)
        {
            if (!IsFinite(position.x) || !IsFinite(position.y) || !IsFinite(position.z)) return true;
            return (position - home).magnitude > maxDistance;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
