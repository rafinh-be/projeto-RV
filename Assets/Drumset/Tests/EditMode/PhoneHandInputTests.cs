using NUnit.Framework;

namespace Drumset.Tests
{
    public class PhoneHandInputTests
    {
        [SetUp]
        public void SetUp()
        {
            PhoneHandInput.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            PhoneHandInput.Clear();
        }

        [Test]
        public void Nothing_IsSetAtStart()
        {
            foreach (HandSide hand in new[] { HandSide.Left, HandSide.Right, HandSide.None })
            {
                Assert.IsNull(PhoneHandInput.Grip(hand));
                Assert.IsNull(PhoneHandInput.Trigger(hand));
                Assert.IsNull(PhoneHandInput.Pedal(hand));
            }
        }

        [Test]
        public void Set_StoresOneHandOnly()
        {
            PhoneHandInput.Set(HandSide.Left, 0.5f, 0.25f, true);

            Assert.AreEqual(0.5f, PhoneHandInput.Grip(HandSide.Left).Value, 1e-5f);
            Assert.AreEqual(0.25f, PhoneHandInput.Trigger(HandSide.Left).Value, 1e-5f);
            Assert.IsTrue(PhoneHandInput.Pedal(HandSide.Left).Value);
            Assert.IsNull(PhoneHandInput.Grip(HandSide.Right));
        }

        [Test]
        public void SetForNoHand_IsIgnored()
        {
            PhoneHandInput.Set(HandSide.None, 1f, 1f, true);

            Assert.IsNull(PhoneHandInput.Grip(HandSide.None));
            Assert.IsNull(PhoneHandInput.Grip(HandSide.Left));
            Assert.IsNull(PhoneHandInput.Grip(HandSide.Right));
        }

        [Test]
        public void ClearOneHand_LeavesTheOther()
        {
            PhoneHandInput.Set(HandSide.Left, 0.5f, 0f, false);
            PhoneHandInput.Set(HandSide.Right, 0.7f, 0f, false);

            PhoneHandInput.Clear(HandSide.Left);

            Assert.IsNull(PhoneHandInput.Grip(HandSide.Left));
            Assert.AreEqual(0.7f, PhoneHandInput.Grip(HandSide.Right).Value, 1e-5f);
        }

        [Test]
        public void ClearAll_ClearsBothHands()
        {
            PhoneHandInput.Set(HandSide.Left, 0.5f, 0f, false);
            PhoneHandInput.Set(HandSide.Right, 0.7f, 0f, false);

            PhoneHandInput.Clear();

            Assert.IsNull(PhoneHandInput.Grip(HandSide.Left));
            Assert.IsNull(PhoneHandInput.Grip(HandSide.Right));
        }

        [Test]
        public void Values_AreClamped()
        {
            PhoneHandInput.Set(HandSide.Left, 2f, -1f, false);

            Assert.AreEqual(1f, PhoneHandInput.Grip(HandSide.Left).Value, 1e-5f);
            Assert.AreEqual(0f, PhoneHandInput.Trigger(HandSide.Left).Value, 1e-5f);
        }

        [Test]
        public void NanValues_BecomeZero()
        {
            PhoneHandInput.Set(HandSide.Left, float.NaN, float.NaN, false);

            Assert.AreEqual(0f, PhoneHandInput.Grip(HandSide.Left).Value, 1e-5f);
            Assert.AreEqual(0f, PhoneHandInput.Trigger(HandSide.Left).Value, 1e-5f);
        }
    }
}
