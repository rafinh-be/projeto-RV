using NUnit.Framework;

namespace Drumset.Tests
{
    public class ExpSmoothingTests
    {
        [Test]
        public void ZeroOrNegativeOrNaNDt_ReturnsCurrent()
        {
            Assert.AreEqual(0.3f, ExpSmoothing.Step(0.3f, 1f, 10f, 0f));
            Assert.AreEqual(0.3f, ExpSmoothing.Step(0.3f, 1f, 10f, -1f));
            Assert.AreEqual(0.3f, ExpSmoothing.Step(0.3f, 1f, 10f, float.NaN));
        }

        [Test]
        public void ZeroRate_ReturnsCurrent()
        {
            Assert.AreEqual(0.3f, ExpSmoothing.Step(0.3f, 1f, 0f, 0.1f));
        }

        [Test]
        public void MovesTowardTarget_WithoutOvershoot()
        {
            float value = 0f;
            for (int i = 0; i < 200; i++)
            {
                value = ExpSmoothing.Step(value, 1f, 25f, 0.016f);
                Assert.LessOrEqual(value, 1f);
            }
            Assert.AreEqual(1f, value, 1e-3f);
        }

        [Test]
        public void HugeDt_LandsOnTargetNotPastIt()
        {
            Assert.AreEqual(1f, ExpSmoothing.Step(0f, 1f, 10f, 100f), 1e-5f);
        }

        [Test]
        public void MovesDownwardToo()
        {
            float value = ExpSmoothing.Step(1f, 0f, 10f, 0.05f);
            Assert.Less(value, 1f);
            Assert.GreaterOrEqual(value, 0f);
        }
    }
}
