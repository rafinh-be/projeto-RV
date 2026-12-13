using NUnit.Framework;
using UnityEngine;

namespace Drumset.Tests
{
    public class BpmMathTests
    {
        [Test]
        public void Clamp_LimitsToRange_AndNaNGivesDefault()
        {
            Assert.AreEqual(BpmMath.MinBpm, BpmMath.Clamp(5f));
            Assert.AreEqual(BpmMath.MaxBpm, BpmMath.Clamp(999f));
            Assert.AreEqual(120f, BpmMath.Clamp(120f));
            Assert.AreEqual(BpmMath.DefaultBpm, BpmMath.Clamp(float.NaN));
        }

        [Test]
        public void SecondsPerBeat_At120IsHalfASecond()
        {
            Assert.AreEqual(0.5f, BpmMath.SecondsPerBeat(120f), 1e-5f);
        }

        [Test]
        public void BpmForWeight_BottomFastTopSlow()
        {
            Assert.AreEqual(208f, BpmMath.BpmForWeight(0f), 1e-3f);
            Assert.AreEqual(40f, BpmMath.BpmForWeight(1f), 1e-3f);
            Assert.AreEqual(124f, BpmMath.BpmForWeight(0.5f), 1e-3f);
        }

        [Test]
        public void BpmForWeight_ClampsOutOfRangeAndNaN()
        {
            Assert.AreEqual(208f, BpmMath.BpmForWeight(-3f), 1e-3f);
            Assert.AreEqual(40f, BpmMath.BpmForWeight(7f), 1e-3f);
            Assert.AreEqual(208f, BpmMath.BpmForWeight(float.NaN), 1e-3f);
        }

        [Test]
        public void WeightForBpm_IsTheInverse()
        {
            foreach (float t in new[] { 0f, 0.25f, 0.5f, 0.8f, 1f })
            {
                Assert.AreEqual(t, BpmMath.WeightForBpm(BpmMath.BpmForWeight(t)), 1e-4f);
            }
        }

        [Test]
        public void ProjectOnSegment_StartMidEndAndBeyond()
        {
            var a = new Vector3(0f, 0f, 0f);
            var b = new Vector3(0f, 2f, 0f);
            Assert.AreEqual(0f, BpmMath.ProjectOnSegment(a, a, b), 1e-5f);
            Assert.AreEqual(1f, BpmMath.ProjectOnSegment(b, a, b), 1e-5f);
            Assert.AreEqual(0.5f, BpmMath.ProjectOnSegment(new Vector3(3f, 1f, 0f), a, b), 1e-5f);
            Assert.AreEqual(1f, BpmMath.ProjectOnSegment(new Vector3(0f, 9f, 0f), a, b), 1e-5f);
            Assert.AreEqual(0f, BpmMath.ProjectOnSegment(new Vector3(0f, -9f, 0f), a, b), 1e-5f);
        }

        [Test]
        public void ProjectOnSegment_DegenerateSegmentIsZero()
        {
            Assert.AreEqual(0f, BpmMath.ProjectOnSegment(Vector3.one, Vector3.zero, Vector3.zero));
        }
    }
}
