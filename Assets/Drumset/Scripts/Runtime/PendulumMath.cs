using System;

namespace Drumset
{
    /// <summary>Pure math for the metronome pendulum.</summary>
    public static class PendulumMath
    {
        /// <summary>
        /// Pendulum angle in degrees for a continuous beat position (beat index plus the fraction of the
        /// beat gone by). At an extreme on every whole beat, swinging to alternating sides, and smooth
        /// when the tempo changes because the phase itself is continuous.
        /// </summary>
        public static float AngleForPhase(double beatPhase, float maxAngle)
        {
            if (double.IsNaN(beatPhase) || double.IsInfinity(beatPhase)) return 0f;
            return maxAngle * (float)Math.Cos(Math.PI * beatPhase);
        }

        /// <summary>
        /// Pendulum angle in degrees. It is at an extreme on every beat, swinging to alternating sides:
        /// even beat indices are on the positive side, odd on the negative side.
        /// </summary>
        public static float Angle(double now, double lastBeatTime, int lastBeatIndex, float bpm, float maxAngle)
        {
            if (float.IsNaN(bpm) || double.IsNaN(now) || double.IsNaN(lastBeatTime)) return 0f;

            double secondsPerBeat = BpmMath.SecondsPerBeat(bpm);
            double phase = Math.PI * (now - lastBeatTime) / secondsPerBeat;
            float angle = maxAngle * (float)Math.Cos(phase);
            return (lastBeatIndex & 1) == 0 ? angle : -angle;
        }
    }
}
