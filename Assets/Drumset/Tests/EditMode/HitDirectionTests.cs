using NUnit.Framework;
using UnityEngine;

namespace Drumset.Tests
{
    public class HitDirectionTests
    {
        private static readonly Vector3 Origin = Vector3.zero;

        [Test]
        public void StraightDown_IsDownward()
        {
            Assert.IsTrue(HitDirection.IsDownward(Origin, new Vector3(0f, -0.1f, 0f)));
        }

        [Test]
        public void FortyFiveDegreesDownAndForward_IsDownward()
        {
            Assert.IsTrue(HitDirection.IsDownward(Origin, new Vector3(0f, -0.1f, 0.1f)));
        }

        [Test]
        public void SeventyDegreesFromDown_IsNotDownward()
        {
            Assert.IsFalse(HitDirection.IsDownward(Origin, new Vector3(0.9397f, -0.3420f, 0f)));
        }

        [Test]
        public void Horizontal_IsNotDownward()
        {
            Assert.IsFalse(HitDirection.IsDownward(Origin, new Vector3(0.1f, 0f, 0f)));
        }

        [Test]
        public void Upward_IsNotDownward()
        {
            Assert.IsFalse(HitDirection.IsDownward(Origin, new Vector3(0f, 0.1f, 0f)));
        }

        [Test]
        public void ZeroMovement_IsNotDownward()
        {
            Assert.IsFalse(HitDirection.IsDownward(Origin, Origin));
        }

        [Test]
        public void NaN_IsNotDownward()
        {
            Assert.IsFalse(HitDirection.IsDownward(Origin, new Vector3(0f, float.NaN, 0f)));
            Assert.IsFalse(HitDirection.IsDownward(new Vector3(float.NaN, 0f, 0f), Origin));
        }

        [Test]
        public void WiderAngle_AcceptsTheSeventyDegreeCase()
        {
            Assert.IsTrue(HitDirection.IsDownward(Origin, new Vector3(0.9397f, -0.3420f, 0f), 80f));
        }
    }
}
