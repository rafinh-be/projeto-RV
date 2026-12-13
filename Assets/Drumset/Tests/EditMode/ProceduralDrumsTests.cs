using System;
using NUnit.Framework;
using UnityEngine;

namespace Drumset.Tests
{
    public class ProceduralDrumsTests
    {
        private const int SampleRate = 44100;

        [Test]
        public void EveryPiece_IsAudibleBoundedAndEndsInSilence()
        {
            foreach (DrumPiece piece in Enum.GetValues(typeof(DrumPiece)))
            {
                foreach (bool open in new[] { false, true })
                {
                    float[] data = ProceduralDrums.Generate(piece, open, SampleRate);
                    Assert.Greater(data.Length, 0, piece + " length");

                    float peak = 0f;
                    foreach (float sample in data)
                    {
                        Assert.LessOrEqual(Mathf.Abs(sample), 1f, piece + " clipping");
                        peak = Mathf.Max(peak, Mathf.Abs(sample));
                    }
                    Assert.Greater(peak, 0.05f, piece + " silent");
                    Assert.Less(Mathf.Abs(data[data.Length - 1]), 0.01f, piece + " tail");
                }
            }
        }

        [Test]
        public void OpenHiHat_IsLongerThanClosed()
        {
            int closed = ProceduralDrums.Generate(DrumPiece.HiHat, false, SampleRate).Length;
            int open = ProceduralDrums.Generate(DrumPiece.HiHat, true, SampleRate).Length;
            Assert.Greater(open, closed);
        }

        [Test]
        public void Output_IsDeterministic()
        {
            float[] a = ProceduralDrums.Generate(DrumPiece.Snare, false, SampleRate);
            float[] b = ProceduralDrums.Generate(DrumPiece.Snare, false, SampleRate);
            CollectionAssert.AreEqual(a, b);
        }

        [Test]
        public void NonPositiveSampleRate_FallsBackToDefault()
        {
            float[] data = ProceduralDrums.Generate(DrumPiece.Kick, false, 0);
            Assert.Greater(data.Length, 0);
        }
    }
}
