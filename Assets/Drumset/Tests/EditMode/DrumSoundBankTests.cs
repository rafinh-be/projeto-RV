using NUnit.Framework;
using UnityEngine;

namespace Drumset.Tests
{
    public class DrumSoundBankTests
    {
        private GameObject _go;
        private DrumSoundBank _bank;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("bank");
            _bank = _go.AddComponent<DrumSoundBank>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
        }

        private static AudioClip Clip(string name)
        {
            return AudioClip.Create(name, 100, 1, 44100, false);
        }

        private static DrumSoundBank.ClipGroup Group(params AudioClip[] clips)
        {
            return new DrumSoundBank.ClipGroup { clips = clips };
        }

        private void SetEntry(DrumSoundBank.Entry entry)
        {
            _bank.SetEntries(new[] { entry });
        }

        [Test]
        public void Layers_ChooseByStrength_WithGainInsideTheLayer()
        {
            AudioClip a = Clip("a"), b = Clip("b"), c = Clip("c");
            SetEntry(new DrumSoundBank.Entry
            {
                piece = DrumPiece.Snare,
                layers = new[] { Group(a), Group(b), Group(c) }
            });

            Assert.AreSame(a, _bank.Get(DrumPiece.Snare, false, HitZone.Normal, 0.1f, out bool zoneSpecific, out float gain));
            Assert.IsTrue(zoneSpecific);
            Assert.AreEqual(0.72f, gain, 1e-5f);

            Assert.AreSame(b, _bank.Get(DrumPiece.Snare, false, HitZone.Normal, 0.5f, out _, out gain));
            Assert.AreEqual(0.8f, gain, 1e-5f);

            Assert.AreSame(c, _bank.Get(DrumPiece.Snare, false, HitZone.Normal, 1f, out _, out gain));
            Assert.AreEqual(1f, gain, 1e-5f);
        }

        [Test]
        public void RimLayers_PlayForARimHit()
        {
            AudioClip r = Clip("r");
            SetEntry(new DrumSoundBank.Entry
            {
                piece = DrumPiece.Snare,
                rimLayers = new[] { Group(r) }
            });

            AudioClip clip = _bank.Get(DrumPiece.Snare, false, HitZone.Rim, 0.5f, out bool zoneSpecific, out float gain);

            Assert.AreSame(r, clip);
            Assert.IsTrue(zoneSpecific);
            Assert.AreEqual(0.5f, gain, 1e-5f);
        }

        [Test]
        public void FlatClips_GainFollowsStrength_AndAStandInIsNotZoneSpecific()
        {
            AudioClip x = Clip("x");
            SetEntry(new DrumSoundBank.Entry { piece = DrumPiece.Snare, clips = new[] { x } });

            Assert.AreSame(x, _bank.Get(DrumPiece.Snare, false, HitZone.Normal, 0.4f, out bool normalSpecific, out float gain));
            Assert.IsTrue(normalSpecific);
            Assert.AreEqual(0.4f, gain, 1e-5f);

            Assert.AreSame(x, _bank.Get(DrumPiece.Snare, false, HitZone.Edge, 0.4f, out bool edgeSpecific, out _));
            Assert.IsFalse(edgeSpecific);
        }

        [Test]
        public void NoEntries_FallBackToAGeneratedClip()
        {
            AudioClip clip = _bank.Get(DrumPiece.Snare, false, HitZone.Normal, 0.3f, out bool zoneSpecific, out float gain);

            Assert.IsNotNull(clip);
            Assert.IsTrue(zoneSpecific);
            Assert.AreEqual(0.3f, gain, 1e-5f);
        }

        [Test]
        public void BadStrength_StaysInRange()
        {
            AudioClip a = Clip("a"), b = Clip("b"), c = Clip("c");
            SetEntry(new DrumSoundBank.Entry
            {
                piece = DrumPiece.Snare,
                layers = new[] { Group(a), Group(b), Group(c) }
            });

            Assert.AreSame(a, _bank.Get(DrumPiece.Snare, false, HitZone.Normal, float.NaN, out _, out float nanGain));
            Assert.AreEqual(0.6f, nanGain, 1e-5f);

            Assert.AreSame(c, _bank.Get(DrumPiece.Snare, false, HitZone.Normal, 7f, out _, out float highGain));
            Assert.AreEqual(1f, highGain, 1e-5f);
        }

        [Test]
        public void EmptyLayer_FallsBackToANeighbour()
        {
            AudioClip a = Clip("a"), c = Clip("c");
            SetEntry(new DrumSoundBank.Entry
            {
                piece = DrumPiece.Snare,
                layers = new[] { Group(a), Group(), Group(c) }
            });

            AudioClip clip = _bank.Get(DrumPiece.Snare, false, HitZone.Normal, 0.5f, out _, out _);

            Assert.IsTrue(clip == a || clip == c);
        }

        [Test]
        public void Takes_NeverRepeatBackToBack()
        {
            AudioClip t1 = Clip("t1"), t2 = Clip("t2"), t3 = Clip("t3");
            SetEntry(new DrumSoundBank.Entry
            {
                piece = DrumPiece.Snare,
                layers = new[] { Group(t1, t2, t3) }
            });

            AudioClip previous = null;
            for (int i = 0; i < 30; i++)
            {
                AudioClip clip = _bank.Get(DrumPiece.Snare, false, HitZone.Normal, 0.5f, out _, out _);

                Assert.IsNotNull(clip);
                Assert.AreNotSame(previous, clip);
                previous = clip;
            }
        }

        [Test]
        public void FourArgumentGet_StillWorks()
        {
            AudioClip x = Clip("x");
            SetEntry(new DrumSoundBank.Entry { piece = DrumPiece.Snare, clips = new[] { x } });

            Assert.AreSame(x, _bank.Get(DrumPiece.Snare, false, HitZone.Normal, out bool zoneSpecific));
            Assert.IsTrue(zoneSpecific);
        }

        [Test]
        public void OpenHat_UsesOpenLayers()
        {
            AudioClip open = Clip("open"), closed = Clip("closed");
            SetEntry(new DrumSoundBank.Entry
            {
                piece = DrumPiece.HiHat,
                layers = new[] { Group(closed) },
                openLayers = new[] { Group(open) }
            });

            Assert.AreSame(open, _bank.Get(DrumPiece.HiHat, true, HitZone.Normal, 0.5f, out _, out _));
            Assert.AreSame(closed, _bank.Get(DrumPiece.HiHat, false, HitZone.Normal, 0.5f, out _, out _));
        }
    }
}
