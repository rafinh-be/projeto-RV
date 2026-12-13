namespace Drumset
{
    /// <summary>
    /// Turns a pedal's held state into press and release steps. A null state means the phone is gone,
    /// which counts as a release so a pedal never stays stuck down.
    /// </summary>
    public struct PhonePedalEdges
    {
        private bool _wasDown;

        public void Update(bool? down, out bool pressed, out bool released)
        {
            bool isDown = down ?? false;
            pressed = isDown && !_wasDown;
            released = !isDown && _wasDown;
            _wasDown = isDown;
        }
    }
}
