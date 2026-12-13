using NUnit.Framework;

namespace Drumset.Tests
{
    public class PhonePedalEdgesTests
    {
        [Test]
        public void PressThenHoldThenRelease_GivesOneEdgeEach()
        {
            var edges = new PhonePedalEdges();

            edges.Update(true, out bool pressed, out bool released);
            Assert.IsTrue(pressed);
            Assert.IsFalse(released);

            edges.Update(true, out pressed, out released);
            Assert.IsFalse(pressed);
            Assert.IsFalse(released);

            edges.Update(false, out pressed, out released);
            Assert.IsFalse(pressed);
            Assert.IsTrue(released);

            edges.Update(false, out pressed, out released);
            Assert.IsFalse(pressed);
            Assert.IsFalse(released);
        }

        [Test]
        public void PhoneGoneWhileDown_CountsAsRelease()
        {
            var edges = new PhonePedalEdges();
            edges.Update(true, out _, out _);

            edges.Update(null, out bool pressed, out bool released);

            Assert.IsFalse(pressed);
            Assert.IsTrue(released);
        }

        [Test]
        public void NoPhoneAndUpFromFresh_GiveNothing()
        {
            var edges = new PhonePedalEdges();

            edges.Update(null, out bool pressed, out bool released);
            Assert.IsFalse(pressed);
            Assert.IsFalse(released);

            edges.Update(false, out pressed, out released);
            Assert.IsFalse(pressed);
            Assert.IsFalse(released);
        }
    }
}
