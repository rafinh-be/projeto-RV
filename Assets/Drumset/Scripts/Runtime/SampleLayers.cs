using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// Pure rules for recorded drum samples: which strength layer a hit uses, how loud it plays inside that
    /// layer, and which take comes next so the same recording never plays twice in a row.
    /// </summary>
    public static class SampleLayers
    {
        // A layer plays at 0.6 for the softest hits it covers and at 1.0 for the hardest.
        private const float LayerFloorGain = 0.6f;

        /// <summary>The layer (0 is the softest) for a hit strength. 0 when there are 0 or 1 layers.</summary>
        public static int Layer(float strength, int layerCount)
        {
            if (layerCount <= 1) return 0;

            float clamped = Clamp01(strength);
            return Mathf.Min(layerCount - 1, Mathf.FloorToInt(clamped * layerCount));
        }

        /// <summary>
        /// The volume for the chosen clip. A single clip (or none) scales straight with strength. With
        /// layers, the recording already carries most of the loudness, so the gain only varies from 0.6 to
        /// 1.0 across the strengths a layer covers.
        /// </summary>
        public static float Gain(float strength, int layerCount)
        {
            float clamped = Clamp01(strength);
            if (layerCount <= 1) return clamped;

            int layer = Layer(clamped, layerCount);
            float within = Mathf.Clamp01(clamped * layerCount - layer);
            return LayerFloorGain + (1f - LayerFloorGain) * within;
        }

        /// <summary>
        /// The index of the next take. Never the same as last when there are two or more takes. random01 is
        /// a random number from 0 to 1 supplied by the caller. A last outside the range means none yet.
        /// </summary>
        public static int NextRoundRobin(int count, int last, float random01)
        {
            if (count <= 1) return 0;

            float random = Clamp01(random01);
            if (last < 0 || last >= count)
            {
                return Mathf.Min(count - 1, Mathf.FloorToInt(random * count));
            }

            int pick = Mathf.Min(count - 2, Mathf.FloorToInt(random * (count - 1)));
            return pick >= last ? pick + 1 : pick;
        }

        private static float Clamp01(float value)
        {
            if (float.IsNaN(value)) return 0f;
            return Mathf.Clamp01(value);
        }
    }
}
