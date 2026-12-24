using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The trick park above the lodge: every lane of every cycle has the same one, everything in it stands
    /// inside its fences, the fences lead whoever rides straight down to the lodge's forecourt, the ground
    /// always falls, and each kicker of the jump line lands a rider at 60 to 100 km/h on its landing with
    /// time left for the next. Behind the fences a field of stumps: slowly there is a way through it, fast there is none.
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
            Assert.AreEqual(2 * TrickParkLayout.LongRailCount, rails.Count, "each of them once a lane");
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
                if (item.Kind == TrickParkItemKind.Stump)
                {
                    Assert.LessOrEqual(room, -TrickParkLayout.SnagClear + 1e-6, $"a stump at x {item.X}, v {v}: behind the fence");
                    continue;
                }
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
            foreach (double x in new[] { TrickParkLayout.RailX, TrickParkLayout.SecondRailX, TrickParkLayout.OuterLeftX, TrickParkLayout.OuterRightX })
            {
                var line = new TrickParkScene(42).Lane()
                    .Where(i => i.X == x && (i.Kind == TrickParkItemKind.Box || i.Kind == TrickParkItemKind.Rail || i.Kind == TrickParkItemKind.SnowCat)).OrderBy(i => i.Z).ToList();
                Assert.GreaterOrEqual(line.Count, 2, $"the line at x {x}");
                for (int i = 0; i + 1 < line.Count; i++)
                {
                    double gap = line[i + 1].Z - line[i].Z - line[i].Length;
                    Assert.GreaterOrEqual(gap / (100 / 3.6), 1.0, $"after v {line[i].Z - start}");
                }
            }

        }

        [Test]
        public void FiveLongRails_StandClearOfEverything_AndEndWellInsideTheFences()
        {
            double start = TrickParkScene.Start(0);
            var rails = new List<RailLineSpec>();
            TrickParkLayout.RailLines(42, new TerrainFeatureSettings(), -256, start, 256, start + Length, rails);
            Assert.AreEqual(5, rails.Count);
            Assert.GreaterOrEqual(rails.Select(r => r.Look).Distinct().Count(), 4, "not all of one make");
            List<TrickParkItem> lane = new TrickParkScene(42).Lane();
            foreach (RailLineSpec rail in rails)
            {
                int last = rail.X.Length - 1;
                double dx = rail.X[last] - rail.X[0], dz = rail.Z[last] - rail.Z[0];
                double length = Math.Sqrt(dx * dx + dz * dz);
                Assert.That(length, Is.InRange(80, 122), "a long rail");
                Assert.Less(Math.Atan2(Math.Abs(dx), dz) * 180 / Math.PI, 13, "down the slope");
                Assert.Greater(TrickParkLayout.FenceHalf(rail.Z[last] - start) - Math.Abs(rail.X[last]), 20, "it ends inside the fences");

                // 14 m to ride onto it and 30 m to ride away on, straight on from both ends
                for (double t = -14; t <= length + 30; t += 0.5)
                {
                    double x = rail.X[0] + dx * t / length, z = rail.Z[0] + dz * t / length;
                    Assert.Greater(TrickParkLayout.FenceHalf(z - start) - Math.Abs(x), 12, $"{rail.Look} at v {z - start:F0}: the fence");
                    foreach (TrickParkItem item in lane)
                    {
                        if (item.Kind != TrickParkItemKind.Kicker && item.Kind != TrickParkItemKind.Box && item.Kind != TrickParkItemKind.Rail
                            && item.Kind != TrickParkItemKind.SnowCat && item.Kind != TrickParkItemKind.Spine && item.Kind != TrickParkItemKind.Wallride) continue;
                        double oz = Math.Max(0, Math.Max(item.Z - z, z - item.Z - item.Length)), ox = item.X - x;
                        Assert.Greater(Math.Sqrt(ox * ox + oz * oz), 10, $"{rail.Look} at v {z - start:F0}: {item.Kind} at x {item.X}, v {item.Z - start}");
                    }
                    foreach (RailLineSpec other in rails)
                    {
                        if (other.X[0] == rail.X[0] && other.Z[0] == rail.Z[0]) continue;
                        // On from one onto the next is meant, with a second to do it in: only beside each other they keep apart
                        double s = (z - other.Z[0]) / (other.Z[1] - other.Z[0]);
                        if (s < 0 || s > 1 || t > length || t < 0) continue;
                        Assert.Greater(Math.Abs(other.X[0] + (other.X[1] - other.X[0]) * s - x), 15, $"{rail.Look} and {other.Look} at v {z - start:F0}");
                    }
                }
            }
        }

        [Test]
        public void ThereIsMoreToPlayOn()
        {
            List<TrickParkItem> lane = new TrickParkScene(42).Lane();
            foreach (int shape in new[] { TrickParkShapes.StairRail, TrickParkShapes.UpRail })
            {
                Assert.AreEqual(1, lane.Count(i => i.Kind == TrickParkItemKind.Rail && i.Size == shape), "rail " + shape);
            }
            foreach (int shape in new[] { TrickParkShapes.CakeBox, TrickParkShapes.FlatBox })
            {
                Assert.AreEqual(1, lane.Count(i => i.Kind == TrickParkItemKind.Box && i.Size == shape), "box " + shape);
            }
            Assert.AreEqual(1, lane.Count(i => i.Kind == TrickParkItemKind.SnowCat));

            // The barrels: off the way of whoever pops off a lip, and out of the riders' own lanes beside the jumps
            List<TrickParkItem> barrels = lane.Where(i => i.Kind == TrickParkItemKind.Bonk).ToList();
            Assert.That(barrels.Count, Is.InRange(6, 10));
            foreach (TrickParkItem b in barrels)
            {
                Assert.Greater(Math.Abs(Math.Abs(b.X) - NpcZonesLane) - TrickParkShapes.BonkReach, 3, "not where the other riders ride");
            }
        }

        private const double NpcZonesLane = Shredsquatch.Npc.NpcZones.ParkLane;

        // ---- Behind the fences ---------------------------------------------------------------

        // The stumps between two lanes, w metres right of the line halfway between them and v into the park
        private static List<(double w, double v, double r, double h)> Wedge(double from, double to)
        {
            double start = TrickParkScene.Start(0);
            var items = new List<TrickParkItem>();
            TrickParkLayout.ItemsInRect(42, new TerrainFeatureSettings(), 0, start + from, 512, start + to, items);
            return items.Where(i => i.Kind == TrickParkItemKind.Stump).Select(i => (i.X - 256, i.Z - start, i.Half, i.Height)).ToList();
        }

        private const double FieldEnd = TrickParkLayout.StumpTop + (TrickParkLayout.StumpRows - 1) * TrickParkLayout.StumpRow;

        [Test]
        public void TheStumps_AreSeenFromAfar_AndStandInNobodysWayInside()
        {
            var stumps = Wedge(0, Length);
            TestContext.WriteLine($"{stumps.Count} stumps between two lanes, {Wedge(0, FieldEnd + 5).Count} of them in the field");
            Assert.Greater(stumps.Count, 180);
            Assert.That(stumps.Count(s => s.h > 3.5), Is.InRange(stumps.Count / 5, stumps.Count / 2), "snags among them");
            foreach (var (w, v, r, h) in stumps)
            {
                // Dark and as big as this it is seen ten seconds ahead, and nothing stands before it for the last one:
                // the rows are 9 m apart with gaps, and only a snag is taller than a rider
                Assert.GreaterOrEqual(r, 0.4);
                Assert.LessOrEqual(r, TrickParkLayout.StumpWidest);
                Assert.IsTrue(h >= 0.6 && h <= 1.15 || h > TrickParkArt.FenceTop, $"{h} m: under a hop, or over the fence for whoever is inside");
                double behind = 256 - Math.Abs(w) - TrickParkLayout.FenceHalf(v);
                Assert.Greater(behind, h > 3.5 ? TrickParkLayout.SnagClear - 0.5 : TrickParkLayout.StumpClear - 1e-6, "room behind the fence");
                Assert.Less(v, 396, "none among the crest's trees");
            }
            foreach (TrickParkItem lamp in new TrickParkScene(42).Lane().Where(i => i.Kind == TrickParkItemKind.Lamp))
            {
                double w = lamp.X > 0 ? lamp.X - 256 : lamp.X + 256, v = lamp.Z - TrickParkScene.Start(0);
                Assert.IsFalse(stumps.Any(s => Math.Abs(s.w - w) < 1.5 && Math.Abs(s.v - v) < 1.5), "a stump in a lamp's foot, v " + v);
            }
        }

        [TestCase(1)]
        [TestCase(7)]
        [TestCase(42)]
        [TestCase(2026)]
        public void NoFoldOfTheSnow_HidesAStump(int seed)
        {
            // Whatever a rider would run into first has nothing standing before it. The snow may not hide it either: from
            // a second and more uphill at 100 km/h, whichever way they come, its upper half is over the snow between
            var scene = new TrickParkScene(seed);
            double start = TrickParkScene.Start(0);
            foreach (var (w, v, r, h) in Wedge(0, Length))
            {
                double x = 256 + w, z = start + v, sight = scene.Snow(x, z) + h * 0.5;
                foreach (double away in new[] { 28.0, 40 })
                {
                    foreach (double slope in new[] { -0.4, 0, 0.4 })
                    {
                        double ex = x - slope * away, ez = z - away;
                        if (ez < start + 5 || Math.Abs(ex - 256) > 256 - TrickParkLayout.FenceHalf(ez - start)) continue;
                        double eye = scene.Snow(ex, ez) + 1.6;
                        for (double t = 0.05; t < 0.97; t += 0.03)
                        {
                            Assert.Less(scene.Snow(ex + (x - ex) * t, ez + (z - ez) * t), eye + (sight - eye) * t, $"the stump at w {w:F0}, v {v:F0} from {away} m");
                        }
                    }
                }
            }
        }

        [Test]
        public void TheStumps_AreTheSame_FromEitherLane()
        {
            // Both sides of the wedge are laid from one plan: nothing twice, nothing missing in the middle
            var stumps = Wedge(0, Length);
            for (int i = 0; i < stumps.Count; i++)
            {
                for (int j = i + 1; j < stumps.Count; j++)
                {
                    double dw = stumps[i].w - stumps[j].w, dv = stumps[i].v - stumps[j].v;
                    Assert.Greater(Math.Sqrt(dw * dw + dv * dv), stumps[i].r + stumps[j].r, $"two in one place, v {stumps[i].v:F0}");
                }
            }
        }

        [Test]
        public void EveryRowOfStumps_LeavesAWay()
        {
            for (int row = 1; row < TrickParkLayout.StumpRows; row++)
            {
                double v = TrickParkLayout.StumpTop + row * TrickParkLayout.StumpRow;
                double edge = 256 - TrickParkLayout.FenceHalf(v) - TrickParkLayout.FenceThickness;
                var line = Wedge(v - 3, v + 3).OrderBy(s => s.w).ToList();
                double widest = 0, last = -edge;
                int ways = 0;
                foreach (var s in line)
                {
                    double gap = s.w - s.r - last;
                    if (gap >= 4) ways++;
                    // (but for the snags close to the fence, which have a neighbour)
                    bool close = edge - Math.Abs(s.w) < 2.6, first = last < -edge + 3;
                    if (!close && !first) Assert.GreaterOrEqual(gap, 3.99, $"v {v}: between any two");
                    widest = Math.Max(widest, gap);
                    last = s.w + s.r;
                }
                Assert.GreaterOrEqual(ways, Math.Max(1, (int)(edge / 8)), $"v {v}: four metres wide in many places");
                Assert.Less(widest, 11, $"v {v}: but no gate");
            }
        }

        // Whether a rider half a metre wide who starts at (w, v) with a slope of w a metre of v rides through the field
        private static bool Through(List<(double w, double v, double r, double h)> stumps, double w, double v, double slope)
        {
            foreach (var s in stumps)
            {
                if (s.v < v) continue;
                double off = (s.w - w - slope * (s.v - v)) / Math.Sqrt(1 + slope * slope);
                if (Math.Abs(off) < s.r * 0.9 + 0.5) return false;
            }
            double end = w + slope * (FieldEnd - v);
            return Math.Abs(end) < 256 - TrickParkLayout.FenceHalf(FieldEnd) - 1;
        }

        [Test]
        public void NobodyBlastsThroughTheStumps()
        {
            var stumps = Wedge(0, FieldEnd + 4);
            int tried = 0, through = 0;
            foreach (double v in new[] { 20.0, 40, 60, 80 })
            {
                double edge = 256 - TrickParkLayout.FenceHalf(v) - 1;
                for (double w = -edge; w <= edge; w += 0.5)
                {
                    for (double slope = -0.45; slope <= 0.45; slope += 0.03)
                    {
                        double end = w + slope * (FieldEnd - v);
                        if (Math.Abs(end) > 256 - TrickParkLayout.FenceHalf(FieldEnd) - 1) continue;
                        tried++;
                        if (Through(stumps, w, v, slope)) through++;
                    }
                }
            }
            TestContext.WriteLine($"{through} of {tried} straight lines come through");
            Assert.LessOrEqual(through, tried * 0.04, "with closed eyes one in twenty-five at the most");
        }

        // A good rider in the field: sees a second and a third ahead, rides pairs of headings in the head and takes the
        // clearest, a quarter of a second late and a little off
        private static bool Weaves(List<(double w, double v, double r, double h)> stumps, double kmh, double w, double v, Random random)
        {
            const double delay = 0.25, turn = 1.2, dt = 1 / 60.0;
            double speed = kmh / 3.6, see = Math.Max(24, speed * 1.3), heading = 0, want = 0, plan = 0, next = 0;
            var decided = new Queue<(double at, double heading)>();
            var near = new (double w, double v, double r, double h)[0];
            for (double time = 0; v < FieldEnd; time += dt)
            {
                if (time >= next)
                {
                    next += 0.15;
                    near = stumps.Where(s => s.v > v - 3 && s.v < v + see && Math.Abs(s.w - w) < see * 0.8 + 2).ToArray();
                    double best = double.MinValue, take = plan;
                    for (int i = -1; i <= 16; i++)
                    {
                        double first = i < 0 ? plan : -0.8 + 0.1 * i;
                        for (int j = -2; j <= 2; j++)
                        {
                            double second = first + j * 0.35;
                            if (Math.Abs(second) > 0.9) continue;
                            double far = Look(near, w, v, heading, want, first, second, speed, see, out double margin);
                            double worth = far + Math.Min(margin, 1.2) * 4 - Math.Abs(first - plan) - 0.7 * Math.Abs(first) - 0.3 * Math.Abs(second - first);
                            if (worth <= best) continue;
                            best = worth;
                            take = first;
                        }
                    }
                    plan = take;
                    decided.Enqueue((time + delay, plan + (random.NextDouble() + random.NextDouble() - 1) * 0.08));
                }
                while (decided.Count > 0 && decided.Peek().at <= time) want = decided.Dequeue().heading;
                heading += Math.Max(-turn * dt, Math.Min(turn * dt, want - heading));
                w += Math.Sin(heading) * speed * dt;
                v += Math.Cos(heading) * speed * dt;
                double edge = 256 - TrickParkLayout.FenceHalf(v) - 1;
                w = Math.Max(-edge, Math.Min(edge, w));
                foreach (var s in near)
                {
                    double reach = s.r * 0.9 + 0.5;
                    if ((s.w - w) * (s.w - w) + (s.v - v) * (s.v - v) < reach * reach) return false;
                }
            }
            return true;

            static double Look((double w, double v, double r, double h)[] stumps, double w, double v, double heading, double want,
                double first, double second, double speed, double see, out double margin)
            {
                double step = Math.Min(0.1, 1 / speed), time = 0;
                margin = 9;
                for (double gone = 0; gone < see - 3; gone += speed * step, time += step)
                {
                    double to = time < delay ? want : gone < delay * speed + see * 0.45 ? first : second;
                    heading += Math.Max(-turn * step, Math.Min(turn * step, to - heading));
                    w += Math.Sin(heading) * speed * step;
                    v += Math.Cos(heading) * speed * step;
                    if (Math.Abs(w) > 256 - TrickParkLayout.FenceHalf(v) - 1.1) return gone * 0.8;
                    foreach (var s in stumps)
                    {
                        if (Math.Abs(s.v - v) > 3 || Math.Abs(s.w - w) > 3) continue;
                        double clear = Math.Sqrt((s.w - w) * (s.w - w) + (s.v - v) * (s.v - v)) - s.r * 0.9 - 0.5;
                        if (clear < 0.1) return gone;
                        margin = Math.Min(margin, clear);
                    }
                }
                return see;
            }
        }

        [Test]
        public void SlowlyThereIsAWayThroughTheStumps_AtFullSpeedSeldom()
        {
            var stumps = Wedge(0, FieldEnd + 4);
            var share = new Dictionary<int, double>();
            foreach (int kmh in new[] { 30, 45, 110 })
            {
                var random = new Random(5);
                const int rides = 30;
                int through = 0;
                for (int i = 0; i < rides; i++)
                {
                    double v, w;
                    do
                    {
                        v = 35 + 35 * random.NextDouble();
                        w = (random.NextDouble() * 2 - 1) * (256 - TrickParkLayout.FenceHalf(v) - 4);
                    }
                    while (stumps.Any(s => Math.Abs(s.w - w) < 3 && s.v > v - 2 && s.v < v + 15));
                    if (Weaves(stumps, kmh, w, v, random)) through++;
                }
                share[kmh] = through / (double)rides;
                TestContext.WriteLine($"{kmh} km/h: {share[kmh]:P0} of good riders come through the field");
            }
            Assert.GreaterOrEqual(share[30], 0.95);
            Assert.GreaterOrEqual(share[45], 0.7);
            Assert.LessOrEqual(share[110], 0.4);
        }

        [Test]
        public void TheStumps_KeepOthersClear()
        {
            var s = new TerrainFeatureSettings();
            double start = TrickParkScene.Start(0);
            foreach (var (w, v, r, h) in Wedge(0, Length))
            {
                foreach (double x in new[] { 256 + w, 256 + w - 512 })
                {
                    Assert.IsTrue(TrickParkLayout.IsReserved(42, s, x, start + v), "nothing else is laid there");
                    Assert.IsTrue(TrickParkLayout.BlocksRider(42, s, x, start + v), "nobody gets up in one");
                    Assert.IsTrue(TrickParkLayout.BlocksStump(42, s, x + r + 0.4, start + v, 0.5), "a boulder breaks on it");

                    // The Sasquatch goes round it, and is on its way again past it
                    Assert.IsTrue(TrickParkLayout.TryWayRound(42, s, x + 0.1, start + v - 4, x + 0.1, start + v + 4, out double wx, out double wz));
                    Assert.IsFalse(TrickParkLayout.BlocksStump(42, s, wx, wz, 0.8), $"a free place, v {v}");
                    Assert.AreEqual(start + v, wz, 3.0);
                    Assert.AreEqual(x, wx, 4.0);
                }
            }
            Assert.IsFalse(TrickParkLayout.BlocksStump(42, s, 0, start + 100, 1), "not inside the park");
            Assert.IsFalse(TrickParkLayout.TryWayRound(42, s, 0, start + 100, 0, start + 180, out _, out _));
            Assert.IsFalse(TrickParkLayout.BlocksStump(42, null, 256, start + 100, 50));

            // Whoever fell among them gets up close by
            for (double v = 60; v < FieldEnd; v += 7)
            {
                bool free = false;
                for (double x = 250; x <= 262 && !free; x += 1) free = !TrickParkLayout.BlocksRider(42, s, x, start + v);
                Assert.IsTrue(free, $"v {v}");
            }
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
            Assert.IsFalse(TrickParkLayout.IsReserved(42, s, 256, start + 213), "and between the thin rows of stumps");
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
            int air = coins.Count(c => c.X == TrickParkLayout.JumpX);
            int pipe = coins.Count(c => Math.Abs(c.X - TrickParkLayout.PipeX) < TrickParkLayout.PipeLip && c.Lift == 0);
            Assert.AreEqual(TrickParkLayout.JumpCount * TrickParkLayout.ArcCoins, air);
            Assert.GreaterOrEqual(pipe, 15);
            foreach (TrickParkCoin c in coins.Where(c => c.X == TrickParkLayout.JumpX)) Assert.That(c.Lift, Is.InRange(1.0, 12.0));
        }

        [Test]
        public void Coins_LeadToTheOuterLines_AndAlongTheLongRails()
        {
            var s = new TerrainFeatureSettings();
            double start = TrickParkScene.Start(0);
            var coins = new List<TrickParkCoin>();
            TrickParkLayout.CoinsInRect(42, s, -256, start, 256, start + Length, coins);
            foreach (double x in new[] { TrickParkLayout.OuterLeftX, TrickParkLayout.OuterRightX })
            {
                Assert.GreaterOrEqual(coins.Count(c => Math.Abs(c.X - x) < 3 && c.Z - start < 250 && c.Z - start > 200), 4, "a trail to its head");
                Assert.GreaterOrEqual(coins.Count(c => Math.Abs(c.X - x) < 3 && c.Z - start > 280), 4, "and on along it");
            }
            var rails = new List<RailLineSpec>();
            TrickParkLayout.RailLines(42, s, -256, start, 256, start + Length, rails);
            int along = 0;
            foreach (RailLineSpec rail in rails)
            {
                foreach (TrickParkCoin c in coins.Where(c => c.Z > rail.Z[0] && c.Z < rail.Z[1]))
                {
                    double x = rail.X[0] + (rail.X[1] - rail.X[0]) * (c.Z - rail.Z[0]) / (rail.Z[1] - rail.Z[0]);
                    if (Math.Abs(c.X - x) > 0.5) continue;
                    along++;
                    Assert.AreEqual(RailLineLooks.Height(rail.Look), c.Lift, 0.01, "at the height it is ridden");
                }
            }
            Assert.AreEqual(4 * TrickParkLayout.LongRailCoins, along);
            foreach (TrickParkCoin c in coins)
            {
                Assert.Greater(TrickParkLayout.FenceHalf(c.Z - start) - Math.Abs(c.X), 8, "all between the fences");
                // None in a solid: only over one
                if (c.Lift == 0) Assert.IsFalse(TrickParkLayout.BlocksRider(42, s, c.X, c.Z), $"x {c.X}, v {c.Z - start}");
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
