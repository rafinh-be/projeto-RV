using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Drumset.Tests
{
    public class GripInteractablesTests
    {
        private sealed class NullHold : IHandHold
        {
            public void Drag(Vector3 handPosition) { }
            public void Release() { }
        }

        private sealed class Stub : IGripInteractable
        {
            public bool Accept;
            public bool AcceptButNoHold;
            public int Calls;

            public bool TryBegin(HandSide hand, Vector3 handPosition, out IHandHold hold)
            {
                Calls++;
                hold = Accept ? new NullHold() : null;
                return Accept || AcceptButNoHold;
            }
        }

        [SetUp]
        public void SetUp()
        {
            GripInteractables.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            GripInteractables.Clear();
        }

        [Test]
        public void FirstAcceptingRegisteredItemWins()
        {
            var first = new Stub { Accept = true };
            var second = new Stub { Accept = true };
            GripInteractables.Register(first);
            GripInteractables.Register(second);

            bool ok = GripInteractables.TryBegin(
                HandSide.Left, Vector3.zero, null, out IHandHold hold, out IGripInteractable owner);

            Assert.IsTrue(ok);
            Assert.IsNotNull(hold);
            Assert.AreSame(first, owner);
            Assert.AreEqual(0, second.Calls);
        }

        [Test]
        public void BusyItemsAreSkipped_AndNextOneIsTried()
        {
            var first = new Stub { Accept = true };
            var second = new Stub { Accept = true };
            GripInteractables.Register(first);
            GripInteractables.Register(second);
            var busy = new HashSet<IGripInteractable> { first };

            bool ok = GripInteractables.TryBegin(
                HandSide.Right, Vector3.zero, busy, out IHandHold _, out IGripInteractable owner);

            Assert.IsTrue(ok);
            Assert.AreSame(second, owner);
            Assert.AreEqual(0, first.Calls);
        }

        [Test]
        public void NoneAccepting_ReturnsFalse()
        {
            GripInteractables.Register(new Stub { Accept = false });

            bool ok = GripInteractables.TryBegin(
                HandSide.Left, Vector3.zero, null, out IHandHold hold, out IGripInteractable owner);

            Assert.IsFalse(ok);
            Assert.IsNull(hold);
            Assert.IsNull(owner);
        }

        [Test]
        public void AcceptingWithoutAHold_IsTreatedAsNotAccepted()
        {
            GripInteractables.Register(new Stub { AcceptButNoHold = true });
            Assert.IsFalse(GripInteractables.TryBegin(
                HandSide.Left, Vector3.zero, null, out IHandHold _, out IGripInteractable _));
        }

        [Test]
        public void UnregisteredItemsAreNeverAsked()
        {
            var item = new Stub { Accept = true };
            GripInteractables.Register(item);
            GripInteractables.Unregister(item);

            Assert.IsFalse(GripInteractables.TryBegin(
                HandSide.Left, Vector3.zero, null, out IHandHold _, out IGripInteractable _));
            Assert.AreEqual(0, item.Calls);
        }

        [Test]
        public void RegisteringTwice_DoesNotDuplicate()
        {
            var item = new Stub { Accept = false };
            GripInteractables.Register(item);
            GripInteractables.Register(item);

            GripInteractables.TryBegin(
                HandSide.Left, Vector3.zero, null, out IHandHold _, out IGripInteractable _);
            Assert.AreEqual(1, item.Calls);
        }
    }
}
