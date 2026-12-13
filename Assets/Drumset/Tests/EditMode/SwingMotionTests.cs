using System.Linq;
using NUnit.Framework;

namespace Drumset.Tests
{
    public class SwingMotionTests
    {
        [Test]
        public void Ease_EndpointsMidpointAndClamping()
        {
            Assert.AreEqual(0f, SwingMotion.Ease(0f), 1e-6f);
            Assert.AreEqual(1f, SwingMotion.Ease(1f), 1e-6f);
            Assert.AreEqual(0.5f, SwingMotion.Ease(0.5f), 1e-6f);
            Assert.AreEqual(0f, SwingMotion.Ease(-1f), 1e-6f);
            Assert.AreEqual(1f, SwingMotion.Ease(2f), 1e-6f);
            Assert.AreEqual(0f, SwingMotion.Ease(float.NaN), 1e-6f);
        }

        [Test]
        public void ArcHeight_IsZeroAtTheStrikesAndPeaksInTheMiddle()
        {
            Assert.AreEqual(0f, SwingMotion.ArcHeight(0f, 0.2f), 1e-6f);
            Assert.AreEqual(0f, SwingMotion.ArcHeight(1f, 0.2f), 1e-5f);
            Assert.AreEqual(0.2f, SwingMotion.ArcHeight(0.5f, 0.2f), 1e-6f);
            Assert.AreEqual(0f, SwingMotion.ArcHeight(float.NaN, 0.2f), 1e-6f);
        }

        [Test]
        public void MaxHeightFor_ClampsAtBothEnds()
        {
            Assert.AreEqual(0.04f, SwingMotion.MaxHeightFor(0f), 1e-6f);
            Assert.AreEqual(0.16f, SwingMotion.MaxHeightFor(1f), 1e-6f);
            Assert.AreEqual(0.25f, SwingMotion.MaxHeightFor(10f), 1e-6f);
            Assert.AreEqual(0.04f, SwingMotion.MaxHeightFor(-5f), 1e-6f);
        }
    }

    public class DemoPatternsTests
    {
        [Test]
        public void RockBeat_StaysInsideTheLoop_AndIsSortedByBeat()
        {
            DemoEvent[] events = DemoPatterns.RockBeat;
            Assert.Greater(events.Length, 0);
            for (int i = 0; i < events.Length; i++)
            {
                Assert.GreaterOrEqual(events[i].Beat, 0f);
                Assert.Less(events[i].Beat, DemoPatterns.RockBeatLength);
                if (i > 0) Assert.GreaterOrEqual(events[i].Beat, events[i - 1].Beat);
            }
        }

        [Test]
        public void RockBeat_HasTheExpectedEventsPerLimb()
        {
            DemoEvent[] events = DemoPatterns.RockBeat;
            Assert.AreEqual(24, DemoPatterns.ForHand(events, HandSide.Right).Length);
            Assert.AreEqual(10, DemoPatterns.ForHand(events, HandSide.Left).Length);
            Assert.AreEqual(7, DemoPatterns.ForHand(events, HandSide.None).Length);
        }

        [Test]
        public void RockBeat_SnareBeatsAndFill()
        {
            float[] snares = DemoPatterns.RockBeat
                .Where(e => e.Piece == DrumPiece.Snare).Select(e => e.Beat).ToArray();
            CollectionAssert.AreEqual(new[] { 1f, 3f, 5f, 7f, 9f, 11f, 12f }, snares);

            float[] toms = DemoPatterns.RockBeat
                .Where(e => e.Piece == DrumPiece.Tom1 || e.Piece == DrumPiece.Tom2 || e.Piece == DrumPiece.FloorTom)
                .Select(e => e.Beat).ToArray();
            CollectionAssert.AreEqual(new[] { 13f, 14f, 15f }, toms);
        }

        [Test]
        public void RockBeat_NoHandPlaysTwoThingsAtOnce()
        {
            foreach (HandSide hand in new[] { HandSide.Left, HandSide.Right })
            {
                DemoEvent[] mine = DemoPatterns.ForHand(DemoPatterns.RockBeat, hand);
                for (int i = 1; i < mine.Length; i++)
                {
                    Assert.Greater(mine[i].Beat, mine[i - 1].Beat, hand + " has two events at beat " + mine[i].Beat);
                }
            }
        }

        [Test]
        public void RockBeat_StrengthsAreValid()
        {
            foreach (DemoEvent e in DemoPatterns.RockBeat)
            {
                Assert.Greater(e.Strength, 0f);
                Assert.LessOrEqual(e.Strength, 1f);
            }
        }
    }
}
