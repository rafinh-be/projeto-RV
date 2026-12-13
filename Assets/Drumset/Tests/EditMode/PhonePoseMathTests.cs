using NUnit.Framework;
using UnityEngine;

namespace Drumset.Tests
{
    public class PhonePoseMathTests
    {
        private const float Tolerance = 1e-4f;

        [Test]
        public void Position_FlipsZ()
        {
            Assert.AreEqual(new Vector3(1f, 2f, -3f), PhonePoseMath.ToUnity(new Vector3(1f, 2f, 3f)));
        }

        [Test]
        public void IdentityRotation_StaysIdentity()
        {
            Assert.Less(Quaternion.Angle(Quaternion.identity, PhonePoseMath.ToUnity(Quaternion.identity)), 0.01f);
        }

        [Test]
        public void NinetyDegreesAboutWebXrUp_TurnsForwardToTheLeft()
        {
            var webXr = new Quaternion(0f, 0.70710678f, 0f, 0.70710678f);

            Vector3 forward = PhonePoseMath.ToUnity(webXr) * Vector3.forward;

            Assert.AreEqual(-1f, forward.x, Tolerance);
            Assert.AreEqual(0f, forward.y, Tolerance);
            Assert.AreEqual(0f, forward.z, Tolerance);
        }

        [Test]
        public void NinetyDegreesAboutWebXrRight_TiltsForwardUp()
        {
            var webXr = new Quaternion(0.70710678f, 0f, 0f, 0.70710678f);

            Vector3 forward = PhonePoseMath.ToUnity(webXr) * Vector3.forward;

            Assert.AreEqual(0f, forward.x, Tolerance);
            Assert.AreEqual(1f, forward.y, Tolerance);
            Assert.AreEqual(0f, forward.z, Tolerance);
        }
    }
}
