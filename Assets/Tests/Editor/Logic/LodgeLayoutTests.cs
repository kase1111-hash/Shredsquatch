using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The Alpine Lodge's plan: it stands where it may, no rider can be shut in anywhere in it, the ways in and
    /// the coffee are in reach of everybody, and nobody sees two lodges.
    /// </summary>
    [TestFixture]
    public class LodgeLayoutTests
    {
        private static readonly int[] Seeds = { 42, 7, 90210, -31 };

        // Both ways round, whatever the seeds roll
        private static List<LodgePlan> Plans()
        {
            var plans = new List<LodgePlan>();
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 3; cycle++) plans.Add(new LodgePlan(seed, cycle, cycle - 1));
            }
            Assert.IsTrue(plans.Exists(p => p.Side > 0) && plans.Exists(p => p.Side < 0), "lodges both ways round");
            return plans;
        }

        private static LodgePlan Either(int side) => Plans().Find(p => p.Side == side);

        #region The ground

        [Test]
        public void TheFloor_StartsAndEndsOnTheSectionsOwnSlope()
        {
            foreach (double v in new[] { 0.0, 50, 100, 620, 671, 720 }) Assert.AreEqual(0.0, LodgeFloor.Offset(v), 1e-9, "at " + v);
            Assert.AreEqual(0.0, CourseMap.LodgeFloorHeight(42, 3, 512 * 5 + 97, 300), 0.0, "plain snow outside");
            Assert.That(LodgeFloor.TreadGrade, Is.InRange(0.045, 0.06));
        }

        [Test]
        public void TheFloor_AlwaysFalls_AndItsBanksAreRideable()
        {
            for (int row = 0; row < 180; row++)
            {
                double v = row * LodgeFloor.Row;
                double grade = (LodgeFloor.Height(v) - LodgeFloor.Height(v + LodgeFloor.Row)) / LodgeFloor.Row;
                Assert.Greater(grade, 0.044, "at " + v);
                Assert.Less(grade, 0.45, "at " + v);
                Assert.Less(Math.Abs(LodgeFloor.Offset(v)), 3.2, "never far from the even slope, at " + v);
            }
            foreach (LodgeFloor.Bank bank in LodgeFloor.Banks)
            {
                Assert.AreEqual(0.0, bank.V0 % 4, "on a row of the snow's grid");
                Assert.AreEqual(0.0, bank.V1 % 4);
                Assert.That(bank.Drop / (bank.V1 - bank.V0) * 4, Is.InRange(1.0, 2.0));
            }
        }

        [Test]
        public void TheSnow_IsThePlansFloor_AcrossTheWholeBuilding()
        {
            var s = new TerrainFeatureSettings();
            for (int cycle = 0; cycle < 3; cycle++)
            {
                double start = CourseMap.SectionStart(CourseSection.Lodge, cycle);
                Assert.AreEqual(0.0, start % 4, "the section starts on a row");
                double top = -CourseMap.Drop(start);
                for (int row = 1; row < 180; row += 3)
                {
                    for (int x = -60; x <= 60; x += 20)
                    {
                        double z = start + row * 4;
                        double snow = -CourseMap.Drop(z) + TerrainFeatures.HeightOffset(42, s, 1024 + x, z);
                        Assert.AreEqual(LodgeFloor.Height(row * 4), snow - top, 1e-6, $"cycle {cycle} at ({x}, {row * 4})");
                    }
                }
            }
        }

        #endregion

        #region The shape of the building

        [Test]
        public void EveryWallRoofAndTread_StandsWhereTheSlopeIsEven()
        {
            foreach (LodgePlan plan in Plans())
            {
                foreach (LodgeSolid s in plan.Solids)
                {
                    Assert.Less(s.X0, s.X1);
                    Assert.Less(s.V0, s.V1);
                    if (s.Kind == LodgeSolidKind.Trunk || s.Kind == LodgeSolidKind.Post || s.Kind == LodgeSolidKind.Ledge
                        || s.Kind == LodgeSolidKind.Bed || s.Kind == LodgeSolidKind.Bench) continue;
                    Assert.GreaterOrEqual(s.V0, 100, s.Kind.ToString());
                    Assert.LessOrEqual(s.V1, 620, s.Kind.ToString());
                    Assert.LessOrEqual(Math.Max(Math.Abs(s.X0), Math.Abs(s.X1)), 100, "at most 200 m wide");
                }
                foreach (LodgeSteps steps in plan.Steps) Assert.That(steps.V0, Is.InRange(100.0, 620.0));
            }
        }

        [Test]
        public void EveryDeck_FallsTheWayTheMountainDoes_AndTheRoofsAreWideAndHigh()
        {
            foreach (LodgePlan plan in Plans())
            {
                int roofs = 0;
                foreach (LodgeSolid s in plan.Solids)
                {
                    if (!s.Ride) continue;
                    double grade = (s.Top0 - s.Top1) / (s.V1 - s.V0);
                    if (s.Kind == LodgeSolidKind.RoofLine || s.Kind == LodgeSolidKind.GapFloor)
                    {
                        Assert.GreaterOrEqual(grade, 0.05, s.Kind.ToString());
                        Assert.GreaterOrEqual(s.X1 - s.X0, 8);
                        roofs++;
                    }
                    double angle = Math.Abs(Math.Atan(grade)) * 180 / Math.PI;
                    Assert.Less(angle, 27, s.Kind + ": a controller climbs it and SignedDeck ground stands up a fallen rider");
                    if (s.Kind == LodgeSolidKind.RampUp)
                    {
                        Assert.AreEqual(LodgeFloor.Height(s.V0), s.Top0, 1e-6, "no lip at the foot");
                        Assert.AreEqual(4.7, s.Top1 - LodgeFloor.Height(s.V1), 0.01);
                    }
                }
                Assert.GreaterOrEqual(roofs, 9);
            }
        }

        [Test]
        public void TheRoofs_AreAlwaysOutOfReachOfTheFloor_AndClearOfTheRoomsUnderThem()
        {
            foreach (LodgePlan plan in Plans())
            {
                foreach (LodgeSolid s in plan.Solids)
                {
                    if (s.Kind == LodgeSolidKind.RoofLine)
                    {
                        for (double v = s.V0; v <= s.V1; v += 1) Assert.That(s.TopAt(v) - LodgeFloor.Height(v), Is.InRange(3.6, 6.4), "at " + v);
                    }
                    if (!s.Overhead) continue;
                    for (double v = s.V0; v <= s.V1; v += 1)
                    {
                        Assert.That(s.UnderAt(v) - LodgeFloor.Height(v), Is.InRange(3.5, 4.2), "head room at " + v);
                        Assert.Greater(s.TopAt(v), s.UnderAt(v));
                    }
                }
            }
        }

        [Test]
        public void NothingToRide_HasAFloorUnderIt_ButWhereAZoneSaysHowHigh()
        {
            foreach (LodgePlan plan in Plans())
            {
                foreach (LodgeSolid s in plan.Solids)
                {
                    if (!s.Overhead) continue;
                    Assert.IsFalse(s.Ride);
                    for (double v = s.V0 + 0.5; v < s.V1; v += 1)
                    {
                        double y = LodgeFloor.Height(v) + 0.9;
                        LodgeZone zone = plan.Zones.Find(z => z.Kind == IndoorKind.LowRoof && s.MidX > z.X0 && s.MidX < z.X1
                            && v >= z.V0 && v <= z.V1 && y >= z.Y0 && y <= z.Y1);
                        Assert.AreEqual(IndoorKind.LowRoof, zone.Kind, "at " + v);
                        Assert.LessOrEqual(zone.Ceiling, s.UnderAt(v) + 1e-6, "a rider on top is in the open air");
                        Assert.Greater(zone.Ceiling, s.UnderAt(v) - 1.3);
                    }
                }
            }
        }

        [Test]
        public void TheZones_CoverTheLodge_FromTheDoorsToTheWayOut()
        {
            // Chunk by chunk, wherever the chunks fall: the open air from under the floor to over the roofs
            for (int shift = 0; shift < 256; shift += 52)
            {
                for (double v = LodgePlan.DoorsV - 4; v < LodgePlan.CourtEnd; v += 4)
                {
                    double from = Math.Floor((v - shift) / 256) * 256 + shift;
                    Assert.IsTrue(LodgePlan.OpenAir(from, from + 256, out LodgeZone zone));
                    Assert.That(v, Is.InRange(zone.V0, zone.V1));
                    Assert.Less(zone.Y0, LodgeFloor.Height(v) - 4.9);
                    Assert.Greater(zone.Y1, LodgeFloor.Height(v) + 24.9);
                    Assert.GreaterOrEqual(zone.X1, LodgePlan.WingOuter);
                }
            }
            Assert.IsFalse(LodgePlan.OpenAir(-256, 0, out _));
            Assert.IsFalse(LodgePlan.OpenAir(640, 896, out _));

            foreach (LodgePlan plan in Plans())
            {
                Assert.AreEqual(1, plan.Zones.FindAll(z => z.Kind == IndoorKind.HighRoof && z.V0 < 120 && z.V1 > 120).Count, "the lobby has a roof over it");
                foreach (LodgeZone z in plan.Zones)
                {
                    if (z.Kind != IndoorKind.LowRoof) continue;
                    Assert.LessOrEqual(z.X1 - z.X0, 2 * LodgePlan.ShopDoorHalf + 1e-9, "no wider than the doorway");
                }
            }
        }

        #endregion

        #region Nobody is shut in

        [Test]
        public void EveryWallThatFacesUpTheHill_IsNarrow_OrHasAWayUpOrRoundInFrontOfIt()
        {
            foreach (LodgePlan plan in Plans())
            {
                foreach (LodgeSolid s in plan.Solids)
                {
                    if (s.Overhead || s.X1 - s.X0 <= 6 || s.Top0 - LodgeFloor.Height(s.V0) < 0.35) continue;

                    // Metres of its face, in a row, that a rider on the floor could run into
                    double open = 0, widest = 0;
                    for (double x = s.X0 + 0.25; x < s.X1; x += 0.5)
                    {
                        bool shut = plan.FloorBlocked(x, s.V0 - 0.4, 0.05);
                        open = shut ? 0 : open + 0.5;
                        widest = Math.Max(widest, open);
                    }

                    // The first of the coffee court's rooms, the wing's first room and the bed stand behind a splayed wall
                    bool behind = plan.Fences.Exists(f => Math.Min(Math.Abs(f.Bx - s.X0), Math.Abs(f.Bx - s.X1)) < 0.6 && Math.Abs(f.Bv - s.V0) < 1);
                    Assert.IsTrue(widest <= 6 || behind, $"{s.Kind} at v {s.V0}, x {s.X0} to {s.X1}: {widest} m square to the hill");
                }
                foreach (LodgeFence f in plan.Fences) Assert.LessOrEqual(f.Angle, 40, "a wall across the way leans at least 50 degrees");
            }
        }

        // Floods the building on a 1 m grid, from the bottom up: a cell is let out when a move within 80 degrees
        // of downhill leads from it to one that is. Two storeys: the floor, and the decks over it
        [Test]
        public void FromEveryPlaceARiderCanBe_AWayDownhillLeadsOut([Values(1, -1)] int side)
        {
            LodgePlan plan = Either(side);
            const int half = 58, last = 700, reach = 5;
            int width = 2 * half + 1;
            var outNext = new bool[2, width];
            var next = new double[2, width];

            void Read(int v, double[,] heights)
            {
                for (int i = 0; i < width; i++)
                {
                    double x = i - half;
                    heights[0, i] = plan.FloorBlocked(x, v + 0.5, 0.5) ? double.NaN : LodgeFloor.Height(v + 0.5);
                    heights[1, i] = plan.DeckAt(x, v + 0.5);
                }
            }

            Read(last, next);
            for (int i = 0; i < width; i++) outNext[0, i] = !double.IsNaN(next[0, i]);

            int free = 0;
            for (int v = last - 1; v >= 0; v--)
            {
                var here = new double[2, width];
                var outHere = new bool[2, width];
                Read(v, here);
                for (int level = 0; level < 2; level++)
                {
                    for (int i = 0; i < width; i++)
                    {
                        double y = here[level, i];
                        if (double.IsNaN(y)) continue;
                        free++;
                        bool found = false;
                        for (int to = 0; to < 2 && !found; to++)
                        {
                            for (int d = -1; d <= 1 && !found; d += 2)
                            {
                                // Down a metre, then along that row
                                for (int step = 0; step <= reach && !found; step++)
                                {
                                    int k = i + d * step;
                                    if (k < 0 || k >= width || double.IsNaN(next[to, k]) || next[to, k] > y + 0.7) break;
                                    found = outNext[to, k];
                                }
                                // Along this row, then down
                                for (int step = 0; step <= reach && !found; step++)
                                {
                                    int k = i + d * step;
                                    if (k < 0 || k >= width || double.IsNaN(here[to, k]) || here[to, k] > y + 0.7) break;
                                    for (int on = 0; on < 2 && !found; on++)
                                    {
                                        found = !double.IsNaN(next[on, k]) && next[on, k] <= here[to, k] + 0.7 && outNext[on, k];
                                    }
                                }
                            }
                        }
                        outHere[level, i] = found;
                        Assert.IsTrue(found, $"shut in at x {i - half}, v {v} on level {level} ({(side > 0 ? "as drawn" : "mirrored")})");
                    }
                }
                next = here;
                outNext = outHere;
            }
            Assert.Greater(free, 40000);
        }

        #endregion

        #region The ways in

        // A rider pointed straight down from the top of the park, turned only by the walls
        private static double Run(LodgePlan plan, double x, double v0, double v1, List<LodgeFence> above)
        {
            const double step = 0.25;
            for (double v = v0; v < v1; v += step)
            {
                List<LodgeFence> fences = v < 0 ? above : plan.Fences;
                foreach (LodgeFence f in fences)
                {
                    double reach = f.Thickness * 0.5 + 0.5;
                    if (LodgePlan.FenceDistance(f, x, v) >= reach) continue;
                    double side = Math.Sign((x - f.Ax) * (f.Bv - f.Av) - (v - f.Av) * (f.Bx - f.Ax));
                    if (side == 0) side = 1;
                    for (int i = 0; i < 200 && LodgePlan.FenceDistance(f, x, v) < reach; i++) x += side * 0.05;
                }
            }
            return x;
        }

        [Test]
        public void EveryLineDownThePark_ComesInAtADoor()
        {
            foreach (LodgePlan plan in Plans())
            {
                // The park's own walls: from the lane's edges at its top to the forecourt's
                var above = new List<LodgeFence>();
                for (int side = -1; side <= 1; side += 2)
                {
                    above.Add(new LodgeFence { Ax = side * 256, Av = -800, Bx = side * 40, Bv = 0, Thickness = 0.6 });
                }
                var doors = new int[3];
                for (double x = -254; x <= 254; x += 1)
                {
                    double at = Run(plan, x, -800, LodgePlan.DoorsV + 3, above);
                    int door = Math.Abs(at) < LodgePlan.DoorHalf ? 1
                        : at > -40 && at < -LodgePlan.BlockOuter ? 0 : at < 40 && at > LodgePlan.BlockOuter ? 2 : -1;
                    Assert.AreNotEqual(-1, door, $"from x {x}: at the doors at {at}");
                    Assert.IsFalse(plan.FloorBlocked(at, LodgePlan.DoorsV + 3, 0.4), "in the doorway at " + at);
                    doors[door]++;
                }
                foreach (int n in doors) Assert.Greater(n, 30, "each of the three has its share");
            }
        }

        [Test]
        public void TheFront_HasThreeWideWaysIn()
        {
            foreach (LodgePlan plan in Plans())
            {
                var openings = new List<double>();
                double open = 0;
                for (double x = -40; x <= 40; x += 0.25)
                {
                    if (plan.FloorBlocked(x, LodgePlan.DoorsV + 1, 0.05))
                    {
                        if (open > 1) openings.Add(open);
                        open = 0;
                    }
                    else open += 0.25;
                }
                if (open > 1) openings.Add(open);
                Assert.AreEqual(3, openings.FindAll(w => w >= 10).Count, "the lobby and a lane either side");
            }
        }

        #endregion

        #region Riding along the walls

        private struct Wall
        {
            public double X, V, HalfAcross, HalfAlong, Yaw;
            public string Name;
        }

        private static bool Furniture(in LodgeBox b)
        {
            return !b.Fence && (b.Kind == LodgeSolidKind.Ledge || b.Kind == LodgeSolidKind.Bench || b.Kind == LodgeSolidKind.Planter
                || b.Kind == LodgeSolidKind.Post || b.Kind == LodgeSolidKind.FirePit || b.Kind == LodgeSolidKind.Trunk || b.Kind == LodgeSolidKind.Porch
                || b.Kind == LodgeSolidKind.Canopy || b.Kind == LodgeSolidKind.FrontDesk || b.Kind == LodgeSolidKind.GameTable);
        }

        // The walls as they are built, seen from above: the lodge's boxes and the last panels of the park's fences
        private static List<Wall> Walls(LodgePlan plan, bool furniture)
        {
            var boxes = new List<LodgeBox>();
            LodgeBoxes.InRange(plan, -200, 1000, boxes);
            var walls = new List<Wall>();
            foreach (LodgeBox b in boxes)
            {
                if (b.Role != LodgeBoxRole.Wall || b.Kind == LodgeSolidKind.Canopy && !b.Fence || (!furniture && Furniture(b))) continue;
                // What is under a ramp, a pad or a roof is ridden over
                if (!b.Fence && (b.Kind == LodgeSolidKind.RampUp || b.Kind == LodgeSolidKind.RampDown || b.Kind == LodgeSolidKind.RoofLine
                    || b.Kind == LodgeSolidKind.GapFloor || b.Kind == LodgeSolidKind.GapBank || b.Kind == LodgeSolidKind.Pad
                    || b.Kind == LodgeSolidKind.PadWedge || b.Kind == LodgeSolidKind.Kicker)) continue;

                // Cut at the height of a rider's middle: the ends of a pitched box lean, so there it is not where its top is
                double pitch = b.Pitch * Math.PI / 180, yaw = b.Yaw * Math.PI / 180, half = b.Height * 0.5;
                double topV = b.V + Math.Sin(pitch) * half * Math.Cos(yaw);
                double under = pitch == 0 ? 0 : half - (b.Y + Math.Cos(pitch) * half - LodgeFloor.Height(topV) - 0.9) * Math.Cos(pitch);
                double shift = Math.Sin(pitch) * under;
                walls.Add(new Wall
                {
                    X = b.X + Math.Sin(yaw) * shift, V = b.V + Math.Cos(yaw) * shift, HalfAcross = b.Width * 0.5,
                    HalfAlong = b.Length * 0.5 * Math.Cos(pitch), Yaw = yaw, Name = b.Fence ? "fence" : b.Kind.ToString()
                });
            }

            // As TrickParkBuilder.AddFence: a box to a panel, its face on FenceHalf
            double lean = Math.Atan(TrickParkLayout.FenceSlope), run = TrickParkLayout.FencePanel / Math.Cos(lean) + 0.05;
            for (double v = -TrickParkLayout.FencePanel * 0.5; v > -100; v -= TrickParkLayout.FencePanel)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    double x = TrickParkLayout.FenceHalf(v + CourseMap.TrickParkLength), out_ = TrickParkLayout.FenceThickness * 0.5;
                    walls.Add(new Wall
                    {
                        X = side * (x + out_ * Math.Cos(lean)), V = v + out_ * Math.Sin(lean), HalfAcross = out_, HalfAlong = run * 0.5,
                        Yaw = -side * lean, Name = "park fence"
                    });
                }
            }
            return walls;
        }

        // A board let go at (x, v), its nose turned heading degrees: it runs straight until it is up against a wall, which
        // turns it as SnowboardPhysics does (WallRules.Turn). Returns the hardest it was thrown at one (km/h) and what that was
        private static double Slide(List<Wall> walls, double x, double v, double heading, double kmh, double radius, double until, out string hit, out double lastX)
        {
            const double step = 0.05, look = 3;
            double dt = step / (kmh / 3.6), worst = 0;
            hit = "";
            var near = new List<Wall>();
            double looked = double.NegativeInfinity;
            while (v < until)
            {
                if (v - looked > look)
                {
                    looked = v;
                    near.Clear();
                    foreach (Wall w in walls) if (Math.Abs(v - w.V) < w.HalfAlong + w.HalfAcross + 1 + 2 * look) near.Add(w);
                }
                double yaw = heading * Math.PI / 180, vx = Math.Sin(yaw), vv = Math.Cos(yaw);
                x += vx * step;
                v += vv * step;
                // The deepest first: where two pieces lie flush, a board meets their face, not the corner between them
                for (int pass = 0; pass < 4 && Deepest(near, x, v, radius, out double nx, out double nv, out double deep, out string name); pass++)
                {
                    double into = WallRules.Into((float)(vx * kmh), (float)(vv * kmh), (float)nx, (float)nv);
                    if (into > worst)
                    {
                        worst = into;
                        hit = $"{name} at x {x:F1}, v {v:F1}";
                    }
                    x += nx * deep;
                    v += nv * deep;
                    heading += WallRules.Turn((float)heading, (float)nx, (float)nv, (float)-nx, 0f, (float)dt);
                }
            }
            lastX = x;
            return worst;
        }

        private static bool Deepest(List<Wall> walls, double x, double v, double radius, out double nx, out double nv, out double deep, out string name)
        {
            nx = nv = 0;
            deep = 1e-9;
            name = "";
            foreach (Wall w in walls)
            {
                double dx = x - w.X, dv = v - w.V;
                if (Math.Abs(dv) > w.HalfAlong + w.HalfAcross + 1 || Math.Abs(dx) > w.HalfAlong + w.HalfAcross + 1) continue;
                double cos = Math.Cos(w.Yaw), sin = Math.Sin(w.Yaw);
                double across = dx * cos - dv * sin, along = dx * sin + dv * cos;
                double ax = across - Math.Max(-w.HalfAcross, Math.Min(w.HalfAcross, across)), al = along - Math.Max(-w.HalfAlong, Math.Min(w.HalfAlong, along));
                double away = Math.Sqrt(ax * ax + al * al);
                if (away < 1e-9 || radius - away <= deep) continue;
                deep = radius - away;
                nx = (ax * cos + al * sin) / away;
                nv = (-ax * sin + al * cos) / away;
                name = w.Name;
            }
            return name.Length > 0;
        }

        private static readonly double[] Speeds = { 40, 50, 60, 80, 100, 120 };
        // The rider's controller, without and with its skin
        private static readonly double[] Bodies = { 0.5, 0.58 };

        [Test]
        public void ABoardThatSlidesDownTheParksFence_GoesOnPastItsFoot()
        {
            double lean = Math.Atan(TrickParkLayout.FenceSlope) * 180 / Math.PI, hardest = 0;
            foreach (int turned in new[] { 1, -1 })
            {
                List<Wall> walls = Walls(Either(turned), false);
                foreach (double kmh in Speeds)
                {
                    foreach (double body in Bodies)
                    {
                        for (int side = -1; side <= 1; side += 2)
                        {
                            for (double off = 0; off <= 0.8; off += 0.05)
                            {
                                double from = TrickParkLayout.FenceHalf(CourseMap.TrickParkLength - 50), half = from - (body + off) / Math.Cos(lean * Math.PI / 180);
                                // Along the fence, touching it or a little off it: past the corner and in to the forecourt
                                double into = Slide(walls, side * half, -50, -side * lean, kmh, body, 20, out string hit, out _);
                                Assert.Less(into, WallRules.CrashKmh, $"{hit}, along the fence {off:F2} m off it at {kmh} km/h");
                                hardest = Math.Max(hardest, into);
                            }

                            // Straight down on to it as it leans in, turned along it and let go at its foot
                            for (double x = 37; x < 52; x += 0.5)
                            {
                                double into = Slide(walls, side * x, -50, 0, kmh, body, 20, out string hit, out _);
                                Assert.Less(into, WallRules.CrashKmh, $"{hit}, on to the fence from x {side * x:F1} at {kmh} km/h");
                                hardest = Math.Max(hardest, into);
                            }

                            // Straight down again at its foot, close to the wall: on past the beds and the rooms
                            for (double x = 36; x <= 40 - body; x += 0.1)
                            {
                                double into = Slide(walls, side * x, -2, 0, kmh, body, 130, out string hit, out _);
                                Assert.Less(into, WallRules.CrashKmh, $"{hit}, straight down from x {side * x:F1} at {kmh} km/h");
                                hardest = Math.Max(hardest, into);
                            }
                        }
                    }
                }
            }
            TestContext.WriteLine($"the hardest knock: {hardest:F1} km/h");
        }

        [Test]
        public void NoFenceEnd_StandsProudOfTheWallBeforeIt()
        {
            // The park's last panel faces the rider on FenceHalf: the lodge's fence and rooms are never nearer the middle
            foreach (int turned in new[] { 1, -1 })
            {
                foreach (Wall w in Walls(Either(turned), false))
                {
                    if (w.V > 120 || Math.Abs(w.X) < 38 || w.Name == "park fence" || w.V < 0) continue;
                    double inner = Math.Abs(w.X) - w.HalfAcross * Math.Cos(w.Yaw) - w.HalfAlong * Math.Abs(Math.Sin(w.Yaw));
                    Assert.GreaterOrEqual(inner, TrickParkLayout.FenceHalf(CourseMap.TrickParkLength) - 1e-6, $"{w.Name} at v {w.V:F0}");
                }
            }
        }

        [Test]
        public void EveryLaneHallAndRoof_LeadsStraightDownIntoTheCoffeeCourt_FlatOut()
        {
            const double flatOut = 120;       // a full tuck in the building
            double hardest = 0;
            foreach (int turned in new[] { 1, -1 })
            {
                LodgePlan plan = Either(turned);
                List<Wall> walls = Walls(plan, false);
                foreach (double body in Bodies)
                {
                    foreach (double kmh in new[] { 60, 90, flatOut })
                    {
                        for (int side = -1; side <= 1; side += 2)
                        {
                            void Down(double x, double v)
                            {
                                double into = Slide(walls, side * x, v, 0, kmh, body, LodgePlan.CourtV + 20, out string hit, out double at);
                                Assert.Less(into, WallRules.CrashKmh, $"{hit}, straight down from x {side * x:F1}, v {v:F0} at {kmh} km/h");
                                Assert.Less(Math.Abs(at), LodgePlan.CourtHalf, "in the court");
                                hardest = Math.Max(hardest, into);
                            }

                            // Off the wings' roofs and the shops', then down the lanes and the hall
                            for (double x = LodgePlan.LaneOuter + 0.1; x < LodgePlan.WingOuter; x += 0.5) Down(x, LodgePlan.WingEnd - 6);
                            for (double x = 0; x < LodgePlan.YardWall(LodgePlan.LowerHallEnd) - 1.2; x += 0.5) Down(x, LodgePlan.LowerHallEnd - 1);
                            for (double x = LodgePlan.BlockOuter + body; x < LodgePlan.LaneOuter - 1.5; x += 0.5) Down(x, LodgePlan.LowerHall + 1);
                        }
                    }
                }
            }
            TestContext.WriteLine($"the hardest knock: {hardest:F1} km/h");
        }

        #endregion

        #region The coffee yard

        [Test]
        public void StraightOffAShopsRoof_NothingInTheYardIsInTheWay()
        {
            foreach (int turned in new[] { 1, -1 })
            {
                List<Wall> walls = Walls(Either(turned), true);
                foreach (double body in Bodies)
                {
                    foreach (double kmh in new[] { 42, 54, 70, 90, 120 })
                    {
                        for (int side = -1; side <= 1; side += 2)
                        {
                            for (double x = LodgePlan.HallHalf + 0.1; x < LodgePlan.BlockOuter; x += 0.2)
                            {
                                double into = Slide(walls, side * x, LodgePlan.RoofsEnd + 1, 0, kmh, body, LodgePlan.CourtV + 20, out string hit, out _);
                                Assert.Less(into, WallRules.CrashKmh, $"{hit}, off the roof at x {side * x:F1} at {kmh} km/h");
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void TheCoffeeYard_IsACourtyard_WithTheStreetLineStraightThroughIt()
        {
            foreach (LodgePlan plan in Plans())
            {
                int In(LodgeSolidKind kind) => plan.Solids.FindAll(s => s.Kind == kind && s.V0 >= LodgePlan.RoofsEnd && s.V1 <= 500).Count;
                Assert.AreEqual(1, In(LodgeSolidKind.FirePit));
                Assert.GreaterOrEqual(In(LodgeSolidKind.Bench), 3);
                Assert.GreaterOrEqual(In(LodgeSolidKind.Ledge), 2);
                Assert.GreaterOrEqual(In(LodgeSolidKind.Planter), 1);
                Assert.AreEqual(2, In(LodgeSolidKind.Post), "its lamps");
                Assert.IsTrue(plan.Trees.Exists(t => t.V > 470 && t.V < 500 && Math.Abs(t.X) < 20), "its tree");
                Assert.AreEqual(2, plan.Solids.FindAll(s => s.Kind == LodgeSolidKind.FirePit).Count, "and the first courtyard has its own fire");

                // Down the middle, off the kicker or beside it, twelve metres wide to the steps and on to the court
                for (double v = 436; v < LodgePlan.CourtV; v += 0.5)
                {
                    for (double x = -5.5; x <= 5.5; x += 0.5)
                    {
                        if (Math.Abs(x) <= 2.5 + 0.5 && v < 462.5) continue;      // the hall's own kicker
                        Assert.IsFalse(plan.FloorBlocked(x, v, 0.4), $"in the street line at x {x}, v {v}");
                    }
                }

                // Nothing to run into in the first moment off a roof, and a way round on both sides of everything
                foreach (LodgeSolid s in plan.Solids)
                {
                    if (s.Overhead || s.Ride || s.V1 < LodgePlan.RoofsEnd || s.V0 > 500 || s.Kind == LodgeSolidKind.Trunk) continue;
                    if (s.Kind != LodgeSolidKind.Ledge) Assert.GreaterOrEqual(s.V0, LodgePlan.RoofsEnd + 20, $"the {s.Kind} at x {s.MidX:F1}");
                    Assert.Greater(LodgePlan.YardWall(s.V1) - Math.Max(Math.Abs(s.X0), Math.Abs(s.X1)), 5, $"beside the {s.Kind} at x {s.MidX:F1}");
                }

                // From the steps down to the mat there is nothing at all
                for (double v = 500; v < LodgePlan.MatV0; v += 1)
                {
                    double half = Math.Max(LodgePlan.CourtHalf, LodgePlan.YardWall(v)) - 1.5;
                    for (double x = -half; x <= half; x += 0.5) Assert.IsFalse(plan.FloorBlocked(x, v, 0.4), $"in the way at x {x:F1}, v {v}");
                }
            }
        }

        [Test]
        public void ABoardOffTheEndOfALedge_MeetsNothing()
        {
            foreach (LodgePlan plan in Plans())
            {
                foreach (LodgeLine l in plan.Lines)
                {
                    if (l.High || l.V1 < LodgePlan.RoofsEnd || l.V1 > LodgePlan.CourtV) continue;
                    for (double v = l.V1 + 0.6; v < l.V1 + 12; v += 0.5) Assert.IsFalse(plan.FloorBlocked(l.X1, v, 0.5), $"off the {l.Name} at x {l.X1:F1}, v {v:F1}");
                }
            }
        }

        #endregion

        #region The coffee

        // One rider at 110 km/h: the nose turns at a brisk carve's rate toward the way to targetX, never past 30 degrees
        private static bool Rides(LodgePlan plan, double x, Func<double, double, double> aim, Func<double, double, bool> there, string from)
        {
            const double speed = 110 / 3.6, dt = 0.01, rate = 60 * Math.PI / 180, most = 30 * Math.PI / 180;
            double v = LodgePlan.CourtV, heading = 0;
            bool reached = false;
            while (v < LodgePlan.CourtEnd)
            {
                double want = Math.Max(-most, Math.Min(most, aim(x, v)));
                heading += Math.Max(-rate * dt, Math.Min(rate * dt, want - heading));
                x += Math.Sin(heading) * speed * dt;
                v += Math.Cos(heading) * speed * dt;
                Assert.IsFalse(plan.FloorBlocked(x, v, 0.4), $"from {from}: into a wall at x {x:F1}, v {v:F1}");
                reached |= there(x, v);
            }
            return reached;
        }

        [Test]
        public void TheMat_AndTheWayPastIt_AreInReachFromEverywhere_At110()
        {
            foreach (LodgePlan plan in Plans())
            {
                plan.Mat(out double m0, out double m1);
                double mat = (m0 + m1) * 0.5, past = -plan.Side * 3.0;
                for (double x = -9; x <= 9; x += 0.5)
                {
                    if (plan.FloorBlocked(x, LodgePlan.CourtV, 0.4)) continue;
                    bool onMat = Rides(plan, x, (at, v) => (mat - at) * 0.16, (at, v) => at > m0 && at < m1 && v > LodgePlan.MatV0 && v < LodgePlan.MatV1 - 6, "x " + x);
                    Assert.IsTrue(onMat, "the mat from x " + x);

                    bool touched = false;
                    Rides(plan, x, (at, v) => (past - at) * 0.16, (at, v) =>
                    {
                        touched |= at > m0 - 0.3 && at < m1 + 0.3 && v > LodgePlan.MatV0 && v < LodgePlan.MatV1;
                        return false;
                    }, "x " + x);
                    Assert.IsFalse(touched, "past the mat from x " + x);
                }
            }
        }

        [Test]
        public void TheCoffeeCourt_IsOneStretchTwentyWide_WithNothingBetweenTheLaneAndTheMat()
        {
            foreach (LodgePlan plan in Plans())
            {
                Assert.AreEqual(24, LodgePlan.MatV1 - LodgePlan.MatV0, 1e-9);
                Assert.AreEqual(6, LodgePlan.MatOuter - LodgePlan.MatInner, 1e-9);
                for (double v = LodgePlan.CourtV + 1; v < 600; v += 1)
                {
                    for (double x = -9.4; x <= 9.4; x += 0.4) Assert.IsFalse(plan.FloorBlocked(x, v, 0.1), $"clear at ({x}, {v})");
                    Assert.IsTrue(plan.FloorBlocked(10.2, v, 0.1) && plan.FloorBlocked(-10.2, v, 0.1), "walled at " + v);
                }
                plan.Mat(out double m0, out double m1);
                double lane = Math.Max(m0 + LodgePlan.CourtHalf, LodgePlan.CourtHalf - m1);
                Assert.GreaterOrEqual(lane, 9, "the lane past the mat");
            }
        }

        [Test]
        public void EveryRoof_IsDownFortyMetresAboveTheCoffeeCourt()
        {
            foreach (LodgePlan plan in Plans())
            {
                foreach (LodgeSolid s in plan.Solids)
                {
                    if (s.Ride) Assert.LessOrEqual(s.V1, LodgePlan.CourtV - 40, s.Kind.ToString());
                }
                foreach (LodgeLine l in plan.Lines)
                {
                    if (l.High) Assert.LessOrEqual(l.V1, LodgePlan.CourtV - 40);
                }
            }
        }

        [Test]
        public void ALodgesCoffee_IsJustPastAHundredKilometres()
        {
            // Counted from the scene's start at z 0
            double from = CourseMap.SectionStart(CourseSection.Lodge, 5);
            Assert.That(from + LodgePlan.MatV0, Is.InRange(100000.0, 101500.0));
            Assert.That(from + LodgePlan.MatV1, Is.InRange(100000.0, 101500.0));
        }

        #endregion

        #region Lines, coins and what else keeps off

        [Test]
        public void EveryLineToGrind_StandsClearOnItsLedgeOrRail()
        {
            foreach (LodgePlan plan in Plans())
            {
                int roofs = 0;
                foreach (LodgeLine l in plan.Lines)
                {
                    Assert.AreEqual(l.V.Length, l.Y.Length);
                    for (int i = 1; i < l.V.Length; i++) Assert.Greater(l.V[i], l.V[i - 1]);
                    for (double v = l.V0; v <= l.V1; v += 0.5)
                    {
                        double y = double.NaN;
                        for (int i = 1; i < l.V.Length; i++)
                        {
                            if (v <= l.V[i] + 1e-9) { y = l.Y[i - 1] + (l.Y[i] - l.Y[i - 1]) * (v - l.V[i - 1]) / (l.V[i] - l.V[i - 1]); break; }
                        }
                        double under = l.High ? plan.DeckAt(l.X0, v) : LodgeFloor.Height(v);
                        Assert.That(y - under, Is.InRange(0.3, 1.3), $"{l.Name} at v {v}");
                    }
                    if (l.High) roofs++;
                }
                Assert.GreaterOrEqual(roofs, 5, "ridges to grind");
                Assert.GreaterOrEqual(plan.Lines.Count, 40, "a street run");
            }
        }

        [Test]
        public void TheHandrail_RunsTheHall_AndEachChunkHasItOnce()
        {
            var s = new TerrainFeatureSettings();
            double start = CourseMap.SectionStart(CourseSection.Lodge, 1);
            var whole = new List<RailLineSpec>();
            LodgeLayout.RailLines(42, s, -700, start - 500, 700, start + 900, whole);
            Assert.AreEqual(3, whole.Count, "one to a lane");
            foreach (RailLineSpec line in whole) Assert.That(line.PlanLength, Is.InRange(95.0, 120.0));

            var parts = new List<RailLineSpec>();
            double first = Math.Floor((start - 500) / 256) * 256 - 128;
            for (int j = 0; j < 7; j++)
            {
                for (int i = -3; i <= 3; i++) LodgeLayout.RailLines(42, s, i * 256 - 128, first + j * 256, i * 256 + 128, first + j * 256 + 256, parts);
            }
            Assert.AreEqual(3, parts.Count);

            // Nothing solid in its way or beside it
            foreach (LodgePlan plan in Plans())
            {
                for (double v = LodgePlan.RailV0 - 8; v <= LodgePlan.RailV1 + 8; v += 1) Assert.IsFalse(plan.FloorBlocked(0, v, 2.5), "at " + v);
            }
        }

        [Test]
        public void EveryCoin_HangsWhereARiderCanBe()
        {
            foreach (LodgePlan plan in Plans())
            {
                Assert.That(plan.Coins.Count, Is.InRange(40, 120));
                foreach (LodgeCoin c in plan.Coins)
                {
                    if (c.OnRoof) Assert.IsFalse(double.IsNaN(plan.DeckAt(c.X, c.V)), $"a roof under ({c.X}, {c.V})");
                    else Assert.IsFalse(plan.FloorBlocked(c.X, c.V, 0.3) && c.Lift < 1, $"a coin in something at ({c.X}, {c.V})");
                }
            }
        }

        [Test]
        public void TheLayout_AnswersOnlyWhereALodgeStands_AndForNothingWhenSectionsAreOff()
        {
            var s = new TerrainFeatureSettings();
            var off = new TerrainFeatureSettings { Sections = false };
            double start = CourseMap.SectionStart(CourseSection.Lodge, 0);

            Assert.IsTrue(LodgeLayout.IsReserved(42, s, 30, start + 200));
            Assert.IsTrue(LodgeLayout.Blocks(42, s, -512 + 50, start + 200), "each lane has one");
            Assert.IsTrue(LodgeLayout.Blocks(42, s, 256, start - 200), "the trees between two lanes");
            Assert.IsFalse(LodgeLayout.Blocks(42, s, 0, start - 200), "the park is another's");
            Assert.IsFalse(LodgeLayout.IsReserved(42, s, 0, start - 200));
            Assert.IsFalse(LodgeLayout.IsReserved(42, s, 256, start + CourseMap.LodgeLength));
            foreach (double z in new[] { 100.0, 5000, 9500, start + 900 })
            {
                Assert.IsFalse(LodgeLayout.IsReserved(42, s, 0, z) || LodgeLayout.BlocksPark(42, s, 0, z) || LodgeLayout.Blocks(42, s, 0, z), "at " + z);
            }

            var plans = new List<LodgePlan>();
            var trees = new List<LodgeLayout.CrestTree>();
            var lines = new List<RailLineSpec>();
            foreach (TerrainFeatureSettings none in new[] { off, null, new TerrainFeatureSettings { Enabled = false } })
            {
                Assert.IsFalse(LodgeLayout.IsReserved(42, none, 0, start + 200) || LodgeLayout.BlocksPark(42, none, 0, start + 200)
                    || LodgeLayout.Blocks(42, none, 0, start + 200));
                LodgeLayout.PlansInRect(42, none, -400, start, 400, start + 700, plans);
                LodgeLayout.CrestTrees(42, none, -400, start, 400, start + 700, trees);
                LodgeLayout.RailLines(42, none, -400, start, 400, start + 700, lines);
            }
            Assert.AreEqual(0, plans.Count + trees.Count + lines.Count);

            LodgeLayout.PlansInRect(42, s, -128, start, 128, start + 100, plans);
            Assert.AreEqual(1, plans.Count);
            Assert.AreEqual(0.0, plans[0].CentreX);
            plans.Clear();
            LodgeLayout.PlansInRect(42, s, 128, start, 384, start + 100, plans);
            Assert.AreEqual(0, plans.Count, "nothing between two lanes");
        }

        #endregion

        #region One lodge at a time

        [Test]
        public void TheCrestsTrees_BelongToOneChunkEach()
        {
            var s = new TerrainFeatureSettings();
            double start = CourseMap.SectionStart(CourseSection.Lodge, 2);
            var whole = new List<LodgeLayout.CrestTree>();
            LodgeLayout.CrestTrees(9, s, 128, start - 512, 384, start + 768, whole);
            var parts = new List<LodgeLayout.CrestTree>();
            for (int j = 0; j < 5; j++) LodgeLayout.CrestTrees(9, s, 128, start - 512 + j * 256, 384, start - 256 + j * 256, parts);
            Assert.AreEqual(whole.Count, parts.Count);
            Assert.That(whole.Count, Is.InRange(1300, 1700));
            foreach (LodgeLayout.CrestTree t in whole) Assert.LessOrEqual(Math.Abs(t.X - 256), 16);
        }

        [Test]
        public void FromInsideALane_TheNextLodge_IsNeverSeen()
        {
            var s = new TerrainFeatureSettings();
            const int seed = 42;
            double start = CourseMap.SectionStart(CourseSection.Lodge, 0);
            double Ground(double x, double z) => -CourseMap.Drop(z) + TerrainFeatures.HeightOffset(seed, s, x, z);

            var trees = new List<LodgeLayout.CrestTree>();
            LodgeLayout.CrestTrees(seed, s, 200, start - 500, 312, start + 800, trees);

            int looked = 0, seen = 0;
            var next = new LodgePlan(seed, 0, 1);
            double nextTop = Ground(512, start);
            for (double ez = start - 380; ez <= start + 700; ez += 27)
            {
                foreach (double ex in new[] { -38.0, 0, 38, 52 })
                {
                    // On the snow, and on a roof
                    foreach (double up in new[] { 2.7, 9.5 })
                    {
                        if (up > 3 && (ez < start + 236 || ez > start + 480)) continue;
                        double ey = Ground(ex, ez) + up;
                        for (double tv = 100; tv <= 620; tv += 26)
                        {
                            // The great roof's ridge, and the walls and roofs behind it, on the side nearest
                            double high = tv <= 152 ? LodgePlan.LobbyRidge : 8;
                            for (int k = 0; k < 3; k++)
                            {
                                double tx = tv <= 152 && k == 2 ? 512 : 512 - LodgePlan.WingOuter;
                                double ty = nextTop + LodgeFloor.Height(tv) + (k == 2 ? high : (tv <= 152 ? LodgePlan.LobbyEaves : high) * (k + 0.5) / 1.5);
                                double fx = tx - ex, fz = start + tv - ez;
                                if (fx * fx + fz * fz > 700 * 700) continue;     // twice as far as a lodge is ever drawn
                                looked++;
                                if (Open(ex, ey, ez, tx, ty, start + tv, Ground, trees)) seen++;
                            }
                        }
                    }
                }
            }
            Assert.Greater(looked, 5000);
            Assert.AreEqual(0, seen, $"of {looked} looks across at the next lodge");
        }

        // True when nothing stands in the way: the crest of the snow, or a tree's boughs
        private static bool Open(double ax, double ay, double az, double bx, double by, double bz, Func<double, double, double> ground,
            List<LodgeLayout.CrestTree> trees)
        {
            double dx = bx - ax, dy = by - ay, dz = bz - az, flat = Math.Sqrt(dx * dx + dz * dz);
            for (double t = 0.05; t < 1; t += 0.05)
            {
                if (ay + dy * t < ground(ax + dx * t, az + dz * t)) return false;
            }
            foreach (LodgeLayout.CrestTree tree in trees)
            {
                double t = (tree.X - ax) / dx;
                double z = az + dz * t;
                if (Math.Abs(z - tree.Z) > 12) continue;
                double away = Math.Abs(z - tree.Z) * Math.Abs(dx) / flat;
                double crown = LodgeLayout.Crown(tree.Height, ay + dy * t - ground(tree.X, tree.Z));
                if (away < crown * 0.85) return false;       // the boughs are cut to six sides
            }
            return true;
        }

        #endregion
    }
}
