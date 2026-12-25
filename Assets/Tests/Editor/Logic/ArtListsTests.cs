using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;

namespace Shredsquatch.Tests
{
    /// <summary>The lists a chunk's models borrow while they are made into meshes.</summary>
    [TestFixture]
    public class ArtListsTests
    {
        private static ArtModel Ground(int chunk) => GroundScatter.Build(12345, chunk, 3, 256f, (x, z) => x * 0.02f - z * 0.3f);

        [SetUp]
        public void SetUp()
        {
            ArtLists<Vec3>.Clear();
            ArtLists<Vec2>.Clear();
        }

        [TearDown]
        public void TearDown() => SetUp();

        [Test]
        public void AListGivenBack_IsTheNextOneTaken_AndIsEmpty()
        {
            List<Vec3> list = ArtLists<Vec3>.Take();
            for (int i = 0; i < 100; i++) list.Add(Vec3.Up);
            ArtLists<Vec3>.Give(list);

            Assert.AreEqual(1, ArtLists<Vec3>.Count);
            Assert.AreSame(list, ArtLists<Vec3>.Take());
            Assert.AreEqual(0, list.Count);
            Assert.AreEqual(0, ArtLists<Vec3>.Kept);
        }

        [Test]
        public void WhatWaits_StaysWithinItsLimits()
        {
            for (int i = 0; i < 40; i++) ArtLists<Vec3>.Give(new List<Vec3>(ArtLists<Vec3>.MaxKept / 8));
            Assert.AreEqual(8, ArtLists<Vec3>.Count);

            ArtLists<Vec3>.Clear();
            for (int i = 0; i < 40; i++) ArtLists<Vec3>.Give(new List<Vec3>(4));
            Assert.AreEqual(ArtLists<Vec3>.MaxLists, ArtLists<Vec3>.Count);

            ArtLists<Vec3>.Clear();
            ArtLists<Vec3>.Give(new List<Vec3>(ArtLists<Vec3>.MaxKept + 1));
            Assert.AreEqual(0, ArtLists<Vec3>.Count);
        }

        [Test]
        public void TheSameChunk_IsTheSameGround_InUsedLists()
        {
            ArtModel fresh = Ground(1);
            var before = new List<Vec3>();
            var normals = new List<Vec3>();
            foreach (ArtPart part in fresh.Parts)
            {
                before.AddRange(part.Vertices);
                normals.AddRange(part.Normals);
            }
            fresh.Release();
            Assert.AreEqual(0, fresh.TriangleCount);
            Assert.Greater(ArtLists<Vec3>.Count, 0);

            Ground(2).Release();
            ArtModel again = Ground(1);
            int at = 0;
            foreach (ArtPart part in again.Parts)
            {
                Assert.AreEqual(part.Vertices.Count, part.Normals.Count);
                for (int i = 0; i < part.Vertices.Count; i++, at++)
                {
                    Assert.AreEqual(before[at], part.Vertices[i]);
                    Assert.AreEqual(normals[at], part.Normals[i]);
                }
            }
            Assert.AreEqual(before.Count, at);
        }

        [Test]
        public void TwoModelsAtOnce_NeverShareAList()
        {
            Ground(1).Release();
            ArtModel one = Ground(1), two = Ground(2);
            var seen = new HashSet<List<Vec3>>();
            foreach (ArtModel model in new[] { one, two })
            {
                foreach (ArtPart part in model.Parts)
                {
                    Assert.IsTrue(seen.Add(part.Vertices));
                    Assert.IsTrue(seen.Add(part.Normals));
                }
            }
        }

        [Test]
        public void ReleasingTwice_OrAModelOfItsOwn_GivesNothingAway()
        {
            ArtModel ground = Ground(1);
            ground.Release();
            int count = ArtLists<Vec3>.Count;
            ground.Release();
            Assert.AreEqual(count, ArtLists<Vec3>.Count);

            ArtModel own = new ModelBuilder("Own").Box(1f, 1f, 1f).Build();
            own.Release();
            Assert.AreEqual(count, ArtLists<Vec3>.Count);
            Assert.AreEqual(12, own.TriangleCount);
        }
    }
}
