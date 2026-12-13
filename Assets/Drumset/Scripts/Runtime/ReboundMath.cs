using UnityEngine;

namespace Drumset
{
    /// <summary>Pure math for how a stick rebounds off a drum depending on how tightly it is gripped.</summary>
    public static class ReboundMath
    {
        /// <summary>Rebound strength with a loose grip, as a fraction of the speed the tip hit with.</summary>
        public const float Loose = 0.55f;

        /// <summary>Rebound strength with a firm grip: almost a dead stroke.</summary>
        public const float Firm = 0.05f;

        /// <summary>The grip amount (0..1) at which the stick is locked to the wrist.</summary>
        public const float LockAmount = 0.95f;

        /// <summary>Rebound strength for a grip amount (0 = loose, 1 = full squeeze). NaN counts as firm.</summary>
        public static float Restitution(float gripAmount)
        {
            if (float.IsNaN(gripAmount)) return Firm;

            float t = Mathf.Clamp01(gripAmount / LockAmount);
            float smooth = t * t * (3f - 2f * t);
            return Mathf.Lerp(Loose, Firm, smooth);
        }

        /// <summary>The speed the tip should leave with: the impact speed times the restitution, capped.</summary>
        public static float TipSpeed(float normalSpeed, float restitution, float cap = 3f)
        {
            if (float.IsNaN(normalSpeed) || float.IsNaN(restitution) || normalSpeed <= 0f) return 0f;
            return Mathf.Min(normalSpeed * restitution, cap);
        }

        /// <summary>
        /// The angular velocity (about the grip point) that gives the tip, at the end of the lever, a
        /// velocity of tipSpeed along the contact normal. A zero lever gives no rotation.
        /// </summary>
        public static Vector3 AngularKick(Vector3 lever, Vector3 normal, float tipSpeed)
        {
            float lengthSquared = lever.sqrMagnitude;
            if (!(lengthSquared >= 1e-8f) || float.IsNaN(tipSpeed)) return Vector3.zero;

            Vector3 kick = Vector3.Cross(lever, normal * tipSpeed) / lengthSquared;
            if (float.IsNaN(kick.x) || float.IsNaN(kick.y) || float.IsNaN(kick.z)) return Vector3.zero;
            return kick;
        }

        /// <summary>
        /// The linear velocity to add with an angular kick so the stick turns about the grip point instead of
        /// its centre of mass: the centre of mass moves at angularKick x (centre of mass - grip).
        /// </summary>
        public static Vector3 PivotLinearKick(Vector3 angularKick, Vector3 gripToCenterOfMass)
        {
            return Vector3.Cross(angularKick, gripToCenterOfMass);
        }
    }
}
