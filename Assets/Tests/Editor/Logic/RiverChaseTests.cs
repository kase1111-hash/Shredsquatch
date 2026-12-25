using System;
using NUnit.Framework;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The chase down the ice river, played out frame by frame as SasquatchAI plays it, against riders on the ice and under it who
    /// change over: it ends up on their level, and never goes through the ice but at a hole.
    /// </summary>
    [TestFixture]
    public class RiverChaseTests
    {
        private static readonly TerrainFeatureSettings On = new TerrainFeatureSettings();
        private static readonly int[] Seeds = { 1, 42, 777, 2026 };
        private const float Dt = 1f / 60f;
        private const float Catch = 3f;

        private static double Snow(int seed, float x, double z)
        {
            IceRiverLayout.TryGetPlace(z, out int cycle, out double v);
            return -CourseMap.Drop(z) + IceRiverLayout.BedOffset(seed, cycle, x, v);
        }

        // What SasquatchAI does with the rules, without the engine
        private sealed class Beast
        {
            public int Seed;
            public float X;
            public double Y, Z;
            public RiverLevel Own, Want;
            public float Brushes;       // m of clear ice that it may brush: none
            public readonly SasquatchLeap Leap = new SasquatchLeap();

            private float Floor(float x, double z, double from) => (float)(Snow(Seed, x, z) - from + RiverChase.Rise(Seed, On, Own, Want, x, z));

            public void Put(RiverLevel way, float riderX, double z)
            {
                Own = Want = way;
                X = (float)RiverChase.SpawnX(Seed, On, way, riderX, z);
                Z = z;
                Y = Floor(X, z, 0);
            }

            public void Step(float riderX, double riderZ, RiverLevel rider, float pace, float riderSpeed)
            {
                Own = RiverFloors.WayAt(Seed, On, X, (float)(Y - Snow(Seed, X, Z)), Z, 0f);
                if (!Leap.InAir) Want = RiverChase.Wanted(Own, rider);
                pace = RiverChase.Pace(pace, Own, Want, (float)(riderZ - Z), riderSpeed);
                if (!RiverChase.TrySteer(Seed, On, X, Z, Own, Want, riderX, riderZ, riderSpeed < RiverChase.SlowRider, out double toX, out double toZ)) { toX = riderX; toZ = riderZ; }
                double dx = toX - X, dz = toZ - Z, length = Math.Sqrt(dx * dx + dz * dz);
                if (length < 0.01) { dx = 0; dz = 1; length = 1; }
                dx /= length;
                dz /= length;
                float nextX = X + (float)(dx * pace * Dt);
                double nextZ = Z + dz * pace * Dt;
                bool ice = RiverFloors.TryPlane(Seed, On, X, Z, out float rise);
                float over = ice ? (float)(Y - Snow(Seed, X, Z)) - rise : 0f;
                RiverChase.Hold(Seed, On, Own, Want, X, Z, over, Leap.InAir, ref nextX, ref nextZ);
                double y = Leap.Tick(Dt, 0f, Floor(X, Z, Y), Floor(nextX, nextZ, Y), Floor(X + (float)dx * SasquatchLeap.Look, Z + dz * SasquatchLeap.Look, Y), pace * Dt);
                CheckTheIce(nextX, nextZ, Y + y);
                if (!Leap.InAir && Own == RiverLevel.Under) CheckTheBed(nextX, nextZ, Y + y);
                X = nextX;
                Y += y;
                Z = nextZ;
            }

            private void CheckTheBed(float x, double z, double y) => RiverChaseTests.CheckTheBed(Seed, x, z, y - Snow(Seed, x, z), Brushes);

            // Its body may not cross the ice's top or underside where there is ice
            private void CheckTheIce(float x, double z, double y)
            {
                if (!IceRiverLayout.TryTop(Seed, On, x, z, out float rise) || rise < 4f) return;
                double top = Snow(Seed, x, z) + rise;
                bool above = y > top - 0.6, under = y < top - IceRiverLayout.SheetThick - 2.4;
                Assert.IsTrue(above || under, $"seed {Seed}: in the ice at x {x:F1} v {z - IceRiverLayout.Start(0):F1}, {y - top:F2} over it, own {Own} want {Want}");
                if (IceRiverLayout.TryTop(Seed, On, X, Z, out float was) && was > 4f)
                    Assert.AreEqual(Y > Snow(Seed, X, Z) + was - 0.6, above, $"seed {Seed}: through the ice at v {z - IceRiverLayout.Start(0):F1}");
            }
        }

        // How far its feet may be out from the river's line, and what is under them
        private static void CheckTheBed(int seed, float x, double z, double over, float brushes)
        {
            IceRiverLayout.TryAt(seed, On, x, z, out RiverPlace p);
            string at = $"seed {seed} at x {x:F1} v {p.V:F1} u {p.U:F1}";
            if (ClearIceLayout.TryAt(seed, On, x, z, -brushes, out ClearIce ice)) Assert.Fail($"{at}: in the {ice.Kind} at {ice.V:F1} {ice.U:F1}, {ice.HalfWide:F1} by {ice.HalfLong:F1}");
            for (int i = 0; i < IceRiverLayout.Logs(seed, p.Cycle, p.Lane); i++)
            {
                RiverLog log = IceRiverLayout.Log(seed, p.Cycle, p.Lane, i);
                if (p.V > log.FootV && p.V < log.TipV && Math.Abs(x - log.X) < 0.6) Assert.Greater(log.HeightAt(p.V) + IceRiverLayout.Depth - 0.9 - over, 2.2, at + ": in a log");
            }
            for (int i = 0; i < IceRiverLayout.Slides(seed, p.Cycle, p.Lane); i++)
            {
                RiverSlide log = IceRiverLayout.Slide(seed, p.Cycle, p.Lane, i);
                if (p.V > log.TopV && p.V < log.FootV && Math.Abs(x - log.X) < 0.6 && over < 1.5) Assert.Greater(log.HeightAt(p.V) + IceRiverLayout.Depth - 0.9 - over, 2.2, at + ": in a log down");
            }

            // On the frozen wall's bend and not in it
            if (p.V < 200f || p.V > 1990f) return;
            double off = x - IceRiverLayout.LineX(seed, p.Cycle, p.Lane, p.V), lastU = 0, last = 0;
            for (int k = 0; k < IceRiverLayout.WallPoints; k++)
            {
                IceRiverLayout.WallAt(seed, p.Cycle, p.Lane, off < 0 ? -1 : 1, k, p.V, out double u, out double height);
                u = Math.Abs(u);
                height += IceRiverLayout.DepthAt(p.V);
                if (Math.Abs(off) < u)
                {
                    if (k > 0) Assert.Greater(over + 0.15, last + (height - last) * (Math.Abs(off) - lastU) / (u - lastU), at + ": in the wall");
                    return;
                }
                lastU = u;
                last = height;
            }
            Assert.Fail(at + ": behind the wall");
        }

        private static float TheirX(int seed, float u, float v) => IceRiverLayout.CentreX(seed, 0, 0, v) + u;

        [Test]
        public void ItComesDownTheRidersWay_AndCatchesThemThere([Values(RiverLevel.Under, RiverLevel.Top)] RiverLevel level, [Values(-20f, 3f, 21f)] float u,
            [Values(12f, 25f, 40f)] float speed)
        {
            foreach (int seed in Seeds)
            {
                // The rider goes straight on down one level, seen from far up the slope, and is a little slower than it
                double start = IceRiverLayout.Start(0);
                var beast = new Beast { Seed = seed };
                beast.Put(RiverLevel.None, TheirX(seed, u, 0f), start - 60);
                double riderZ = start + 230;
                bool caught = false;
                for (int i = 0; i < 60 * 240 && riderZ < start + 1960; i++)
                {
                    float v = (float)(riderZ - start), x = TheirX(seed, u, v);
                    double floor = Snow(seed, x, riderZ) + RiverFloors.Rise(seed, On, level, x, riderZ);
                    if (level == RiverLevel.Top && RiverFloors.TryPlane(seed, On, x, riderZ, out float plane)) floor = Snow(seed, x, riderZ) + plane;
                    beast.Step(x, riderZ, level, speed * 1.25f, speed);
                    double dx = x - beast.X, dy = floor - beast.Y, dz = riderZ - beast.Z;
                    if (beast.Z > start + 200)
                    {
                        Assert.AreEqual(level, beast.Own, $"seed {seed}: on the rider's level at v {beast.Z - start:F0}");
                        if (level == RiverLevel.Top) Assert.IsFalse(RiverFloors.OverHole(seed, On, beast.X, beast.Z), $"seed {seed}: over a hole at v {beast.Z - start:F0}");
                    }
                    if (Math.Sqrt(dx * dx + dy * dy + dz * dz) <= Catch) { caught = true; break; }
                    riderZ += speed * Dt;
                }
                Assert.IsTrue(caught, $"seed {seed}: never caught at {speed} m/s, {riderZ - beast.Z:F0} m behind at v {beast.Z - start:F0}");
            }
        }

        [Test]
        public void ItRunsTheWholeTunnel_RoundEverythingThatStandsThere_AndKeepsUp([Values(1, 42, 777, 2026, 31337)] int seed, [Values(14f, 26f, 40f)] float speed, [Values(8f, 30f, 60f)] float gap)
        {
            foreach (int lane in new[] { -1, 0, 1 })
            {
                double start = IceRiverLayout.Start(0), riderZ = start + 262;
                float Clear(float v) => IceRiverLayout.CentreX(seed, 0, lane, v) + ClearIceLayout.Way(seed, 0, lane, v);
                var beast = new Beast { Seed = seed };
                beast.Put(RiverLevel.Under, Clear(262f - gap), riderZ - gap);
                double most = 0;
                for (; riderZ < start + 1970; riderZ += speed * Dt)
                {
                    beast.Step(Clear((float)(riderZ - start)), riderZ, RiverLevel.Under, speed, speed);
                    Assert.AreEqual(RiverLevel.Under, beast.Own);
                    most = Math.Max(most, riderZ - beast.Z);
                }
                Assert.Less(most, gap + 45, "at the rider's own pace it hardly falls back over the seventeen hundred metres");
            }
        }

        [Test]
        public void ARiderWhoStops_IsReached_WhereverTheyStand([Values(1, 42, 777)] int seed, [Values(-40f, 40f)] float from)
        {
            // Beside every formation and in front of it and behind it, out on the wall's bend, and by the logs' feet
            double start = IceRiverLayout.Start(0);
            foreach (ClearIce ice in ClearIceLayout.All(seed, 0, 0))
            {
                foreach (var (u, v) in new[] { (-ice.HalfWide - 0.55f, 0f), (ice.HalfWide + 0.55f, 0f), (0f, -ice.HalfLong - 0.55f), (0f, ice.HalfLong + 0.55f), (0.99f * ice.HalfWide, ice.HalfLong + 0.55f) })
                {
                    float x = (float)ice.X + u;
                    double z = ice.Z + v, off = x - IceRiverLayout.LineX(seed, 0, 0, z - start), up = 0;
                    if (Math.Abs(off) > 25.2 || ClearIceLayout.Blocks(seed, On, x, z, 0.5f) || z - start + from < 200) continue;
                    if (Math.Abs(off) > 21.5) up = 1.45 * (Math.Abs(off) - 21.5) / 3.8;

                    // Between the ice and the wall there may be less room than it takes up: then the ice does not keep it off them
                    var beast = new Beast { Seed = seed, Brushes = 3f };
                    beast.Put(RiverLevel.Under, x, z + from);
                    double nearest = double.MaxValue, floor = Snow(seed, x, z) + up;
                    for (int i = 0; i < 60 * 8 && nearest > Catch; i++)
                    {
                        beast.Step(x, z, RiverLevel.Under, 22f, 0f);
                        double dx = x - beast.X, dy = floor - beast.Y, dz = z - beast.Z;
                        nearest = Math.Min(nearest, Math.Sqrt(dx * dx + dy * dy + dz * dz));
                    }
                    Assert.LessOrEqual(nearest, Catch, $"seed {seed}: {ice.Kind} at {ice.V:F1} {ice.U:F1}, the rider {u:F1} {v:F1} from it");
                }
            }
        }

        [Test]
        public void ItChangesOver_AtTheNextHole_AndNowhereElse([Values(RiverLevel.Under, RiverLevel.Top)] RiverLevel first, [Values(12f, 22f, 38f)] float speed,
            [Values(30f, 120f, 300f)] float gap)
        {
            RiverLevel then = first == RiverLevel.Under ? RiverLevel.Top : RiverLevel.Under;
            foreach (int seed in Seeds)
            {
                foreach (float from in new[] { 300f, 520f, 800f, 1540f })
                {
                    double start = IceRiverLayout.Start(0);
                    if (from - gap < 200f) continue;
                    var beast = new Beast { Seed = seed };
                    double riderZ = start + from;
                    beast.Put(first, TheirX(seed, 5f, from - gap), riderZ - gap);
                    double changed = 0;
                    for (int i = 0; i < 60 * 120; i++)
                    {
                        float v = (float)(riderZ - start);
                        if (v > 1950f) break;
                        beast.Step(TheirX(seed, 5f, v), riderZ, then, speed + 6f, speed);
                        Assert.Greater(riderZ - beast.Z, 1.0, "it does not run on past a rider on the move");
                        if (beast.Own == then && !beast.Leap.InAir) { changed = beast.Z - start; break; }
                        riderZ += speed * Dt;
                    }
                    bool more = from < 900f;
                    if (more) Assert.Greater(changed, 0.0, $"seed {seed}: still {beast.Own} at v {beast.Z - start:F0} for {first} at {speed} m/s, {gap} m back from {from}");
                    if (changed > 0) Assert.Less(changed, 1120.0 > from ? from + 900.0 : 1990.0);
                }
            }
        }

        [Test]
        public void ARiderWhoStopsOnTheOtherLevel_IsComeBackFor([Values(RiverLevel.Under, RiverLevel.Top)] RiverLevel first, [Values(420f, 1300f, 1940f)] float at)
        {
            RiverLevel theirs = first == RiverLevel.Under ? RiverLevel.Top : RiverLevel.Under;
            foreach (int seed in Seeds)
            {
                double start = IceRiverLayout.Start(0), riderZ = start + at;
                float x = TheirX(seed, 0f, at);
                var beast = new Beast { Seed = seed };
                beast.Put(first, x, riderZ - 60);
                double floor = Snow(seed, x, riderZ) + RiverFloors.Rise(seed, On, theirs, x, riderZ);
                bool caught = false;
                for (int i = 0; i < 60 * 120 && !caught; i++)
                {
                    beast.Step(x, riderZ, theirs, 22f, 0f);
                    double dx = x - beast.X, dy = floor - beast.Y, dz = riderZ - beast.Z;
                    caught = Math.Sqrt(dx * dx + dy * dy + dz * dz) <= Catch;
                }
                Assert.IsTrue(caught, $"seed {seed}: {beast.Own} at v {beast.Z - start:F0}, u {beast.X - TheirX(seed, 0f, (float)(beast.Z - start)):F0}");
            }
        }

        [Test]
        public void ARiderWhoKeepsChangingOver_IsFollowed_AndNeverThroughTheIce([Values(15f, 28f)] float speed, [Values(1.3f, 3.1f)] float every)
        {
            foreach (int seed in Seeds)
            {
                // Quicker than any rider could: it has made up its mind in the air and lands before it turns round
                double start = IceRiverLayout.Start(0), riderZ = start + 260;
                var beast = new Beast { Seed = seed };
                beast.Put(RiverLevel.Under, TheirX(seed, 0f, 220f), start + 220);
                for (int i = 0; riderZ < start + 2100; i++, riderZ += speed * Dt)
                {
                    RiverLevel theirs = (int)(i * Dt / every) % 2 == 0 ? RiverLevel.Under : RiverLevel.Top;
                    beast.Step(TheirX(seed, 9f, (float)(riderZ - start)), riderZ, riderZ < start + 1980 ? theirs : RiverLevel.None, speed + 5f, speed);
                }
                Assert.Greater(beast.Z, start + 1900, "nor is it held up");
            }
        }

        [Test]
        public void ItAppears_OnTheRidersFloor()
        {
            foreach (int seed in Seeds)
            {
                double start = IceRiverLayout.Start(0);
                for (float v = 0f; v < 2300f; v += 7f)
                {
                    foreach (float riderX in new[] { -30f, -9f, 0f, 14f, 27f })
                    {
                        double under = RiverChase.SpawnX(seed, On, RiverLevel.Under, riderX, start + v), top = RiverChase.SpawnX(seed, On, RiverLevel.Top, riderX, start + v);
                        if (v > 200f && v < 1980f)
                        {
                            Assert.Less(Math.Abs(under - TheirX(seed, 0f, v)), IceRiverLayout.BedHalf - 1.0, "on the bed");
                            Assert.AreEqual(IceRiverLayout.Depth, -IceRiverLayout.BedOffset(seed, 0, under, v), 0.6);
                            Assert.IsFalse(RiverFloors.OverHole(seed, On, (float)top, start + v), "not over a hole");
                        }
                        if (v > 60f && v < 192f) Assert.GreaterOrEqual(IceRiverLayout.BedOffset(seed, 0, top, v), -0.01, "on the bank and not in the ramp");
                    }
                }
            }
        }

        [Test]
        public void RoundBoxes_ByTheShortestWay_AndNeverByAClosedSide()
        {
            Span<StandingBox> boxes = stackalloc StandingBox[2];
            double x = 0, z = 20;
            boxes[0] = new StandingBox(-2, 3, 8, 12);
            boxes[1] = new StandingBox(30, 40, 8, 12);
            StandingBox.NextStop(boxes, double.PositiveInfinity, 0, 0, ref x, ref z);
            Assert.AreEqual((-2.0, 8.0), (x, z), "by the nearer corner");

            x = 0;
            z = 20;
            boxes[0] = new StandingBox(double.NegativeInfinity, 3, 8, 12);
            StandingBox.NextStop(boxes, double.PositiveInfinity, 0, 0, ref x, ref z);
            Assert.AreEqual((3.0, 8.0), (x, z), "that way is closed");

            x = 5;
            z = 20;
            StandingBox.NextStop(boxes, double.PositiveInfinity, 5, 0, ref x, ref z);
            Assert.AreEqual((5.0, 20.0), (x, z), "nothing in between");

            x = 2;
            z = 10;
            StandingBox.NextStop(boxes, double.PositiveInfinity, 5, 0, ref x, ref z);
            Assert.AreEqual((3.0, 10.0), (x, z), "beside what it is in");
        }

        [Test]
        public void OffTheRiver_ItSteersNowhere()
        {
            Assert.IsFalse(RiverChase.TrySteer(42, On, 0f, 3000, RiverLevel.None, RiverLevel.None, 5f, 3100, false, out double x, out double z));
            Assert.AreEqual(5.0, x);
            Assert.AreEqual(3100.0, z);
            float stepX = 3f;
            double stepZ = 3001;
            Assert.IsFalse(RiverChase.Hold(42, On, RiverLevel.None, RiverLevel.None, 3f, 3000, 0f, true, ref stepX, ref stepZ));
            Assert.AreEqual(0f, RiverChase.Rise(42, On, RiverLevel.Top, RiverLevel.Top, 0f, 3000));
            Assert.AreEqual(3.0, RiverChase.SpawnX(42, On, RiverLevel.Under, 3.0, 3000));
        }

        [Test]
        public void OnTheOtherLevel_ItKeepsBehindARiderOnTheMove()
        {
            Assert.AreEqual(30f, RiverChase.Pace(30f, RiverLevel.Top, RiverLevel.Top, 5f, 20f), "on their level it comes on");
            Assert.AreEqual(20f, RiverChase.Pace(30f, RiverLevel.Under, RiverLevel.Top, RiverChase.Behind, 20f), 1e-3f);
            Assert.AreEqual(30f, RiverChase.Pace(30f, RiverLevel.Under, RiverLevel.Top, 100f, 20f), "from far back it closes in");
            Assert.AreEqual(30f, RiverChase.Pace(30f, RiverLevel.Under, RiverLevel.Top, 5f, 1f), "and it waits for nobody who stands");
        }
    }
}
