using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>How the two pictures lie on the board: over its whole box, nose up, and neither of them mirrored.</summary>
    [TestFixture]
    public class BoardArtTests
    {
        private static ArtPart Part(string name)
        {
            foreach (ArtPart part in BoardArt.Build().Parts)
            {
                if (part.Name == name) return part;
            }
            Assert.Fail("no part " + name);
            return null;
        }

        [Test]
        public void Build_HasItsThreeParts()
        {
            var names = new List<string>();
            foreach (ArtPart part in BoardArt.Build().Parts)
            {
                names.Add(part.Name);
                Assert.Greater(part.TriangleCount, 0, part.Name);
            }
            CollectionAssert.AreEquivalent(new[] { "Top", "Base", "Edge" }, names);
        }

        [TestCase("Top", 1f)]
        [TestCase("Base", -1f)]
        public void Picture_LiesFlatOverTheWholeBoard(string name, float side)
        {
            ArtPart part = Part(name);
            Assert.AreEqual(part.Vertices.Count, part.Uvs.Count);
            for (int i = 0; i < part.Vertices.Count; i++)
            {
                Vec3 v = part.Vertices[i];
                Assert.AreEqual(0.5f + side * v.X / RiderProportions.BoardWidth, part.Uvs[i].X, 1e-4f);
                Assert.AreEqual(v.Z / RiderProportions.BoardLength + 0.5f, part.Uvs[i].Y, 1e-4f, "the nose is the picture's top");
                Assert.That(part.Uvs[i].X, Is.InRange(-1e-4f, 1.0001f));
                Assert.That(part.Uvs[i].Y, Is.InRange(-1e-4f, 1.0001f));
            }
        }

        // A front face runs clockwise as it is seen. Where its corners run clockwise in the picture too,
        // the picture is seen as it is; the other way round it would be mirrored
        [TestCase("Top", 1f)]
        [TestCase("Base", -1f)]
        public void Picture_IsNotMirrored(string name, float up)
        {
            ArtPart part = Part(name);
            for (int i = 0; i < part.Vertices.Count; i += 3)
            {
                Vec3 face = Vec3.Cross(part.Vertices[i + 1] - part.Vertices[i], part.Vertices[i + 2] - part.Vertices[i]);
                Assert.Greater(face.Y * up, 0f, "it faces its own way");

                Vec2 a = part.Uvs[i], b = part.Uvs[i + 1], c = part.Uvs[i + 2];
                float turn = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
                Assert.Less(turn, 0f, "clockwise in the picture");
            }
        }

        [Test]
        public void Board_FillsTheSizeThePoseCountsOn()
        {
            Assert.IsTrue(BoardArt.Build().Bounds(out Vec3 min, out Vec3 max));
            Assert.AreEqual(RiderProportions.BoardLength, max.Z - min.Z, 0.02f);
            Assert.AreEqual(RiderProportions.BoardWidth, max.X - min.X, 0.02f);
            Assert.AreEqual(-BoardArt.HalfThickness, min.Y, 0.002f, "the base lies where the block's did");
            Assert.AreEqual(0f, BoardArt.Kick(0f));
            Assert.That(BoardArt.HalfWidth(0f), Is.InRange(0.1f, RiderProportions.BoardWidth * 0.5f));
        }

        [Test]
        public void BootsAndBindings_HaveTheirParts()
        {
            CollectionAssert.AreEquivalent(new[] { "Binding", "Strap", "Metal" }, Names(BindingArt.Build()));
            CollectionAssert.AreEquivalent(new[] { "Boot", "BootTrim" }, Names(BootArt.Build(true)));
            CollectionAssert.AreEquivalent(new[] { "Boot", "BootTrim" }, Names(BootArt.Build(false)));
        }

        private static List<string> Names(ArtModel model)
        {
            var names = new List<string>();
            foreach (ArtPart part in model.Parts) names.Add(part.Name);
            return names;
        }
    }
}
