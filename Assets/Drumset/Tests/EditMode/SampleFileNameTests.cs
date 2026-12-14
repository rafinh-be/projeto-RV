using NUnit.Framework;

namespace Drumset.Tests
{
    public class SampleFileNameTests
    {
        [TestCase("normal_1_1.ogg", SampleVariant.Normal, 1, 1)]
        [TestCase("Rim_2_3.OGG", SampleVariant.Rim, 2, 3)]
        [TestCase("open_1_2", SampleVariant.Open, 1, 2)]
        [TestCase("chick_1_1.wav", SampleVariant.Chick, 1, 1)]
        [TestCase("centre_3_1.ogg", SampleVariant.Centre, 3, 1)]
        [TestCase("edge_1_1.ogg", SampleVariant.Edge, 1, 1)]
        [TestCase("Assets/Drumset/Audio/Kit/Snare/normal_2_2.ogg", SampleVariant.Normal, 2, 2)]
        public void Valid_NamesParse(string name, SampleVariant variant, int layer, int take)
        {
            Assert.IsTrue(SampleFileName.TryParse(name, out SampleVariant v, out int l, out int t));
            Assert.AreEqual(variant, v);
            Assert.AreEqual(layer, l);
            Assert.AreEqual(take, t);
        }

        [TestCase("foo_1_1.ogg")]
        [TestCase("normal_0_1.ogg")]
        [TestCase("normal_1_0.ogg")]
        [TestCase("normal_a_1.ogg")]
        [TestCase("normal_1.ogg")]
        [TestCase("normal_1_1_1.ogg")]
        [TestCase("normal__1.ogg")]
        [TestCase("normal_+1_1.ogg")]
        [TestCase("")]
        [TestCase(null)]
        public void Invalid_NamesAreRejected(string name)
        {
            Assert.IsFalse(SampleFileName.TryParse(name, out _, out _, out _));
        }
    }
}
