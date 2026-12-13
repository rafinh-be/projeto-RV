using System.Collections.Generic;
using NUnit.Framework;

namespace Drumset.Tests
{
    public class EntryPickerTests
    {
        [Test]
        public void PicksClosestCandidate()
        {
            bool found = EntryPicker.TryPick(
                new HashSet<int>(), new[] { 10, 20 }, new[] { 0.5f, 0.2f }, 2, out int id);
            Assert.IsTrue(found);
            Assert.AreEqual(20, id);
        }

        [Test]
        public void SkipsPadsAlreadyInside()
        {
            bool found = EntryPicker.TryPick(
                new HashSet<int> { 20 }, new[] { 10, 20 }, new[] { 0.5f, 0.2f }, 2, out int id);
            Assert.IsTrue(found);
            Assert.AreEqual(10, id);
        }

        [Test]
        public void AllInside_FindsNothing()
        {
            bool found = EntryPicker.TryPick(
                new HashSet<int> { 10, 20 }, new[] { 10, 20 }, new[] { 0f, 0f }, 2, out int _);
            Assert.IsFalse(found);
        }

        [Test]
        public void NoCandidates_FindsNothing()
        {
            Assert.IsFalse(EntryPicker.TryPick(new HashSet<int>(), new int[4], new float[4], 0, out int _));
        }

        [Test]
        public void OverlapOnlyCandidate_IsUsedWhenNoSweepHit()
        {
            bool found = EntryPicker.TryPick(
                new HashSet<int>(), new[] { 30 }, new[] { float.MaxValue }, 1, out int id);
            Assert.IsTrue(found);
            Assert.AreEqual(30, id);
        }

        [Test]
        public void MovingFromInsideOnePadIntoAnother_PicksTheNewOne()
        {
            // Inside pad 10 last step; this step the sweep reports 10 at distance 0 and the new pad 20 ahead.
            bool found = EntryPicker.TryPick(
                new HashSet<int> { 10 }, new[] { 10, 20 }, new[] { 0f, 0.05f }, 2, out int id);
            Assert.IsTrue(found);
            Assert.AreEqual(20, id);
        }

        [Test]
        public void ZeroIdIsAValidPad()
        {
            bool found = EntryPicker.TryPick(new HashSet<int>(), new[] { 0 }, new[] { 0.1f }, 1, out int id);
            Assert.IsTrue(found);
            Assert.AreEqual(0, id);
        }
    }
}
