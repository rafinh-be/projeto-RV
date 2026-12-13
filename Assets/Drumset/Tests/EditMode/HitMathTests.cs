using NUnit.Framework;
using UnityEngine;

namespace Drumset.Tests
{
    public class HitMathTests
    {
        [Test]
        public void Speed_ZeroDt_ReturnsZero()
        {
            Assert.AreEqual(0f, HitMath.Speed(Vector3.zero, Vector3.one, 0f));
        }

        [Test]
        public void Speed_NegativeDt_ReturnsZero()
        {
            Assert.AreEqual(0f, HitMath.Speed(Vector3.zero, Vector3.one, -0.02f));
        }

        [Test]
        public void Speed_Computes()
        {
            Assert.AreEqual(4f, HitMath.Speed(Vector3.zero, new Vector3(0, 0, 2), 0.5f), 1e-5f);
        }

        [Test]
        public void Speed_NaN_ReturnsZero()
        {
            Assert.AreEqual(0f, HitMath.Speed(Vector3.zero, new Vector3(float.NaN, 0, 0), 0.02f));
        }

        [Test]
        public void Strength_BelowMin_IsZero()
        {
            Assert.AreEqual(0f, HitMath.Strength(0.2f, 0.3f, 4f));
        }

        [Test]
        public void Strength_AtMin_IsPointOne()
        {
            Assert.AreEqual(0.1f, HitMath.Strength(0.3f, 0.3f, 4f), 1e-5f);
        }

        [Test]
        public void Strength_AtMaxAndAbove_IsOne()
        {
            Assert.AreEqual(1f, HitMath.Strength(4f, 0.3f, 4f), 1e-5f);
            Assert.AreEqual(1f, HitMath.Strength(9f, 0.3f, 4f), 1e-5f);
        }

        [Test]
        public void Strength_NaN_IsZero()
        {
            Assert.AreEqual(0f, HitMath.Strength(float.NaN, 0.3f, 4f));
        }
    }
}
