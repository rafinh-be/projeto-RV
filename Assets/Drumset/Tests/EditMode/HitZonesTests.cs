using NUnit.Framework;
using UnityEngine;

namespace Drumset.Tests
{
    public class HitZonesTests
    {
        [TestCase(0f, HitZone.Centre)]
        [TestCase(0.299f, HitZone.Centre)]
        [TestCase(0.30f, HitZone.Normal)]
        [TestCase(0.5f, HitZone.Normal)]
        [TestCase(0.80f, HitZone.Edge)]
        [TestCase(0.92f, HitZone.Rim)]
        [TestCase(1.5f, HitZone.Rim)]
        [TestCase(-1f, HitZone.Centre)]
        public void Snare_ClassifiesByRadius(float radial, HitZone expected)
        {
            Assert.AreEqual(expected, HitZones.Classify(DrumPiece.Snare, radial));
        }

        [Test]
        public void Snare_NaNIsNormal()
        {
            Assert.AreEqual(HitZone.Normal, HitZones.Classify(DrumPiece.Snare, float.NaN));
        }

        [TestCase(DrumPiece.Crash)]
        [TestCase(DrumPiece.Ride)]
        [TestCase(DrumPiece.HiHat)]
        public void Cymbals_HaveBellBowAndEdgeButNeverRim(DrumPiece piece)
        {
            Assert.AreEqual(HitZone.Centre, HitZones.Classify(piece, 0.1f));
            Assert.AreEqual(HitZone.Normal, HitZones.Classify(piece, 0.5f));
            Assert.AreEqual(HitZone.Edge, HitZones.Classify(piece, 0.75f));
            Assert.AreEqual(HitZone.Edge, HitZones.Classify(piece, 1.0f));
            Assert.AreEqual(HitZone.Edge, HitZones.Classify(piece, 5.0f));
        }

        [Test]
        public void Kick_IsAlwaysNormal()
        {
            Assert.AreEqual(HitZone.Normal, HitZones.Classify(DrumPiece.Kick, 0.95f));
            Assert.AreEqual(HitZone.Normal, HitZones.Classify(DrumPiece.Kick, 0f));
        }

        [Test]
        public void RadialFraction_UsesTheHorizontalDistanceFromTheAxis()
        {
            Assert.AreEqual(1f, HitZones.RadialFraction(new Vector3(0.5f, 3f, 0f)), 1e-5f);
            Assert.AreEqual(0.5f, HitZones.RadialFraction(new Vector3(0f, 5f, 0.25f)), 1e-5f);
            Assert.AreEqual(0f, HitZones.RadialFraction(Vector3.zero), 1e-5f);
        }

        [Test]
        public void ScaleTables()
        {
            Assert.AreEqual(1f, HitZones.VolumeScale(HitZone.Centre), 1e-6f);
            Assert.AreEqual(1f, HitZones.VolumeScale(HitZone.Normal), 1e-6f);
            Assert.AreEqual(0.85f, HitZones.VolumeScale(HitZone.Edge), 1e-6f);
            Assert.AreEqual(1f, HitZones.VolumeScale(HitZone.Rim), 1e-6f);

            Assert.AreEqual(0.95f, HitZones.PitchScale(HitZone.Centre), 1e-6f);
            Assert.AreEqual(1f, HitZones.PitchScale(HitZone.Normal), 1e-6f);
            Assert.AreEqual(1.05f, HitZones.PitchScale(HitZone.Edge), 1e-6f);
            Assert.AreEqual(1f, HitZones.PitchScale(HitZone.Rim), 1e-6f);
        }
    }
}
