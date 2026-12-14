using NUnit.Framework;

namespace Drumset.Tests
{
    public class PlayAlongScorerTests
    {
        private const float Bpm = 60f; // one beat is 1000 ms, so 0.02 of a beat is 20 ms

        private static PlayAlongScorer Scorer(params PlayTarget[] targets)
        {
            return new PlayAlongScorer(targets, PlayAlongWindows.Default);
        }

        private static PlayAlongScorer BasicScorer()
        {
            return Scorer(
                new PlayTarget(4f, DrumPiece.Snare),
                new PlayTarget(5f, DrumPiece.Snare),
                new PlayTarget(6f, DrumPiece.Kick));
        }

        [Test]
        public void OnTimeHit_IsPerfect()
        {
            PlayAlongScorer scorer = BasicScorer();

            HitResult result = scorer.OnHit(DrumPiece.Snare, 4.02, Bpm);

            Assert.IsTrue(result.Matched);
            Assert.AreEqual(0, result.TargetIndex);
            Assert.AreEqual(PlayGrade.Perfect, result.Grade);
            Assert.AreEqual(20f, result.OffsetMs, 0.01f);
            Assert.AreEqual(100, scorer.Score);
            Assert.AreEqual(1, scorer.Combo);
            Assert.AreEqual(1, scorer.Perfects);
        }

        [Test]
        public void EarlyHit_MatchesTheNearerTarget()
        {
            PlayAlongScorer scorer = BasicScorer();

            HitResult result = scorer.OnHit(DrumPiece.Snare, 4.95, Bpm);

            Assert.IsTrue(result.Matched);
            Assert.AreEqual(1, result.TargetIndex);
            Assert.AreEqual(PlayGrade.Good, result.Grade);
            Assert.AreEqual(-50f, result.OffsetMs, 0.01f);
            Assert.AreEqual(70, scorer.Score);
        }

        [Test]
        public void WrongDrum_IsAnExtraAndCostsNothing()
        {
            PlayAlongScorer scorer = BasicScorer();

            HitResult result = scorer.OnHit(DrumPiece.Kick, 4.0, Bpm);

            Assert.IsFalse(result.Matched);
            Assert.AreEqual(1, scorer.Extras);
            Assert.AreEqual(0, scorer.Score);
            Assert.AreEqual(0, scorer.Combo);
        }

        [Test]
        public void WindowEdges_OkInsideAndNothingOutside()
        {
            PlayAlongScorer scorer = BasicScorer();

            HitResult ok = scorer.OnHit(DrumPiece.Snare, 4.12, Bpm);
            Assert.IsTrue(ok.Matched);
            Assert.AreEqual(PlayGrade.Ok, ok.Grade);
            Assert.AreEqual(40, scorer.Score);

            PlayAlongScorer other = BasicScorer();
            Assert.IsFalse(other.OnHit(DrumPiece.Snare, 4.14, Bpm).Matched);
        }

        [Test]
        public void TwoCloseTargets_TheNearestWinsFirst()
        {
            PlayAlongScorer scorer = Scorer(new PlayTarget(4f, DrumPiece.Snare), new PlayTarget(4.1f, DrumPiece.Snare));

            HitResult first = scorer.OnHit(DrumPiece.Snare, 4.06, Bpm);
            Assert.AreEqual(1, first.TargetIndex);
            Assert.AreEqual(PlayGrade.Perfect, first.Grade);

            HitResult second = scorer.OnHit(DrumPiece.Snare, 4.06, Bpm);
            Assert.AreEqual(0, second.TargetIndex);
            Assert.AreEqual(PlayGrade.Good, second.Grade);
        }

        [Test]
        public void OneTarget_CannotBeMatchedTwice()
        {
            PlayAlongScorer scorer = Scorer(new PlayTarget(4f, DrumPiece.Snare));

            Assert.IsTrue(scorer.OnHit(DrumPiece.Snare, 4.0, Bpm).Matched);
            Assert.IsFalse(scorer.OnHit(DrumPiece.Snare, 4.0, Bpm).Matched);
            Assert.AreEqual(1, scorer.Extras);
        }

        [Test]
        public void Advance_MissesATargetOnlyOncePastTheWindow()
        {
            PlayAlongScorer scorer = Scorer(new PlayTarget(4f, DrumPiece.Snare));

            Assert.AreEqual(0, scorer.Advance(4.1, Bpm));
            Assert.AreEqual(1, scorer.Advance(4.14, Bpm));
            Assert.AreEqual(0, scorer.Advance(4.5, Bpm));

            Assert.AreEqual(1, scorer.Misses);
            Assert.AreEqual(1, scorer.Resolved);
            Assert.IsTrue(scorer.Finished);
        }

