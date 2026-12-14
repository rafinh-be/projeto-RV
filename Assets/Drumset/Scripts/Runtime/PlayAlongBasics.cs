using System;

namespace Drumset
{
    /// <summary>How well a hit matched its target, from best to worst. Miss means no hit in time.</summary>
    public enum PlayGrade
    {
        Miss,
        Ok,
        Good,
        Perfect
    }

    /// <summary>How far from the target time (in milliseconds, early or late) each grade still counts.</summary>
    public struct PlayAlongWindows
    {
        public float PerfectMs;
        public float GoodMs;
        public float OkMs;

        public PlayAlongWindows(float perfectMs, float goodMs, float okMs)
        {
            PerfectMs = perfectMs;
            GoodMs = goodMs;
            OkMs = okMs;
        }

        public static PlayAlongWindows Default => new PlayAlongWindows(45f, 90f, 130f);

        /// <summary>The grade for a hit this many milliseconds from its target (early or late).</summary>
        public PlayGrade Classify(float offsetMs)
        {
            if (float.IsNaN(offsetMs)) return PlayGrade.Miss;

            float distance = Math.Abs(offsetMs);
            if (distance <= PerfectMs) return PlayGrade.Perfect;
            if (distance <= GoodMs) return PlayGrade.Good;
            if (distance <= OkMs) return PlayGrade.Ok;
            return PlayGrade.Miss;
        }
    }

    /// <summary>One note the player should hit: which drum and on which beat of the session.</summary>
    public struct PlayTarget
    {
        public float Beat;
        public DrumPiece Piece;

        public PlayTarget(float beat, DrumPiece piece)
        {
            Beat = beat;
            Piece = piece;
        }
    }

    /// <summary>Builds the list of notes for a play-along session from a demo song.</summary>
    public static class PlayAlongTargets
    {
        public const int MaxLoops = 8;

        /// <summary>
        /// Every event of the song, repeated loops times after countInBeats of count-in, sorted by beat
        /// and then by drum order. Hand, strength, zone and hi-hat openness are ignored.
        /// </summary>
        public static PlayTarget[] Build(DemoSong song, int loops, float countInBeats)
        {
            if (song == null || song.Events == null) return new PlayTarget[0];

            int passes = Math.Max(1, Math.Min(MaxLoops, loops));
            float countIn = ClampCountIn(countInBeats);

            var targets = new PlayTarget[song.Events.Length * passes];
            int next = 0;
            for (int pass = 0; pass < passes; pass++)
            {
                foreach (DemoEvent e in song.Events)
                {
                    targets[next++] = new PlayTarget(countIn + pass * song.LengthBeats + e.Beat, e.Piece);
                }
            }

            Array.Sort(targets, Compare);
            return targets;
        }

        /// <summary>The length of the whole session in beats: the count-in plus every pass.</summary>
        public static float TotalBeats(DemoSong song, int loops, float countInBeats)
        {
            if (song == null) return 0f;

            int passes = Math.Max(1, Math.Min(MaxLoops, loops));
            return ClampCountIn(countInBeats) + passes * song.LengthBeats;
        }

        private static float ClampCountIn(float countInBeats)
        {
            if (float.IsNaN(countInBeats) || countInBeats < 0f) return 0f;
            return countInBeats;
        }

        private static int Compare(PlayTarget a, PlayTarget b)
        {
            int byBeat = a.Beat.CompareTo(b.Beat);
            return byBeat != 0 ? byBeat : ((int)a.Piece).CompareTo((int)b.Piece);
        }
    }

    /// <summary>The letter grade for a session's accuracy.</summary>
    public static class PlayAlongGrades
    {
        public static string Letter(float accuracy)
        {
            if (float.IsNaN(accuracy)) return "D";
            if (accuracy >= 0.95f) return "S";
            if (accuracy >= 0.85f) return "A";
            if (accuracy >= 0.70f) return "B";
            if (accuracy >= 0.50f) return "C";
            return "D";
        }
    }

    /// <summary>The timing of the ring that closes in on a drum before its note is due.</summary>
    public static class PlayAlongCue
    {
        private const float StartScale = 2.2f;
        private const float EndScale = 1.0f;

        /// <summary>
        /// 0 when the cue first appears (leadBeats before the target), 1 at the target, above 1 once it is
        /// past and below 0 before it appears. 0 when there is no lead time.
        /// </summary>
        public static double Progress(double targetBeat, double beat, float leadBeats)
        {
            if (!(leadBeats > 0f)) return 0.0;
            return (beat - (targetBeat - leadBeats)) / leadBeats;
        }

        /// <summary>The ring size: 2.2 times its final size when it appears, 1.0 at the target.</summary>
        public static float RingScale(double progress)
        {
            if (double.IsNaN(progress)) return StartScale;

            float clamped = (float)Math.Max(0.0, Math.Min(1.0, progress));
            return StartScale + (EndScale - StartScale) * clamped;
        }
    }
}
