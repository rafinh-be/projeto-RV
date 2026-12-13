using NUnit.Framework;

namespace Drumset.Tests
{
    public class PatternSchedulerTests
    {
        private static DemoEvent At(float beat)
        {
            return new DemoEvent(beat, DrumPiece.Snare, HandSide.Left, 1f);
        }

        // ---- Due ----

        [Test]
        public void Due_EmptyOrInvertedWindow_ReturnsZero()
        {
            var events = new[] { At(1f) };
            var found = new int[8];
            Assert.AreEqual(0, PatternScheduler.Due(events, 4f, 2.0, 2.0, found));
            Assert.AreEqual(0, PatternScheduler.Due(events, 4f, 3.0, 2.0, found));
            Assert.AreEqual(0, PatternScheduler.Due(new DemoEvent[0], 4f, 0.0, 4.0, found));
        }

        [Test]
        public void Due_SingleEventInsideTheWindow()
        {
            var found = new int[8];
            int count = PatternScheduler.Due(new[] { At(1f) }, 4f, 0.5, 1.5, found);
            Assert.AreEqual(1, count);
            Assert.AreEqual(0, found[0]);
        }

        [Test]
        public void Due_WindowStartIsInclusive_WindowEndIsExclusive()
        {
            var found = new int[8];
            Assert.AreEqual(1, PatternScheduler.Due(new[] { At(1f) }, 4f, 1.0, 1.5, found));
            Assert.AreEqual(0, PatternScheduler.Due(new[] { At(1f) }, 4f, 0.5, 1.0, found));
        }

        [Test]
        public void Due_ConsecutiveWindows_NeverDoubleOrMiss()
        {
            var events = new[] { At(0f), At(1.5f), At(3f) };
            var found = new int[8];
            int total = 0;
            double from = 0.0;
            for (int step = 0; step < 100; step++)
            {
                double to = from + 0.37;
                total += PatternScheduler.Due(events, 4f, from, to, found);
                from = to;
            }
            // 100 * 0.37 = 37 beats = 9 full loops (36 beats) of 3 events, plus events in [36, 37): beat 36.
            Assert.AreEqual(9 * 3 + 1, total);
        }

        [Test]
        public void Due_WindowAcrossTheLoopBoundary()
        {
            var events = new[] { At(0f), At(3.5f) };
            var found = new int[8];
            int count = PatternScheduler.Due(events, 4f, 3.4, 4.1, found);
            Assert.AreEqual(2, count); // 3.5 and the repeat of 0 at 4.0
        }

        [Test]
        public void Due_LaterLoops()
        {
            var found = new int[8];
            Assert.AreEqual(1, PatternScheduler.Due(new[] { At(1f) }, 4f, 400.5, 401.5, found));
        }

        [Test]
        public void Due_RespectsTheOutputBound()
        {
            var events = new[] { At(0f), At(0.1f), At(0.2f), At(0.3f) };
            var found = new int[2];
            Assert.AreEqual(2, PatternScheduler.Due(events, 4f, 0.0, 1.0, found));
        }

        [Test]
        public void Due_BadLoopLength_ReturnsZero()
        {
            var found = new int[4];
            Assert.AreEqual(0, PatternScheduler.Due(new[] { At(0f) }, 0f, 0.0, 1.0, found));
            Assert.AreEqual(0, PatternScheduler.Due(new[] { At(0f) }, float.NaN, 0.0, 1.0, found));
        }

        // ---- Neighbors ----

        private static readonly DemoEvent[] Hand = { At(0f), At(1f), At(3f) };

        private static void Check(
            DemoEvent[] events, double beat, int prev, double prevBeat, int next, double nextBeat, float loop = 4f)
        {
            PatternScheduler.Neighbors(
                events, loop, beat, out int p, out double pb, out int n, out double nb);
            Assert.AreEqual(prev, p, "prev index at " + beat);
            Assert.AreEqual(prevBeat, pb, 1e-9, "prev beat at " + beat);
            Assert.AreEqual(next, n, "next index at " + beat);
            Assert.AreEqual(nextBeat, nb, 1e-9, "next beat at " + beat);
        }

        [Test]
        public void Neighbors_InTheMiddle()
        {
            Check(Hand, 0.5, 0, 0.0, 1, 1.0);
        }

        [Test]
        public void Neighbors_AtAnExactBeat_PreviousIsThatBeat()
        {
            Check(Hand, 1.0, 1, 1.0, 2, 3.0);
        }

        [Test]
        public void Neighbors_WrapsToTheNextLoop()
        {
            Check(Hand, 3.5, 2, 3.0, 0, 4.0);
        }

        [Test]
        public void Neighbors_InLaterLoops()
        {
            Check(Hand, 4.5, 0, 4.0, 1, 5.0);
        }

        [Test]
        public void Neighbors_BeforeTheFirstEvent_UsesThePreviousLoop()
        {
            var events = new[] { At(1f), At(3f) };
            Check(events, 0.5, 1, -1.0, 0, 1.0);
        }

        [Test]
        public void Neighbors_SingleEvent()
        {
            Check(new[] { At(2f) }, 3.0, 0, 2.0, 0, 6.0);
        }

        [Test]
        public void Neighbors_EmptyList_ReturnsMinusOne()
        {
            Check(new DemoEvent[0], 1.0, -1, 0.0, -1, 0.0);
        }
    }
}
