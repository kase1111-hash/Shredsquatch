using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The couloir's walls (CourseMap.CouloirSide, CouloirFaces, CouloirCragArt): the zig-zag and how much of
    /// it a rider sees coming, the funnel's angle, faces that are never low, rock in front of every steep
    /// piece of snow, the smooth wall a rider slides along, and what a chunk's share costs to draw.
    /// </summary>
    [TestFixture]
    public class CouloirWallsTests
    {
        private static readonly int[] Seeds = { 42, 7, 1234, -91 };
        private const double Cell = 4, Chunk = 256;

        // 110 km/h
        private const double Fast = 110 / 3.6;

        private static double Start(int cycle) => CourseMap.SectionStart(CourseSection.Couloir, cycle);

        // The snow with nothing but the couloir on the course's own slope
        private static Func<double, double, double> Snow(int seed, int cycle)
        {
            double top = CourseMap.Drop(Start(cycle));
            return (x, z) => top - CourseMap.Drop(z) + CourseMap.CouloirWall(seed, x, z);
        }

        // Every gully in a chunk row's share across [-400, 400) as the terrain builds it: its walls, whole
        private static IEnumerable<(RockFaceArt.Built Built, CouloirGully Gully, double OriginX, double OriginZ)> Rock(int seed, int cycle, bool light)
        {
            Func<double, double, double> snow = Snow(seed, cycle);
            double start = Start(cycle), end = start + CourseMap.CouloirLength;
            var gullies = new List<CouloirGully>();
            for (int cz = (int)Math.Floor((start + 128) / Chunk); cz * Chunk - 128 < end; cz++)
            {
                for (int cx = -1; cx <= 1; cx++)
                {
                    double ox = cx * Chunk, oz = cz * Chunk;
                    gullies.Clear();
                    CouloirFaces.GulliesOf(seed, ox - 128, ox + 128, oz - 128, oz + 128, gullies);
                    foreach (CouloirGully g in gullies)
                    {
                        var built = new RockFaceArt.Built { Model = new ArtModel { Name = "Couloir" } };
                        for (int side = -1; side <= 1; side += 2)
                        {
                            for (int tier = 1; tier <= CouloirFaces.Tiers; tier++)
                            {
                                RockFaceSpec spec = CouloirFaces.Line(seed, g.Cycle, g.Index, side, tier, oz - 128, oz + 128, ox, oz, snow, light);
                                CouloirFaces.AddTo(built, spec, g.Cycle, g.Index, side, tier);
                            }
                        }
                        yield return (built, g, ox, oz);
                    }
                }
            }
        }

        [Test]
        public void TheGullies_ZigZag_FiftyMetresAcross()
        {
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 3; cycle++)
                {
                    double start = Start(cycle), least = double.MaxValue, most = double.MinValue, lastTurn = 280, steepest = 0;
                    int turns = 0;
                    double X(double v) => CourseMap.GullyCentreX(seed, cycle, 0, start + v);
                    for (double v = 280; v <= CourseMap.CouloirLength - 240; v += 1)
                    {
                        least = Math.Min(least, X(v));
                        most = Math.Max(most, X(v));
                        double before = X(v) - X(v - 1), after = X(v + 1) - X(v);
                        steepest = Math.Max(steepest, Math.Abs(after));
                        if (before * after >= 0) continue;
                        turns++;
                        if (turns > 1) Assert.That(v - lastTurn, Is.InRange(140, 160), "a bend, then the other way, every 150 m");
                        lastTurn = v;
                    }

                    Assert.That(most - least, Is.InRange(48.0, 52.0), "25 m each way: wider than any floor");
                    Assert.GreaterOrEqual(turns, 5);
                    Assert.That(Math.Atan(steepest) * 180 / Math.PI, Is.InRange(24.0, 30.0), "degrees off the fall line between bends");
                }
            }
        }

        [Test]
        public void ARiderSeesEveryBendComing()
        {
            // From the middle of the floor, the middle of the floor two seconds on at 110 km/h: no rock between
            foreach (int seed in Seeds)
            {
                double start = Start(0);
                for (double v = 0; v < CourseMap.CouloirLength - 70; v += 5)
                {
                    double z = start + v, far = z + 2 * Fast;
                    double x0 = CourseMap.GullyCentreX(seed, 0, 1, z), x1 = CourseMap.GullyCentreX(seed, 0, 1, far);
                    for (double t = 0; t <= 1; t += 0.05)
                    {
                        double x = x0 + (x1 - x0) * t, at = z + (far - z) * t;
                        Assert.IsTrue(CourseMap.TryGetGully(seed, x, at, out CouloirGully g) && g.Index == 1);
                        Assert.Greater(x, g.RockLeftX + RockFaceSpecRelief, $"seed {seed} v {v}: the left wall is in the way");
                        Assert.Less(x, g.RockRightX - RockFaceSpecRelief, $"seed {seed} v {v}: the right wall is in the way");
                    }
                }
            }
        }

        private const double RockFaceSpecRelief = 2;

        [Test]
        public void TheFunnel_TurnsARiderIn_ItDoesNotStopThem()
        {
            // Straight down the fall line at 110 km/h into any side of the funnel, before the bends begin:
            // the speed into the wall is under WallRules' wipeout
            foreach (int seed in Seeds)
            {
                for (int gully = -8; gully <= 8; gully++)
                {
                    for (double v = 1; v < 120; v += 1)
                    {
                        double z = Start(0) + v;
                        double x = CourseMap.GullyCentreX(seed, 0, gully, z), next = CourseMap.GullyCentreX(seed, 0, gully, z + 1);
                        CourseMap.TryGetGully(seed, x, z, out CouloirGully a);
                        CourseMap.TryGetGully(seed, next, z + 1, out CouloirGully b);
                        foreach (double turn in new[] { b.RockLeftX - a.RockLeftX, a.RockRightX - b.RockRightX })
                        {
                            Assert.Less(WallRules.Into(0f, 110f, 1f, (float)-turn), WallRules.CrashKmh, $"seed {seed} gully {gully} v {v}");
                        }
                    }
                }
            }
        }

        [Test]
        public void AFace_IsNeverLow_AndEveryLedgeTilts()
        {
            Assert.GreaterOrEqual(CouloirProfile.LedgeSlope, 0.4);
            Assert.GreaterOrEqual(CouloirProfile.RoofSlope, 0.4);
            Assert.LessOrEqual(CourseMap.CouloirFinWidth, 12.0, "a ridge's top");
            foreach (int seed in Seeds)
            {
                double low = double.MaxValue, high = 0;
                for (int ridge = -6; ridge <= 6; ridge++)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (double v = 0.5; v < CourseMap.CouloirLength; v += 2)
                        {
                            CouloirProfile p = CourseMap.CouloirSide(seed, 1, ridge, side, v);
                            string at = $"seed {seed} ridge {ridge} side {side} v {v}";
                            if (p.W1 <= 0) continue;
                            low = Math.Min(low, p.Y1 - p.Bank);
                            high = Math.Max(high, p.Y1 - p.Bank);
                            Assert.Greater(p.Half, p.W1, at + ": a bank below the rock");
                            if (p.W2 > 0)
                            {
                                Assert.GreaterOrEqual(p.W1 - p.W2, 8, at + ": room for the ledge");
                                Assert.GreaterOrEqual(p.Y2 - p.OnTop(1, p.W2), 7.0, at + ": the second face");
                            }
                            if (p.W3 > 0)
                            {
                                Assert.GreaterOrEqual(p.W2 - p.W3, 4, at + ": room for the upper ledge");
                                Assert.GreaterOrEqual(p.Y3 - p.OnTop(2, p.W3), 7.0, at + ": the fin");
                                Assert.AreEqual(CourseMap.CouloirSide(seed, 1, ridge, -side, v).Y3, p.Y3, 1e-9, at + ": the fin's top is one top");
                            }
                        }
                    }
                }
                Assert.That(low, Is.InRange(12.0, 14.0), "the lowest wall");
                Assert.That(high, Is.InRange(21.0, 25.0), "the highest");
            }
        }

        [Test]
        public void EveryStepInTheSnow_IsOneCell_AndNeverALowOne()
        {
            // Along the grid's rows, between the fins: a cell is a ledge or the floor, or a step of 7 m or more
            foreach (int seed in Seeds)
            {
                for (double v = 4; v < CourseMap.CouloirLength; v += 4)
                {
                    double z = Start(0) + v;
                    for (double x = -400; x < 400; x += Cell)
                    {
                        CourseMap.TryGetGully(seed, x, z, out CouloirGully a);
                        CourseMap.TryGetGully(seed, x + Cell, z, out CouloirGully b);
                        if (a.Index != b.Index) continue;       // over the crest, under the fin
                        double step = Math.Abs(a.WallHeight - b.WallHeight);
                        Assert.IsTrue(step < 0.6 * Cell || step >= 7, $"seed {seed} ({x}, v {v}): a step of {step:F1} m");
                    }
                }
            }
        }

        [Test]
        public void RockStandsInFrontOfEverySteepPieceOfSnow()
        {
            // Every triangle of the grid that is part of a step lies between a face's line and the start of
            // its cap (or under a fin), so no smear of stretched snow shows, and the caps join the ledges
            foreach (int seed in new[] { 42, 7 })
            foreach (int gully in new[] { -1, 0, 3 })
            {
                double start = Start(0);
                Func<double, double, double> snow = Snow(seed, 0);
                var lines = new List<RockFaceSpec>();
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int tier = 1; tier <= CouloirFaces.Tiers; tier++)
                    {
                        lines.Add(CouloirFaces.Line(seed, 0, gully, side, tier, start, start + CourseMap.CouloirLength, 0, start, snow, false));
                    }
                }

                int steep = 0;
                for (double z = start + Cell; z < start + CourseMap.CouloirLength - Cell; z += Cell)
                {
                    double middle = Math.Round(CourseMap.GullyCentreX(seed, 0, gully, z) / Cell) * Cell;
                    for (double x = middle - 92; x < middle + 92; x += Cell)
                    {
                        double a = CourseMap.CouloirWall(seed, x, z), b = CourseMap.CouloirWall(seed, x + Cell, z);
                        double c = CourseMap.CouloirWall(seed, x, z + Cell), d = CourseMap.CouloirWall(seed, x + Cell, z + Cell);
                        if (Math.Abs(b - a) >= 6) Check((x, z), (x + Cell, z), (x + Cell, z + Cell));
                        if (Math.Abs(d - c) >= 6) Check((x, z), (x, z + Cell), (x + Cell, z + Cell));
                    }
                }
                Assert.Greater(steep, 1000, "steps to look at");

                void Check((double X, double Z) p, (double X, double Z) q, (double X, double Z) o)
                {
                    for (int i = 0; i <= 4; i++)
                    {
                        for (int j = 0; j <= 4 - i; j++)
                        {
                            double u = i / 4.0, w = j / 4.0, r = 1 - u - w;
                            double px = p.X * u + q.X * w + o.X * r, pz = p.Z * u + q.Z * w + o.Z * r;
                            if (!CourseMap.TryGetGully(seed, px, pz, out CouloirGully g) || g.Index != gully) continue;
                            // The middle of the fin: the next gully's half of it meets this one there
                            if (Math.Min(px - g.LeftRidgeX, g.RightRidgeX - px) < 0.5 && Math.Min(pz - start - 120, start + CourseMap.CouloirLength - 85 - pz) > 5) continue;
                            steep++;
                            bool covered = false;
                            for (int k = 0; k < lines.Count && !covered; k++) covered = Covers(lines[k], px, pz - start);
                            Assert.IsTrue(covered, $"gully {gully}: a step in the snow shows at ({px:F1}, v {pz - start:F1})");
                        }
                    }
                }
            }
        }

        // Whether (x, z) lies between a face's line and where its cap starts
        private static bool Covers(RockFaceSpec spec, double x, double z)
        {
            for (int i = 0; i + 1 < spec.Line.Count; i++)
            {
                RockFaceSpec.Point a = spec.Line[i], b = spec.Line[i + 1];
                if (z < a.Z || z > b.Z) continue;
                double t = (z - a.Z) / Math.Max(1e-6, b.Z - a.Z);
                double edge = a.X + (b.X - a.X) * t, back = a.BackX + (b.BackX - a.BackX) * t;
                return x >= Math.Min(edge, back) - 0.1 && x <= Math.Max(edge, back) + 0.1;
            }
            return false;
        }

        [Test]
        public void TheSmoothWall_IsUpright_OffTheFloor_AndInFrontOfTheRock()
        {
            foreach ((RockFaceArt.Built built, CouloirGully gully, double ox, double oz) in Rock(42, 0, false))
            {
                Assert.AreEqual(0, built.Solid.Count % 3);
                Assert.Greater(built.Solid.Count, 0);
                for (int i = 0; i < built.Solid.Count; i += 3)
                {
                    Vec3 a = built.Solid[i], b = built.Solid[i + 1], c = built.Solid[i + 2];
                    Vec3 normal = Vec3.Cross(b - a, c - a).Normalized();
                    Assert.Less(Math.Abs(normal.Y), WallRules.FaceUp, "a face to slide along, nothing to stand on");

                    // It faces the gully's middle
                    double z = oz + (a.Z + b.Z + c.Z) / 3, x = ox + (a.X + b.X + c.X) / 3;
                    if (CourseMap.SectionAt(z) != CourseSection.Couloir) continue;
                    double centre = CourseMap.GullyCentreX(42, 0, gully.Index, z);
                    Assert.Greater(normal.X * (centre - x), 0, $"wound outward at ({x:F1}, {z:F1})");
                    CourseMap.TryGetGully(42, centre, z, out CouloirGully here);
                    double into = z - Start(0), tip = into < 60 || into > CourseMap.CouloirLength - 60 ? CouloirFaces.Guide : 0;    // the bank narrows to the prow
                    Assert.IsTrue(x < here.FloorLeftX + tip || x > here.FloorRightX - tip, $"no wall on the floor at ({x:F1}, {z:F1})");
                }
            }
        }

        [Test]
        public void AGullysShareOfAChunk_FitsTheBudget()
        {
            foreach (int seed in new[] { 42, 7 })
            {
                for (int cycle = 0; cycle < 2; cycle++)
                {
                    int most = 0, mostLight = 0, gullies = 0;
                    foreach (var piece in Rock(seed, cycle, false))
                    {
                        most = Math.Max(most, piece.Built.Model.TriangleCount);
                        gullies++;
                        foreach (ArtPart part in piece.Built.Model.Parts)
                        {
                            Assert.AreEqual(part.Vertices.Count, part.Normals.Count);
                            Assert.Less(part.Vertices.Count / 3, 21845);
                            foreach (Vec3 v in part.Vertices) Assert.IsFalse(float.IsNaN(v.X + v.Y + v.Z));
                        }
                    }
                    foreach (var piece in Rock(seed, cycle, true)) mostLight = Math.Max(mostLight, piece.Built.Model.TriangleCount);
                    TestContext.WriteLine($"seed {seed} cycle {cycle}: {gullies} gully pieces, at most {most} triangles, light {mostLight}");
                    // About one lap in twenty has a piece a little over the 6,000 the other rock faces keep to: 6,183 is the most of 60 seeds' two laps
                    Assert.LessOrEqual(most, 6200, "the rock faces' budget");
                    Assert.LessOrEqual(mostLight, 3000);
                }
            }
        }

        [Test]
        public void TwoChunksOfOneWall_ShareTheirSeam()
        {
            Func<double, double, double> snow = Snow(42, 0);
            double seam = (CourseRows.First(CourseSection.Couloir) + 4) * Chunk - 128;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int tier = 1; tier <= CouloirFaces.Tiers; tier++)
                {
                    RockFaceSpec above = CouloirFaces.Line(42, 0, 0, side, tier, seam - Chunk, seam, 0, seam - 128, snow, false);
                    RockFaceSpec below = CouloirFaces.Line(42, 0, 0, side, tier, seam, seam + Chunk, Chunk, seam + 128, snow, false);
                    var one = new RockFaceArt.Built { Model = new ArtModel() };
                    var two = new RockFaceArt.Built { Model = new ArtModel() };
                    CouloirFaces.AddTo(one, above, 0, 0, side, tier);
                    CouloirFaces.AddTo(two, below, 0, 0, side, tier);

                    // The caps' and the smooth walls' corners on the seam, in course space
                    AreShared(OnSeam(one.Cap, 0, seam - 128, seam), OnSeam(two.Cap, Chunk, seam + 128, seam), "cap");
                    AreShared(OnSeam(one.Solid, 0, seam - 128, seam), OnSeam(two.Solid, Chunk, seam + 128, seam), "smooth wall");
                }
            }
        }

        private static List<Vec3> OnSeam(List<Vec3> points, double originX, double originZ, double seam)
        {
            var found = new List<Vec3>();
            foreach (Vec3 p in points)
            {
                if (Math.Abs(originZ + p.Z - seam) < 0.01) found.Add(new Vec3((float)(originX + p.X), p.Y, 0f));
            }
            return found;
        }

        private static void AreShared(List<Vec3> a, List<Vec3> b, string what)
        {
            Assert.Greater(a.Count, 0, what);
            foreach (Vec3 p in a)
            {
                bool met = false;
                foreach (Vec3 q in b) met |= (p - q).Length < 0.02f;
                Assert.IsTrue(met, $"{what}: ({p.X}, {p.Y}) has no partner across the seam");
            }
        }

        [Test]
        public void EveryGully_IsBuiltByOneChunkOfARow()
        {
            var seen = new HashSet<int>();
            var gullies = new List<CouloirGully>();
            int top = CourseRows.First(CourseSection.Couloir);
            double row = (top + 3) * Chunk;
            for (int cx = -8; cx <= 8; cx++)
            {
                gullies.Clear();
                CouloirFaces.GulliesOf(42, cx * Chunk - 128, cx * Chunk + 128, row - 128, row + 128, gullies);
                foreach (CouloirGully g in gullies) Assert.IsTrue(seen.Add(g.Index), $"gully {g.Index} twice");
            }
            int low = int.MaxValue, high = int.MinValue;
            foreach (int g in seen)
            {
                low = Math.Min(low, g);
                high = Math.Max(high, g);
            }
            Assert.AreEqual(high - low + 1, seen.Count, "none left out");

            gullies.Clear();
            CouloirFaces.GulliesOf(42, -128, 128, (top - 4) * Chunk - 128, (top - 4) * Chunk + 128, gullies);
            Assert.AreEqual(0, gullies.Count, "none above the couloir");
        }

        [Test]
        public void ARiderInTheCouloir_IsShownTheirOwnGully()
        {
            double start = Start(0), z = start + 300;     // above every snow tunnel between them
            double x = CourseMap.GullyCentreX(42, 0, 2, z);
            Assert.IsTrue(CouloirFaces.Shows(42, 0, 2, z, z + Chunk, x, z));
            Assert.IsFalse(CouloirFaces.Shows(42, 0, 1, z, z + Chunk, x, z), "behind the ridge");
            Assert.IsTrue(CouloirFaces.Shows(42, 0, 1, start, start + Chunk, x, start - 100), "from above the couloir");
            double low = start + CourseMap.CouloirLength - 200;
            Assert.IsTrue(CouloirFaces.Shows(42, 0, 1, low - 60, low + 200, CourseMap.GullyCentreX(42, 0, 2, low), low), "where the ridges run out");
        }

        [Test]
        public void NearestFloorX_FollowedDownTheGully_StaysOnTheFloor()
        {
            // The spots OpenSnow tries down the mountain from a fall: along the gully, not into its wall
            foreach (int seed in Seeds)
            {
                for (double v = 230; v < CourseMap.CouloirLength - 200; v += 13)
                {
                    double z = Start(1) + v;
                    for (double x = -200; x < 200; x += 11)
                    {
                        double floor = CourseMap.NearestFloorX(seed, x, z, 3);
                        for (double down = 0; down <= 20; down += 4)
                        {
                            double at = CourseMap.AlongGully(seed, floor, z, z + down);
                            Assert.IsTrue(CourseMap.TryGetGully(seed, at, z + down, out CouloirGully g) && g.OnFloor, $"seed {seed} v {v} x {x} down {down}");
                        }
                    }
                }
            }
            Assert.AreEqual(12.5, CourseMap.AlongGully(42, 12.5, 5000, 5020), "outside the couloir");
        }
    }
}
