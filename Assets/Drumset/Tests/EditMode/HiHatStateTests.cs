using NUnit.Framework;

namespace Drumset.Tests
{
    public class HiHatStateTests
    {
        [Test]
        public void StartsOpen()
        {
            Assert.IsFalse(new HiHatState().IsClosed);
        }

        [Test]
        public void PressFromOpen_ChokesAndCloses()
        {
            var hat = new HiHatState();
            Assert.IsTrue(hat.SetPedal(true));
            Assert.IsTrue(hat.IsClosed);
        }

        [Test]
        public void PressWhenClosed_DoesNotChoke()
        {
            var hat = new HiHatState();
            hat.SetPedal(true);
            Assert.IsFalse(hat.SetPedal(true));
            Assert.IsTrue(hat.IsClosed);
        }

        [Test]
        public void Release_OpensWithoutChoke()
        {
            var hat = new HiHatState();
            hat.SetPedal(true);
            Assert.IsFalse(hat.SetPedal(false));
            Assert.IsFalse(hat.IsClosed);
        }

        [Test]
        public void RapidAlternation_DoesNotThrow_AndEndsInLastState()
        {
            var hat = new HiHatState();
            for (int i = 0; i < 1000; i++)
            {
                Assert.DoesNotThrow(() => hat.SetPedal(i % 2 == 0));
            }
            Assert.IsFalse(hat.IsClosed); // last call was i = 999, odd, so pedal up
        }
    }
}
