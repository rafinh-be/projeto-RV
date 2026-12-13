namespace Drumset
{
    /// <summary>Hi-hat pedal state. The hat starts open; holding the pedal closes it.</summary>
    public sealed class HiHatState
    {
        public bool IsClosed { get; private set; }

        /// <summary>
        /// Sets the pedal. Returns true only when this press closes a previously open hat,
        /// which is when a ringing open sound must be choked.
        /// </summary>
        public bool SetPedal(bool down)
        {
            bool choke = down && !IsClosed;
            IsClosed = down;
            return choke;
        }
    }
}
