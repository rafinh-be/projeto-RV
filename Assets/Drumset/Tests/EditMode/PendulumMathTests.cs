using NUnit.Framework;

namespace Drumset.Tests
{
    public class PendulumMathTests
    {
        [Test]
        public void AtAnEvenBeat_IsAtThePositiveExtreme()
        {
            Assert.AreEqual(25f, PendulumMath.Angle(10.0, 10.0, 0, 120f, 25f), 1e-3f);
        }

        [Test]
        public void HalfABeatLater_IsAtCentre()
        {
            Assert.AreEqual(0f, PendulumMath.Angle(10.25, 10.0, 0, 120f, 25f), 1e-3f);
        }

        [Test]
        public void AtAnOddBeat_IsAtTheNegativeExtreme()
        {
            Assert.AreEqual(-25f, PendulumMath.Angle(10.5, 10.5, 1, 120f, 25f), 1e-3f);
        }

        [Test]
        public void IsContinuousAcrossBeats()
        {
            // One full beat after an even beat the pendulum is where an odd beat puts it.
            float fromEven = PendulumMath.Angle(10.5, 10.0, 0, 120f, 25f);
            float fromOdd = PendulumMath.Angle(10.5, 10.5, 1, 120f, 25f);
            Assert.AreEqual(fromOdd, fromEven, 1e-3f);
        }

        [Test]
        public void AngleForPhase_ExtremesOnWholeBeats_CentreOnHalfBeats()
        {
            Assert.AreEqual(25f, PendulumMath.AngleForPhase(0.0, 25f), 1e-3f);
            Assert.AreEqual(0f, PendulumMath.AngleForPhase(0.5, 25f), 1e-3f);
            Assert.AreEqual(-25f, PendulumMath.AngleForPhase(1.0, 25f), 1e-3f);
            Assert.AreEqual(25f, PendulumMath.AngleForPhase(2.0, 25f), 1e-3f);
            Assert.AreEqual(0f, PendulumMath.AngleForPhase(1.5, 25f), 1e-3f);
        }

        [Test]
        public void AngleForPhase_BadPhaseGivesZero()
        {
            Assert.AreEqual(0f, PendulumMath.AngleForPhase(double.NaN, 25f));
            Assert.AreEqual(0f, PendulumMath.AngleForPhase(double.PositiveInfinity, 25f));
        }

        [Test]
        public void BadInputs_GiveZero()
        {
            Assert.AreEqual(0f, PendulumMath.Angle(1.0, 0.0, 0, float.NaN, 25f));
            Assert.AreEqual(0f, PendulumMath.Angle(double.NaN, 0.0, 0, 120f, 25f));
        }
    }
}
