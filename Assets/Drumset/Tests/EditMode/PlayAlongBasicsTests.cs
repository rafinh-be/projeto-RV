using NUnit.Framework;

namespace Drumset.Tests
{
    public class PlayAlongBasicsTests
    {
        private static DemoEvent E(float beat, DrumPiece piece)
        {
            return new DemoEvent(beat, piece, HandSide.None, 1f);
        }

        private static DemoSong Song(float length, params DemoEvent[] events)
        {
            return new DemoSong("test", 120f, length, events);
        }

        [TestCase(0f, PlayGrade.Perfect)]
        [TestCase(45f, PlayGrade.Perfect)]
        [TestCase(-45f, PlayGrade.Perfect)]
        [TestCase(45.1f, PlayGrade.Good)]
        [TestCase(90f, PlayGrade.Good)]
        [TestCase(90.1f, PlayGrade.Ok)]
        [TestCase(-130f, PlayGrade.Ok)]
        [TestCase(130.1f, PlayGrade.Miss)]
        [TestCase(float.NaN, PlayGrade.Miss)]
        public void Classify_UsesTheDefaultWindows(float offsetMs, PlayGrade expected)
        {
            Assert.AreEqual(expected, PlayAlongWindows.Default.Classify(offsetMs));
        }

        [Test]
        public void Build_RepeatsTheSongAfterTheCountIn_AndSortsByBeat()
        {
            DemoSong song = Song(4f, E(0f, DrumPiece.Kick), E(1f, DrumPiece.Snare), E(0.5f, DrumPiece.HiHat));

            PlayTarget[] targets = PlayAlongTargets.Build(song, 2, 4f);

            float[] beats = { 4f, 4.5f, 5f, 8f, 8.5f, 9f };
            DrumPiece[] pieces =
            {
                DrumPiece.Kick, DrumPiece.HiHat, DrumPiece.Snare, DrumPiece.Kick, DrumPiece.HiHat, DrumPiece.Snare
            };
            Assert.AreEqual(6, targets.Length);
            for (int i = 0; i < 6; i++)
            {
                Assert.AreEqual(beats[i], targets[i].Beat, 1e-5f);
                Assert.AreEqual(pieces[i], targets[i].Piece);
            }
        }

        [Test]
        public void Build_TiesGoByDrumOrder()
        {
            DemoSong song = Song(4f, E(0f, DrumPiece.Kick), E(0f, DrumPiece.Snare));

            PlayTarget[] targets = PlayAlongTargets.Build(song, 1, 0f);

            Assert.AreEqual(DrumPiece.Snare, targets[0].Piece);
            Assert.AreEqual(DrumPiece.Kick, targets[1].Piece);
        }

        [Test]
        public void Build_ClampsLoopsAndCountIn()
        {
            DemoSong song = Song(4f, E(0f, DrumPiece.Kick));

            Assert.AreEqual(1, PlayAlongTargets.Build(song, 0, 0f).Length);
            Assert.AreEqual(8, PlayAlongTargets.Build(song, 99, 0f).Length);
            Assert.AreEqual(0f, PlayAlongTargets.Build(song, 1, -3f)[0].Beat, 1e-5f);
            Assert.AreEqual(0f, PlayAlongTargets.Build(song, 1, float.NaN)[0].Beat, 1e-5f);
        }

        [Test]
        public void Build_NullSong_IsEmpty()
        {
            Assert.AreEqual(0, PlayAlongTargets.Build(null, 4, 4f).Length);
            Assert.AreEqual(0f, PlayAlongTargets.TotalBeats(null, 4, 4f), 1e-5f);
        }

        [Test]
        public void TotalBeats_IsCountInPlusEveryPass()
        {
            DemoSong song = Song(4f, E(0f, DrumPiece.Kick));

            Assert.AreEqual(12f, PlayAlongTargets.TotalBeats(song, 2, 4f), 1e-5f);
        }

        [TestCase(1.0f, "S")]
        [TestCase(0.95f, "S")]
        [TestCase(0.949f, "A")]
        [TestCase(0.85f, "A")]
        [TestCase(0.70f, "B")]
        [TestCase(0.50f, "C")]
        [TestCase(0.49f, "D")]
        [TestCase(float.NaN, "D")]
        public void Letter_UsesTheThresholds(float accuracy, string expected)
        {
            Assert.AreEqual(expected, PlayAlongGrades.Letter(accuracy));
        }

        [Test]
        public void Progress_RunsFromZeroToOneOverTheLead()
        {
            Assert.AreEqual(0.0, PlayAlongCue.Progress(10.0, 8.0, 2f), 1e-9);
            Assert.AreEqual(0.5, PlayAlongCue.Progress(10.0, 9.0, 2f), 1e-9);
            Assert.AreEqual(1.0, PlayAlongCue.Progress(10.0, 10.0, 2f), 1e-9);
            Assert.AreEqual(-0.5, PlayAlongCue.Progress(10.0, 7.0, 2f), 1e-9);
            Assert.AreEqual(0.0, PlayAlongCue.Progress(10.0, 9.0, 0f), 1e-9);
        }

        [TestCase(0.0, 2.2f)]
        [TestCase(0.5, 1.6f)]
        [TestCase(1.0, 1.0f)]
        [TestCase(-1.0, 2.2f)]
        [TestCase(2.0, 1.0f)]
        [TestCase(double.NaN, 2.2f)]
        public void RingScale_ShrinksAndIsClamped(double progress, float expected)
        {
            Assert.AreEqual(expected, PlayAlongCue.RingScale(progress), 1e-5f);
        }
    }
}
