namespace Drumset
{
    /// <summary>
    /// Bridges short gaps in a tracking signal. A frame or two of lost AR tracking during a fast flick
    /// should not hand the hand back to the simulator. Usable stays true for holdSeconds after the last
    /// good sample, and is false if there was never one.
    /// </summary>
    public struct TrackingHold
    {
        private bool _hasGood;
        private float _lastGood;

        public bool Update(bool good, float now, float holdSeconds)
        {
            if (good)
            {
                _hasGood = true;
                _lastGood = now;
                return true;
            }

            return _hasGood && now - _lastGood <= holdSeconds;
        }

        public void Reset()
        {
            _hasGood = false;
            _lastGood = 0f;
        }
    }
}
