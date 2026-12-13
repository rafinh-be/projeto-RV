using NUnit.Framework;

namespace Drumset.Tests
{
    public class HoldRegistryTests
    {
        private const int Stick = 7;
        private const int Left = 1;
        private const int Right = 2;

        [Test]
        public void SecondHand_CannotClaimHeldStick()
        {
            var registry = new HoldRegistry();
            Assert.IsTrue(registry.TryClaim(Stick, Left));
            Assert.IsFalse(registry.TryClaim(Stick, Right));
            Assert.IsTrue(registry.IsHeld(Stick));
        }

        [Test]
        public void ReleaseByNonHolder_DoesNothing()
        {
            var registry = new HoldRegistry();
            registry.TryClaim(Stick, Left);
            registry.Release(Stick, Right);
            Assert.IsTrue(registry.IsHeld(Stick));
        }

        [Test]
        public void AfterHolderReleases_OtherHandCanClaim()
        {
            var registry = new HoldRegistry();
            registry.TryClaim(Stick, Left);
            registry.Release(Stick, Left);
            Assert.IsFalse(registry.IsHeld(Stick));
            Assert.IsTrue(registry.TryClaim(Stick, Right));
        }

        [Test]
        public void SameHandReclaim_IsAllowed()
        {
            var registry = new HoldRegistry();
            registry.TryClaim(Stick, Left);
            Assert.IsTrue(registry.TryClaim(Stick, Left));
        }
    }
}
