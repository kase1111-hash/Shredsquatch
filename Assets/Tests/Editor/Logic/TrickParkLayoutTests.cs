using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The trick park above the lodge: every lane of every cycle has the same one, everything in it stands
    /// inside its fences, the fences lead whoever rides straight down to the lodge's forecourt, the ground
    /// always falls, and each kicker of the jump line lands a rider at 60 to 100 km/h on its landing with
    /// time left for the next.
    /// </summary>
    [TestFixture]
    public class TrickParkLayoutTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };
        private const double Length = CourseMap.TrickParkLength;

        // ---- Who has what --------------------------------------------------------------------

        [Test]
        public void EveryLaneOfEveryCycle_HasTheSamePark()
        {
            var s = new TerrainFeatureSettings();
            var first = new List<TrickParkItem>();
            double z0 = TrickParkScene.Start(0);
            TrickParkLayout.ItemsInRect(42, s, -256, z0, 256, z0 + Length, first);
            Assert.Greater(first.Count, 300);

            for (int cycle = 0; cycle < 3; cycle++)
            {
                for (int lane = -3; lane <= 3; lane++)
                {
                    double x = lane * CourseMap.LodgeLanePitch, z = TrickParkScene.Start(cycle);
                    var items = new List<TrickParkItem>();
                    Assert.AreEqual(first.Count, TrickParkLayout.ItemsInRect(7 * cycle, s, x - 256, z, x + 256, z + Length, items));
                    for (int i = 0; i < items.Count; i++)
                    {
                        Assert.AreEqual(first[i].Kind, items[i].Kind);
                        Assert.AreEqual(first[i].X + x, items[i].X, 1e-6);
                        Assert.AreEqual(first[i].Z - z0 + z, items[i].Z, 1e-6);
                    }
                }
            }
        }

        [Test]
        public void Chunks_ShareTheParkOut_EachThingOnce()
        {
            var scene = new TrickParkScene(42);
            double z0 = TrickParkScene.Start(0);
            var whole = new List<TrickParkItem>();
            TrickParkLayout.ItemsInRect(42, scene.Settings, -384, z0 - 300, 640, z0 + Length + 300, whole);
            int shared = TrickParkScene.Chunks().Sum(c => scene.InChunk(c.cx, c.cz).Count);
            Assert.AreEqual(whole.Count, shared);

            var coins = new List<TrickParkCoin>();
            TrickParkLayout.CoinsInRect(42, scene.Settings, -384, z0 - 300, 640, z0 + Length + 300, coins);
            var parts = new List<TrickParkCoin>();
            var rails = new List<RailLineSpec>();
            foreach (var (cx, cz) in TrickParkScene.Chunks())
            {
                TrickParkLayout.CoinsInRect(42, scene.Settings, (cx - 0.5) * 256, (cz - 0.5) * 256, (cx + 0.5) * 256, (cz + 0.5) * 256, parts);
                TrickParkLayout.RailLines(42, scene.Settings, (cx - 0.5) * 256, (cz - 0.5) * 256, (cx + 0.5) * 256, (cz + 0.5) * 256, rails);
            }
            Assert.AreEqual(coins.Count, parts.Count);
            Assert.Greater(coins.Count, 60, "two lanes' worth");
            Assert.AreEqual(2, rails.Count, "one steel pipe a lane");
        }

        [Test]
        public void NothingOutsideTheSection_NorWithoutTheSettings()
        {
            var on = new TerrainFeatureSettings();
            double z0 = TrickParkScene.Start(0);
            var items = new List<TrickParkItem>();
            var coins = new List<TrickParkCoin>();
            var rails = new List<RailLineSpec>();
            Assert.AreEqual(0, TrickParkLayout.ItemsInRect(42, on, -2000, -1000, 2000, z0, items), "above it");
            Assert.AreEqual(0, TrickParkLayout.ItemsInRect(42, on, -2000, z0 + Length, 2000, TrickParkScene.Start(1), items), "below it");

            foreach (var s in new[] { null, new TerrainFeatureSettings { Sections = false }, new TerrainFeatureSettings { Enabled = false } })
            {
                Assert.AreEqual(0, TrickParkLayout.ItemsInRect(42, s, -300, z0, 300, z0 + Length, items));
                Assert.AreEqual(0, TrickParkLayout.CoinsInRect(42, s, -300, z0, 300, z0 + Length, coins));
                TrickParkLayout.RailLines(42, s, -300, z0, 300, z0 + Length, rails);
                Assert.IsFalse(TrickParkLayout.IsReserved(42, s, 0, z0 + 400));
                Assert.IsFalse(TrickParkLayout.BlocksPark(42, s, 0, z0 + 400));
                Assert.IsFalse(TrickParkLayout.Blocks(42, s, 0, z0 + 440));
            }
            Assert.AreEqual(0, items.Count + coins.Count + rails.Count);
            Assert.AreEqual(0, TrickParkLayout.ItemsInRect(42, on, 0, 0, double.NaN, 1, items));
            Assert.AreEqual(0, TrickParkLayout.ItemsInRect(42, on, -300, z0, 300, z0 + Length, null));
        }

        // ---- The fences ----------------------------------------------------------------------

        [Test]
        public void TheFences_RunFromTheLanesEdge_To40Metres_WithoutAGap()
        {
            Assert.AreEqual(256.0, TrickParkLayout.FenceHalf(0), 1e-9);
            Assert.AreEqual(40.0, TrickParkLayout.FenceHalf(Length), 1e-9);
            double angle = Math.Atan(TrickParkLayout.FenceSlope) * 180 / Math.PI;
            Assert.AreEqual(15.1, angle, 0.1);
            Assert.Less(120 * Math.Sin(angle * Math.PI / 180), WallRules.CrashKmh, "running into one at top speed is no wipeout");

            var fences = new TrickParkScene(42).Lane().Where(i => i.Kind == TrickParkItemKind.Fence && Math.Abs(i.X) < 256).ToList();
            foreach (int side in new[] { -1, 1 })
            {
                var run = fences.Where(f => f.Side == side).OrderBy(f => f.Z).ToList();
                Assert.AreEqual(100, run.Count);
                double z = TrickParkScene.Start(0);
                foreach (TrickParkItem f in run)
                {
                    Assert.AreEqual(z, f.Z - f.Length * 0.5, 1e-6, "one panel ends where the next begins");
                    Assert.AreEqual(side * TrickParkLayout.FenceHalf(f.Z - TrickParkScene.Start(0)), f.X, 1e-6);
                    Assert.AreEqual(-side * angle, f.Yaw, 1e-6, "turned in toward the middle");
                    z += f.Length;
                }
                Assert.AreEqual(TrickParkScene.Start(0) + Length, z, 1e-6, "down to the lodge's first metre");
            }
        }

        // One upright face: from (x0, z0) down to (x1, z1), its normal toward the rider
        private struct Face
        {
            public double X0, Z0, X1, Z1, NX, NZ;
            public bool Nose, Bank;
        }

        // Every solid a rider can run into, as TrickParkBuilder builds them, in lane metres and v
        private static List<Face> Faces()
        {
            double start = TrickParkScene.Start(0), sin = Math.Sin(Math.Atan(TrickParkLayout.FenceSlope)), cos = Math.Cos(Math.Atan(TrickParkLayout.FenceSlope));
            var faces = new List<Face>();
            var x = new double[2];
            var z = new double[2];
            foreach (TrickParkItem item in new TrickParkScene(42).Lane())
            {
                double v = item.Z - start;
                if (item.Kind == TrickParkItemKind.Fence)
                {
                    double half = item.Length * 0.5, lean = item.Side * TrickParkLayout.FenceSlope * half;
                    faces.Add(new Face { X0 = item.X + lean, Z0 = v - half, X1 = item.X - lean, Z1 = v + half, NX = -item.Side * cos, NZ = -sin });
                }
                if (item.Kind == TrickParkItemKind.Wallride)
                {
                    double back = item.X + item.Side * TrickParkLayout.BankWidth;
                    faces.Add(new Face { X0 = back, Z0 = v, X1 = back, Z1 = v + item.Length, NX = item.Side, NZ = 0, Bank = true });
                }
                int pads = TrickParkShapes.Pads(item, x, z);
                for (int i = 0; i < pads; i++)
                {
                    double pv = z[i] - start;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        double edge = x[i] + side * TrickParkShapes.PadHalf;
                        faces.Add(new Face { X0 = x[i], Z0 = pv - TrickParkShapes.PadReach, X1 = edge, Z1 = pv, NX = side * cos, NZ = -sin, Nose = true });
                        faces.Add(new Face { X0 = edge, Z0 = pv, X1 = edge, Z1 = pv + TrickParkShapes.PadBack, NX = side, NZ = 0 });
                    }
                }
            }
            faces.Sort((a, b) => a.Z0.CompareTo(b.Z0));
            return faces;
        }

        // Rides from (x, -8) with the nose straight down, sliding along whatever it meets by the game's own
        // rule (WallRules); hold: turned back down the slope as soon as nothing is in the way, else left to run
        // as the last thing turned it. The hardest it was ever pushed into anything, in km/h
        private static double Ride(List<Face> faces, double x, double kmh, bool hold, out double endX, out bool nose)
        {
            const double radius = 0.5, dt = 1.0 / 60;
            double v = -8, heading = 0, hardest = 0;
            int first = 0;
            nose = false;
            for (int step = 0; step < 20000 && v < Length; step++)
            {
                double fx = Math.Sin(heading * Math.PI / 180), fz = Math.Cos(heading * Math.PI / 180);
                x += fx * kmh / 3.6 * dt;
                v += fz * kmh / 3.6 * dt;
                bool touched = false;
                while (first < faces.Count && faces[first].Z0 < v - 30) first++;      // no face is longer
                for (int i = first; i < faces.Count && faces[i].Z0 < v + 2; i++)
                {
                    Face f = faces[i];
                    double dx = f.X1 - f.X0, dz = f.Z1 - f.Z0;
                    double t = Math.Max(0, Math.Min(1, ((x - f.X0) * dx + (v - f.Z0) * dz) / (dx * dx + dz * dz)));
                    double ox = x - (f.X0 + dx * t), oz = v - (f.Z0 + dz * t), away = Math.Sqrt(ox * ox + oz * oz);
                    if (away >= radius || away < 1e-9) continue;
                    // A wallride grows out of the snow: nothing to meet at its uphill end, nor from its own side
                    if (f.Bank && (t <= 0 || ox * f.NX <= 0)) continue;
                    touched = true;
                    double nx = ox / away, nz = oz / away;
                    x += nx * (radius - away);
                    v += nz * (radius - away);

                    double into = WallRules.Into((float)(fx * kmh), (float)(fz * kmh), (float)nx, (float)nz);
                    if (into > hardest)
                    {
                        hardest = into;
                        nose = f.Nose && t == 0;
                    }
                    heading += WallRules.Turn((float)heading, (float)nx, (float)nz, (float)ox, (float)oz, (float)dt);
                }
                if (hold && !touched) heading -= Math.Sign(heading) * Math.Min(Math.Abs(heading), 60 * dt);
            }
            endX = v >= Length ? x : double.NaN;
            return hardest;
        }

        [Test]
        public void WhoeverHoldsStraight_ReachesTheForecourt([Values(40.0, 80.0, 120.0)] double kmh)
        {
            // At 40 even a rider who never steers at all; at top speed one who keeps the nose down the slope
            List<Face> faces = Faces();
            double hardest = 0;
            int rides = 0, noses = 0;
            for (double x = -255.4; x <= 255.4; x += 0.4)
            {
                double into = Ride(faces, x, kmh, kmh > 70, out double end, out bool nose);
                rides++;
                Assert.IsFalse(double.IsNaN(end), $"from x {x} a rider got stuck");
                Assert.LessOrEqual(Math.Abs(end), 40.0, $"from x {x}: out between the fences' feet");
                if (WallRules.Crashes((float)into))
                {
                    // Only dead on the nose of a post's pad, as with any post
                    Assert.IsTrue(nose, $"from x {x}: {into:F0} km/h into something");
                    noses++;
                }
                else hardest = Math.Max(hardest, into);
            }
            TestContext.WriteLine($"{kmh} km/h: {rides} rides, hardest knock {hardest:F0} km/h, {noses} square on a post's nose");
            Assert.LessOrEqual(noses, rides * 0.02, "the lanes between the posts are wide open");
        }

        [Test]
        public void EverythingStandsInsideTheFences_AndTheLinesKeepApart()
        {
            double start = TrickParkScene.Start(0);
            List<TrickParkItem> lane = new TrickParkScene(42).Lane();
            foreach (TrickParkItem item in lane)
            {
                double v = item.Z - start;
                if (item.Kind == TrickParkItemKind.Fence || item.Kind == TrickParkItemKind.Arrows) continue;
                double room = TrickParkLayout.FenceHalf(v + item.Length) - Math.Abs(item.X);
                if (item.Kind == TrickParkItemKind.Lamp)
                {
                    Assert.That(TrickParkLayout.FenceHalf(v) - Math.Abs(item.X), Is.InRange(-2.0, -0.6), "a lamp stands behind the fence");
                    continue;
                }
                double half = item.Kind == TrickParkItemKind.Flag || item.Kind == TrickParkItemKind.Dash ? 0
                    : item.Kind == TrickParkItemKind.Arch || item.Kind == TrickParkItemKind.Gate ? item.Half + 1.5 : 5;
                Assert.Greater(room - half, 3.0, $"{item.Kind} at x {item.X}, v {v}");
            }

            foreach (TrickParkLine line in Enum.GetValues(typeof(TrickParkLine)))
            {
                int things = lane.Count(i => i.Line == line && (i.Kind == TrickParkItemKind.Kicker || i.Kind == TrickParkItemKind.Box || i.Kind == TrickParkItemKind.Rail
                    || i.Kind == TrickParkItemKind.PipeLip || i.Kind == TrickParkItemKind.Spine || i.Kind == TrickParkItemKind.Wallride));
                Assert.GreaterOrEqual(things, 6, $"the {line} line has enough on it");
            }
            Assert.AreEqual(2, lane.Count(i => i.Kind == TrickParkItemKind.Wallride));
            Assert.AreEqual(1, lane.Count(i => i.Kind == TrickParkItemKind.Spine));
            Assert.GreaterOrEqual(lane.Count(i => i.Kind == TrickParkItemKind.Flag), 40);
            Assert.GreaterOrEqual(lane.Count(i => i.Kind == TrickParkItemKind.Lamp), 24);
        }

        [Test]
        public void RailsAndBoxes_LeaveTimeForTheNext()
        {
            double start = TrickParkScene.Start(0);
            foreach (double x in new[] { TrickParkLayout.RailX, TrickParkLayout.SecondRailX })
            {
                var line = new TrickParkScene(42).Lane()
                    .Where(i => i.X == x && (i.Kind == TrickParkItemKind.Box || i.Kind == TrickParkItemKind.Rail)).OrderBy(i => i.Z).ToList();
                for (int i = 0; i + 1 < line.Count; i++)
                {
                    double gap = line[i + 1].Z - line[i].Z - line[i].Length;
                    Assert.GreaterOrEqual(gap / (100 / 3.6), 1.0, $"after v {line[i].Z - start}");
                }
            }

            var pipe = new List<RailLineSpec>();
            TrickParkLayout.RailLines(42, new TerrainFeatureSettings(), -100, start, 100, start + Length, pipe);
            Assert.AreEqual(1, pipe.Count);
            Assert.AreEqual(RailLineLook.Pipe, pipe[0].Look);
            int last = pipe[0].X.Length - 1;
            double dx = pipe[0].X[last] - pipe[0].X[0], dz = pipe[0].Z[last] - pipe[0].Z[0];
            Assert.AreEqual(100, Math.Sqrt(dx * dx + dz * dz), 1.0, "a hundred metres of steel");
            Assert.Greater(TrickParkLayout.FenceHalf(pipe[0].Z[last] - start) - Math.Abs(pipe[0].X[last]), 20, "it ends inside the fences");
        }

        // ---- The ground -----------------------------------------------------------------------

        [Test]
        public void TheGround_AlwaysFalls()
        {
            // Nowhere more than 8 m down the slope so level that a slow board stops on it; and between the
            // fences every 8 m falls
            double gentlest = double.MaxValue;
            string where = "";
            foreach (int seed in Seeds)
            {
                var scene = new TrickParkScene(seed);
                for (int cycle = 0; cycle < 3; cycle++)
                {
                    int j0 = (int)Math.Round(TrickParkScene.Start(cycle) / 4);
                    for (int i = -64; i < 64; i++)
                    {
                        int level = 0;
                        for (int j = 0; j < Length / 4; j++)
                        {
                            float here = scene.Vertex(i, j0 + j);
                            level = Math.Abs(here - scene.Vertex(i, j0 + j + 1)) < 0.04 * 4 ? level + 1 : 0;
                            Assert.LessOrEqual(level, 2, $"seed {seed}, park {cycle}, x {4 * i}, v {4 * j}: {4 * level} m of it level");

                            double grade = (here - scene.Vertex(i, j0 + j + 2)) / 8;
                            if (grade >= gentlest || Math.Abs(4 * i) > TrickParkLayout.FenceHalf(4 * j)) continue;
                            gentlest = grade;
                            where = $"seed {seed}, park {cycle}, x {4 * i}, v {4 * j}";
                        }
                    }
                }
            }
            TestContext.WriteLine($"the gentlest 8 m between the fences falls {gentlest:F3} a metre: {where}");
            Assert.Greater(gentlest, 0.04, where);
        }

        [Test]
        public void TheParksShapes_AreGoneAtBothEnds()
        {
            for (double x = -256; x <= 256; x += 4)
            {
                Assert.AreEqual(0.0, CourseMap.ParkBowlHeight(42, 0, x, 0));
                Assert.AreEqual(0.0, CourseMap.ParkBowlHeight(42, 0, x, Length));
                Assert.Less(Math.Abs(CourseMap.ParkBowlHeight(42, 0, x, Length - 4)), 0.02, $"x {x}: no step to the forecourt");
                Assert.Less(Math.Abs(CourseMap.ParkBowlHeight(42, 0, x, 4)), 0.02);
            }
        }

        [Test]
        public void TheHalfPipe_IsDeepWideAndLong()
        {
            Assert.That(TrickParkLayout.PipeProfile(TrickParkLayout.PipeLip) - TrickParkLayout.PipeProfile(0), Is.InRange(5.0, 6.0), "deep");
            Assert.GreaterOrEqual(2 * TrickParkLayout.PipeLip, 24.0, "wide");
            Assert.GreaterOrEqual(TrickParkLayout.PipeBottom - TrickParkLayout.PipeTop - 2 * TrickParkLayout.PipeRamp, 160.0, "long at its full depth");

            // As the snow has it, 4 m vertices and all
            var scene = new TrickParkScene(42);
            double z = TrickParkScene.Start(0) + 320, floor = scene.Snow(TrickParkLayout.PipeX, z);
            Assert.That(scene.Snow(TrickParkLayout.PipeX - TrickParkLayout.PipeLip, z) - floor, Is.InRange(4.5, 6.5));
            Assert.That(scene.Snow(TrickParkLayout.PipeX + TrickParkLayout.PipeLip, z) - floor, Is.InRange(4.5, 6.5));

            // Takeoffs all along both lips
            foreach (int side in new[] { -1, 1 })
            {
                var lips = scene.Lane().Where(i => i.Kind == TrickParkItemKind.PipeLip && i.Side == side).OrderBy(i => i.Z).ToList();
                Assert.GreaterOrEqual(lips.Sum(l => l.Length), 160.0);
                for (int i = 0; i + 1 < lips.Count; i++) Assert.AreEqual(lips[i].Z + lips[i].Length, lips[i + 1].Z, 1e-6);
                foreach (TrickParkItem l in lips) Assert.AreEqual(TrickParkLayout.PipeX + side * TrickParkLayout.PipeLip, l.X, 1e-6);
            }
        }

        // ---- The jumps -----------------------------------------------------------------------

        // A flight off a kicker's lip: how far past the lip it comes down, how long it lasts, and how fast it meets the snow (m/s)
        private static double Fly(TrickParkScene scene, double lipZ, int size, double vx, double vy, out double time, out double into)
        {
            const double dt = 0.005;
            double y0 = scene.Snow(0, lipZ) + TrickParkShapes.LipOverSnow(size), x = 0, y = y0;
            for (time = dt; time < 20; time += dt)
            {
                x = vx * time;
                y = y0 + vy * time - 10 * time * time;
                if (y <= scene.Snow(0, lipZ + x)) break;
            }
            double fall = (scene.Snow(0, lipZ + x - 1) - scene.Snow(0, lipZ + x + 1)) / 2;
            into = -((vy - 20 * time) + vx * fall) / Math.Sqrt(1 + fall * fall);
            return x;
        }

        [Test]
        public void EachLanding_SetsUpTheNextTakeoff([Values(60.0, 70.0, 80.0, 90.0, 100.0)] double kmh)
        {
            // JumpController: a press on a takeoff pops 2 m plus the ramp's 1, 2 or 4, and adds 0, 10 or 20 km/h
            double[] bonus = { 1, 2, 4 }, boost = { 0, 10, 20 };
            var scene = new TrickParkScene(42);
            double start = TrickParkScene.Start(0);
            Assert.GreaterOrEqual(TrickParkLayout.JumpCount, 5);
            for (int i = 0; i < TrickParkLayout.JumpCount; i++)
            {
                double lip = TrickParkLayout.JumpLip(i, out int size);
                double speed = (kmh + boost[size]) / 3.6;
                double x = Fly(scene, start + lip, size, speed, Math.Sqrt(40 * (2 + bonus[size])), out double time, out double into);

                double knuckle = TrickParkLayout.TableLength(size), end = knuckle + TrickParkLayout.LandingLength(size);
                Assert.Greater(x, knuckle, $"kicker {i}: over the table");
                Assert.Less(x, end + 6, $"kicker {i}: still on the way down");
                double bare = Math.Sqrt(40 * (2 + bonus[size])) + CourseMap.TrickParkGrade * speed;
                bare = Math.Sqrt(bare * bare + 40 * TrickParkShapes.LipOverSnow(size));
                Assert.LessOrEqual(into, bare + 0.3, $"kicker {i}: never harder than on the bare slope");

                double next = i + 1 < TrickParkLayout.JumpCount ? TrickParkLayout.JumpLip(i + 1, out int s) - TrickParkShapes.DeckRun(s) : Length;
                Assert.GreaterOrEqual((next - lip - x) / speed, 1.0, $"kicker {i}: a second to set up the next");
                TestContext.WriteLine($"kicker {i} (v {lip}) at {kmh}: {x:F0} m, {time:F1} s, {into:F0} m/s into the snow, {(next - lip - x) / speed:F1} s to the next");
            }
        }

        [Test]
        public void RollingOffALip_StaysOnTheTable()
        {
            var scene = new TrickParkScene(42);
            for (int i = 0; i < TrickParkLayout.JumpCount; i++)
            {
                double lip = TrickParkLayout.JumpLip(i, out int size), a = TrickParkShapes.LipAngle(size) * Math.PI / 180;
                Fly(scene, TrickParkScene.Start(0) + lip, size, 40 / 3.6 * Math.Cos(a), 40 / 3.6 * Math.Sin(a), out _, out double into);
                Assert.Less(into, 15, $"kicker {i}");
            }
        }

        // ---- What keeps off ------------------------------------------------------------------

        [Test]
        public void KeepOffs_CoverWhatIsThere()
        {
            var s = new TerrainFeatureSettings();
            double start = TrickParkScene.Start(0);
            foreach (TrickParkItem item in new TrickParkScene(42).Lane())
            {
                if (item.Kind == TrickParkItemKind.Arrows) continue;
                Assert.IsTrue(TrickParkLayout.IsReserved(42, s, item.X, item.Z), $"{item.Kind} at v {item.Z - start}: nothing is scattered over it");
                Assert.IsTrue(TrickParkLayout.BlocksPark(42, s, item.X, item.Z));
                if (item.Kind == TrickParkItemKind.Flag || item.Kind == TrickParkItemKind.Dash) continue;
                Assert.IsTrue(TrickParkLayout.Blocks(42, s, item.X, item.Z), $"{item.Kind} at v {item.Z - start}: nobody is put down on it");
            }
            Assert.IsFalse(TrickParkLayout.IsReserved(42, s, 200, start + 700), "the slope behind the fences keeps its trees");
            Assert.IsTrue(TrickParkLayout.BlocksPark(42, s, 0, start - 30), "and no kicker above lands in the arch");

            // There is always somewhere to put a rider down
            for (double v = 0; v < Length; v += 10)
            {
                bool free = false;
                for (double x = -250; x <= 250 && !free; x += 2) free = Math.Abs(x) < TrickParkLayout.FenceHalf(v) - 6 && !TrickParkLayout.Blocks(42, s, x, start + v);
                Assert.IsTrue(free, $"v {v}");
            }
        }

        [Test]
        public void Coins_HangOverTheTables_AndLieInThePipe()
        {
            double start = TrickParkScene.Start(0);
            var coins = new List<TrickParkCoin>();
            TrickParkLayout.CoinsInRect(42, new TerrainFeatureSettings(), -256, start, 256, start + Length, coins);
            int air = coins.Count(c => c.X == TrickParkLayout.JumpX), pipe = coins.Count(c => c.X != TrickParkLayout.JumpX);
            Assert.AreEqual(TrickParkLayout.JumpCount * TrickParkLayout.ArcCoins, air);
            Assert.GreaterOrEqual(pipe, 15);
            foreach (TrickParkCoin c in coins)
            {
                if (c.X == TrickParkLayout.JumpX) Assert.That(c.Lift, Is.InRange(1.0, 12.0));
                else Assert.Less(Math.Abs(c.X - TrickParkLayout.PipeX), TrickParkLayout.PipeLip, "between the lips");
            }
        }

        [Test]
        public void ThePark_IsGroomed_AndShowsNoEarth()
        {
            var s = new TerrainFeatureSettings();
            double start = TrickParkScene.Start(0);
            for (double v = 70; v < Length - 40; v += 10)
            {
                double x = TrickParkLayout.FenceHalf(v) - 10;
                Assert.AreEqual(1.0, GroundTint.Groomed(42, s, 0, start + v), 1e-9);
                Assert.AreEqual(1.0, GroundTint.Groomed(42, s, -x, start + v), 1e-9);
                Assert.AreEqual(0.0, TrickParkLayout.Packed(x + 14, start + v), 1e-9, "not behind the fences");
            }
            Assert.AreEqual(0.0, TrickParkLayout.Packed(0, start - 1));
            Assert.AreEqual(0.0, TrickParkLayout.Packed(0, start + Length + 1));
            Assert.AreEqual(0.0, GroundTint.Exposure(0.8, 0, start + 320, GroundTint.Groomed(42, s, TrickParkLayout.PipeX + 14, start + 320), 0),
                "the half pipe's walls are snow");
        }
    }
}
