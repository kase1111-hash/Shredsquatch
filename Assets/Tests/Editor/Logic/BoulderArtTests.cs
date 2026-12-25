using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The boulder field drawn (BoulderArt, BoulderRampArt, BoulderCreekArt): boulders as wide and as high as they
    /// are laid out, sunk in the snow, all inside the budgets of the full and the light quality; ramps whose
    /// solid is what is seen; creek edges skinned to one smooth line.
    /// </summary>
    [TestFixture]
    public class BoulderArtTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };
        private const double Size = 256;

        private static TerrainFeatureSettings Settings() => new TerrainFeatureSettings();
        private static float Ground(double x, double z) => (float)(-0.2 * (z - 12000) + 0.05 * x);

        private static List<BoulderRock> RocksOf(int seed, int cx, int cz)
        {
            var rocks = new List<BoulderRock>();
            BoulderFieldLayout.RocksInRect(seed, Settings(), cx * Size - 128, cz * Size - 128, cx * Size + 128, cz * Size + 128, rocks);
            return rocks;
        }

        private static BoulderArt.ChunkBuild Built(List<BoulderRock> rocks, double ox, double oz, bool light)
        {
            var build = new BoulderArt.ChunkBuild(rocks, ox, oz, Ground, light);
            for (int i = 0; i < 100 && !build.Done; i++) build.Step();
            Assert.IsTrue(build.Done);
            return build;
        }

        [Test]
        public void AChunk_StaysInsideTheBudgets()
        {
            foreach (int seed in Seeds)
            {
                for (int cz = CourseRows.First(CourseSection.Boulders); cz <= CourseRows.Last(CourseSection.Boulders); cz++)
                {
                    for (int cx = -2; cx <= 2; cx++)
                    {
                        double ox = cx * Size, oz = cz * Size;
                        List<BoulderRock> rocks = RocksOf(seed, cx, cz);
                        foreach (bool light in new[] { false, true })
                        {
                            BoulderArt.ChunkBuild build = Built(rocks, ox, oz, light);
                            var ice = new ModelBuilder("BoulderIce");
                            var ramps = new List<BoulderRamp>();
                            BoulderFieldLayout.RampsInRect(seed, Settings(), ox - 128, oz - 128, ox + 128, oz + 128, ramps);
                            foreach (BoulderRamp ramp in ramps) BoulderRampArt.Add(ice, in ramp, ox, oz, Ground, light);
                            BoulderCreekArt.AddEdges(ice, seed, ox, oz, Size, 64, 0, 64, Ground);

                            int boulders = build.Tall.TriangleCount + build.Low.TriangleCount, draws = 0;
                            Assert.LessOrEqual(boulders, light ? 16000 : 24000, $"seed {seed} chunk ({cx},{cz})");
                            Assert.LessOrEqual(ice.Build().TriangleCount, 7000, $"seed {seed} chunk ({cx},{cz})");
                            foreach (ArtModel model in new[] { build.Tall, build.Low, ice.Build() })
                            {
                                foreach (ArtPart part in model.Parts)
                                {
                                    if (part.Vertices.Count == 0) continue;
                                    draws++;
                                    Assert.Less(part.TriangleCount, 21845);
                                    Assert.AreEqual(part.Vertices.Count, part.Normals.Count);
                                }
                            }
                            Assert.LessOrEqual(draws, 16);
                            if (light) Assert.AreEqual(0, build.Tall.TriangleCount, "the light build throws no shadows");
                        }
                    }
                }
            }
        }

        [Test]
        public void EveryBoulder_IsAsBigAsItIsLaidOut_AndFacesOutward()
        {
            for (int variant = 0; variant < BoulderFieldLayout.Variants; variant++)
            {
                foreach (double radius in new[] { 0.5, 1.0, 1.5, 2.6 })
                {
                    foreach (bool light in new[] { false, true })
                    {
                        var rock = new BoulderRock { X = 40, Z = 12010, Radius = radius, Height = radius * 1.1, Yaw = 77f, Variant = variant };
                        BoulderArt.ChunkBuild build = Built(new List<BoulderRock> { rock }, 0, 12000, light);
                        ArtModel model = build.Tall.TriangleCount > 0 ? build.Tall : build.Low;
                        Assert.IsTrue(model.Bounds(out Vec3 min, out Vec3 max));
                        float snow = Ground(rock.X, rock.Z);
                        Assert.AreEqual(rock.Height, max.Y - snow, 0.02, "as high");
                        Assert.Less(min.Y, snow - 0.25f * radius, "let into the snow");

                        double far = 0;
                        bool cap = false;
                        foreach (ArtPart part in model.Parts)
                        {
                            for (int i = 0; i < part.Vertices.Count; i++)
                            {
                                Vec3 v = part.Vertices[i];
                                far = Math.Max(far, Math.Sqrt((v.X - 40) * (v.X - 40) + (v.Z - 10) * (v.Z - 10)));
                            }
                            for (int i = 0; i < part.Vertices.Count; i += 3)
                            {
                                Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], c = part.Vertices[i + 2];
                                Assert.Greater(Vec3.Dot(Vec3.Cross(b - a, c - a), part.Normals[i]), 0f, "wound the way it faces");
                                if (part.Name == BoulderArt.SnowPart)
                                {
                                    cap = true;
                                    Assert.Greater(part.Normals[i].Y, 0.4f, "snow lies on what faces the sky");
                                }
                            }
                        }
                        Assert.LessOrEqual(far, radius + 0.01, "no wider than it is laid out");
                        Assert.Greater(far, radius * 0.85);
                        Assert.IsTrue(cap || light || radius < 1, $"variant {variant}: snow on a boulder of {radius} m");
                    }
                }
            }
        }

        [Test]
        public void ARamp_CurvesUpToItsLip_AndIsSolidWhereItIsSeen()
        {
            foreach (int seed in Seeds)
            {
                var ramps = new List<BoulderRamp>();
                double start = CourseMap.SectionStart(CourseSection.Boulders, 0);
                BoulderFieldLayout.RampsInRect(seed, Settings(), -200, start, 200, start + CourseMap.BouldersLength, ramps);
                Assert.Greater(ramps.Count, 2);
                foreach (BoulderRamp ramp in ramps)
                {
                    double ox = 0, oz = start + 360;
                    ArtPart solid = BoulderRampArt.Solid(in ramp, ox, oz, Ground);
                    Vec3 lip = BoulderRampArt.Lip(in ramp, ox, oz, Ground, out float angle);
                    Assert.AreEqual(ramp.LipX, lip.X, 1e-3);
                    Assert.AreEqual(ramp.LipZ - oz, lip.Z, 1e-3);
                    Assert.AreEqual(BoulderRamp.Rise, lip.Y - Ground(ramp.LipX, ramp.LipZ), 0.05);
                    Assert.That(angle, Is.InRange(8f, 20f), "degrees above level");

                    int deck = 0;
                    var corners = new List<Vec3>();
                    for (int i = 0; i < solid.Vertices.Count; i += 3)
                    {
                        for (int k = 0; k < 3; k++) corners.Add(solid.Vertices[i + k]);
                        if (solid.Normals[i].Y > 0.7f) deck++;
                        else Assert.Less(solid.Normals[i].Y, 0.05f, "nothing between the deck and the walls");
                    }
                    Assert.AreEqual(2 * BoulderRampArt.Rows * BoulderRampArt.Columns, deck, "the whole deck faces up");

                    // The deck as seen is the deck as ridden, all of it ice, with the lime sprayed on at the lip
                    var b = new ModelBuilder("R");
                    BoulderRampArt.Add(b, in ramp, ox, oz, Ground, false);
                    int lime = 0, ice = 0, specks = 0;
                    foreach (ArtPart part in b.Build().Parts)
                    {
                        bool band = part.Name == BoulderRampArt.BandPart;
                        if (!band && part.Name != BoulderRampArt.IcePart) continue;
                        var lift = new Vec3(0f, band ? BoulderRampArt.BandLift : 0f, 0f);
                        for (int i = 0; i < part.Vertices.Count; i += 3)
                        {
                            if (part.Normals[i].Y < 0.7f) continue;
                            int on = 0;
                            for (int k = 0; k < 3; k++)
                            {
                                if (corners.Any(c => (c - (part.Vertices[i + k] - lift)).Length < 5e-3f)) on++;
                            }
                            if (on == 3 && band) lime++;
                            else if (on == 3) ice++;
                            else if (band) specks++;
                        }
                    }
                    Assert.AreEqual(2 * BoulderRampArt.BandRows * BoulderRampArt.Columns, lime);
                    Assert.AreEqual(2 * BoulderRampArt.Rows * BoulderRampArt.Columns, ice, "ice all the way to the lip, and shining through the paint");
                    Assert.AreEqual(2 * BoulderRampArt.Columns, specks, "the overspray past the band");
                    var simple = new ModelBuilder("L");
                    BoulderRampArt.Add(simple, in ramp, ox, oz, Ground, true);
                    Assert.Less(simple.Build().TriangleCount, b.Build().TriangleCount);
                    Assert.LessOrEqual(b.Build().TriangleCount, 700);
                }
            }
        }

        [Test]
        public void CreekEdges_AreSkinnedOntoTheMesh_WhereverTheCellsAreWrong()
        {
            foreach (int seed in Seeds)
            {
                foreach (int cells in new[] { 64, 128 })
                {
                    double ox = 0, oz = (CourseRows.First(CourseSection.Boulders) + 2) * Size, cell = Size / cells;
                    var b = new ModelBuilder("E");
                    for (int k = 0; k < 4; k++) BoulderCreekArt.AddEdges(b, seed, ox, oz, Size, cells, cells * k / 4, cells * (k + 1) / 4, Ground);
                    var whole = new ModelBuilder("W");
                    BoulderCreekArt.AddEdges(whole, seed, ox, oz, Size, cells, 0, cells, Ground);
                    Assert.AreEqual(whole.Build().TriangleCount, b.Build().TriangleCount, "the same in stretches");
                    Assert.Greater(b.Build().TriangleCount, 200);

                    int cut = 0, off = 0;
                    foreach (ArtPart part in b.Build().Parts)
                    {
                        bool ice = part.Name == BoulderRampArt.IcePart;
                        for (int i = 0; i < part.Vertices.Count; i += 3)
                        {
                            Vec3 a = part.Vertices[i], c = part.Vertices[i + 1], d = part.Vertices[i + 2];
                            Assert.Greater(Vec3.Cross(c - a, d - a).Y, 0f, "seen from above");
                            double x = (a.X + c.X + d.X) / 3.0 + ox, z = (a.Z + c.Z + d.Z) / 3.0 + oz;
                            Assert.AreEqual(Ground(x, z) + BoulderCreekArt.Lift, (a.Y + c.Y + d.Y) / 3f, 0.01f, "in the snow's own face");

                            // Ice where the cell is snow but the creek runs, snow where the cell is ice but it does not
                            Assert.AreEqual(ice ? 0.0 : 1.0, BoulderFieldLayout.IceAt(seed, x, z), $"seed {seed} at ({x},{z})");
                            double edge = BoulderCreeks.EdgeAt(seed, 0, x, z - CourseMap.SectionStart(CourseSection.Boulders, 0));
                            cut++;
                            if (ice ? edge > 0.4 : edge < -0.4) off++;      // the edge is cut straight through each triangle
                            Assert.Less(Math.Abs(edge), 3 * cell);
                        }
                    }
                    Assert.Less(off, cut * 0.03, "but where two creeks part or end");
                }
            }
        }

        [Test]
        public void NothingIsDrawn_OffTheSection()
        {
            var b = new ModelBuilder("E");
            BoulderCreekArt.AddEdges(b, 42, 0, 5120, Size, 64, 0, 64, Ground);
            BoulderCreekArt.AddEdges(b, 42, 0, (CourseRows.Last(CourseSection.Boulders) + 2) * Size, Size, 64, 0, 64, Ground);
            Assert.AreEqual(0, b.Build().TriangleCount);
            Assert.AreEqual(0, RocksOf(42, 0, 20).Count);
            Assert.IsFalse(BoulderFieldLayout.Reaches(5000, 5256));
            double end = CourseMap.SectionEnd(CourseSection.Boulders, 0);
            Assert.IsFalse(BoulderFieldLayout.Reaches(end, end + 260));
            Assert.IsTrue(BoulderFieldLayout.Reaches(end - 40, end + 260));
        }
    }
}
