namespace Drumset
{
    /// <summary>Anything a HitSource can strike: a drum pad, the metronome button.</summary>
    public interface IHittable
    {
        /// <summary>Unique among all hittables.</summary>
        int Id { get; }

        void Hit(float strength);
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
