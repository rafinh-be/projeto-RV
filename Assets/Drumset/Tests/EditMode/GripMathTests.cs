using NUnit.Framework;

namespace Drumset.Tests
{
    public class GripMathTests
    {
        [Test]
        public void Amount_AtEngage_IsZero()
        {
            Assert.AreEqual(0f, GripMath.Amount(0.3f, 0.3f), 1e-5f);
        }

        [Test]
        public void Amount_BelowEngage_IsZero()
        {
            Assert.AreEqual(0f, GripMath.Amount(0.1f, 0.3f), 1e-5f);
        }

        [Test]
        public void Amount_AtOne_IsOne()
        {
            Assert.AreEqual(1f, GripMath.Amount(1f, 0.3f), 1e-5f);
        }

        [Test]
        public void Amount_Midpoint()
        {
            Assert.AreEqual(0.5f, GripMath.Amount(0.65f, 0.3f), 1e-4f);
        }

        [Test]
        public void Scale_Midpoint()
        {
            Assert.AreEqual(101f, GripMath.Scale(0.65f, 0.3f, 2f, 200f), 1e-2f);
        }

        [Test]
        public void IsLocked_OnlyNearFullSqueeze()
        {
            Assert.IsTrue(GripMath.IsLocked(1f, 0.3f));
            Assert.IsTrue(GripMath.IsLocked(0.97f, 0.3f));
            Assert.IsFalse(GripMath.IsLocked(0.9f, 0.3f));
            Assert.IsFalse(GripMath.IsLocked(0.35f, 0.3f));
            Assert.IsFalse(GripMath.IsLocked(float.NaN, 0.3f));
        }

        [Test]
        public void Step_MovesUp()
        {
            Assert.AreEqual(0.7f, GripMath.Step(0.5f, 1, 0.1f, 2f), 1e-5f);
        }

        [Test]
        public void Step_ClampsAtBothEnds()
        {
            Assert.AreEqual(1f, GripMath.Step(0.95f, 1, 1f, 2f));
            Assert.AreEqual(0f, GripMath.Step(0.05f, -1, 1f, 2f));
        }
    }
}
