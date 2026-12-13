using NUnit.Framework;

namespace Drumset.Tests
{
    public class StickRecallTests
    {
        [Test]
        public void RestingFarFromHome_RecallsAfterRestSeconds()
        {
            var recall = new StickRecall(2f, 0.75f, 0.05f);
            Assert.IsFalse(recall.Update(false, 0f, 2f, 0.5f));
            Assert.IsFalse(recall.Update(false, 0f, 2f, 0.5f));
            Assert.IsFalse(recall.Update(false, 0f, 2f, 0.5f));
            Assert.IsTrue(recall.Update(false, 0f, 2f, 0.5f));
        }

        [Test]
        public void Movement_ResetsTheTimer()
        {
            var recall = new StickRecall(2f, 0.75f, 0.05f);
            recall.Update(false, 0f, 2f, 1.5f);
            Assert.IsFalse(recall.Update(false, 1f, 2f, 0.1f)); // moving
            Assert.IsFalse(recall.Update(false, 0f, 2f, 1.5f)); // timer restarted
        }

        [Test]
        public void HeldStick_IsNeverRecalled()
        {
            var recall = new StickRecall(2f, 0.75f, 0.05f);
            Assert.IsFalse(recall.Update(true, 0f, 2f, 5f));
        }

        [Test]
        public void NearHome_IsNeverRecalled()
        {
            var recall = new StickRecall(2f, 0.75f, 0.05f);
            Assert.IsFalse(recall.Update(false, 0f, 0.3f, 5f));
        }

        [Test]
        public void ZeroOrNegativeDt_DoesNotAccumulate()
        {
            var recall = new StickRecall(2f, 0.75f, 0.05f);
            Assert.IsFalse(recall.Update(false, 0f, 2f, 0f));
            Assert.IsFalse(recall.Update(false, 0f, 2f, -3f));
            Assert.IsFalse(recall.Update(false, 0f, 2f, 1f));
        }
    }
}
