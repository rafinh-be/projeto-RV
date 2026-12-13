using NUnit.Framework;

namespace Drumset.Tests
{
    public class CymbalMotionTests
    {
        private static void Run(CymbalMotion motion, float seconds)
        {
            for (float t = 0f; t < seconds; t += 0.01f)
            {
                motion.Step(0.01f);
            }
        }

        [Test]
        public void StartsAtRest()
        {
            var motion = new CymbalMotion();
            Assert.IsFalse(motion.IsActive);
            Assert.AreEqual(0f, motion.SpinDegrees);
        }

        [Test]
        public void FullHit_AddsSpinImpulse()
        {
            var motion = new CymbalMotion();
            motion.Hit(1f, 0f, 1f);
            Assert.AreEqual(CymbalMotion.SpinImpulse, motion.SpinVelocity, 1e-3f);
            Assert.IsTrue(motion.IsActive);
        }

        [Test]
        public void Spin_KeepsMomentumAndSlowsGradually()
        {
            var motion = new CymbalMotion();
            motion.Hit(1f, 0f, 1f);
            Run(motion, 1f);

            Assert.Less(motion.SpinVelocity, CymbalMotion.SpinImpulse);
            Assert.Greater(motion.SpinVelocity, CymbalMotion.SpinImpulse * 0.3f); // still clearly spinning
            Assert.Greater(motion.SpinDegrees, 0f);
        }

        [Test]
        public void EventuallyComesToRest()
        {
            var motion = new CymbalMotion();
            motion.Hit(1f, 0.7f, -1f);
            Run(motion, 30f);
            Assert.IsFalse(motion.IsActive);
        }

        [Test]
        public void SecondHitWhileSpinning_KeepsDirectionAndAddsSpeed()
        {
            var motion = new CymbalMotion();
            motion.Hit(1f, 0f, 1f);
            motion.Hit(1f, 0f, -1f); // the random sign is ignored while already spinning
            Assert.Greater(motion.SpinVelocity, CymbalMotion.SpinImpulse);
        }

        [Test]
        public void SpinSpeed_IsCapped()
        {
            var motion = new CymbalMotion();
            for (int i = 0; i < 20; i++) motion.Hit(1f, 0f, -1f);
            Assert.GreaterOrEqual(motion.SpinVelocity, -CymbalMotion.MaxSpinSpeed);
            Assert.LessOrEqual(motion.SpinVelocity, CymbalMotion.MaxSpinSpeed);
        }

        [Test]
        public void Wiggle_OscillatesAboutRest_AlongTheHitDirection()
        {
            var motion = new CymbalMotion();
            motion.Hit(1f, 0f, 1f); // direction 0: tilt about X only

            float max = float.MinValue;
            float min = float.MaxValue;
            float maxAbsZ = 0f;
            for (int i = 0; i < 100; i++)
            {
                motion.Step(0.01f);
                if (motion.TiltX > max) max = motion.TiltX;
                if (motion.TiltX < min) min = motion.TiltX;
                if (System.Math.Abs(motion.TiltZ) > maxAbsZ) maxAbsZ = System.Math.Abs(motion.TiltZ);
            }

            Assert.Greater(max, 3f);
            Assert.Less(min, -1f);
            Assert.Less(maxAbsZ, 1e-3f);
        }

        [Test]
        public void Tilt_StaysWithinLimit()
        {
            var motion = new CymbalMotion(0.7f, 6f, 0.12f, 15f);
            for (int i = 0; i < 20; i++) motion.Hit(1f, 0.3f, 1f);
            for (int i = 0; i < 200; i++)
            {
                motion.Step(0.01f);
                Assert.LessOrEqual(System.Math.Abs(motion.TiltX), 15f + 1e-3f);
                Assert.LessOrEqual(System.Math.Abs(motion.TiltZ), 15f + 1e-3f);
            }
        }

        [Test]
        public void Stop_KillsSpinAndWiggle()
        {
            var motion = new CymbalMotion();
            motion.Hit(1f, 0f, 1f);
            motion.Stop();
            Assert.AreEqual(0f, motion.SpinVelocity);
            Assert.IsFalse(motion.IsActive);
        }

        [Test]
        public void Stop_AlsoFlattensTheTilt_SoNothingKeepsWobbling()
        {
            var motion = new CymbalMotion();
            motion.Hit(1f, 0.3f, 1f);
            Run(motion, 0.05f); // mid-wobble, tilted
            Assert.IsTrue(System.Math.Abs(motion.TiltX) > 0.1f || System.Math.Abs(motion.TiltZ) > 0.1f);

            motion.Stop();
            Assert.AreEqual(0f, motion.TiltX);
            Assert.AreEqual(0f, motion.TiltZ);

            Run(motion, 2f);
            Assert.AreEqual(0f, motion.TiltX, 1e-6f);
            Assert.IsFalse(motion.IsActive);
        }

        [Test]
        public void BadInputs_ChangeNothing()
        {
            var motion = new CymbalMotion();
            motion.Hit(0f, 0f, 1f);
            motion.Hit(-1f, 0f, 1f);
            motion.Hit(float.NaN, 0f, 1f);
            motion.Step(0f);
            motion.Step(-1f);
            motion.Step(float.NaN);
            Assert.IsFalse(motion.IsActive);
            Assert.AreEqual(0f, motion.SpinDegrees);
        }

        [Test]
        public void SpinAngle_StaysWrapped()
        {
            var motion = new CymbalMotion();
            motion.Hit(1f, 0f, -1f);
            for (int i = 0; i < 300; i++)
            {
                motion.Step(0.01f);
                Assert.GreaterOrEqual(motion.SpinDegrees, 0f);
                Assert.Less(motion.SpinDegrees, 360f);
            }
        }
    }
}
