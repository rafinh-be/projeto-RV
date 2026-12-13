using System.Collections.Generic;

namespace Drumset
{
    /// <summary>Tracks which hand holds which stick so two hands cannot hold the same one.</summary>
    public sealed class HoldRegistry
    {
        private readonly Dictionary<int, int> _holderByStick = new Dictionary<int, int>();

        /// <summary>True if the hand now holds the stick (or already did). False if another hand holds it.</summary>
        public bool TryClaim(int stickId, int handId)
        {
            if (_holderByStick.TryGetValue(stickId, out int holder))
            {
                return holder == handId;
            }
            _holderByStick[stickId] = handId;
            return true;
        }

        /// <summary>Frees the stick, but only if this hand is the one holding it.</summary>
        public void Release(int stickId, int handId)
        {
            if (_holderByStick.TryGetValue(stickId, out int holder) && holder == handId)
            {
                _holderByStick.Remove(stickId);
            }
        }

        public bool IsHeld(int stickId)
        {
            return _holderByStick.ContainsKey(stickId);
        }
    }
}
