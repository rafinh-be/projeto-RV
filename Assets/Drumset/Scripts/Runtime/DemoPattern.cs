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
        public HitZone Zone;

        /// <summary>Hi-hat events only: play this one with the pedal up (open). Otherwise the hat is closed.</summary>
        public bool HiHatOpen;

        public DemoEvent(
            float beat, DrumPiece piece, HandSide hand, float strength,
            HitZone zone = HitZone.Normal, bool hiHatOpen = false)
        {
            Beat = beat;
            Piece = piece;
            Hand = hand;
            Strength = strength;
            Zone = zone;
            HiHatOpen = hiHatOpen;
        }
    }

    /// <summary>A looping demo pattern with its name and the tempo it sounds best at.</summary>
    public sealed class DemoSong
    {
        public string Name { get; }
        public float DefaultBpm { get; }
        public float LengthBeats { get; }
        public DemoEvent[] Events { get; }

        public DemoSong(string name, float defaultBpm, float lengthBeats, DemoEvent[] events)
        {
            Name = name;
            DefaultBpm = defaultBpm;
            LengthBeats = lengthBeats;
            Events = events;
        }
    }

    /// <summary>The built-in demo songs.</summary>
    public static class DemoPatterns
    {
        /// <summary>Every song is four bars of four beats.</summary>
        public const float SongLength = 16f;

        /// <summary>The length of the rock beat (kept for existing callers).</summary>
        public const float RockBeatLength = SongLength;

        private const float Third = 1f / 3f;
        private const float TwoThirds = 2f / 3f;

        /// <summary>
        /// A rock beat: crash on the first beat, closed hi-hat eighths with the right hand, kick on 1 and 3,
        /// snare on 2 and 4 with the left hand, and a tom fill in the last bar. Sorted by beat.
        /// </summary>
        public static readonly DemoEvent[] RockBeat = BuildRockBeat();

        /// <summary>Rock, Funk, Blues, Jazz, Metal and Bossa, in that order.</summary>
        public static readonly DemoSong[] Songs =
        {
            new DemoSong("Rock", 100f, SongLength, RockBeat),
            new DemoSong("Funk", 95f, SongLength, BuildFunk()),
            new DemoSong("Blues", 90f, SongLength, BuildBlues()),
            new DemoSong("Jazz", 130f, SongLength, BuildJazz()),
            new DemoSong("Metal", 170f, SongLength, BuildMetal()),
            new DemoSong("Bossa", 120f, SongLength, BuildBossa())
        };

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

        /// <summary>Keeps a song index inside 0..count-1 (0 when there are no songs).</summary>
        public static int ClampSongIndex(int index, int count)
        {
            if (count <= 0 || index < 0) return 0;
            return index > count - 1 ? count - 1 : index;
        }

        private static void Add(
            List<DemoEvent> list, float beat, DrumPiece piece, HandSide hand, float strength,
            HitZone zone = HitZone.Normal, bool hiHatOpen = false)
        {
            list.Add(new DemoEvent(beat, piece, hand, strength, zone, hiHatOpen));
        }

        private static DemoEvent[] Finish(List<DemoEvent> list)
        {
            list.Sort((a, b) => a.Beat.CompareTo(b.Beat));
            return list.ToArray();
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

            return Finish(list);
        }

        /// <summary>Sixteenth-note hi-hat, snare backbeats with soft ghost notes, syncopated kick.</summary>
        private static DemoEvent[] BuildFunk()
        {
            var list = new List<DemoEvent>();
            for (int bar = 0; bar < 4; bar++)
            {
                float start = bar * 4f;

                if (bar < 3)
                {
                    for (int i = 0; i < 16; i++)
                    {
                        float strength = i % 4 == 0 ? 0.7f : (i % 2 == 0 ? 0.5f : 0.35f);
                        bool open = bar == 2 && i == 15; // an open hat on the last sixteenth of bar 3
                        Add(list, start + i * 0.25f, DrumPiece.HiHat, HandSide.Right, strength, HitZone.Normal, open);
                    }

                    Add(list, start + 1f, DrumPiece.Snare, HandSide.Left, 0.95f);
                    Add(list, start + 3f, DrumPiece.Snare, HandSide.Left, 0.95f);
                    foreach (float ghost in new[] { 0.75f, 1.75f, 2.75f, 3.25f })
                    {
                        Add(list, start + ghost, DrumPiece.Snare, HandSide.Left, 0.25f);
                    }

                    Add(list, start, DrumPiece.Kick, HandSide.None, 0.85f);
                    Add(list, start + 1.75f, DrumPiece.Kick, HandSide.None, 0.7f);
                    Add(list, start + 2.5f, DrumPiece.Kick, HandSide.None, 0.8f);
                }
                else
                {
                    for (int i = 0; i < 8; i++)
                    {
                        Add(list, start + i * 0.25f, DrumPiece.HiHat, HandSide.Right, i % 4 == 0 ? 0.7f : 0.4f);
                    }
                    Add(list, start + 3.5f, DrumPiece.Crash, HandSide.Right, 1f);

                    Add(list, start + 1f, DrumPiece.Snare, HandSide.Left, 0.95f);
                    Add(list, start + 2f, DrumPiece.Tom1, HandSide.Left, 0.85f);
                    Add(list, start + 2.25f, DrumPiece.Tom1, HandSide.Left, 0.8f);
                    Add(list, start + 2.5f, DrumPiece.Tom2, HandSide.Left, 0.85f);
                    Add(list, start + 2.75f, DrumPiece.Tom2, HandSide.Left, 0.8f);
                    Add(list, start + 3f, DrumPiece.FloorTom, HandSide.Left, 0.9f);
                    Add(list, start + 3.25f, DrumPiece.FloorTom, HandSide.Left, 0.85f);

                    Add(list, start, DrumPiece.Kick, HandSide.None, 0.85f);
                    Add(list, start + 2f, DrumPiece.Kick, HandSide.None, 0.8f);
                    Add(list, start + 3.5f, DrumPiece.Kick, HandSide.None, 0.9f);
                }
            }
            return Finish(list);
        }

        /// <summary>A triplet shuffle: the hi-hat plays each beat and the swung "and" two thirds later.</summary>
        private static DemoEvent[] BuildBlues()
        {
            var list = new List<DemoEvent>();
            for (int bar = 0; bar < 4; bar++)
            {
                float start = bar * 4f;
                bool fill = bar == 3;

                int hatBeats = fill ? 2 : 4; // the fill takes over after two beats
                for (int i = 0; i < hatBeats; i++)
                {
                    Add(list, start + i, DrumPiece.HiHat, HandSide.Right, 0.7f);
                    Add(list, start + i + TwoThirds, DrumPiece.HiHat, HandSide.Right, 0.45f);
                }

                Add(list, start, DrumPiece.Kick, HandSide.None, 0.8f);
                Add(list, start + 2f, DrumPiece.Kick, HandSide.None, 0.8f);
                Add(list, start + 1f, DrumPiece.Snare, HandSide.Left, 0.9f);

                if (!fill)
                {
                    Add(list, start + 3f, DrumPiece.Snare, HandSide.Left, 0.9f);
                }
                else
                {
                    Add(list, start + 2f, DrumPiece.Crash, HandSide.Right, 1f);
                    Add(list, start + 2f, DrumPiece.Tom1, HandSide.Left, 0.9f);
                    Add(list, start + 2f + TwoThirds, DrumPiece.Tom2, HandSide.Left, 0.85f);
                    Add(list, start + 3f, DrumPiece.FloorTom, HandSide.Left, 0.9f);
                    Add(list, start + 3f + TwoThirds, DrumPiece.FloorTom, HandSide.Left, 0.85f);
                }
            }
            return Finish(list);
        }

        /// <summary>Swing ride ("ding, ding-a, ding"), soft snare comping and a feathered kick.</summary>
        private static DemoEvent[] BuildJazz()
        {
            var list = new List<DemoEvent>();
            for (int bar = 0; bar < 4; bar++)
            {
                float start = bar * 4f;

                if (bar < 3)
                {
                    Add(list, start, DrumPiece.Ride, HandSide.Right, 0.7f);
                    Add(list, start + 1f, DrumPiece.Ride, HandSide.Right, 0.7f);
                    Add(list, start + 1f + TwoThirds, DrumPiece.Ride, HandSide.Right, 0.5f);
                    Add(list, start + 2f, DrumPiece.Ride, HandSide.Right, 0.7f);
                    Add(list, start + 3f, DrumPiece.Ride, HandSide.Right, 0.7f);
                    Add(list, start + 3f + TwoThirds, DrumPiece.Ride, HandSide.Right, 0.5f);

                    Add(list, start + 1f + TwoThirds, DrumPiece.Snare, HandSide.Left, 0.3f);
                    Add(list, start + 2f + TwoThirds, DrumPiece.Snare, HandSide.Left, 0.3f);

                    for (int i = 0; i < 4; i++)
                    {
                        Add(list, start + i, DrumPiece.Kick, HandSide.None, 0.3f);
                    }
                }
                else
                {
                    Add(list, start, DrumPiece.Ride, HandSide.Right, 0.7f);
                    Add(list, start + 1f, DrumPiece.Ride, HandSide.Right, 0.7f);
                    Add(list, start + 1f + TwoThirds, DrumPiece.Ride, HandSide.Right, 0.5f);
                    Add(list, start + 3f, DrumPiece.Crash, HandSide.Right, 1f);

                    Add(list, start + 2f, DrumPiece.Tom1, HandSide.Left, 0.8f);
                    Add(list, start + 2f + Third, DrumPiece.Tom2, HandSide.Left, 0.8f);
                    Add(list, start + 2f + TwoThirds, DrumPiece.FloorTom, HandSide.Left, 0.85f);
                    Add(list, start + 3f, DrumPiece.Snare, HandSide.Left, 0.9f);

                    for (int i = 0; i < 3; i++)
                    {
                        Add(list, start + i, DrumPiece.Kick, HandSide.None, 0.3f);
                    }
                    Add(list, start + 3f, DrumPiece.Kick, HandSide.None, 0.8f);
                }
            }
            return Finish(list);
        }

        /// <summary>Double-kick sixteenths, crash on every bar, backbeat snare, a fast tom run.</summary>
        private static DemoEvent[] BuildMetal()
        {
            var list = new List<DemoEvent>();
            for (int bar = 0; bar < 4; bar++)
            {
                float start = bar * 4f;

                if (bar < 3)
                {
                    Add(list, start, DrumPiece.Crash, HandSide.Right, 1f);
                    for (int i = 1; i < 8; i++)
                    {
                        Add(list, start + i * 0.5f, DrumPiece.HiHat, HandSide.Right, 0.7f);
                    }

                    Add(list, start + 1f, DrumPiece.Snare, HandSide.Left, 1f);
                    Add(list, start + 3f, DrumPiece.Snare, HandSide.Left, 1f);

                    for (int k = 0; k < 16; k++)
                    {
                        Add(list, start + k * 0.25f, DrumPiece.Kick, HandSide.None, k % 2 == 0 ? 0.85f : 0.7f);
                    }
                }
                else
                {
                    Add(list, start, DrumPiece.Crash, HandSide.Right, 1f);
                    Add(list, start + 0.5f, DrumPiece.HiHat, HandSide.Right, 0.7f);
                    Add(list, start + 1f, DrumPiece.HiHat, HandSide.Right, 0.7f);
                    Add(list, start + 1.5f, DrumPiece.HiHat, HandSide.Right, 0.7f);
                    Add(list, start + 3.5f, DrumPiece.Crash, HandSide.Right, 1f);

                    Add(list, start + 1f, DrumPiece.Snare, HandSide.Left, 1f);
                    DrumPiece[] run = { DrumPiece.Tom1, DrumPiece.Tom1, DrumPiece.Tom2, DrumPiece.Tom2,
                                        DrumPiece.FloorTom, DrumPiece.FloorTom, DrumPiece.FloorTom, DrumPiece.FloorTom };
                    for (int i = 0; i < run.Length; i++)
                    {
                        Add(list, start + 2f + i * 0.25f, run[i], HandSide.Left, 0.95f);
                    }

                    for (int k = 0; k < 8; k++)
                    {
                        Add(list, start + k * 0.25f, DrumPiece.Kick, HandSide.None, 0.9f);
                    }
                    foreach (float beat in new[] { 2f, 2.5f, 3f, 3.5f })
                    {
                        Add(list, start + beat, DrumPiece.Kick, HandSide.None, 0.9f);
                    }
                }
            }
            return Finish(list);
        }

        /// <summary>Hi-hat eighths, a rim-click (cross-stick) clave and the bossa kick.</summary>
        private static DemoEvent[] BuildBossa()
        {
            var list = new List<DemoEvent>();

            // The rim-click clave repeats every 8 beats (two bars); the last half-bar is a fill.
            float[] clave = { 0f, 1.5f, 3f, 5f, 6.5f };
            for (int cycle = 0; cycle < 2; cycle++)
            {
                foreach (float position in clave)
                {
                    float beat = cycle * 8f + position;
                    if (beat >= 14f) continue; // the fill takes the last two beats
                    Add(list, beat, DrumPiece.Snare, HandSide.Left, 0.7f, HitZone.Rim);
                }
            }

            for (int bar = 0; bar < 4; bar++)
            {
                float start = bar * 4f;
                int hats = bar < 3 ? 8 : 4;
                for (int i = 0; i < hats; i++)
                {
                    Add(list, start + i * 0.5f, DrumPiece.HiHat, HandSide.Right, i % 2 == 0 ? 0.6f : 0.4f);
                }

                Add(list, start, DrumPiece.Kick, HandSide.None, 0.8f);
                Add(list, start + 1.5f, DrumPiece.Kick, HandSide.None, 0.7f);
                Add(list, start + 2f, DrumPiece.Kick, HandSide.None, 0.8f);
                if (bar < 3) Add(list, start + 3.5f, DrumPiece.Kick, HandSide.None, 0.7f);
            }

            Add(list, 14f, DrumPiece.Tom1, HandSide.Left, 0.85f);
            Add(list, 14.5f, DrumPiece.Tom2, HandSide.Left, 0.85f);
            Add(list, 15f, DrumPiece.FloorTom, HandSide.Left, 0.9f);
            Add(list, 15.5f, DrumPiece.FloorTom, HandSide.Left, 0.85f);
            Add(list, 15f, DrumPiece.Crash, HandSide.Right, 1f);
            return Finish(list);
        }
    }
}
