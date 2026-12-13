using NUnit.Framework;
using UnityEngine;

namespace Drumset.Tests
{
    public class ReboundMathTests
    {
        [Test]
        public void Restitution_LooseIsStrong_FirmIsDead()
        {
            Assert.AreEqual(0.55f, ReboundMath.Restitution(0f), 1e-5f);
            Assert.AreEqual(0.30f, ReboundMath.Restitution(0.475f), 1e-4f);
            Assert.AreEqual(0.05f, ReboundMath.Restitution(0.95f), 1e-5f);
            Assert.AreEqual(0.05f, ReboundMath.Restitution(1f), 1e-5f);
        }

        [Test]
        public void Restitution_OutOfRangeAndNaN()
        {
            Assert.AreEqual(0.55f, ReboundMath.Restitution(-1f), 1e-5f);
            Assert.AreEqual(0.05f, ReboundMath.Restitution(float.NaN), 1e-5f);
        }

        [Test]
        public void Restitution_FallsAsTheGripTightens()
        {
            Assert.Greater(ReboundMath.Restitution(0.2f), ReboundMath.Restitution(0.6f));
        }

        [Test]
        public void TipSpeed_ScalesAndCaps()
        {
            Assert.AreEqual(2.2f, ReboundMath.TipSpeed(4f, 0.55f), 1e-5f);
            Assert.AreEqual(3f, ReboundMath.TipSpeed(10f, 0.55f), 1e-5f);
        }

        [Test]
        public void TipSpeed_NegativeOrNaNGivesZero()
        {
            Assert.AreEqual(0f, ReboundMath.TipSpeed(-1f, 0.5f), 1e-6f);
            Assert.AreEqual(0f, ReboundMath.TipSpeed(float.NaN, 0.5f), 1e-6f);
            Assert.AreEqual(0f, ReboundMath.TipSpeed(2f, float.NaN), 1e-6f);
        }

        [Test]
        public void AngularKick_LiftsTheTipAlongTheNormal()
        {
            Vector3 lever = new Vector3(0f, 0f, 0.3f);
            Vector3 normal = Vector3.up;
            Vector3 kick = ReboundMath.AngularKick(lever, normal, 2f);

            Assert.AreEqual(-6.6667f, kick.x, 1e-3f);
            Assert.AreEqual(0f, kick.y, 1e-3f);
            Assert.AreEqual(0f, kick.z, 1e-3f);

            // The tip's velocity from this rotation is cross(kick, lever): 2 m/s along the normal.
            Vector3 tipVelocity = Vector3.Cross(kick, lever);
            Assert.AreEqual(0f, (tipVelocity - normal * 2f).magnitude, 1e-3f);
        }

        [Test]
        public void PivotLinearKick_MovesTheCentreOfMassSoTheStickTurnsAboutTheGrip()
        {
            Vector3 kick = new Vector3(-6.6667f, 0f, 0f);
            Vector3 linear = ReboundMath.PivotLinearKick(kick, new Vector3(0f, 0f, 0.12f));
            Assert.AreEqual(0f, (linear - new Vector3(0f, 0.8f, 0f)).magnitude, 1e-3f);
        }

        [Test]
        public void PivotLinearKick_GivesTheTipTheFullIntendedSpeed()
        {
            // Grip at the origin, centre of mass 0.12 m along the stick, tip 0.32 m along it.
            Vector3 lever = new Vector3(0f, 0f, 0.32f);
            Vector3 centre = new Vector3(0f, 0f, 0.12f);
            Vector3 kick = ReboundMath.AngularKick(lever, Vector3.up, 2f);
            Vector3 linear = ReboundMath.PivotLinearKick(kick, centre);

            // The tip's velocity is the centre's velocity plus the spin about the centre.
            Vector3 tipVelocity = linear + Vector3.Cross(kick, lever - centre);
            Assert.AreEqual(0f, (tipVelocity - new Vector3(0f, 2f, 0f)).magnitude, 1e-3f);
        }

        [Test]
        public void PivotLinearKick_ZeroInputsGiveZero()
        {
            Assert.AreEqual(Vector3.zero, ReboundMath.PivotLinearKick(Vector3.zero, new Vector3(0f, 0f, 0.12f)));
            Assert.AreEqual(Vector3.zero, ReboundMath.PivotLinearKick(new Vector3(1f, 2f, 3f), Vector3.zero));
        }

        [Test]
        public void AngularKick_ZeroLeverOrZeroSpeedGivesZero()
        {
            Assert.AreEqual(Vector3.zero, ReboundMath.AngularKick(Vector3.zero, Vector3.up, 2f));
            Assert.AreEqual(Vector3.zero, ReboundMath.AngularKick(new Vector3(0f, 0f, 0.3f), Vector3.up, 0f));
            Assert.AreEqual(Vector3.zero, ReboundMath.AngularKick(new Vector3(0f, 0f, 0.3f), Vector3.up, float.NaN));
        }
    }
}
