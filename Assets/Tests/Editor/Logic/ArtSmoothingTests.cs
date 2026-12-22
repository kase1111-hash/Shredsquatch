using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Rounding by normals: small angles run into each other, sharp ones stay edges, no triangle moves,
    /// and a paint that never asked for it stays flat.
    /// </summary>
    [TestFixture]
    public class ArtSmoothingTests
    {
        private static ArtPart Tube(int sides, float crease)
        {
            var b = new ModelBuilder("Tube").Paint("P", new ArtColor(1f, 1f, 1f)).Soft(crease);
            b.Tube(new Vec3(0f, 0f, 0f), new Vec3(0f, 1f, 0f), 0.5f, 0.5f, sides);
            return b.Build().Parts[0];
        }

        private static Vec3 Face(ArtPart part, int vertex)
        {
            int t = vertex / 3 * 3;
            return Vec3.Cross(part.Vertices[t + 1] - part.Vertices[t], part.Vertices[t + 2] - part.Vertices[t]).Normalized();
        }

        [Test]
        public void Tube_IsRoundAroundAndKeepsItsRims()
        {
            ArtPart part = Tube(16, 40f);
            for (int i = 0; i < part.Vertices.Count; i++)
            {
                Vec3 v = part.Vertices[i], n = part.Normals[i];
                Assert.AreEqual(1f, n.Length, 1e-3f);
                Vec3 expected = MathF.Abs(Face(part, i).Y) > 0.5f
                    ? new Vec3(0f, v.Y > 0.5f ? 1f : -1f, 0f)
                    : new Vec3(v.X, 0f, v.Z).Normalized();
                // Two triangles of a side meet at one corner and one at the next, so a normal leans a little
                Assert.Greater(Vec3.Dot(expected, n), 0.99f, "vertex " + i);
            }
        }

        [Test]
        public void Vertices_StayWhereTheyWere()
        {
            CollectionAssert.AreEqual(Tube(12, 0f).Vertices, Tube(12, 60f).Vertices);
        }

        [Test]
        public void SharperThanTheCrease_StaysFlat()
        {
            var box = new ModelBuilder("Box").Paint("P", new ArtColor(1f, 1f, 1f)).Soft(80f);
            box.Box(1f, 1f, 1f);
            ArtPart part = box.Build().Parts[0];
            for (int i = 0; i < part.Normals.Count; i++) Assert.Greater(Vec3.Dot(Face(part, i), part.Normals[i]), 0.9999f);
        }

        [Test]
        public void Zero_MakesFlatAgain_AndTwiceIsOnce()
        {
            ArtPart part = Tube(16, 40f);
            var once = new List<Vec3>(part.Normals);
            ArtSmoothing.Apply(part, 40f);
            CollectionAssert.AreEqual(once, part.Normals);

            ArtSmoothing.Apply(part, 0f);
            for (int i = 0; i < part.Normals.Count; i++) Assert.Greater(Vec3.Dot(Face(part, i), part.Normals[i]), 0.9999f);
        }

        // Corners a hair apart are one, wherever the grid they are looked up in has its lines
        [Test]
        public void CornersAHairApart_AreOne([Values(0f, 0.002f, 0.0019999f, -0.004f, 0.00095f)] float x)
        {
            var part = new ArtPart();
            const float Hair = 5e-5f;
            Vec3 bend = new Vec3(0f, 0.2f, 0f);
            Add(part, new Vec3(x, 0f, 0f), new Vec3(x, 0f, 1f), new Vec3(x + 1f, 0f, 0f) - bend);
            Add(part, new Vec3(x - Hair, 0f, 0f), new Vec3(x - 1f, 0f, 0f) - bend, new Vec3(x - Hair, 0f, 1f));
            ArtSmoothing.Apply(part, 45f);

            Assert.Greater(part.Normals[0].Y, 0.999f, "the ridge looks straight up");
            Assert.Greater(Vec3.Dot(part.Normals[0], part.Normals[3]), 0.9999f, "and is one from both sides");
            Assert.Less(Vec3.Dot(part.Normals[2], part.Normals[4]), 0.98f, "the far corners are not");
        }

        [Test]
        public void EmptyPart_IsLeftAlone()
        {
            var part = new ArtPart();
            Assert.DoesNotThrow(() => ArtSmoothing.Apply(part, 45f));
            Assert.AreEqual(0, part.Normals.Count);
        }

        private static void Add(ArtPart part, Vec3 a, Vec3 b, Vec3 c)
        {
            part.Vertices.Add(a);
            part.Vertices.Add(b);
            part.Vertices.Add(c);
        }
    }
}
