using NUnit.Framework;

namespace Drumset.Tests
{
    public class HitPulseTests
    {
        [Test]
        public void AtImpact_IsOnePlusAmplitude()
        {
            Assert.AreEqual(1.15f, HitPulse.Scale(0f, 0.15f), 1e-5f);
        }

        [Test]
        public void AfterDuration_IsExactlyOne()
        {
            Assert.AreEqual(1f, HitPulse.Scale(HitPulse.DefaultDuration, 0.15f));
            Assert.AreEqual(1f, HitPulse.Scale(5f, 0.15f));
        }

        [Test]
        public void BadTime_IsOne()
        {
            Assert.AreEqual(1f, HitPulse.Scale(-0.1f, 0.15f));
            Assert.AreEqual(1f, HitPulse.Scale(float.NaN, 0.15f));
        }

        [Test]
        public void ZeroAmplitude_IsAlwaysOne()
        {
            Assert.AreEqual(1f, HitPulse.Scale(0f, 0f));
            Assert.AreEqual(1f, HitPulse.Scale(0.1f, 0f));
        }

        [Test]
        public void Wobble_DecaysOverTime()
        {
            float early = System.Math.Abs(HitPulse.Scale(0f, 0.15f) - 1f);
            float late = System.Math.Abs(HitPulse.Scale(0.5f, 0.15f) - 1f);
            Assert.Less(late, early);
        }

        [Test]
        public void Wobble_DipsBelowOneButStaysNearIt()
        {
            // Sample the whole pulse: it should undershoot a little (squash) and never go wild.
            float min = float.MaxValue;
            float max = float.MinValue;
            for (float t = 0f; t < HitPulse.DefaultDuration; t += 0.005f)
            {
                float s = HitPulse.Scale(t, 0.15f);
                if (s < min) min = s;
                if (s > max) max = s;
            }
            Assert.Less(min, 1f);
            Assert.Greater(min, 0.9f);
            Assert.LessOrEqual(max, 1.15f + 1e-4f);
        }
    }
}
