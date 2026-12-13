using System.Collections.Generic;

namespace Drumset
{
    /// <summary>Stops the same key (for example one pad) from triggering again within a short window.</summary>
    public sealed class CooldownGate
    {
        private readonly float _seconds;
        private readonly Dictionary<int, float> _lastPass = new Dictionary<int, float>();

        public CooldownGate(float seconds)
        {
            _seconds = seconds;
        }

        /// <summary>True if the key is allowed now; records the time when it is.</summary>
        public bool TryPass(int key, float now)
        {
            if (_lastPass.TryGetValue(key, out float last) && now - last < _seconds)
            {
                return false;
            }
            _lastPass[key] = now;
            return true;
        }
    }
}
