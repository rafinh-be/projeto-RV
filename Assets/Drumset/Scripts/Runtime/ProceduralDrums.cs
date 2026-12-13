using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// Generates simple synthetic drum sounds so the kit works with no imported audio.
    /// Output is mono samples in [-1, 1], deterministic per piece, ending in silence.
    /// </summary>
    public static class ProceduralDrums
    {
        private const int DefaultSampleRate = 44100;
        private const float PeakLevel = 0.9f;
        private const float FadeOutSeconds = 0.02f;

        public static float[] Generate(DrumPiece piece, bool hiHatOpen, int sampleRate)
        {
            if (sampleRate <= 0) sampleRate = DefaultSampleRate;

            bool open = piece == DrumPiece.HiHat && hiHatOpen;
            int count = Mathf.Max(1, Mathf.CeilToInt(DurationFor(piece, open) * sampleRate));
            var data = new float[count];
            var rng = new System.Random(1000 + (int)piece * 2 + (open ? 1 : 0));

            float phase = 0f;
            float phase2 = 0f;
            float previousNoise = 0f;
            float peak = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)sampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float bright = noise - previousNoise; // first difference: a cheap high-pass
                previousNoise = noise;

                float s = SampleFor(piece, open, t, noise, bright, ref phase, ref phase2, sampleRate);
                data[i] = s;
                float abs = Mathf.Abs(s);
                if (abs > peak) peak = abs;
            }

            float norm = peak > 1e-6f ? PeakLevel / peak : 1f;
            int fade = Mathf.Min(count, Mathf.CeilToInt(FadeOutSeconds * sampleRate));
            for (int i = 0; i < count; i++)
            {
                float gain = norm;
                int fromEnd = count - 1 - i;
                if (fromEnd < fade) gain *= fromEnd / (float)fade;
                data[i] *= gain;
            }
            return data;
        }

        /// <summary>The short "chick" of a hi-hat pedal closing. Mono, deterministic, ends in silence.</summary>
        public static float[] GenerateChick(int sampleRate)
        {
            if (sampleRate <= 0) sampleRate = DefaultSampleRate;

            int count = Mathf.Max(1, Mathf.CeilToInt(0.06f * sampleRate));
            var data = new float[count];
            var rng = new System.Random(2000);
            float previousNoise = 0f;
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)sampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float bright = noise - previousNoise;
                previousNoise = noise;

                phase += 2f * Mathf.PI * 1800f / sampleRate;
                data[i] = bright * Env(t, 70f) + 0.3f * Mathf.Sin(phase) * Env(t, 110f);
            }

            NormalizeAndFade(data, sampleRate, 0.01f);
            return data;
        }

        /// <summary>A metronome click. The accent click is higher pitched. Mono, deterministic.</summary>
        public static float[] GenerateClick(bool accent, int sampleRate)
        {
            if (sampleRate <= 0) sampleRate = DefaultSampleRate;

            int count = Mathf.Max(1, Mathf.CeilToInt(0.04f * sampleRate));
            var data = new float[count];
            float hertz = accent ? 2400f : 1600f;
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)sampleRate;
                phase += 2f * Mathf.PI * hertz / sampleRate;
                data[i] = Mathf.Sin(phase) * Env(t, 100f);
            }

            NormalizeAndFade(data, sampleRate, 0.005f);
            return data;
        }

        private static void NormalizeAndFade(float[] data, int sampleRate, float fadeSeconds)
        {
            float peak = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float abs = Mathf.Abs(data[i]);
                if (abs > peak) peak = abs;
            }

            float norm = peak > 1e-6f ? PeakLevel / peak : 1f;
            int fade = Mathf.Min(data.Length, Mathf.CeilToInt(fadeSeconds * sampleRate));
            for (int i = 0; i < data.Length; i++)
            {
                float gain = norm;
                int fromEnd = data.Length - 1 - i;
                if (fromEnd < fade) gain *= fromEnd / (float)fade;
                data[i] *= gain;
            }
        }

        private static float DurationFor(DrumPiece piece, bool open)
        {
            switch (piece)
            {
                case DrumPiece.Kick: return 0.45f;
                case DrumPiece.Snare: return 0.25f;
                case DrumPiece.HiHat: return open ? 0.6f : 0.08f;
                case DrumPiece.Tom1:
                case DrumPiece.Tom2:
                case DrumPiece.FloorTom: return 0.5f;
                case DrumPiece.Crash: return 1.5f;
                case DrumPiece.Ride: return 1.2f;
                default: return 0.3f;
            }
        }

        private static float SampleFor(
            DrumPiece piece, bool open, float t, float noise, float bright,
            ref float phase, ref float phase2, int sampleRate)
        {
            switch (piece)
            {
                case DrumPiece.Kick:
                    return Tone(ref phase, 120f, 45f, 0.05f, t, sampleRate) * Env(t, 9f);
                case DrumPiece.Snare:
                    return noise * 0.7f * Env(t, 18f)
                         + Tone(ref phase, 190f, 170f, 0.05f, t, sampleRate) * 0.5f * Env(t, 25f);
                case DrumPiece.HiHat:
                    return bright * Env(t, open ? 7f : 60f);
                case DrumPiece.Tom1:
                    return Tone(ref phase, 200f, 130f, 0.06f, t, sampleRate) * Env(t, 8f);
                case DrumPiece.Tom2:
                    return Tone(ref phase, 150f, 100f, 0.06f, t, sampleRate) * Env(t, 8f);
                case DrumPiece.FloorTom:
                    return Tone(ref phase, 100f, 65f, 0.06f, t, sampleRate) * Env(t, 7f);
                case DrumPiece.Crash:
                    return bright * Env(t, 3.5f);
                case DrumPiece.Ride:
                    return bright * 0.4f * Env(t, 2.5f)
                         + Tone(ref phase, 3100f, 3100f, 1f, t, sampleRate) * 0.3f * Env(t, 4f)
                         + Tone(ref phase2, 4700f, 4700f, 1f, t, sampleRate) * 0.2f * Env(t, 4f);
                default:
                    return 0f;
            }
        }

        private static float Env(float t, float decay)
        {
            return Mathf.Exp(-t * decay);
        }

        /// <summary>Sine whose frequency glides from startHz down to endHz with the given time constant.</summary>
        private static float Tone(ref float phase, float startHz, float endHz, float sweepSeconds, float t, int sampleRate)
        {
            float hz = endHz + (startHz - endHz) * Mathf.Exp(-t / sweepSeconds);
            phase += 2f * Mathf.PI * hz / sampleRate;
            return Mathf.Sin(phase);
        }
    }
}
