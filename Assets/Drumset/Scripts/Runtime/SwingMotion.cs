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

        /// <summary>Height above the strike points at fraction u of the way between two strikes: 0 at both ends.</summary>
        public static float ArcHeight(float u, float maxHeight)
        {
            if (float.IsNaN(u)) return 0f;
            return maxHeight * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u));
        }

        /// <summary>Longer gaps between strikes lift the stick higher, within 4 cm to 25 cm.</summary>
        public static float MaxHeightFor(float intervalSeconds)
        {
            if (float.IsNaN(intervalSeconds)) return 0.04f;
            return Mathf.Clamp(0.04f + 0.12f * intervalSeconds, 0.04f, 0.25f);
        }
    }
}
