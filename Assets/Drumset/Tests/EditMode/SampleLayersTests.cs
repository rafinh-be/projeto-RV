using NUnit.Framework;

namespace Drumset.Tests
{
    public class SampleLayersTests
    {
        [TestCase(0f, 0)]
        [TestCase(0.33f, 0)]
        [TestCase(0.34f, 1)]
        [TestCase(0.66f, 1)]
        [TestCase(0.67f, 2)]
        [TestCase(1f, 2)]
        [TestCase(-1f, 0)]
        [TestCase(2f, 2)]
        [TestCase(float.NaN, 0)]
        public void Layer_ThreeLayers_SplitsTheStrengthRange(float strength, int expected)
        {
            Assert.AreEqual(expected, SampleLayers.Layer(strength, 3));
        }

        [Test]
        public void Layer_ZeroOrOneLayer_IsAlwaysZero()
        {
            Assert.AreEqual(0, SampleLayers.Layer(0.9f, 0));
            Assert.AreEqual(0, SampleLayers.Layer(0.9f, 1));
        }

        [Test]
        public void Gain_SingleClip_FollowsStrength()
        {
            Assert.AreEqual(0.5f, SampleLayers.Gain(0.5f, 1), 1e-5f);
            Assert.AreEqual(0.5f, SampleLayers.Gain(0.5f, 0), 1e-5f);
            Assert.AreEqual(0f, SampleLayers.Gain(float.NaN, 1), 1e-5f);
            Assert.AreEqual(1f, SampleLayers.Gain(2f, 1), 1e-5f);
        }

        [TestCase(0f, 0.6f)]
        [TestCase(0.25f, 0.9f)]
        [TestCase(0.5f, 0.8f)]
        [TestCase(1f, 1f)]
        [TestCase(float.NaN, 0.6f)]
        public void Gain_ThreeLayers_RisesWithinEachLayer(float strength, float expected)
        {
            Assert.AreEqual(expected, SampleLayers.Gain(strength, 3), 1e-5f);
        }

        [Test]
        public void NextRoundRobin_OneOrNoTakes_IsZero()
        {
            Assert.AreEqual(0, SampleLayers.NextRoundRobin(0, 0, 0.5f));
            Assert.AreEqual(0, SampleLayers.NextRoundRobin(1, 0, 0.5f));
        }

        [TestCase(0.0f, 0)]
        [TestCase(0.5f, 2)]
        [TestCase(0.99f, 2)]
        [TestCase(1.0f, 2)]
        public void NextRoundRobin_ThreeTakesAfterTake1_SkipsTake1(float random, int expected)
        {
            Assert.AreEqual(expected, SampleLayers.NextRoundRobin(3, 1, random));
        }

        [Test]
        public void NextRoundRobin_NoPreviousTake_ChoosesAnyTake()
        {
            Assert.AreEqual(1, SampleLayers.NextRoundRobin(3, -1, 0.5f));
            Assert.AreEqual(2, SampleLayers.NextRoundRobin(3, 5, 0.99f));
        }

        [Test]
        public void NextRoundRobin_TwoTakes_AlternatesWhateverTheRandomNumber()
        {
            Assert.AreEqual(1, SampleLayers.NextRoundRobin(2, 0, 0f));
            Assert.AreEqual(1, SampleLayers.NextRoundRobin(2, 0, 1f));
            Assert.AreEqual(0, SampleLayers.NextRoundRobin(2, 1, 0f));
            Assert.AreEqual(0, SampleLayers.NextRoundRobin(2, 1, 1f));
        }

        [Test]
        public void NextRoundRobin_NeverRepeatsAndStaysInRange()
        {
            for (int count = 2; count <= 6; count++)
            {
                for (int last = 0; last < count; last++)
                {
                    for (int step = 0; step <= 20; step++)
                    {
                        float random = step / 20f;
                        int next = SampleLayers.NextRoundRobin(count, last, random);

                        Assert.GreaterOrEqual(next, 0);
                        Assert.Less(next, count);
                        Assert.AreNotEqual(last, next);
                    }
                }
            }
        }
    }
}
