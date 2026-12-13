using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// Where on a pad a hit landed. Drums: Centre, Normal, Edge and Rim (the hoop). Cymbals use the same
    /// names for bell (Centre), bow (Normal) and edge (Edge) and never Rim.
    /// </summary>
    public enum HitZone
    {
        Centre,
        Normal,
        Edge,
        Rim
    }

    /// <summary>Pure helpers for hit zones.</summary>
    public static class HitZones
    {
        /// <summary>The unit cylinder mesh used for pads has this radius in local units.</summary>
        private const float UnitRadius = 0.5f;

        /// <summary>Distance from the pad's axis divided by its radius: 0 at the centre, 1 at the edge.</summary>
        public static float RadialFraction(Vector3 localPoint)
        {
            return Mathf.Sqrt(localPoint.x * localPoint.x + localPoint.z * localPoint.z) / UnitRadius;
        }

        /// <summary>The zone for a hit at the given radial fraction. NaN gives Normal; negative counts as 0.</summary>
        public static HitZone Classify(DrumPiece piece, float radialFraction)
        {
            if (float.IsNaN(radialFraction)) return HitZone.Normal;
            if (piece == DrumPiece.Kick) return HitZone.Normal;

            float r = Mathf.Max(0f, radialFraction);
            if (IsCymbal(piece))
            {
                if (r < 0.18f) return HitZone.Centre;
                if (r < 0.75f) return HitZone.Normal;
                return HitZone.Edge;
            }

            if (r < 0.30f) return HitZone.Centre;
            if (r < 0.80f) return HitZone.Normal;
            if (r < 0.92f) return HitZone.Edge;
            return HitZone.Rim;
        }

        /// <summary>Volume factor used when a zone has no sound of its own.</summary>
        public static float VolumeScale(HitZone zone)
        {
            return zone == HitZone.Edge ? 0.85f : 1f;
        }

        /// <summary>Pitch factor used when a zone has no sound of its own.</summary>
        public static float PitchScale(HitZone zone)
        {
            switch (zone)
            {
                case HitZone.Centre: return 0.95f;
                case HitZone.Edge: return 1.05f;
                default: return 1f;
            }
        }

        public static bool IsCymbal(DrumPiece piece)
        {
            return piece == DrumPiece.Crash || piece == DrumPiece.Ride || piece == DrumPiece.HiHat;
        }
    }
}