        [Test]
        public void AMiss_BreaksTheCombo()
        {
            PlayAlongScorer scorer = Scorer(
                new PlayTarget(1f, DrumPiece.Snare),
                new PlayTarget(2f, DrumPiece.Snare),
                new PlayTarget(3f, DrumPiece.Snare));
            scorer.OnHit(DrumPiece.Snare, 1.0, Bpm);
            scorer.OnHit(DrumPiece.Snare, 2.0, Bpm);

            scorer.Advance(3.2, Bpm);

            Assert.AreEqual(0, scorer.Combo);
            Assert.AreEqual(2, scorer.MaxCombo);
            Assert.AreEqual(1, scorer.Misses);
        }

        [Test]
        public void ComboMultiplier_RisesEveryTenHitsAndCapsAtFour()
        {
            var targets = new PlayTarget[35];
            for (int i = 0; i < targets.Length; i++) targets[i] = new PlayTarget(i, DrumPiece.Snare);
            PlayAlongScorer scorer = Scorer(targets);

            for (int i = 0; i < 35; i++) scorer.OnHit(DrumPiece.Snare, i, Bpm);

            // 10 hits x100, 10 x200, 10 x300, 5 x400.
            Assert.AreEqual(8000, scorer.Score);
            Assert.AreEqual(35, scorer.Combo);
            Assert.AreEqual(35, scorer.MaxCombo);
        }

        [Test]
        public void Accuracy_WeightsTheGrades()
        {
            PlayAlongScorer scorer = Scorer(
                new PlayTarget(0f, DrumPiece.Snare),
                new PlayTarget(10f, DrumPiece.Snare),
                new PlayTarget(20f, DrumPiece.Snare),
                new PlayTarget(30f, DrumPiece.Snare));

            scorer.OnHit(DrumPiece.Snare, 0.0, Bpm);
            scorer.OnHit(DrumPiece.Snare, 10.06, Bpm);
            scorer.OnHit(DrumPiece.Snare, 20.12, Bpm);
            scorer.Advance(31.0, Bpm);

            Assert.AreEqual(1, scorer.Perfects);
            Assert.AreEqual(1, scorer.Goods);
            Assert.AreEqual(1, scorer.Oks);
            Assert.AreEqual(1, scorer.Misses);
            Assert.AreEqual(0.525f, scorer.Accuracy, 1e-5f);
        }

        [Test]
        public void Upcoming_ListsTheDrumsUnresolvedNotesDueSoon()
        {
            PlayAlongScorer scorer = Scorer(
                new PlayTarget(4f, DrumPiece.Snare),
                new PlayTarget(5f, DrumPiece.Snare),
                new PlayTarget(5f, DrumPiece.Kick),
                new PlayTarget(8f, DrumPiece.Snare));
            var output = new int[4];

            int snares = scorer.Upcoming(DrumPiece.Snare, 3.5, 2f, output);
            Assert.AreEqual(2, snares);
            Assert.AreEqual(0, output[0]);
            Assert.AreEqual(1, output[1]);

            int kicks = scorer.Upcoming(DrumPiece.Kick, 3.5, 2f, output);
            Assert.AreEqual(1, kicks);
            Assert.AreEqual(2, output[0]);

            scorer.OnHit(DrumPiece.Snare, 4.0, Bpm);
            Assert.AreEqual(1, scorer.Upcoming(DrumPiece.Snare, 3.5, 2f, output));
            Assert.AreEqual(1, output[0]);

            var small = new int[1];
            Assert.AreEqual(1, scorer.Upcoming(DrumPiece.Snare, 3.5, 2f, small));
        }

        [Test]
        public void EmptyAndNullTargets_AreSafe()
        {
            foreach (PlayAlongScorer scorer in new[]
                     {
                         new PlayAlongScorer(null, PlayAlongWindows.Default),
                         new PlayAlongScorer(new PlayTarget[0], PlayAlongWindows.Default)
                     })
            {
                Assert.AreEqual(0, scorer.Total);
                Assert.AreEqual(0f, scorer.Accuracy, 1e-5f);
                Assert.IsTrue(scorer.Finished);
                Assert.IsFalse(scorer.OnHit(DrumPiece.Snare, 1.0, Bpm).Matched);
                Assert.AreEqual(0, scorer.Advance(5.0, Bpm));
                Assert.AreEqual(0, scorer.Upcoming(DrumPiece.Snare, 1.0, 2f, new int[3]));
            }
        }

        [TestCase(0f)]
        [TestCase(-60f)]
        [TestCase(float.NaN)]
        public void BadTempo_MatchesAndMissesNothing(float bpm)
        {
            PlayAlongScorer scorer = BasicScorer();

            Assert.IsFalse(scorer.OnHit(DrumPiece.Snare, 4.0, bpm).Matched);
            Assert.AreEqual(0, scorer.Advance(99.0, bpm));
            Assert.AreEqual(0, scorer.Misses);
        }
    }
}
