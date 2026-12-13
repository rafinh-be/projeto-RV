using System;

namespace Drumset
{
    /// <summary>Pure scheduling for looping demo patterns.</summary>
    public static class PatternScheduler
    {
        /// <summary>
        /// Writes the indices of events whose beat (repeating every loopLength beats) falls in
        /// [fromBeat, toBeat) and returns how many. An event exactly at fromBeat is included and one
        /// exactly at toBeat is not, so consecutive windows never double or miss an event.
        /// Never writes more than outIndices holds.
        /// </summary>
        public static int Due(DemoEvent[] events, float loopLength, double fromBeat, double toBeat, int[] outIndices)
        {
            if (events == null || outIndices == null) return 0;
            if (!(loopLength > 0f) || !(toBeat > fromBeat)) return 0;

            int count = 0;
            for (int i = 0; i < events.Length; i++)
            {
                double beat = events[i].Beat;
                double loops = Math.Ceiling((fromBeat - beat) / loopLength);
                double time = beat + loops * loopLength;

                while (time < toBeat)
                {
                    if (count >= outIndices.Length) return count;
                    outIndices[count++] = i;
                    time += loopLength;
                }
            }
            return count;
        }

        /// <summary>
        /// For events sorted by beat (one hand's events): the last event at or before beat and the first
        /// event after it, with beats unrolled across loops. Indexes are -1 if the list is empty.
        /// </summary>
        public static void Neighbors(
            DemoEvent[] handEvents,
            float loopLength,
            double beat,
            out int prevIndex,
            out double prevBeat,
            out int nextIndex,
            out double nextBeat)
        {
            prevIndex = -1;
            prevBeat = 0.0;
            nextIndex = -1;
            nextBeat = 0.0;
            if (handEvents == null || handEvents.Length == 0 || !(loopLength > 0f)) return;

            double loops = Math.Floor(beat / loopLength);
            double within = beat - loops * loopLength;

            int last = -1;
            for (int i = 0; i < handEvents.Length; i++)
            {
                if (handEvents[i].Beat <= within) last = i;
                else break;
            }

            if (last >= 0)
            {
                prevIndex = last;
                prevBeat = loops * loopLength + handEvents[last].Beat;
            }
            else
            {
                prevIndex = handEvents.Length - 1;
                prevBeat = (loops - 1.0) * loopLength + handEvents[prevIndex].Beat;
            }

            int next = last + 1;
            if (next < handEvents.Length)
            {
                nextIndex = next;
                nextBeat = loops * loopLength + handEvents[next].Beat;
            }
            else
            {
                nextIndex = 0;
                nextBeat = (loops + 1.0) * loopLength + handEvents[0].Beat;
            }
        }
    }
}
