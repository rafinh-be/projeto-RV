using NUnit.Framework;
using UnityEngine;

namespace Drumset.Tests
{
    public class StickBoundsTests
    {
        private static readonly Vector3 Home = new Vector3(0f, 1f, 0.5f);

        [Test]
        public void FarAway_IsLost()
        {
            Assert.IsTrue(StickBounds.IsLost(new Vector3(0f, -50f, 0f), Home, 10f));
        }

        [Test]
        public void NearHome_IsNotLost()
        {
            Assert.IsFalse(StickBounds.IsLost(Home + new Vector3(0.5f, 0f, 0f), Home, 10f));
        }

        [Test]
        public void NaNPosition_IsLost()
        {
            Assert.IsTrue(StickBounds.IsLost(new Vector3(float.NaN, 0f, 0f), Home, 10f));
        }

        [Test]
        public void InfinitePosition_IsLost()
        {
            Assert.IsTrue(StickBounds.IsLost(new Vector3(0f, float.PositiveInfinity, 0f), Home, 10f));
        }
    }
}
