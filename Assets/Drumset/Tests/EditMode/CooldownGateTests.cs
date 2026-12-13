using NUnit.Framework;

namespace Drumset.Tests
{
    public class CooldownGateTests
    {
        [Test]
        public void SameKey_BlockedInsideWindow_AllowedAfter()
        {
            var gate = new CooldownGate(0.08f);
            Assert.IsTrue(gate.TryPass(1, 0f));
            Assert.IsFalse(gate.TryPass(1, 0.05f));
            Assert.IsTrue(gate.TryPass(1, 0.09f));
        }

        [Test]
        public void DifferentKeys_AreIndependent()
        {
            var gate = new CooldownGate(0.08f);
            Assert.IsTrue(gate.TryPass(1, 0f));
            Assert.IsTrue(gate.TryPass(2, 0.05f));
        }
    }
}
