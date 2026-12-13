using NUnit.Framework;

namespace Drumset.Tests
{
    public class BeaterMotionTests
    {
        [Test]
        public void Angle_FollowsTheStroke()
        {
            Assert.AreEqual(0f, BeaterMotion.Angle(0f, 28f), 1e-4f);
            Assert.AreEqual(7f, BeaterMotion.Angle(0.04f, 28f), 1e-3f);
            Assert.AreEqual(28f, BeaterMotion.Angle(0.08f, 28f), 1e-3f);
            Assert.AreEqual(14f, BeaterMotion.Angle(0.14f, 28f), 1e-3f);
            Assert.AreEqual(0f, BeaterMotion.Angle(0.2f, 28f), 1e-4f);
            Assert.AreEqual(0f, BeaterMotion.Angle(1f, 28f), 1e-4f);
        }

        [Test]
        public void Angle_NegativeOrNaNTimeIsAtRest()
        {
            Assert.AreEqual(0f, BeaterMotion.Angle(-0.5f, 28f), 1e-4f);
            Assert.AreEqual(0f, BeaterMotion.Angle(float.NaN, 28f), 1e-4f);
        }
    }
}
