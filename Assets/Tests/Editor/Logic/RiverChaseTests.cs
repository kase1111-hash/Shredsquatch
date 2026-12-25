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
            public readonly SasquatchLeap Leap = new SasquatchLeap();
            public float Slowest = float.MaxValue;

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
                X = nextX;
                Y += y;
                Z = nextZ;
            }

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
