using UnityEngine;

namespace Drumset
{
    /// <summary>The transform that stretches Unity's cylinder primitive between two points.</summary>
    public struct PoleTransform
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public Vector3 Scale;
    }

    public static class PoleMath
    {
        /// <summary>
        /// Position, rotation and scale that make Unity's cylinder primitive (height 2, diameter 1) span from
        /// one point to another with the given radius. A zero-length span gives identity rotation and a
        /// zero height.
        /// </summary>
        public static PoleTransform Between(Vector3 from, Vector3 to, float radius)
        {
            Vector3 delta = to - from;
            float length = delta.magnitude;

            var result = new PoleTransform { Position = (from + to) * 0.5f };
            if (!(length > 1e-6f))
            {
                result.Rotation = Quaternion.identity;
                result.Scale = new Vector3(2f * radius, 0f, 2f * radius);
                return result;
            }

            result.Rotation = Quaternion.FromToRotation(Vector3.up, delta / length);
            result.Scale = new Vector3(2f * radius, length * 0.5f, 2f * radius);
            return result;
        }
    }
}
