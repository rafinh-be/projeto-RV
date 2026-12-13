using NUnit.Framework;
using UnityEngine;

namespace Drumset.Tests
{
    public class PhoneCalibrationTests
    {
        private static readonly Vector3 Rest = new Vector3(0.2f, 1.0f, 0.4f);
        private static readonly Vector3 Origin = new Vector3(1f, 1f, 1f);

        private static PhoneCalibration Create(Quaternion originRotation, Quaternion restRotation, float scale = 1f)
        {
            Assert.IsTrue(PhoneCalibration.TryCreate(Origin, originRotation, Rest, restRotation, scale, out PhoneCalibration c));
            return c;
        }

        private static void AssertVector(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.x, actual.x, 1e-5f);
            Assert.AreEqual(expected.y, actual.y, 1e-5f);
            Assert.AreEqual(expected.z, actual.z, 1e-5f);
        }

        [Test]
        public void AtTheOriginPose_ReturnsTheRestPose()
        {
            Quaternion rest = Quaternion.Euler(0f, 10f, 0f);
            PhoneCalibration c = Create(Quaternion.identity, rest);

            c.Apply(Origin, Quaternion.identity, out Vector3 position, out Quaternion rotation);

            AssertVector(Rest, position);
            Assert.Less(Quaternion.Angle(rest, rotation), 0.01f);
        }

        [Test]
        public void Movement_IsAppliedFromTheRestPosition()
        {
            PhoneCalibration c = Create(Quaternion.identity, Quaternion.identity);

            c.Apply(Origin + new Vector3(0.1f, 0.2f, 0.3f), Quaternion.identity, out Vector3 position, out _);

            AssertVector(Rest + new Vector3(0.1f, 0.2f, 0.3f), position);
        }

        [Test]
        public void PositionScale_MultipliesTheMovement()
        {
            PhoneCalibration c = Create(Quaternion.identity, Quaternion.identity, 2f);

            c.Apply(Origin + new Vector3(0.1f, 0.2f, 0.3f), Quaternion.identity, out Vector3 position, out _);

            AssertVector(Rest + new Vector3(0.2f, 0.4f, 0.6f), position);
        }

        [Test]
        public void PhoneFacingSideways_ForwardStillMovesTheHandForward()
        {
            PhoneCalibration c = Create(Quaternion.Euler(0f, 90f, 0f), Quaternion.identity);

            c.Apply(Origin + new Vector3(0.5f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f), out Vector3 position, out _);

            AssertVector(Rest + new Vector3(0f, 0f, 0.5f), position);
        }

        [Test]
        public void Yaw_IsAppliedAroundTheRestRotation()
        {
            PhoneCalibration c = Create(Quaternion.identity, Quaternion.identity);

            c.Apply(Origin, Quaternion.Euler(0f, 45f, 0f), out _, out Quaternion rotation);

            Assert.Less(Quaternion.Angle(Quaternion.Euler(0f, 45f, 0f), rotation), 0.01f);
        }

        [Test]
        public void RotationAboutThePhoneWorldAxis_BecomesRotationAboutTheRigAxis()
        {
            Quaternion origin = Quaternion.Euler(0f, 90f, 0f);
            PhoneCalibration c = Create(origin, Quaternion.identity);

            c.Apply(Origin, Quaternion.AngleAxis(30f, Vector3.right) * origin, out _, out Quaternion rotation);

            Assert.Less(Quaternion.Angle(Quaternion.AngleAxis(30f, Vector3.forward), rotation), 0.01f);
        }

        [Test]
        public void TryCreate_AcceptsAPhoneTiltedFortyFiveDegrees()
        {
            Assert.IsTrue(PhoneCalibration.TryCreate(
                Origin, Quaternion.Euler(45f, 0f, 0f), Rest, Quaternion.identity, 1f, out _));
        }

        [Test]
        public void TryCreate_RefusesAPhonePointingSteeplyDown()
        {
            Assert.IsFalse(PhoneCalibration.TryCreate(
                Origin, Quaternion.Euler(80f, 0f, 0f), Rest, Quaternion.identity, 1f, out _));
        }

        [Test]
        public void TryCreate_RefusesNanAndBadScale()
        {
            Assert.IsFalse(PhoneCalibration.TryCreate(
                new Vector3(float.NaN, 0f, 0f), Quaternion.identity, Rest, Quaternion.identity, 1f, out _));
            Assert.IsFalse(PhoneCalibration.TryCreate(
                Origin, Quaternion.identity, Rest, Quaternion.identity, 0f, out _));
            Assert.IsFalse(PhoneCalibration.TryCreate(
                Origin, Quaternion.identity, Rest, Quaternion.identity, float.NaN, out _));
        }
    }
}
