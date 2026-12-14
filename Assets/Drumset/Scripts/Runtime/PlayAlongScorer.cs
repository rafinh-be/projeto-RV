using System;

namespace Drumset
{
    /// <summary>The outcome of one hit: whether it matched a target, how well, and how far off it was.</summary>
    public struct HitResult
    {
        public bool Matched;
        public PlayGrade Grade;
        /// <summary>Milliseconds from the target: negative is early, positive is late.</summary>
        public float OffsetMs;
        public int TargetIndex;
    }

    /// <summary>
    /// Scores a play-along session. Targets are notes sorted by beat. A hit is matched to the nearest unmatched
    /// target of the same drum within the Ok window; a target nobody hits in time becomes a miss when Advance
    /// sees the clock move past its window. Extra hits that match nothing are counted but cost nothing.
    /// Pure logic with no allocation after construction.
    /// </summary>
    public class PlayAlongScorer
    {
        private const int PerfectPoints = 100;
        private const int GoodPoints = 70;
        private const int OkPoints = 40;
        private const int CombosPerLevel = 10;
        private const int MaxExtraMultiplier = 3;

        private readonly PlayTarget[] _targets;
        private readonly bool[] _resolved;
        private readonly PlayAlongWindows _windows;
        private int _firstUnresolved;

        public PlayAlongScorer(PlayTarget[] targets, PlayAlongWindows windows)
        {
            _targets = targets ?? new PlayTarget[0];
            _resolved = new bool[_targets.Length];
            _windows = windows;
        }

        public PlayTarget[] Targets => _targets;
        public int Score { get; private set; }
        public int Combo { get; private set; }
        public int MaxCombo { get; private set; }
        public int Perfects { get; private set; }
        public int Goods { get; private set; }
        public int Oks { get; private set; }
        public int Misses { get; private set; }
        public int Extras { get; private set; }
        public int Resolved { get; private set; }
        public int Total => _targets.Length;
        public bool Finished => Resolved >= Total;

        /// <summary>The share of notes hit well: a Perfect counts 1, Good 0.7, Ok 0.4, a miss 0.</summary>
        public float Accuracy
        {
            get
            {
                if (Total == 0) return 0f;
                return (Perfects + 0.7f * Goods + 0.4f * Oks) / Total;
            }
        }

        public bool IsResolved(int index)
        {
            return index >= 0 && index < _resolved.Length && _resolved[index];
        }

        /// <summary>A drum was hit at this beat. Returns what it matched, if anything.</summary>
        public HitResult OnHit(DrumPiece piece, double beat, float bpm)
        {
            var result = new HitResult { TargetIndex = -1, Grade = PlayGrade.Miss };
            if (!(bpm > 0f) || double.IsNaN(beat)) return result;

            double msPerBeat = 60000.0 / bpm;
            int best = -1;
            double bestDistance = double.MaxValue;
            double bestOffset = 0.0;

            for (int i = _firstUnresolved; i < _targets.Length; i++)
            {
                if (_resolved[i]) continue;

                double offset = (beat - _targets[i].Beat) * msPerBeat;
                if (offset < -_windows.OkMs) break; // this and every later target is still too far ahead
                if (offset > _windows.OkMs || _targets[i].Piece != piece) continue;

                double distance = Math.Abs(offset);
                if (distance < bestDistance)
                {
                    best = i;
                    bestDistance = distance;
                    bestOffset = offset;
                }
            }

            if (best < 0)
            {
                Extras++;
                return result;
            }

            PlayGrade grade = _windows.Classify((float)bestOffset);
            Resolve(best);

            int multiplier = 1 + Math.Min(MaxExtraMultiplier, Combo / CombosPerLevel);
            Score += PointsFor(grade) * multiplier;
            Combo++;
            if (Combo > MaxCombo) MaxCombo = Combo;

            if (grade == PlayGrade.Perfect) Perfects++;
            else if (grade == PlayGrade.Good) Goods++;
            else Oks++;

            result.Matched = true;
            result.Grade = grade;
            result.OffsetMs = (float)bestOffset;
            result.TargetIndex = best;
            return result;
        }

        /// <summary>
        /// The clock is now at this beat. Targets that are more than the Ok window late become misses.
        /// Returns how many were newly missed.
        /// </summary>
        public int Advance(double beat, float bpm)
        {
            if (!(bpm > 0f) || double.IsNaN(beat)) return 0;

            double msPerBeat = 60000.0 / bpm;
            int missed = 0;
            for (int i = _firstUnresolved; i < _targets.Length; i++)
            {
                if (_resolved[i]) continue;

                double late = (beat - _targets[i].Beat) * msPerBeat;
                if (late <= _windows.OkMs) break; // later targets are even less late

                Resolve(i);
                Misses++;
                Combo = 0;
                missed++;
            }
            return missed;
        }

        /// <summary>
        /// Writes the indices (in beat order) of this drum's unresolved targets that are due within
        /// leadBeats of the given beat, and returns how many. Never writes more than output holds.
        /// </summary>
        public int Upcoming(DrumPiece piece, double beat, float leadBeats, int[] output)
        {
            if (output == null || output.Length == 0 || float.IsNaN(leadBeats) || double.IsNaN(beat)) return 0;

            int count = 0;
            for (int i = _firstUnresolved; i < _targets.Length && count < output.Length; i++)
            {
                if (_resolved[i]) continue;
                if (_targets[i].Beat - leadBeats > beat) break; // later targets are even further away
                if (_targets[i].Piece != piece) continue;

                output[count++] = i;
            }
            return count;
        }

        private void Resolve(int index)
        {
            _resolved[index] = true;
            Resolved++;
            while (_firstUnresolved < _targets.Length && _resolved[_firstUnresolved]) _firstUnresolved++;
        }

        private static int PointsFor(PlayGrade grade)
        {
            switch (grade)
            {
                case PlayGrade.Perfect: return PerfectPoints;
                case PlayGrade.Good: return GoodPoints;
                default: return OkPoints;
            }
        }
    }
}
