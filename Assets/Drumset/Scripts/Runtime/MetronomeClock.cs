using System;

namespace Drumset
{
    /// <summary>
    /// Works out which metronome beats to schedule. Pure timing: the caller supplies the current time,
    /// how far ahead to schedule, and the tempo. A tempo change keeps the beat phase: the part of the
    /// current beat still to come shrinks or grows with the tempo, so there is no skipped beat, no double
    /// beat and no jump in the beat numbering.
    /// </summary>
    public sealed class MetronomeClock
    {
        private double _nextBeatTime;   // the next beat that has not been handed out yet
        private double _lastBeatTime;   // the last beat handed out
        private bool _hasLastBeat;
        private double _spacing = double.NaN; // seconds per beat used on the previous call
        private int _nextIndex;

        public bool Running { get; private set; }

        /// <summary>Starts the beat count at index 0, with the first beat at the given time.</summary>
        public void Start(double firstBeatTime)
        {
            _nextBeatTime = firstBeatTime;
            _hasLastBeat = false;
            _spacing = double.NaN;
            _nextIndex = 0;
            Running = true;
        }

        public void Stop()
        {
            Running = false;
        }

        /// <summary>
        /// Writes every beat due before now + lookahead into times and indices and returns how many.
        /// Never writes more than the arrays hold; the rest are returned by the next call. If the caller
        /// fell far behind, past beats are skipped (the beat numbering stays aligned) instead of bursting.
        /// </summary>
        public int Collect(double now, double lookahead, float bpm, double[] times, int[] indices)
        {
            if (!Running || times == null || indices == null) return 0;

            int capacity = Math.Min(times.Length, indices.Length);
            double spacing = BpmMath.SecondsPerBeat(bpm);

            if (!double.IsNaN(_spacing) && Math.Abs(spacing - _spacing) > 1e-9)
            {
                if (_hasLastBeat && _lastBeatTime > now)
                {
                    // The last beat is already scheduled ahead of us, so the next one follows it at the new spacing.
                    _nextBeatTime = _lastBeatTime + spacing;
                }
                else if (_nextBeatTime > now)
                {
                    // We are partway through a beat: scale what is left of it to the new tempo.
                    _nextBeatTime = now + (_nextBeatTime - now) * spacing / _spacing;
                }
            }
            _spacing = spacing;

            if (_nextBeatTime < now)
            {
                double missed = Math.Floor((now - _nextBeatTime) / spacing) + 1.0;
                _nextIndex += (int)missed;
                _nextBeatTime += missed * spacing;
                _lastBeatTime = _nextBeatTime - spacing;
                _hasLastBeat = true;
            }

            double horizon = now + lookahead;
            int count = 0;
            while (count < capacity && _nextBeatTime < horizon)
            {
                times[count] = _nextBeatTime;
                indices[count] = _nextIndex;
                count++;

                _lastBeatTime = _nextBeatTime;
                _hasLastBeat = true;
                _nextIndex++;
                _nextBeatTime += spacing;
            }
            return count;
        }
    }
}
