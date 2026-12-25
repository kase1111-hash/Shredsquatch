using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What stands under the lips of the cliff section (CliffField, CliffFieldArt): never in a landing lane, tall things
    /// where they show over the lip, and all of it within a chunk's budget.
    /// </summary>
    [TestFixture]
    public class CliffFieldTests
    {
        private static readonly int[] Seeds = { 1, 7, 42, 2026 };
        private static readonly TerrainFeatureSettings On = new TerrainFeatureSettings();

        private static IEnumerable<CliffField> Fields()
        {
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 2; cycle++)
                {
                    for (int row = 0; row < CliffTerraces.Rows; row++)
                    {
                        for (int i = -10; i < 10; i++) yield return CliffField.At(seed, cycle, row, i);
                    }
                }
            }
        }

        // Clear snow between something reach wide and the nearer landing lane, worst of its uphill and downhill ends
        private static double Clear(CliffField f, double x, double z, double reach)
        {
            double worst = double.MaxValue;
            double v = z - CourseMap.SectionStart(CourseSection.Cliffs, f.Cycle);
            foreach (CliffWay way in new[] { f.Left, f.Right })
            {
                worst = Math.Min(worst, Math.Abs(x - way.X) - reach - CliffTerraces.LaneWidth(v - way.Edge) * 0.5);
            }
            return worst;
        }

        [Test]
        public void Lanes_AreClearOfEverything_AllTheWayOut()
        {
            foreach (CliffField f in Fields())
            {
                double start = CourseMap.SectionStart(CourseSection.Cliffs, f.Cycle), lip = start + CliffTerraces.RowV(f.Row);
                foreach (TreeLineTree t in f.Trees)
                {
                    Assert.GreaterOrEqual(Clear(f, t.X, t.Z, t.Height * CliffField.CrownShare), 0.5, "a tree's crown");
                    Assert.LessOrEqual(t.Z - lip, CliffField.FarEnd + 12);
                }
                foreach (CliffBoulder b in f.Boulders)
                {
                    Assert.GreaterOrEqual(Clear(f, b.X, b.Z, b.Height * CliffField.BoulderWide), 0.5, "a boulder");
                    Assert.LessOrEqual(b.Z - lip, CliffField.FarEnd + 12);
                }
                foreach (CliffCabin c in f.Cabins)
                {
                    Assert.GreaterOrEqual(Clear(f, c.X, c.Z, CliffField.CabinReach), 0.5, "a cabin");
                    Assert.LessOrEqual(c.Z - lip, CliffField.FarEnd + 12);
                }
            }
        }

        [Test]
        public void NearThings_AreTall_AndLowBouldersLieFurtherOut()
        {
            int kinds = 0, empty = 0, fields = 0;
            foreach (CliffField f in Fields())
            {
                double start = CourseMap.SectionStart(CourseSection.Cliffs, f.Cycle);
                double edge = start + Math.Max(f.Left.Edge, f.Right.Edge);
                foreach (TreeLineTree t in f.Trees)
                {
                    Assert.GreaterOrEqual(t.Z - edge, CliffField.NearTall - 1e-6, "nothing under the face itself");
                    if (t.Z - edge < CliffField.NearEnd) Assert.GreaterOrEqual(t.Height, 12, "a tree near the lip shows over it");
                }
                foreach (CliffBoulder b in f.Boulders) Assert.GreaterOrEqual(b.Z - b.Height * CliffField.BoulderWide - edge, CliffField.NearEnd - 1e-6);

                kinds |= 1 << (int)f.Kind;
                fields++;
                bool near = f.Cabins.Exists(c => c.Z - edge < CliffField.NearEnd) || f.Trees.Exists(t => t.Z - edge < CliffField.NearEnd);
                if (!near) empty++;
            }
            Assert.AreEqual(7, kinds, "boulder fields, cabins and tree stands");
            Assert.Less(empty, fields * 0.03, "a field hardly ever has nothing tall to say it is there");
        }

        [Test]
        public void TallThings_ShowOverTheLip_FromTheLastPoles()
        {
            // From the chase camera 60 m above a lip, the near trees and cabins of the fields beside it
            int seen = 0, all = 0;
            var scene = new CliffScene(42);
            for (int row = 0; row < CliffTerraces.Rows; row++)
            {
                for (int i = -9; i < 9; i += 2)
                {
                    CliffWay way = CliffTerraces.Way(42, 0, row, i);
                    double eyeZ = way.LipZ - 66, eyeY = scene.Snow(way.X, way.LipZ - 60) + 2.7 + 6 * 0.45;
                    for (int side = -1; side <= 0; side++)
                    {
                        CliffField f = CliffField.At(42, 0, row, i + side);
                        bool shows = false;
                        foreach (TreeLineTree t in f.Trees) shows |= Seen(scene, way.X, eyeY, eyeZ, t.X, scene.Snow(t.X, t.Z) + t.Height * 0.9, t.Z);
                        foreach (CliffCabin c in f.Cabins) shows |= Seen(scene, way.X, eyeY, eyeZ, c.X, scene.Snow(c.X, c.Z) + CliffFieldArt.FloorLift + CliffFieldArt.RidgeRise, c.Z);
                        all++;
                        if (shows) seen++;
                    }
                }
            }
            Assert.Greater(seen, all * 0.95, seen + " of " + all + " fields show over the lip from 60 m above it");
        }

        private static bool Seen(CliffScene scene, double ex, double ey, double ez, double x, double y, double z)
        {
            for (double t = 0.02; t < 0.99; t += 0.01)
            {
                if (scene.Snow(ex + (x - ex) * t, ez + (z - ez) * t) > ey + (y - ey) * t) return false;
            }
            return true;
        }

        [Test]
        public void Trees_KeepOffCabins_AndMeetsKnowsThemAll()
        {
            foreach (CliffField f in Fields())
            {
                foreach (CliffCabin c in f.Cabins)
                {
                    Assert.IsTrue(f.Meets(c.X, c.Z, 0));
                    foreach (TreeLineTree t in f.Trees)
                    {
                        double dx = t.X - c.X, dz = t.Z - c.Z;
                        Assert.Greater(Math.Sqrt(dx * dx + dz * dz), CliffField.CabinReach, "no tree through a roof");
                    }
                }
                foreach (TreeLineTree t in f.Trees) Assert.IsTrue(f.Meets(t.X + 0.5, t.Z, 0));
                foreach (CliffBoulder b in f.Boulders) Assert.IsTrue(f.Meets(b.X, b.Z, 0));
                Assert.IsFalse(f.Meets(f.Left.X, f.Left.EdgeZ + 40, 0.8), "the lane is open");
            }
        }

        [Test]
        public void Field_IsTheSame_HoweverItIsAskedFor()
        {
            CliffField a = CliffField.At(42, 0, 1, 3);
            var trees = new List<TreeLineTree>(a.Trees);
            var boulders = new List<CliffBoulder>(a.Boulders);
            for (int i = 0; i < 300; i++) CliffField.At(7, 4, 1, i);        // pushes it out of what is remembered
            CliffField b = CliffField.At(42, 0, 1, 3);
            Assert.AreNotSame(a, b);
            Assert.AreEqual(trees.Count, b.Trees.Count);
            for (int i = 0; i < trees.Count; i++) Assert.AreEqual(trees[i], b.Trees[i]);
            CollectionAssert.AreEqual(boulders, b.Boulders);
        }

        // ---- Models -----------------------------------------------------------------------------

        [Test]
        public void Boulders_AreCheap_StandInTheSnow_AndKeepToTheirSize()
        {
            for (int k = 0; k < CliffFieldArt.BoulderVariants; k++)
            {
                ArtModel m = CliffFieldArt.Boulder(k);
                Assert.That(m.TriangleCount, Is.InRange(30, 60));
                float top = 0, low = 0;
                foreach (ArtPart part in m.Parts)
                {
                    foreach (Vec3 v in part.Vertices)
                    {
                        Assert.LessOrEqual(Math.Sqrt(v.X * v.X + v.Z * v.Z), CliffField.BoulderWide + 0.05, "variant " + k);
                        top = Math.Max(top, v.Y);
                        low = Math.Min(low, v.Y);
                    }
                }
                Assert.That(top, Is.InRange(0.8f, 1.3f));
                Assert.Less(low, -0.3f, "sunk, so a slope shows no gap");
            }
        }

        [Test]
        public void Cabins_KeepToTheirSize_HaveALitWindowEveryWay_AndStandOnTheirWall()
        {
            for (int k = 0; k < CliffFieldArt.CabinVariants; k++)
            {
                ArtModel m = CliffFieldArt.Cabin(k);
                Assert.LessOrEqual(m.TriangleCount, 800);
                ArtPart windows = m.Parts.Find(p => p.Name == CliffFieldArt.WindowPart);
                Assert.IsNotNull(windows);
                Assert.LessOrEqual(Math.Max(windows.Emission.R, Math.Max(windows.Emission.G, windows.Emission.B)), 1f);
                int ways = 0;
                foreach (Vec3 n in windows.Normals)
                {
                    if (n.X > 0.9f) ways |= 1;
                    if (n.X < -0.9f) ways |= 2;
                    if (n.Z > 0.9f) ways |= 4;
                    if (n.Z < -0.9f) ways |= 8;
                }
                Assert.AreEqual(15, ways);

                float low = 0;
                foreach (ArtPart part in m.Parts)
                {
                    foreach (Vec3 v in part.Vertices)
                    {
                        Assert.LessOrEqual(Math.Abs(v.X), CliffField.CabinHalfX + 0.4);
                        Assert.LessOrEqual(Math.Abs(v.Z), CliffField.CabinHalfZ + 1.5, "with the snow banked behind it");
                        low = Math.Min(low, v.Y);
                    }
                }

                // Its downhill corner on the steepest ground it may stand on, base noise and all
                Assert.Less(low, -CliffFieldArt.FloorLift - 0.45 * CliffField.CabinReach);
            }
        }

        [Test]
        public void Poles_FlyTheirPennantsAwayFromTheLane_AndGlow()
        {
            foreach (int side in new[] { -1, 1 })
            {
                ArtModel m = CliffFieldArt.Pole(side);
                Assert.LessOrEqual(m.TriangleCount, 90);
                float far = 0, high = 0;
                foreach (ArtPart part in m.Parts)
                {
                    foreach (Vec3 v in part.Vertices)
                    {
                        if (Math.Abs(v.X) > Math.Abs(far)) far = v.X;
                        high = Math.Max(high, v.Y);
                    }
                }
                Assert.AreEqual(side, Math.Sign(far));
                Assert.Greater(high, CliffFieldArt.PoleHeight);
                ArtPart glow = m.Parts.Find(p => p.Name == CliffFieldArt.GlowPart);
                Assert.That(glow.Emission.G, Is.InRange(0.5f, 1f), "seen at night and in a storm");
            }
        }

        [Test]
        public void Chunks_StayInTheirBudget([Values(false, true)] bool light)
        {
            int most = 0, mostSolids = 0, mostDraws = 0;
            foreach (int seed in new[] { 1, 42, 2026 })
            {
                for (int cz = CourseRows.First(CourseSection.Cliffs); cz <= CourseRows.Last(CourseSection.Cliffs); cz++)
                {
                    for (int cx = -3; cx <= 3; cx++)
                    {
                        double ox = cx * 256.0, oz = cz * 256.0;
                        var trees = new List<TreeLineTree>();
                        var boulders = new List<CliffBoulder>();
                        var cabins = new List<CliffCabin>();
                        var poles = new List<CliffPole>();
                        CliffSectionLayout.PiecesInRect(seed, On, ox - 128, oz - 128, ox + 128, oz + 128, trees, boulders, cabins);
                        CliffSectionLayout.MarkersInRect(seed, On, ox - 128, oz - 128, ox + 128, oz + 128, poles, null);
                        TreeLineArt.ChunkTrees built = TreeLineArt.Build(trees, ox, oz, (x, z) => 0f, TreeLineArt.MaxTriangles, light);
                        CliffFieldArt.Built field = CliffFieldArt.Build(boulders, cabins, poles, ox, oz, (x, z) => 0);

                        most = Math.Max(most, built.TriangleCount + field.Field.TriangleCount + field.Markers.TriangleCount);
                        mostSolids = Math.Max(mostSolids, built.Trunks.Count + 3);     // the boulders, the cabins' walls and their roofs

                        // With the lip's three, and a fence's
                        mostDraws = Math.Max(mostDraws, built.Canopy.Parts.Count + built.Understorey.Parts.Count + field.Field.Parts.Count + field.Markers.Parts.Count + 3);
                        Assert.AreEqual(trees.Count, built.Trunks.Count, "every tree is solid");
                        foreach (ArtPart part in field.Field.Parts) Assert.Less(part.Vertices.Count / 3, 21845);
                    }
                }
            }
            TestContext.WriteLine("light " + light + ": " + most + " triangles, " + mostSolids + " colliders, " + mostDraws + " draws with the lip's");
            Assert.LessOrEqual(most, (light ? 16000 : 24000) - (light ? 3000 : 6000), "with room for the lip's rock");
            Assert.LessOrEqual(mostSolids, 340);
            Assert.LessOrEqual(mostDraws, 16);
        }

        [Test]
        public void Solid_HasEveryCabinAndEveryBoulderWorthCrashingInto()
        {
            var boulders = new List<CliffBoulder>
            {
                new CliffBoulder { X = 1000, Z = 16000, Height = 0.6f },
                new CliffBoulder { X = 1010, Z = 16000, Height = 2f, Yaw = 40, Variant = 3 }
            };
            var cabins = new List<CliffCabin> { new CliffCabin { X = 1040, Z = 16010, Yaw = 20 } };
            CliffFieldArt.Built built = CliffFieldArt.Build(boulders, cabins, new List<CliffPole> { new CliffPole { X = 990, Z = 16000, Side = 1 } }, 1000, 16000, (x, z) => 5);

            foreach (Vec3 v in built.Walls.Concat(built.Roofs))
            {
                Assert.LessOrEqual(Math.Sqrt((v.X - 40) * (v.X - 40) + (v.Z - 10) * (v.Z - 10)), CliffField.CabinReach + CliffField.LaneMargin, "a cabin out in the lane");
            }
            Assert.IsTrue(double.IsNaN(CliffScene.Top(built.Solid, 0, 0)), "a stone under 0.8 m is ridden over");
            Assert.That(CliffScene.Top(built.Solid, 10, 0), Is.InRange(6.4, 7.4));
            foreach (Vec3 v in built.Solid) Assert.Less(v.X, 25, "a cabin is no boulder");
            Assert.AreEqual(5 + CliffFieldArt.FloorLift + CliffFieldArt.RidgeRise, CliffScene.Top(built.Roofs, 40, 10), 0.3);

            // The roof lies over all of the walls, out of the way of a rider on it, and is no steeper than one can land on
            int over = 0;
            for (double x = 34.25; x < 46; x += 0.5)
            {
                for (double z = 4.25; z < 16; z += 0.5)
                {
                    double wall = CliffScene.Top(built.Walls, x, z), roof = CliffScene.Top(built.Roofs, x, z);
                    if (double.IsNaN(wall)) continue;
                    Assert.Greater(roof - wall, 0.4, $"at x {x} z {z}");
                    over++;
                }
            }
            Assert.Greater(over, 200);
            for (int i = 0; i < built.Roofs.Count; i += 3)
            {
                Vec3 up = Vec3.Cross(built.Roofs[i + 1] - built.Roofs[i], built.Roofs[i + 2] - built.Roofs[i]);
                Assert.Greater(up.Y / up.Length, Math.Cos(44.5 * Math.PI / 180), "no steeper than a controller climbs");
            }
            Assert.IsTrue(double.IsNaN(CliffScene.Top(built.Solid, -10, 0)), "a marker pole gives way");
            Assert.AreEqual(2, built.Markers.Parts.Count);
        }
    }
}
