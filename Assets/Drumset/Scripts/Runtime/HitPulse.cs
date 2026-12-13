using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// Cartoon "pop" curve for a struck drum: it jumps up in size, then wobbles back to normal like a
    /// damped spring. Pure math; DrumPad applies the result to its scale.
    /// </summary>
    public static class HitPulse
    {
        public const float DefaultFrequency = 4f;
        public const float DefaultDecay = 7f;
        public const float DefaultDuration = 0.6f;

        /// <summary>
        /// Scale multiplier at the given time since the hit. 1 + amplitude at the moment of impact,
        /// then a decaying wobble that dips slightly below 1. Exactly 1 before the hit, after the
        /// duration, or for a bad time value.
        /// </summary>
        public static float Scale(
            float elapsed,
            float amplitude,
            float frequency = DefaultFrequency,
            float decay = DefaultDecay,
            float duration = DefaultDuration)
        {
            if (!(elapsed >= 0f) || elapsed >= duration) return 1f;
            return 1f + amplitude * Mathf.Exp(-decay * elapsed) * Mathf.Cos(2f * Mathf.PI * frequency * elapsed);
        }
    }
}
