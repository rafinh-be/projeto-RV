using NUnit.Framework;

namespace Drumset.Tests
{
    public class MetronomeClockTests
    {
        private readonly double[] _times = new double[8];
        private readonly int[] _indices = new int[8];

        [Test]
        public void NotRunning_ReturnsNothing()
        {
            var clock = new MetronomeClock();
            Assert.AreEqual(0, clock.Collect(0, 1, 120f, _times, _indices));
        }

        [Test]
        public void FirstBeat_IsScheduledInsideTheLookahead()
        {
            var clock = new MetronomeClock();
            clock.Start(10.0);

            int count = clock.Collect(9.95, 0.1, 120f, _times, _indices);

            Assert.AreEqual(1, count);
            Assert.AreEqual(10.0, _times[0], 1e-9);
            Assert.AreEqual(0, _indices[0]);
        }

        [Test]
        public void BeatsAreSpacedByTheTempo()
        {
            var clock = new MetronomeClock();
            clock.Start(0.0);

            int count = clock.Collect(0.0, 1.6, 120f, _times, _indices);

            Assert.AreEqual(4, count); // 0, 0.5, 1.0, 1.5
            Assert.AreEqual(0.5, _times[1], 1e-9);
            Assert.AreEqual(1.5, _times[3], 1e-9);
            Assert.AreEqual(3, _indices[3]);
        }

        [Test]
        public void NothingDue_ReturnsZero_AndDoesNotRepeatBeats()
        {
            var clock = new MetronomeClock();
            clock.Start(0.0);
            clock.Collect(0.0, 0.1, 120f, _times, _indices);

            Assert.AreEqual(0, clock.Collect(0.1, 0.1, 120f, _times, _indices));
            Assert.AreEqual(1, clock.Collect(0.45, 0.1, 120f, _times, _indices));
            Assert.AreEqual(1, _indices[0]);
        }

        [Test]
        public void SlowerTempo_ScalesWhatIsLeftOfTheCurrentBeat()
        {
            var clock = new MetronomeClock();
            clock.Start(0.0);
            clock.Collect(0.0, 0.1, 120f, _times, _indices); // beat 0 at 0.0, next would be 0.5

            // At 0.3 the tempo halves (60 BPM). The 0.2 s still to come doubles, so the next beat is at 0.7.
            Assert.AreEqual(0, clock.Collect(0.3, 0.1, 60f, _times, _indices));
            Assert.AreEqual(1, clock.Collect(0.65, 0.1, 60f, _times, _indices));
            Assert.AreEqual(0.7, _times[0], 1e-9);
            Assert.AreEqual(1, _indices[0]);
        }

        [Test]
        public void FasterTempo_DoesNotSkipABeat()
        {
            var clock = new MetronomeClock();
            clock.Start(10.0);
            Assert.AreEqual(1, clock.Collect(9.9, 0.2, 60f, _times, _indices)); // beat 0 at 10.0, next would be 11.0

            // At 10.6 the tempo doubles (120 BPM). The 0.4 s still to come halves, so the next beat is at 10.8.
            Assert.AreEqual(0, clock.Collect(10.6, 0.1, 120f, _times, _indices));
            Assert.AreEqual(1, clock.Collect(10.75, 0.1, 120f, _times, _indices));
            Assert.AreEqual(10.8, _times[0], 1e-9);
            Assert.AreEqual(1, _indices[0]); // no skipped index, so the accent stays where it was
        }

        [Test]
        public void TempoChange_WhenTheNextBeatIsAlreadyScheduled_FollowsItAtTheNewSpacing()
        {
            var clock = new MetronomeClock();
            clock.Start(10.0);
            clock.Collect(9.9, 0.2, 60f, _times, _indices); // beat 0 scheduled at 10.0

            Assert.AreEqual(0, clock.Collect(9.95, 0.2, 120f, _times, _indices));
            Assert.AreEqual(1, clock.Collect(10.4, 0.2, 120f, _times, _indices));
            Assert.AreEqual(10.5, _times[0], 1e-9);
            Assert.AreEqual(1, _indices[0]);
        }

        [Test]
        public void ContinuousTempoSweep_KeepsIndicesConsecutiveAndTimesIncreasing()
        {
            var clock = new MetronomeClock();
            clock.Start(0.0);

            int expectedIndex = 0;
            double lastTime = -1.0;
            double now = 0.0;
            for (int step = 0; step < 600; step++)
            {
                now += 0.016;
                float bpm = 80f + 60f * (float)System.Math.Sin(step * 0.07);

                int count = clock.Collect(now, 0.1, bpm, _times, _indices);
                for (int i = 0; i < count; i++)
                {
                    Assert.AreEqual(expectedIndex, _indices[i], "index at step " + step);
                    Assert.Greater(_times[i], lastTime, "time at step " + step);
                    expectedIndex++;
                    lastTime = _times[i];
                }
            }
            Assert.Greater(expectedIndex, 10);
        }

        [Test]
        public void StopThenStart_RestartsAtIndexZero()
        {
            var clock = new MetronomeClock();
            clock.Start(0.0);
            clock.Collect(0.0, 2.0, 120f, _times, _indices);
            clock.Stop();
            Assert.IsFalse(clock.Running);

            clock.Start(50.0);
            int count = clock.Collect(49.95, 0.1, 120f, _times, _indices);

            Assert.AreEqual(1, count);
            Assert.AreEqual(50.0, _times[0], 1e-9);
            Assert.AreEqual(0, _indices[0]);
        }

        [Test]
        public void ArrayBound_IsRespected_AndRemainingBeatsComeNextCall()
        {
            var clock = new MetronomeClock();
            clock.Start(0.0);
            var times = new double[2];
            var indices = new int[2];

            Assert.AreEqual(2, clock.Collect(0.0, 10.0, 120f, times, indices));
            Assert.AreEqual(1, indices[1]);

            Assert.AreEqual(2, clock.Collect(0.0, 10.0, 120f, times, indices));
            Assert.AreEqual(2, indices[0]);
            Assert.AreEqual(3, indices[1]);
        }

        [Test]
        public void FarBehind_SkipsPastBeatsInsteadOfBursting_KeepingNumberingAligned()
        {
            var clock = new MetronomeClock();
            clock.Start(0.0);

            Assert.AreEqual(0, clock.Collect(100.0, 0.1, 120f, _times, _indices));
            Assert.AreEqual(1, clock.Collect(100.45, 0.1, 120f, _times, _indices));
            Assert.AreEqual(100.5, _times[0], 1e-9);
            Assert.AreEqual(201, _indices[0]);
        }

        [Test]
        public void NullArrays_ReturnZero()
        {
            var clock = new MetronomeClock();
            clock.Start(0.0);
            Assert.AreEqual(0, clock.Collect(0.0, 1.0, 120f, null, null));
        }
    }
}
