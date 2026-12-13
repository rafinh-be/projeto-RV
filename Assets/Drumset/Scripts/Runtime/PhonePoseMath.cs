using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// Converts WebXR poses (right-handed, +Y up, -Z forward) to Unity's left-handed axes. Mirroring the Z
    /// axis flips a position's z, and for a rotation it flips the signs of the x and y components.
    /// </summary>
    public static class PhonePoseMath
    {
        public static Vector3 ToUnity(Vector3 webXr)
        {
            return new Vector3(webXr.x, webXr.y, -webXr.z);
        }

        public static Quaternion ToUnity(Quaternion webXr)
        {
            return new Quaternion(-webXr.x, -webXr.y, webXr.z, webXr.w);
        }
    }
}
