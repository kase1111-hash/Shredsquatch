using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The snow the rock is hung on (DrawnSnow), kept from one frame to the next: the planes of the drawn
    /// mesh, in the chunk's own heights, and the same after the world has been moved in between. A gully's six
    /// faces are built one a frame, so a move can come after any of them.
    /// </summary>
    [TestFixture]
    public class DrawnSnowTests
    {
        private const double Chunk = 256, Cell = 4;

        // Stands in for the world: heights answered in world space, as the generator's formula does
        private sealed class World
        {
            public double OffsetZ, OffsetY;
            public Func<double, double, double> Course;

            public float WorldHeight(float x, float z) => (float)(Course(x, z + OffsetZ) - OffsetY);
            public double CourseHeight(double x, double z) => WorldHeight((float)x, (float)(z - OffsetZ)) + OffsetY;

            public void MoveTo(double z)
            {
                OffsetZ = CourseOriginMath.OffsetZFor(z);
                OffsetY = CourseOriginMath.OffsetYFor(OffsetZ);
            }
        }

        [Test]
        public void ItIsTheDrawnMesh_InTheChunksOwnHeights()
        {
            double Hill(double x, double z) => 3 * Math.Sin(x / 17) + 2 * Math.Cos(z / 13) - 0.2 * z;
            var snow = new DrawnSnow(512, 1024, Cell, 100, Hill);
            double lift = 100 - Hill(512, 1024);
            for (int i = -3; i <= 3; i++)
            {
                for (int j = -3; j <= 3; j++)
                {
                    double x = 512 + i * Cell, z = 1024 + j * Cell;
                    Assert.AreEqual(Hill(x, z) + lift, snow.At(x, z), 1e-3, "on a vertex");
                    double along = 0.5 * (Hill(x, z) + Hill(x + Cell, z + Cell)) + lift;
                    Assert.AreEqual(along, snow.At(x + 2, z + 2), 1e-3, "halfway down the cut of a cell");
                }
            }
        }

        [Test]
        public void ACouloirGully_BuiltAcrossAMoveOfTheWorld_IsTheSameRock([Range(0, 5)] int movedAfter)
        {
            // The row of chunks that loads, two ahead of the rider, at the first move of the world in a couloir's reach
            const int seed = 42;
            double shiftAt = CourseOriginMath.ShiftAt;
            while (CourseMap.SectionAt(shiftAt + 2.5 * Chunk) != CourseSection.Couloir || CourseMap.SectionAt(shiftAt + 1.5 * Chunk) != CourseSection.Couloir)
            {
                shiftAt += CourseOriginMath.Step;
            }
            double oz = shiftAt + 2 * Chunk;
            var gullies = new List<CouloirGully>();
            double ox = 0;
            for (int cx = -2; cx <= 2 && gullies.Count == 0; cx++)
            {
                ox = cx * Chunk;
                CouloirFaces.GulliesOf(seed, ox - 128, ox + 128, oz - 128, oz + 128, gullies);
            }
            Assert.Greater(gullies.Count, 0);

            RockFaceArt.Built Rock(int moveAfter)
            {
                var world = new World { Course = (x, z) => CourseMap.CouloirWall(seed, x, z) - CourseMap.Drop(z) };
                world.MoveTo(shiftAt - 1);
                double before = world.OffsetY;
                var snow = new DrawnSnow(ox, oz, Cell, world.Course(ox, oz), world.CourseHeight);
                var built = new RockFaceArt.Built { Model = new ArtModel { Name = "Couloir" } };
                for (int face = 0; face < 2 * CouloirFaces.Tiers; face++)
                {
                    if (face == moveAfter)
                    {
                        world.MoveTo(shiftAt);
                        Assert.Less(world.OffsetY, before - 500, "the world went a long way");
                    }
                    int side = face < CouloirFaces.Tiers ? -1 : 1, tier = 1 + face % CouloirFaces.Tiers;
                    RockFaceSpec spec = CouloirFaces.Line(seed, gullies[0].Cycle, gullies[0].Index, side, tier, oz - 128, oz + 128, ox, oz, snow.At, false);
                    CouloirFaces.AddTo(built, spec, gullies[0].Cycle, gullies[0].Index, side, tier);
                }
                return built;
            }

            RockFaceArt.Built still = Rock(-1), moved = Rock(movedAfter);
            Assert.AreEqual(still.Solid.Count, moved.Solid.Count);
            Assert.Greater(still.Solid.Count, 300);
            for (int i = 0; i < still.Solid.Count; i++)
            {
                Assert.Less((still.Solid[i] - moved.Solid[i]).Length, 0.01f, "a corner of the solid rock went with the world");
            }
            for (int i = 0; i < still.Cap.Count; i++) Assert.Less((still.Cap[i] - moved.Cap[i]).Length, 0.01f, "a corner of the ledges");

            // No sheet of rock into the sky: no triangle to ride into taller than the couloir's walls
            for (int i = 0; i + 2 < moved.Solid.Count; i += 3)
            {
                float low = Math.Min(moved.Solid[i].Y, Math.Min(moved.Solid[i + 1].Y, moved.Solid[i + 2].Y));
                float high = Math.Max(moved.Solid[i].Y, Math.Max(moved.Solid[i + 1].Y, moved.Solid[i + 2].Y));
                Assert.Less(high - low, 40f);
            }
        }
    }
}
