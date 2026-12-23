using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The frozen lake's ground (CourseMap.LakePointHeight on the course's own slope): one plane from bank
    /// to bank, level across, that nowhere stops falling; low snowy points between two lanes' lakes; and nothing of
    /// the mountain's hills, rollers or drops on it.
    /// </summary>
    [TestFixture]
    public class LakeGroundTests
    {
        private static readonly int[] Seeds = { 1, 7, 42, 2026 };
        private static readonly TerrainFeatureSettings On = new TerrainFeatureSettings();

        // Every shape the features make, on the course's slope (m, upward)
        private static double Ground(int seed, double x, double z) => TerrainFeatures.HeightOffset(seed, On, x, z) - CourseMap.Drop(z);

        [Test]
        public void TheIce_IsOnePlane_LevelAcross()
        {
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 3; cycle++)
                {
                    double start = CourseMap.SectionStart(CourseSection.Lake, cycle);
                    foreach (double lane in new[] { -512.0, 0, 512 })
                    {
                        double top = Ground(seed, lane, start + CourseMap.LakeEntry);
                        for (double v = CourseMap.LakeEntry; v <= CourseMap.LakeLength - CourseMap.LakeExit; v += 13)
                        {
                            for (double u = -CourseMap.LakePointFoot; u <= CourseMap.LakePointFoot; u += 10.7)
                            {
                                Assert.AreEqual(top - CourseMap.LakeGrade * (v - CourseMap.LakeEntry), Ground(seed, lane + u, start + v), 1e-6, $"seed {seed} cycle {cycle} ({lane + u}, {v})");
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void AllTheIce_LiesClearOfThePoints()
        {
            foreach (int seed in Seeds)
            {
                double start = CourseMap.SectionStart(CourseSection.Lake, 1);
                for (double z = start + 2; z < start + CourseMap.LakeLength; z += 4)
                {
                    for (double x = -766; x < 768; x += 4)
                    {
                        if (LakeLayout.IceAt(seed, x, z) > 0) Assert.AreEqual(0.0, CourseMap.LakePointHeight(x, z - start), $"seed {seed}: ice on the side of a point at ({x}, {z - start})");
                    }
                }
            }
        }

        [Test]
        public void NowhereDoesItStopFalling()
        {
            // Cell by cell as the snow is drawn, on the points and the banks too
            const double quad = GlacierLayout.Quad;
            foreach (int seed in Seeds)
            {
                double gentlest = 1;
                double start = CourseMap.SectionStart(CourseSection.Lake, 0);
                for (double z = start; z < start + CourseMap.LakeLength; z += quad)
                {
                    for (double x = -256; x < 512; x += quad)
                    {
                        gentlest = Math.Min(gentlest, (Ground(seed, x, z) - Ground(seed, x, z + quad)) / quad);
                    }
                }
                Assert.GreaterOrEqual(gentlest, CourseMap.LakeGrade - 1e-6, $"seed {seed}: a level place on the lake");
            }

            // And even there a rider at a standstill gets away
            float speed = 0f;
            for (int i = 0; i < 60; i++)
            {
                speed = BoardSpeed.Step(speed, BoardSpeed.SlopeAngle((float)CourseMap.LakeGrade), 15f, false, 1.5f, false, 0.5f, false, 120f / 3.6f, 1f, 0.1f, 1f);
            }
            Assert.Greater(speed * 3.6f, 5f, "in six seconds, on snow and untucked");
        }

        [Test]
        public void ThePoints_AreLow_AndGentle()
        {
            for (double v = 0; v <= CourseMap.LakeLength; v += 4)
            {
                for (double x = 200; x <= 312; x += 1)
                {
                    double h = CourseMap.LakePointHeight(x, v);
                    Assert.That(h, Is.InRange(0.0, CourseMap.LakePointRise));
                    Assert.AreEqual(h, CourseMap.LakePointHeight(512 - x, v), 1e-12, "alike seen from either lake");
                    Assert.Less(Math.Abs(CourseMap.LakePointHeight(x + 1, v) - h), 0.06, $"({x}, {v}): a side to ride up without a bump");
                }
            }
            Assert.AreEqual(CourseMap.LakePointRise, CourseMap.LakePointHeight(256, 640));
            Assert.AreEqual(0.0, CourseMap.LakePointHeight(200, 640));
        }

        [Test]
        public void TheHills_AreGone()
        {
            for (double v = 0; v <= CourseMap.LakeLength; v += 10)
            {
                for (double x = -700; x <= 700; x += 100) Assert.AreEqual(0.0, CourseMap.NoiseRoom(x, CourseMap.SectionStart(CourseSection.Lake, 1) + v), $"({x}, {v})");
            }
        }
    }
}
