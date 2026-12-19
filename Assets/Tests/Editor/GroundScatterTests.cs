using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// GroundScatter is plain data from a seed, a chunk and a height function, so a chunk's
    /// ground cover can be checked without a scene: it sits on the snow, stays out of reserved
    /// areas, is the same every time and stays inside its triangle budget.
    /// </summary>
    [TestFixture]
    public class GroundScatterTests
    {
        private const float Chunk = 256f;

        // A slope with some swell in it, like the game's
        private static float Slope(float x, float z)
        {
            return -0.15f * z + 2.5f * MathF.Sin(x * 0.031f) * MathF.Cos(z * 0.027f);
        }

        private static ArtModel Build(int seed = 12345, int cx = 0, int cz = 3, Func<float, float, bool> blocked = null)
        {
            return GroundScatter.Build(seed, cx, cz, Chunk, Slope, blocked);
        }

        private static ArtPart Part(ArtModel model, string name)
        {
            foreach (ArtPart part in model.Parts)
            {
                if (part.Name == name) return part;
            }
            return null;
        }

        [Test]
        public void AChunk_GetsAllFourKinds_InFourParts()
        {
            ArtModel model = Build();

            Assert.AreEqual(4, model.Parts.Count, "one part per colour, however many things there are");
            foreach (string name in new[] { GroundScatter.SnowPart, GroundScatter.GrassPart, GroundScatter.StonePart, GroundScatter.TwigPart })
            {
                ArtPart part = Part(model, name);
                Assert.IsNotNull(part, name);
                Assert.Greater(part.TriangleCount, 30, name);
                Assert.AreEqual(part.Vertices.Count, part.Normals.Count, name);
                Assert.AreEqual(0, part.Vertices.Count % 3, name);
            }

            // The drifts are the terrain's own snow
            ArtPart snow = Part(model, GroundScatter.SnowPart);
            Assert.AreEqual(0.95f, snow.Color.R, 1e-4f);
            Assert.AreEqual(0.97f, snow.Color.G, 1e-4f);
            Assert.AreEqual(1.00f, snow.Color.B, 1e-4f);
        }

        [Test]
        public void Triangles_StayInsideTheBudget()
        {
            for (int cz = 0; cz < 6; cz++)
            {
                ArtModel model = Build(777, cz - 2, cz);
                Assert.That(model.TriangleCount, Is.InRange(4000, 11000), $"chunk {cz}");
            }
        }

        [Test]
        public void Everything_SitsOnTheSnow_InsideTheChunk()
        {
            ArtModel model = Build();
            float half = Chunk * 0.5f;

            foreach (ArtPart part in model.Parts)
            {
                foreach (Vec3 v in part.Vertices)
                {
                    Assert.IsFalse(float.IsNaN(v.X) || float.IsNaN(v.Y) || float.IsNaN(v.Z), part.Name);

                    // A drift may reach a little over the chunk's edge; nothing strays further
                    Assert.That(v.X, Is.InRange(-half - 2.5f, half + 2.5f), part.Name);
                    Assert.That(v.Z, Is.InRange(-half - 2.5f, half + 2.5f), part.Name);

                    float above = v.Y - Slope(v.X, v.Z);
                    Assert.Less(above, GroundScatter.MaxHeight, $"{part.Name} stands too tall");
                    Assert.Greater(above, -0.45f, $"{part.Name} is buried");
                }
            }
        }

        [Test]
        public void Drifts_FollowTheGround_AndFaceUp()
        {
            ArtPart drifts = Part(Build(), GroundScatter.SnowPart);

            float lowest = float.MaxValue, highest = float.MinValue;
            for (int i = 0; i < drifts.Vertices.Count; i++)
            {
                Vec3 v = drifts.Vertices[i];
                float above = v.Y - Slope(v.X, v.Z);
                lowest = Math.Min(lowest, above);
                highest = Math.Max(highest, above);

                Assert.Greater(drifts.Normals[i].Y, 0f, "a drift has no underside to show");
            }

            // Rims are just under the surface everywhere, crests a hand or two above it
            Assert.That(lowest, Is.InRange(-0.08f, -0.04f));
            Assert.That(highest, Is.InRange(0.2f, 0.4f));
        }

        [Test]
        public void Normals_AreUnitLength_AndMatchTheirTriangles()
        {
            ArtModel model = Build();

            foreach (ArtPart part in model.Parts)
            {
                for (int i = 0; i < part.Vertices.Count; i += 3)
                {
                    Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], c = part.Vertices[i + 2];
                    Vec3 cross = Vec3.Cross(b - a, c - a);
                    if (cross.Length < 1e-9f) continue;

                    Vec3 face = cross.Normalized();
                    Vec3 normal = part.Normals[i];
                    Assert.AreEqual(1f, normal.Length, 1e-3f, part.Name);
                    Assert.Greater(Vec3.Dot(face, normal), 0.99f, $"{part.Name}: a triangle is wound against its normal");
                }
            }
        }

        [Test]
        public void TheSameChunk_IsTheSameEveryTime_AndOtherChunksDiffer()
        {
            ArtModel first = Build(99, 2, 5);
            ArtModel again = Build(99, 2, 5);

            Assert.AreEqual(first.TriangleCount, again.TriangleCount);
            for (int p = 0; p < first.Parts.Count; p++)
            {
                Assert.AreEqual(first.Parts[p].Name, again.Parts[p].Name);
                for (int i = 0; i < first.Parts[p].Vertices.Count; i += 37)
                {
                    Assert.AreEqual(first.Parts[p].Vertices[i].X, again.Parts[p].Vertices[i].X);
                    Assert.AreEqual(first.Parts[p].Vertices[i].Y, again.Parts[p].Vertices[i].Y);
                    Assert.AreEqual(first.Parts[p].Vertices[i].Z, again.Parts[p].Vertices[i].Z);
                }
            }

            Vec3 mine = Part(first, GroundScatter.SnowPart).Vertices[0];
            foreach (ArtModel other in new[] { Build(99, 3, 5), Build(99, 2, 6), Build(100, 2, 5) })
            {
                Vec3 theirs = Part(other, GroundScatter.SnowPart).Vertices[0];
                Assert.IsTrue(mine.X != theirs.X || mine.Z != theirs.Z, "another chunk or seed is other ground");
            }
        }

        [Test]
        public void ReservedGround_IsLeftBare_AndTheRestIsUnchanged()
        {
            // A landing strip down the middle of the chunk
            Func<float, float, bool> strip = (x, z) => Math.Abs(x) < 30f;

            ArtModel open = Build();
            ArtModel kept = Build(blocked: strip);

            Assert.Less(kept.TriangleCount, open.TriangleCount);

            var openGrass = new HashSet<(float, float)>();
            foreach (Vec3 v in Part(open, GroundScatter.GrassPart).Vertices) openGrass.Add((v.X, v.Z));

            foreach (ArtPart part in kept.Parts)
            {
                foreach (Vec3 v in part.Vertices)
                {
                    // Things are placed by their middle; a drift's rim may lap a couple of metres over
                    Assert.Greater(Math.Abs(v.X), 30f - 2.5f, $"{part.Name} in the reserved strip");
                }
            }

            // What stands outside the strip stands exactly where it did
            foreach (Vec3 v in Part(kept, GroundScatter.GrassPart).Vertices)
            {
                Assert.IsTrue(openGrass.Contains((v.X, v.Z)), "blocking one place moved something elsewhere");
            }
        }

        [Test]
        public void Things_AreSpreadOverTheWholeChunk()
        {
            ArtModel model = Build();
            var quadrants = new int[4];

            foreach (ArtPart part in model.Parts)
            {
                for (int i = 0; i < part.Vertices.Count; i += 3)
                {
                    Vec3 v = part.Vertices[i];
                    quadrants[(v.X >= 0f ? 1 : 0) + (v.Z >= 0f ? 2 : 0)]++;
                }
            }

            int total = quadrants[0] + quadrants[1] + quadrants[2] + quadrants[3];
            foreach (int count in quadrants)
            {
                Assert.Greater(count, total / 8, "a quarter of the chunk is nearly empty");
            }
        }

        [Test]
        public void BadInput_GivesAnEmptyModel_NotAnError()
        {
            Assert.AreEqual(0, GroundScatter.Build(1, 0, 0, Chunk, null).TriangleCount);
            Assert.AreEqual(0, GroundScatter.Build(1, 0, 0, 0f, Slope).TriangleCount);
            Assert.AreEqual(0, GroundScatter.Build(1, 0, 0, float.NaN, Slope).TriangleCount);
            Assert.AreEqual(0, GroundScatter.Build(1, 0, 0, Chunk, (x, z) => float.NaN).TriangleCount);
            Assert.AreEqual(0, GroundScatter.Build(1, 0, 0, Chunk, Slope, (x, z) => true).TriangleCount);

            // A tiny chunk still works
            Assert.DoesNotThrow(() => GroundScatter.Build(1, 0, 0, 4f, Slope));
        }
    }
}
