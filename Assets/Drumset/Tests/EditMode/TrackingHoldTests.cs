using NUnit.Framework;

namespace Drumset.Tests
{
    public class TrackingHoldTests
    {
        [Test]
        public void NeverTracked_IsNotUsable()
        {
            var hold = new TrackingHold();

            Assert.IsFalse(hold.Update(false, 0f, 0.5f));
            Assert.IsFalse(hold.Update(false, 10f, 0.5f));
        }

        [Test]
        public void Tracked_IsUsable()
        {
            var hold = new TrackingHold();

            Assert.IsTrue(hold.Update(true, 1f, 0.5f));
        }

        [Test]
        public void ShortLoss_IsBridged()
        {
            var hold = new TrackingHold();
            hold.Update(true, 1f, 0.5f);

            Assert.IsTrue(hold.Update(false, 1.3f, 0.5f));
            Assert.IsTrue(hold.Update(false, 1.5f, 0.5f));
        }

        [Test]
        public void LongLoss_IsNotBridged()
        {
            var hold = new TrackingHold();
            hold.Update(true, 1f, 0.5f);

            Assert.IsFalse(hold.Update(false, 1.51f, 0.5f));
        }

        [Test]
        public void TrackingAgain_RestartsTheHold()
        {
            var hold = new TrackingHold();
            hold.Update(true, 1f, 0.5f);
            hold.Update(false, 2f, 0.5f);

            Assert.IsTrue(hold.Update(true, 2.1f, 0.5f));
            Assert.IsTrue(hold.Update(false, 2.4f, 0.5f));
        }

        [Test]
        public void Reset_ForgetsTheLastGoodTime()
        {
            var hold = new TrackingHold();
            hold.Update(true, 1f, 0.5f);

            hold.Reset();

            Assert.IsFalse(hold.Update(false, 1.1f, 0.5f));
        }
    }
}
