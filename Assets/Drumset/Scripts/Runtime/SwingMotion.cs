using UnityEngine;

namespace Drumset
{
    /// <summary>Pure shaping functions for the demo's stick swings.</summary>
    public static class SwingMotion
    {
        /// <summary>Smoothstep from 0 to 1, clamped. NaN gives 0.</summary>
        public static float Ease(float u)
        {
            if (float.IsNaN(u)) return 0f;
            u = Mathf.Clamp01(u);
            return u * u * (3f - 2f * u);
        }

        /// <summary>
        /// The wrist's cock at fraction u of the way between two strikes, 0 to 1: it snaps up fast right
        /// after a strike (the rebound), peaks, then drops with increasing speed so the stick is fastest at
        /// the next strike. It is exactly 0 at both strikes.
        /// </summary>
        public static float Wrist(float u, float peak = 0.35f)
        {
            if (float.IsNaN(u)) return 0f;

            u = Mathf.Clamp01(u);
            peak = Mathf.Clamp(peak, 0.01f, 0.99f);
            if (u < peak) return Mathf.Sin(Mathf.PI * 0.5f * u / peak);

            float s = (u - peak) / (1f - peak);
            return 1f - Mathf.Pow(s, 2.2f);
        }

        /// <summary>Longer gaps between strikes cock the stick higher: 20 degrees up to 75 degrees.</summary>
        public static float CockAngle(float intervalSeconds)
        {
            if (float.IsNaN(intervalSeconds)) return 20f;
            return Mathf.Clamp(20f + 80f * intervalSeconds, 20f, 75f);
        }

        /// <summary>A small twist of the stick about its own axis (up to 10 degrees) that follows the wrist.</summary>
        public static float Roll(float u, HandSide hand)
        {
            float roll = 10f * Wrist(u);
            return hand == HandSide.Left ? -roll : roll;
        }
    }
}
