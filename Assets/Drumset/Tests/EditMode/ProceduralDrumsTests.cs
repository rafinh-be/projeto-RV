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

        private static void AssertAudibleBoundedAndSilentAtEnd(float[] data, string name)
        {
            Assert.Greater(data.Length, 0, name + " length");
            float peak = 0f;
            foreach (float sample in data)
            {
                Assert.LessOrEqual(Mathf.Abs(sample), 1f, name + " clipping");
                peak = Mathf.Max(peak, Mathf.Abs(sample));
            }
            Assert.Greater(peak, 0.05f, name + " silent");
            Assert.Less(Mathf.Abs(data[data.Length - 1]), 0.01f, name + " tail");
        }

        private static int ZeroCrossings(float[] data)
        {
            int crossings = 0;
            for (int i = 1; i < data.Length; i++)
            {
                if ((data[i - 1] < 0f) != (data[i] < 0f)) crossings++;
            }
            return crossings;
        }

        [Test]
        public void Chick_IsAudibleBoundedAndEndsInSilence()
        {
            AssertAudibleBoundedAndSilentAtEnd(ProceduralDrums.GenerateChick(SampleRate), "chick");
        }

        [Test]
        public void Clicks_AreAudibleBoundedAndEndInSilence()
        {
            AssertAudibleBoundedAndSilentAtEnd(ProceduralDrums.GenerateClick(false, SampleRate), "click");
            AssertAudibleBoundedAndSilentAtEnd(ProceduralDrums.GenerateClick(true, SampleRate), "accent click");
        }

        [Test]
        public void AccentClick_IsHigherPitchedThanPlainClick()
        {
            int plain = ZeroCrossings(ProceduralDrums.GenerateClick(false, SampleRate));
            int accent = ZeroCrossings(ProceduralDrums.GenerateClick(true, SampleRate));
            Assert.Greater(accent, plain);
        }

        [Test]
        public void ChickAndClicks_AreDeterministic()
        {
            CollectionAssert.AreEqual(
                ProceduralDrums.GenerateChick(SampleRate), ProceduralDrums.GenerateChick(SampleRate));
            CollectionAssert.AreEqual(
                ProceduralDrums.GenerateClick(true, SampleRate), ProceduralDrums.GenerateClick(true, SampleRate));
        }

        [Test]
        public void EveryPieceAndZone_IsAudibleBoundedAndEndsInSilence()
        {
            foreach (DrumPiece piece in Enum.GetValues(typeof(DrumPiece)))
            {
                foreach (HitZone zone in Enum.GetValues(typeof(HitZone)))
                {
                    foreach (bool open in new[] { false, true })
                    {
                        float[] data = ProceduralDrums.Generate(piece, open, zone, SampleRate);
                        AssertAudibleBoundedAndSilentAtEnd(data, piece + " " + zone + " open=" + open);
                        CollectionAssert.AreEqual(data, ProceduralDrums.Generate(piece, open, zone, SampleRate));
                    }
                }
            }
        }

        [Test]
        public void ThreeArgumentGenerate_IsTheNormalZone()
        {
            foreach (DrumPiece piece in Enum.GetValues(typeof(DrumPiece)))
            {
                CollectionAssert.AreEqual(
                    ProceduralDrums.Generate(piece, false, SampleRate),
                    ProceduralDrums.Generate(piece, false, HitZone.Normal, SampleRate));
            }
        }

        [Test]
        public void SnareRim_IsShorterThanNormal_AndCentreDiffersFromNormal()
        {
            float[] normal = ProceduralDrums.Generate(DrumPiece.Snare, false, HitZone.Normal, SampleRate);
            float[] rim = ProceduralDrums.Generate(DrumPiece.Snare, false, HitZone.Rim, SampleRate);
            float[] centre = ProceduralDrums.Generate(DrumPiece.Snare, false, HitZone.Centre, SampleRate);
            Assert.Less(rim.Length, normal.Length);
            CollectionAssert.AreNotEqual(centre, normal);
        }

        [Test]
        public void NonPositiveSampleRate_FallsBackToDefault()
        {
            float[] data = ProceduralDrums.Generate(DrumPiece.Kick, false, 0);
            Assert.Greater(data.Length, 0);
        }
    }
}
