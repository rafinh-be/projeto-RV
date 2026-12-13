using UnityEngine;

namespace Drumset
{
    /// <summary>Anything a HitSource can strike: a drum pad, the metronome button.</summary>
    public interface IHittable
    {
        /// <summary>Unique among all hittables.</summary>
        int Id { get; }

        /// <summary>True when only a downward strike counts (drums). False when any direction does.</summary>
        bool RequiresDownStrike { get; }

        /// <summary>Called when a tip strikes this at worldPoint, with a strength from 0 to 1.</summary>
        void Hit(float strength, Vector3 worldPoint);
    }

    /// <summary>Hands out ids that are unique across every kind of hittable.</summary>
    public static class HittableIds
    {
        private static int s_next;

        public static int Next()
        {
            return ++s_next;
        }
    }
}
