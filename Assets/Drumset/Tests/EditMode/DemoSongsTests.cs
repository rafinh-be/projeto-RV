using System.Linq;
using NUnit.Framework;

namespace Drumset.Tests
{
    public class DemoSongsTests
    {
        private const float MinHandGapSeconds = 0.08f;

        [Test]
        public void HasSixSongsStartingWithRock()
        {
            Assert.AreEqual(6, DemoPatterns.Songs.Length);
            Assert.AreEqual("Rock", DemoPatterns.Songs[0].Name);
            Assert.AreSame(DemoPatterns.RockBeat, DemoPatterns.Songs[0].Events);
        }

        [Test]
        public void NamesAreUniqueAndNotEmpty_AndTemposAreInRange()
        {
            foreach (DemoSong song in DemoPatterns.Songs)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(song.Name));
                Assert.GreaterOrEqual(song.DefaultBpm, BpmMath.MinBpm, song.Name);
                Assert.LessOrEqual(song.DefaultBpm, BpmMath.MaxBpm, song.Name);
                Assert.AreEqual(DemoPatterns.SongLength, song.LengthBeats, song.Name);
            }
            Assert.AreEqual(
                DemoPatterns.Songs.Length, DemoPatterns.Songs.Select(s => s.Name).Distinct().Count());
        }

        [Test]
        public void ClampSongIndex_KeepsTheIndexInRange()
        {
            Assert.AreEqual(0, DemoPatterns.ClampSongIndex(-1, 6));
            Assert.AreEqual(0, DemoPatterns.ClampSongIndex(0, 6));
            Assert.AreEqual(3, DemoPatterns.ClampSongIndex(3, 6));
            Assert.AreEqual(5, DemoPatterns.ClampSongIndex(99, 6));
            Assert.AreEqual(0, DemoPatterns.ClampSongIndex(4, 0));
        }

        [Test]
        public void EveryEvent_IsSortedInsideTheLoopWithAValidStrength()
        {
            foreach (DemoSong song in DemoPatterns.Songs)
            {
                Assert.Greater(song.Events.Length, 0, song.Name);
                for (int i = 0; i < song.Events.Length; i++)
                {
                    DemoEvent e = song.Events[i];
                    Assert.GreaterOrEqual(e.Beat, 0f, song.Name);
                    Assert.Less(e.Beat, song.LengthBeats, song.Name);
                    Assert.Greater(e.Strength, 0f, song.Name);
                    Assert.LessOrEqual(e.Strength, 1f, song.Name);
                    if (i > 0) Assert.GreaterOrEqual(e.Beat, song.Events[i - 1].Beat, song.Name);
                }
            }
        }

        [Test]
        public void OnlyTheKickUsesTheFoot_AndSpecialFlagsStayOnTheirPieces()
        {
            foreach (DemoSong song in DemoPatterns.Songs)
            {
                foreach (DemoEvent e in song.Events)
                {
                    if (e.Piece == DrumPiece.Kick) Assert.AreEqual(HandSide.None, e.Hand, song.Name);
                    else Assert.AreNotEqual(HandSide.None, e.Hand, song.Name + " " + e.Piece + " at " + e.Beat);

                    if (e.HiHatOpen) Assert.AreEqual(DrumPiece.HiHat, e.Piece, song.Name);
                    if (e.Zone == HitZone.Rim) Assert.IsFalse(HitZones.IsCymbal(e.Piece), song.Name);
                }
            }
        }

        [Test]
        public void EachHandPlaysAndNeverTwoStrikesCloserThanTheMinimumGap()
        {
            foreach (DemoSong song in DemoPatterns.Songs)
            {
                foreach (HandSide hand in new[] { HandSide.Left, HandSide.Right })
                {
                    DemoEvent[] mine = DemoPatterns.ForHand(song.Events, hand);
                    Assert.Greater(mine.Length, 0, song.Name + " " + hand);

                    for (int i = 0; i < mine.Length; i++)
                    {
                        float next = i + 1 < mine.Length ? mine[i + 1].Beat : mine[0].Beat + song.LengthBeats;
                        float gapSeconds = (next - mine[i].Beat) * 60f / song.DefaultBpm;
                        Assert.GreaterOrEqual(
                            gapSeconds, MinHandGapSeconds,
                            song.Name + " " + hand + " at beat " + mine[i].Beat);
                    }
                }
            }
        }
    }
}
