using UnityEngine;

namespace Drumset
{
    /// <summary>Pure math for metronome tempo and the sliding weight.</summary>
    public static class BpmMath
    {
        public const float MinBpm = 40f;
        public const float MaxBpm = 208f;
        public const float DefaultBpm = 100f;

        /// <summary>Clamps to the metronome range. NaN gives the default tempo.</summary>
        public static float Clamp(float bpm)
        {
            if (float.IsNaN(bpm)) return DefaultBpm;
            return Mathf.Clamp(bpm, MinBpm, MaxBpm);
        }

        public static float SecondsPerBeat(float bpm)
        {
            return 60f / Clamp(bpm);
        }

        /// <summary>Weight position 0 (bottom) is the fastest tempo, 1 (top) the slowest, like a real metronome.</summary>
        public static float BpmForWeight(float t)
        {
            if (float.IsNaN(t)) t = 0f;
            return Mathf.Lerp(MaxBpm, MinBpm, Mathf.Clamp01(t));
        }

        /// <summary>Inverse of BpmForWeight.</summary>
        public static float WeightForBpm(float bpm)
        {
            return Mathf.InverseLerp(MaxBpm, MinBpm, Clamp(bpm));
        }

        /// <summary>Where a point falls along the segment a to b, from 0 (at a) to 1 (at b), clamped.</summary>
        public static float ProjectOnSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float lengthSquared = ab.sqrMagnitude;
            if (lengthSquared < 1e-9f) return 0f;
            return Mathf.Clamp01(Vector3.Dot(p - a, ab) / lengthSquared);
        }
    }
}
