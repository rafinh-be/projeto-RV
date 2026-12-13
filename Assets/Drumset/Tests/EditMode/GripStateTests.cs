using NUnit.Framework;

namespace Drumset.Tests
{
    public class GripStateTests
    {
        [Test]
        public void EngagesAtThreshold_ReleasesBelowLowerThreshold()
        {
            var state = new GripState();
            Assert.IsFalse(state.Update(0.29f));
            Assert.IsTrue(state.Update(0.31f));
            Assert.IsTrue(state.Update(0.25f));
            Assert.IsFalse(state.Update(0.19f));
        }

        [Test]
        public void Jitter_DoesNotFlap()
        {
            var state = new GripState();
            Assert.IsTrue(state.Update(0.31f));
            foreach (float value in new[] { 0.29f, 0.31f, 0.29f, 0.31f })
            {
                Assert.IsTrue(state.Update(value));
            }
        }

        [Test]
        public void NaN_KeepsCurrentState()
        {
            var state = new GripState();
            Assert.IsFalse(state.Update(float.NaN));
            state.Update(0.5f);
            Assert.IsTrue(state.Update(float.NaN));
        }
    }
}
