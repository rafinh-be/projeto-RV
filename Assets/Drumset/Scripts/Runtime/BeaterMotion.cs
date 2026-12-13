namespace Drumset
{
    /// <summary>Pure shape of the kick beater's swing: fast into the head, then back.</summary>
    public static class BeaterMotion
    {
        private const float DownSeconds = 0.08f;
        private const float BackSeconds = 0.12f;

        /// <summary>
        /// How far the beater has swung toward the head, in degrees, this many seconds after a strike.
        /// It reaches maxDegrees at 0.08 s (accelerating) and is back at rest at 0.20 s.
        /// Negative or NaN time gives 0.
        /// </summary>
        public static float Angle(float secondsSinceStrike, float maxDegrees)
        {
            float t = secondsSinceStrike;
            if (float.IsNaN(t) || t < 0f || t >= DownSeconds + BackSeconds) return 0f;

            if (t <= DownSeconds)
            {
                float u = t / DownSeconds;
                return maxDegrees * u * u;
            }

            return maxDegrees * (1f - SwingMotion.Ease((t - DownSeconds) / BackSeconds));
        }
    }
}
