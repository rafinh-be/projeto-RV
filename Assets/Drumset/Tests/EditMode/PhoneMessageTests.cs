using NUnit.Framework;
using UnityEngine;

namespace Drumset.Tests
{
    public class PhoneMessageTests
    {
        private const string Valid =
            "{\"s\":\"abc\",\"hand\":\"right\",\"p\":[0.1,1.2,-0.3],\"q\":[0,0,0,1]," +
            "\"grip\":0.6,\"trigger\":1,\"pedal\":1,\"track\":1,\"cal\":2}";

        [Test]
        public void ValidMessage_ParsesEveryField()
        {
            Assert.IsTrue(PhoneMessage.TryParse(Valid, out PhoneMessage message));

            Assert.AreEqual(HandSide.Right, message.Side);
            Assert.AreEqual("abc", message.Session);
            Assert.AreEqual(0.1f, message.WebXrPosition.x, 1e-5f);
            Assert.AreEqual(1.2f, message.WebXrPosition.y, 1e-5f);
            Assert.AreEqual(-0.3f, message.WebXrPosition.z, 1e-5f);
            Assert.Less(Quaternion.Angle(Quaternion.identity, message.WebXrRotation), 0.01f);
            Assert.AreEqual(0.6f, message.Grip, 1e-5f);
            Assert.AreEqual(1f, message.Trigger, 1e-5f);
            Assert.IsTrue(message.Pedal);
            Assert.IsTrue(message.Tracking);
            Assert.AreEqual(2, message.CalibrateCount);
        }

        [Test]
        public void LeftHand_IsLeft()
        {
            Assert.IsTrue(PhoneMessage.TryParse(Valid.Replace("\"right\"", "\"left\""), out PhoneMessage message));

            Assert.AreEqual(HandSide.Left, message.Side);
        }

        [Test]
        public void GripAndTrigger_AreClamped()
        {
            string json = Valid.Replace("\"grip\":0.6", "\"grip\":1.7").Replace("\"trigger\":1", "\"trigger\":-0.2");

            Assert.IsTrue(PhoneMessage.TryParse(json, out PhoneMessage message));

            Assert.AreEqual(1f, message.Grip, 1e-5f);
            Assert.AreEqual(0f, message.Trigger, 1e-5f);
        }

        [Test]
        public void NonUnitQuaternion_IsNormalised()
        {
            string json = Valid.Replace("[0,0,0,1]", "[0,0,0,2]");

            Assert.IsTrue(PhoneMessage.TryParse(json, out PhoneMessage message));

            Assert.AreEqual(1f, message.WebXrRotation.w, 1e-5f);
        }

        [TestCase("not json")]
        [TestCase("")]
        [TestCase(null)]
        [TestCase("{}")]
        public void Garbage_IsRejected(string json)
        {
            Assert.IsFalse(PhoneMessage.TryParse(json, out PhoneMessage message));
            Assert.IsNull(message);
        }

        [Test]
        public void UnknownHand_IsRejected()
        {
            Assert.IsFalse(PhoneMessage.TryParse(Valid.Replace("\"right\"", "\"middle\""), out _));
        }

        [Test]
        public void WrongArrayLengths_AreRejected()
        {
            Assert.IsFalse(PhoneMessage.TryParse(Valid.Replace("[0.1,1.2,-0.3]", "[0.1,1.2]"), out _));
            Assert.IsFalse(PhoneMessage.TryParse(Valid.Replace("[0,0,0,1]", "[0,0,1]"), out _));
        }

        [Test]
        public void ZeroQuaternion_IsRejected()
        {
            Assert.IsFalse(PhoneMessage.TryParse(Valid.Replace("[0,0,0,1]", "[0,0,0,0]"), out _));
        }

        [Test]
        public void MissingSession_IsRejected()
        {
            Assert.IsFalse(PhoneMessage.TryParse(Valid.Replace("\"s\":\"abc\",", string.Empty), out _));
        }

        [Test]
        public void PeekHand_FindsTheHandWithoutParsing()
        {
            Assert.AreEqual(HandSide.Left, PhoneMessage.PeekHand(Valid.Replace("\"right\"", "\"left\"")));
            Assert.AreEqual(HandSide.Right, PhoneMessage.PeekHand(Valid));
            Assert.AreEqual(HandSide.None, PhoneMessage.PeekHand("{\"hand\":\"x\"}"));
            Assert.AreEqual(HandSide.None, PhoneMessage.PeekHand(null));
        }
    }
}
