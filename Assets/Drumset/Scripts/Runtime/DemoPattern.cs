using System.Collections.Generic;

namespace Drumset
{
    /// <summary>One drum strike in a demo pattern. Hand None means the foot (the kick pedal).</summary>
    public struct DemoEvent
    {
        public float Beat;
        public DrumPiece Piece;
        public HandSide Hand;
        public float Strength;

        public DemoEvent(float beat, DrumPiece piece, HandSide hand, float strength)
        {
            Beat = beat;
            Piece = piece;
            Hand = hand;
            Strength = strength;
        }
    }

    /// <summary>The built-in demo pattern.</summary>
    public static class DemoPatterns
    {
        /// <summary>Four bars of four beats.</summary>
        public const float RockBeatLength = 16f;

        /// <summary>
        /// A rock beat: crash on the first beat, closed hi-hat eighths with the right hand, kick on 1 and 3,
        /// snare on 2 and 4 with the left hand, and a tom fill in the last bar. Sorted by beat.
        /// </summary>
        public static readonly DemoEvent[] RockBeat = BuildRockBeat();

        /// <summary>The events played by one hand (or the foot for HandSide.None), in beat order.</summary>
        public static DemoEvent[] ForHand(DemoEvent[] events, HandSide hand)
        {
            var result = new List<DemoEvent>();
            foreach (DemoEvent e in events)
            {
                if (e.Hand == hand) result.Add(e);
            }
            return result.ToArray();
        }

        private static DemoEvent[] BuildRockBeat()
        {
            var list = new List<DemoEvent>();
            list.Add(new DemoEvent(0f, DrumPiece.Crash, HandSide.Right, 1f));

            for (int bar = 0; bar < 4; bar++)
            {
                float start = bar * 4f;
                bool fill = bar == 3;

                if (!fill)
                {
                    for (int i = 0; i < 8; i++)
                    {
                        if (bar == 0 && i == 0) continue; // the crash takes the first beat
                        list.Add(new DemoEvent(start + i * 0.5f, DrumPiece.HiHat, HandSide.Right, i % 2 == 0 ? 0.7f : 0.45f));
                    }

                    list.Add(new DemoEvent(start, DrumPiece.Kick, HandSide.None, 0.8f));
                    list.Add(new DemoEvent(start + 2f, DrumPiece.Kick, HandSide.None, 0.8f));
                    list.Add(new DemoEvent(start + 1f, DrumPiece.Snare, HandSide.Left, 0.9f));
                    list.Add(new DemoEvent(start + 3f, DrumPiece.Snare, HandSide.Left, 0.9f));
                }
                else
                {
                    list.Add(new DemoEvent(start, DrumPiece.Kick, HandSide.None, 0.8f));
                    list.Add(new DemoEvent(start, DrumPiece.Snare, HandSide.Left, 0.9f));
                    list.Add(new DemoEvent(start + 1f, DrumPiece.Tom1, HandSide.Left, 0.85f));
                    list.Add(new DemoEvent(start + 2f, DrumPiece.Tom2, HandSide.Left, 0.85f));
                    list.Add(new DemoEvent(start + 3f, DrumPiece.FloorTom, HandSide.Left, 0.9f));
                }
            }

            list.Sort((a, b) => a.Beat.CompareTo(b.Beat));
            return list.ToArray();
        }
    }
}
