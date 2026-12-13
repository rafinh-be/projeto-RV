using NUnit.Framework;
using UnityEngine;

namespace Drumset.Tests
{
    public class MeshFactoryTests
    {
        private static void AssertValid(Mesh mesh)
        {
            Assert.AreEqual(0, mesh.triangles.Length % 3);
            foreach (int index in mesh.triangles)
            {
                Assert.GreaterOrEqual(index, 0);
                Assert.Less(index, mesh.vertexCount);
            }
        }

        [Test]
        public void Lathe_HasTheExpectedCounts()
        {
            Mesh mesh = MeshFactory.Lathe(new[] { new Vector2(0f, 1f), new Vector2(1f, 0f) }, 8);
            Assert.AreEqual(18, mesh.vertexCount);
            Assert.AreEqual(48, mesh.triangles.Length);
            AssertValid(mesh);
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Lathe_TooFewSegmentsBehavesLikeThree()
        {
            Mesh mesh = MeshFactory.Lathe(new[] { new Vector2(0f, 1f), new Vector2(1f, 0f) }, 1);
            Assert.AreEqual(8, mesh.vertexCount);
            AssertValid(mesh);
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Lathe_NullOrTinyProfileGivesAnEmptyMeshWithoutThrowing()
        {
            Mesh none = MeshFactory.Lathe(null, 8);
            Mesh one = MeshFactory.Lathe(new[] { new Vector2(1f, 1f) }, 8);
            Assert.AreEqual(0, none.vertexCount);
            Assert.AreEqual(0, one.vertexCount);
            Object.DestroyImmediate(none);
            Object.DestroyImmediate(one);
        }

        [Test]
        public void Disc_IsFlatWithPlanarUvs()
        {
            Mesh mesh = MeshFactory.Disc(0.1f, 16);
            Assert.AreEqual(17, mesh.vertexCount);
            Assert.AreEqual(48, mesh.triangles.Length);
            Assert.AreEqual(0.2f, mesh.bounds.size.x, 1e-4f);
            Assert.AreEqual(0f, mesh.bounds.size.y, 1e-6f);
            Assert.AreEqual(new Vector2(0.5f, 0.5f), mesh.uv[0]);
            AssertValid(mesh);
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Disc_TooFewSegmentsBehavesLikeThree()
        {
            Mesh mesh = MeshFactory.Disc(1f, 0);
            Assert.AreEqual(4, mesh.vertexCount);
            AssertValid(mesh);
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Ring_HasTheRightSize()
        {
            Mesh mesh = MeshFactory.Ring(0.9f, 1.0f, 0.02f);
            Assert.AreEqual(2.0f, mesh.bounds.size.x, 1e-4f);
            Assert.AreEqual(0.02f, mesh.bounds.size.y, 1e-4f);
            Assert.AreEqual(0f, mesh.bounds.min.y, 1e-4f);
            AssertValid(mesh);
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Cymbal_HasTheRightSize()
        {
            Mesh mesh = MeshFactory.Cymbal(0.2f, 0.04f, 0.03f, 0.01f, 0.003f);
            Assert.AreEqual(0.4f, mesh.bounds.size.x, 1e-4f);
            Assert.AreEqual(0.03f, mesh.bounds.max.y, 1e-4f);
            Assert.AreEqual(-0.013f, mesh.bounds.min.y, 1e-4f);
            AssertValid(mesh);
            Object.DestroyImmediate(mesh);
        }
    }

    public class PoleMathTests
    {
        private static void AssertVector(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(0f, (expected - actual).magnitude, 1e-4f, "expected " + expected + " got " + actual);
        }

        [Test]
        public void Vertical()
        {
            PoleTransform pole = PoleMath.Between(Vector3.zero, new Vector3(0f, 2f, 0f), 0.05f);
            AssertVector(new Vector3(0f, 1f, 0f), pole.Position);
            AssertVector(Vector3.up, pole.Rotation * Vector3.up);
            AssertVector(new Vector3(0.1f, 1f, 0.1f), pole.Scale);
        }

        [Test]
        public void Horizontal()
        {
            PoleTransform pole = PoleMath.Between(Vector3.zero, new Vector3(2f, 0f, 0f), 0.05f);
            AssertVector(new Vector3(1f, 0f, 0f), pole.Position);
            AssertVector(Vector3.right, pole.Rotation * Vector3.up);
            Assert.AreEqual(1f, pole.Scale.y, 1e-4f);
        }

        [Test]
        public void Downward()
        {
            PoleTransform pole = PoleMath.Between(new Vector3(0f, 2f, 0f), Vector3.zero, 0.05f);
            AssertVector(Vector3.down, pole.Rotation * Vector3.up);
        }

        [Test]
        public void ZeroLength()
        {
            PoleTransform pole = PoleMath.Between(Vector3.one, Vector3.one, 0.05f);
            Assert.AreEqual(0f, pole.Scale.y, 1e-6f);
            Assert.Less(Quaternion.Angle(pole.Rotation, Quaternion.identity), 1e-3f);
        }
    }
}
