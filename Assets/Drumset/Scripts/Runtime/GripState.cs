namespace Drumset
{
    /// <summary>
    /// Held/not-held with hysteresis: engage at or above the engage value,
    /// release only below the lower release value, so a jittery grip does not flap.
    /// </summary>
    public sealed class GripState
    {
        private readonly float _engage;
        private readonly float _release;

        public bool Held { get; private set; }

        public GripState(float engage = 0.3f, float release = 0.2f)
        {
            _engage = engage;
            _release = release;
        }

        /// <summary>Feeds the latest grip value and returns the new Held state. NaN keeps the current state.</summary>
        public bool Update(float grip)
        {
            if (float.IsNaN(grip)) return Held;

            if (!Held && grip >= _engage)
            {
                Held = true;
            }
            else if (Held && grip < _release)
            {
                Held = false;
            }
            return Held;
        }
    }
}
