using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Laying a texture on a part from six sides: the right plane for each face, the right size, no torn triangle.</summary>
    [TestFixture]
    public class ArtProjectionTests
    {
        private const float Metres = 0.5f;

        private static List<Vec2> Project(ArtPart part)
        {
            var uvs = new List<Vec2> { new Vec2(9f, 9f) };      // whatever was in the list goes
            ArtProjection.Box(part, Metres, uvs);
            Assert.AreEqual(part.Vertices.Count, uvs.Count);
            return uvs;
        }

        [Test]
        public void Box_TakesThePlaneEachFaceLiesIn()
        {
            var b = new ModelBuilder("Box");
            b.Box(1f, 2f, 3f);
            ArtPart part = b.Build().Parts[0];
            List<Vec2> uvs = Project(part);
            for (int i = 0; i < uvs.Count; i++)
            {
                Vec3 v = part.Vertices[i], n = part.Normals[i];
                float u = MathF.Abs(n.X) > 0.5f ? v.Z : v.X;
                float w = MathF.Abs(n.Y) > 0.5f ? v.Z : v.Y;
                Assert.AreEqual(u / Metres, uvs[i].X, 1e-4f);
                Assert.AreEqual(w / Metres, uvs[i].Y, 1e-4f);
            }
        }

        [Test]
        public void SmoothNormals_DoNotTearATriangle()
        {
            var flat = new ModelBuilder("Ball");
            flat.Ball(1f, 2);
            var soft = new ModelBuilder("Ball").Paint("P", new ArtColor(1f, 1f, 1f)).Soft(90f);
            soft.Ball(1f, 2);
            CollectionAssert.AreEqual(Project(flat.Build().Parts[0]), Project(soft.Build().Parts[0]));
        }

        [Test]
        public void EveryFace_ShowsTheTextureLargeEnoughToSee()
        {
            // The plane a face is projected on is never more than about 55 degrees off its own
            var b = new ModelBuilder("Ball");
            b.Ball(1f, 2);
            ArtPart part = b.Build().Parts[0];
            List<Vec2> uvs = Project(part);
            for (int i = 0; i < uvs.Count; i += 3)
            {
                float world = Vec3.Cross(part.Vertices[i + 1] - part.Vertices[i], part.Vertices[i + 2] - part.Vertices[i]).Length;
                float ux = uvs[i + 1].X - uvs[i].X, uy = uvs[i + 1].Y - uvs[i].Y;
                float wx = uvs[i + 2].X - uvs[i].X, wy = uvs[i + 2].Y - uvs[i].Y;
                float laid = MathF.Abs(ux * wy - uy * wx) * Metres * Metres;
                Assert.Greater(laid / world, 0.55f, "triangle " + i / 3);
            }
        }
    }
}
