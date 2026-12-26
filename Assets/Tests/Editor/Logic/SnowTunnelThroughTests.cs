using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Npc;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The snow tunnels through the couloir's ridges (SnowTunnelThrough): where they are, that the hollow is free of the mountain's snow and rock and
    /// the ridge whole over it, that whoever does not want one rides past it, what keeps clear, and the chase through one.
    /// </summary>
    [TestFixture]
    public class SnowTunnelThroughTests
    {
        private static readonly int[] Seeds = { 1, 7, 42, 777, 1234, 31337 };
        private static readonly TerrainFeatureSettings S = new TerrainFeatureSettings();
        private const int Across = 6;

        private static double Start(int cycle) => CourseMap.SectionStart(CourseSection.Couloir, cycle);

        private static IEnumerable<SnowTunnel> All(int across = Across, int cycles = 1)
        {
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < cycles; cycle++)
                {
                    for (int ridge = -across; ridge <= across; ridge++)
                    {
                        foreach (SnowTunnel t in SnowTunnelThrough.Of(seed, cycle, ridge)) yield return t;
                    }
                }
            }
        }

        private static double X(in SnowTunnel t, double u, double z) => t.CentreX(z) + u * SnowTunnel.Widen(t.Drift(z));

        private static string Name(in SnowTunnel t, double z) => $"seed {t.Seed} lap {t.Cycle} ridge {t.Ridge}, {z - t.StartZ:F0} m in, {t.EndZ - z:F0} from the end";

        // The mountain's snow over its even slope, as the chunks draw it: with the tunnels cut out of it, or as it was
        private static Func<double, double, double> Snow(int seed, double x, double z, bool whole)
        {
            double Y(double wx, double wz) => TerrainFeatures.HeightOffset(seed, S, wx, wz) - CourseMap.Drop(wz) + (whole ? SnowTunnelThrough.CutAt(seed, S, wx, wz) : 0);
            double ox = Math.Round(x / 256) * 256, oz = Math.Round(z / 256) * 256;
            return new DrawnSnow(ox, oz, 4, Y(ox, oz), Y).At;
        }

        #region Which there are

        [Test]
        public void AboutHalfOfTheBends_HaveOne_AndNeverTwoInARow()
        {
            int could = 0, taken = 0, left = 0;
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 4; cycle++)
                {
                    int bends = Enumerable.Range(0, 16).Count(n => SnowTunnelThrough.TryCrossing(seed, cycle, n, out _, out _));
                    Assert.That(bends, Is.InRange(5, 6));
                    for (int ridge = -20; ridge <= 20; ridge++)
                    {
                        SnowTunnel[] tunnels = SnowTunnelThrough.Of(seed, cycle, ridge);
                        could += bends;
                        taken += tunnels.Length;
                        left += tunnels.Count(t => t.Dir < 0);
                        for (int k = 1; k < tunnels.Length; k++) Assert.That((tunnels[k].Line & 15) - (tunnels[k - 1].Line & 15), Is.GreaterThanOrEqualTo(2));
                    }
                }
            }
            Assert.That(taken / (double)could, Is.InRange(0.36, 0.56));
            Assert.That(left / (double)taken, Is.InRange(0.3, 0.7), "they go both ways");
        }

        [Test]
        public void EveryGully_HasAWayOut_EarlyInEveryCouloir()
        {
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 5; cycle++)
                {
                    for (int gully = -20; gully <= 20; gully++)
                    {
                        double first = double.MaxValue;
                        foreach (int to in new[] { gully - 1, gully + 1 })
                        {
                            if (SnowTunnelThrough.TryWayOut(seed, cycle, gully, to, 0, double.MaxValue, out SnowTunnel t)) first = Math.Min(first, t.StartZ - Start(cycle));
                        }
                        Assert.That(first, Is.LessThan(710), $"seed {seed} lap {cycle} gully {gully}");
                    }
                }
            }
        }

        [Test]
        public void ItLeavesOneGully_GoesStraightThroughTheRidge_AndComesOutInTheNext()
        {
            foreach (SnowTunnel t in All(Across, 3))
            {
                Assert.That(Math.Abs(t.FromGully - t.ToGully), Is.EqualTo(1));
                Assert.That(Math.Sign(t.CentreX(t.FootZ) - t.CentreX(t.TopZ)), Is.EqualTo(t.ToGully - t.FromGully));
                foreach ((double z, int gully) in new[] { (t.TopZ, t.FromGully), (t.FootZ, t.ToGully) })
                {
                    Assert.That(CourseMap.TryGetGully(t.Seed, t.CentreX(z), z, out CouloirGully g) && g.OnFloor && g.Index == gully, Name(in t, z));
                }
                Assert.That(CourseMap.CouloirWall(t.Seed, t.CentreX(t.MiddleZ), t.MiddleZ), Is.GreaterThan(t.Shape.Top + 6), "a mountain over it: " + Name(in t, t.MiddleZ));
                Assert.That(Math.Abs(t.Drift(t.MiddleZ)), Is.InRange(0.43, 0.6));
                Assert.That(CourseMap.Drop(t.EndZ) - CourseMap.Drop(t.StartZ), Is.InRange(30, 80), "it is ridden down");
            }
        }

        [Test]
        public void TheSettingsSwitchThemOff_AndTheMountainIsWhole()
        {
            var off = new TerrainFeatureSettings { SnowTunnels = false };
            SnowTunnel t = SnowTunnelThrough.Of(42, 0, 0)[0];
            double x = t.CentreX(t.MiddleZ), wall = CourseMap.CouloirWall(42, x, t.MiddleZ);
            Assert.That(TerrainFeatures.HeightOffset(42, off, x, t.MiddleZ) - TerrainFeatures.HeightOffset(42, S, x, t.MiddleZ), Is.EqualTo(wall).Within(1e-6));
            Assert.That(SnowTunnelThrough.CutAt(42, S, x, t.MiddleZ), Is.EqualTo(wall));
            Assert.That(SnowTunnelThrough.CutAt(42, off, x, t.MiddleZ), Is.EqualTo(0));
        }

        #endregion

        #region The hole in the mountain

        [Test]
        public void NoSnowOfTheRidge_StandsInTheHollow()
        {
            foreach (SnowTunnel t in All())
            {
                for (double z = t.TopZ; z <= t.FootZ; z += 1.7)
                {
                    for (double u = -t.Shape.Half; u <= t.Shape.Half; u += 1.1)
                    {
                        // The square of the snow's grid it is on
                        double x = X(in t, u, z), gx = Math.Floor(x / 4) * 4, gz = Math.Floor(z / 4) * 4;
                        for (int k = 0; k < 4; k++)
                        {
                            double wx = gx + 4 * (k & 1), wz = gz + 4 * (k >> 1);
                            if (CourseMap.CouloirWall(t.Seed, wx, wz) > 0.2) Assert.That(SnowTunnelThrough.InSlot(t.Seed, wx, wz), $"{Name(in t, z)}, {u:F1} across");
                        }
                    }
                }
            }
        }

        [Test]
        public void TheRidge_IsWholeOverIt()
        {
            var squares = new List<(int X, int Y)>();
            foreach (SnowTunnel t in All(3))
            {
                double x0 = Math.Floor(Math.Min(t.CentreX(t.TopZ), t.CentreX(t.FootZ)) / 4) * 4 - 40, z0 = t.TopZ - 40;
                int width = (int)((Math.Abs(t.CentreX(t.TopZ) - t.CentreX(t.FootZ)) + 80) / 4) + 3, height = (int)((t.FootZ - t.TopZ + 80) / 4) + 3;
                var cut = new float[width, height];
                Assert.That(SnowTunnelLid.Cut(t.Seed, S, x0 - 4, z0 - 4, 4, cut));
                squares.Clear();
                SnowTunnelLid.Squares(t.Seed, x0 - 4, z0 - 4, 4, cut, squares);
                Assert.That(squares.Count, Is.InRange(100, 900));
                var lid = new HashSet<(int X, int Y)>(squares);
                for (int x = 0; x < width - 3; x++)
                {
                    for (int y = 0; y < height - 3; y++)
                    {
                        bool any = cut[x + 1, y + 1] > 0 || cut[x + 2, y + 1] > 0 || cut[x + 1, y + 2] > 0 || cut[x + 2, y + 2] > 0;
                        if (!any)
                        {
                            Assert.That(lid.Contains((x, y)), Is.False);
                            continue;
                        }

                        // Where there is none it is the foot of the rock, over the hood or beside it
                        double wx = x0 + x * 4 + 2, wz = z0 + y * 4 + 2;
                        if (!lid.Contains((x, y)))
                        {
                            double low = double.MaxValue;
                            for (int k = 0; k < 4; k++) low = Math.Min(low, CourseMap.CouloirWall(t.Seed, wx - 2 + 4 * (k & 1), wz - 2 + 4 * (k >> 1)));
                            Assert.That(low, Is.LessThan(t.Shape.Top + 1.2), $"{Name(in t, wz)}: a hole high up in the mountain");
                            continue;
                        }
                        if (Math.Abs(t.Across(wx, wz)) > t.Shape.Half || wz < t.StartZ || wz > t.EndZ) continue;
                        Assert.That(CourseMap.CouloirWall(t.Seed, wx, wz), Is.GreaterThan(t.Shape.HumpAt(t.Across(wx, wz))), "over the roof: " + Name(in t, wz));
                    }
                }
            }
        }

        [Test]
        public void NoRock_AndNoSmoothWall_ReachesIntoTheHollow([Values(false, true)] bool light)
        {
            foreach (SnowTunnel t in All(2).Where(t => t.Seed != 777))
            {
                foreach (bool below in new[] { false, true })
                {
                    double at = below ? t.EndZ : t.StartZ, ox = Math.Round(t.CentreX(at) / 256) * 256, oz = Math.Round(at / 256) * 256;
                    Func<double, double, double> whole = Snow(t.Seed, ox, oz, true), floor = Snow(t.Seed, ox, oz, false);
                    int gully = below ? t.ToGully : t.FromGully, side = gully == t.Ridge ? 1 : -1;
                    var built = new RockFaceArt.Built { Model = new ArtModel { Name = "Rock" } };
                    for (int tier = 1; tier <= CouloirFaces.Tiers; tier++)
                    {
                        for (int chunk = -1; chunk <= 1; chunk++)
                        {
                            RockFaceSpec spec = CouloirFaces.Line(t.Seed, t.Cycle, gully, side, tier, oz + chunk * 256 - 128, oz + chunk * 256 + 128, ox, oz, whole, light, true);
                            if (spec != null) CouloirFaces.AddTo(built, spec, t.Cycle, gully, side, tier);
                        }
                    }
                    Clear(in t, built.Solid, ox, oz, floor);
                    foreach (ArtPart part in built.Model.Parts) Clear(in t, part.Vertices, ox, oz, floor);
                }
            }
        }

        // Every triangle is looked at every half metre
        private static void Clear(in SnowTunnel t, List<Vec3> triangles, double ox, double oz, Func<double, double, double> floor)
        {
            for (int i = 0; i < triangles.Count; i += 3)
            {
                Vec3 a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                if (Math.Max(a.Z, Math.Max(b.Z, c.Z)) + oz < t.TopZ || Math.Min(a.Z, Math.Min(b.Z, c.Z)) + oz > t.FootZ) continue;
                double near = Math.Min(Math.Abs(t.Across(a.X + ox, a.Z + oz)), Math.Min(Math.Abs(t.Across(b.X + ox, b.Z + oz)), Math.Abs(t.Across(c.X + ox, c.Z + oz))));
                int steps = (int)Math.Ceiling(2 * Math.Max((b - a).Length, (c - a).Length));
                if (near > t.Shape.Half + steps * 0.5) continue;
                for (int p = 0; p <= steps; p++)
                {
                    for (int q = 0; q <= steps - p; q++)
                    {
                        Vec3 at = steps == 0 ? a : a + (b - a) * (p / (float)steps) + (c - a) * (q / (float)steps);
                        double x = at.X + ox, z = at.Z + oz, u = Math.Abs(t.Across(x, z));
                        if (z <= t.TopZ || z >= t.FootZ || u >= t.Shape.Half) continue;
                        // High up the vault is as high over the snow in its middle as it is anywhere
                        double up = at.Y - floor(x, z), high = at.Y - floor(t.CentreX(z), z);
                        if (up < 0) continue;
                        if (up > 3.5) up = high;

                        // Under the roof, or over the way in between the ridges
                        Assert.That(up, Is.GreaterThan(t.Shape.RoofAt(u) - 0.1), $"{Name(in t, z)}, {u:F1} across, {up:F1} up");
                    }
                }
            }
        }

        [Test]
        public void TheTint_IsPlainOnItsFloor_AndRockOnTheRidge()
        {
            SnowTunnel t = SnowTunnelThrough.Of(42, 0, 0)[0];
            int cx = (int)Math.Round(t.CentreX(t.MiddleZ) / 256), cz = (int)Math.Round(t.MiddleZ / 256);
            const int n = 65;
            var cutMap = new float[n + 2, n + 2];
            var wholeMap = new float[n + 2, n + 2];
            for (int x = 0; x < n + 2; x++)
            {
                for (int y = 0; y < n + 2; y++)
                {
                    double wx = cx * 256 - 128 + (x - 1) * 4, wz = cz * 256 - 128 + (y - 1) * 4, h = TerrainFeatures.HeightOffset(42, S, wx, wz) - CourseMap.Drop(wz);
                    cutMap[x, y] = (float)h;
                    wholeMap[x, y] = (float)(h + SnowTunnelThrough.CutAt(42, S, wx, wz));
                }
            }
            float[] floor = new float[2 * n * n], ridge = new float[2 * n * n];
            GroundTint.Build(42, S, cx, cz, 256, cutMap, 1, (x, z) => 0, floor);
            GroundTint.Build(42, S, cx, cz, 256, wholeMap, 1, (x, z) => 0, ridge, true);
            int differ = 0;
            for (int i = 0; i < n * n; i++)
            {
                double wx = cx * 256 - 128 + i % n * 4, wz = cz * 256 - 128 + i / n * 4;
                bool slot = SnowTunnelThrough.InSlot(42, wx, wz);
                if (slot && CourseMap.CouloirRock(42, wx, wz) > 0.5 && ridge[2 * i] - floor[2 * i] > 0.05f) differ++;
                if (Math.Abs(t.Across(wx, wz)) < 8 && wz > t.StartZ && wz < t.EndZ) Assert.That(floor[2 * i], Is.LessThan(0.2f), $"snow at {wx}, {wz}");
            }
            Assert.That(differ, Is.GreaterThan(30));
        }

        #endregion

        #region Its hoods

        [Test]
        public void WhoDoesNothing_RidesPastIt()
        {
            foreach (SnowTunnel t in All(Across, 2))
            {
                foreach (bool below in new[] { false, true })
                {
                    int gully = below ? t.ToGully : t.FromGully, wall = below ? -t.Dir : t.Dir;
                    double from = below ? t.EndZ - 60 : t.TopZ, to = below ? t.FootZ : t.StartZ + 60;
                    for (double z = from; z <= to; z += 2)
                    {
                        SnowTunnelHood hood = SnowTunnelHood.At(in t, z);
                        if (hood.Buried) continue;
                        double middle = CourseMap.GullyCentreX(t.Seed, t.Cycle, gully, z);
                        Assert.That(CourseMap.TryGetGully(t.Seed, middle, z, out CouloirGully g));
                        double foot = X(in t, -wall * hood.OpenTo, z), free = wall > 0 ? foot - g.FloorLeftX : g.FloorRightX - foot;
                        Assert.That(free, Is.GreaterThan(5.5), "room beside it: " + Name(in t, z));

                        // Down the middle of the gully nobody gets into the mouth
                        double u = -wall * t.Across(middle, z);
                        if (!below && z >= t.StartZ) Assert.That(u, Is.GreaterThan(t.Shape.Half), "in the mouth: " + Name(in t, z));

                        // And who has gone round it is past the hood, on the floor
                        double past = SnowTunnelThrough.PastHoods(t.Seed, middle, z);
                        Assert.That(-wall * t.Across(past, z), Is.GreaterThanOrEqualTo(hood.OpenTo), Name(in t, z));
                        Assert.That(past, Is.InRange(g.FloorLeftX + 2, g.FloorRightX - 2), Name(in t, z));
                    }
                }
            }
        }

        [Test]
        public void TheHood_IsAHumpTowardTheGully_ABankAtTheRock_AndGoneInTheMountain()
        {
            foreach (SnowTunnel t in All())
            {
                foreach (bool below in new[] { false, true })
                {
                    double z = below ? t.EndZ - 1 : t.StartZ + 1;
                    SnowTunnelHood hood = SnowTunnelHood.At(in t, z);
                    Assert.That(hood.Buried, Is.False);
                    Assert.That(hood.Wall, Is.EqualTo(below ? -t.Dir : t.Dir));
                    Assert.That(hood.Height(0), Is.GreaterThan(t.Shape.High), "the arch");
                    Assert.That(hood.Height(-hood.Wall * (hood.OpenTo + 0.1)), Is.EqualTo(0), "nothing past its foot");
                    if (hood.Rock > t.Shape.Half) Assert.That(hood.Height(hood.Wall * (hood.Rock - 0.5)), Is.GreaterThan(0.9 * t.Shape.High), "no way through behind it");

                    // The rock's foot is over it, and the snow blown up to that
                    double x = X(in t, hood.Wall * hood.Rock, z), lift = SnowTunnelHood.RockLift(t.Seed, x, z);
                    Assert.That(lift - hood.Height(hood.Wall * hood.Rock), Is.LessThan(0.9), "the rock goes 0.9 m under its foot");
                }
                Assert.That(SnowTunnelHood.At(in t, t.MiddleZ).Buried);
                Assert.That(t.HeapAt(t.CentreX(t.MiddleZ), t.MiddleZ), Is.EqualTo(0));
            }
        }

        [Test]
        public void ItsBoardAndItsCoins_TellOfIt_AndStandOnTheFloor()
        {
            var coins = new List<SnowTunnelCoin>();
            foreach (SnowTunnel t in All())
            {
                SnowTunnelLayout.Board(in t, out double x, out double z, out bool right);
                Assert.That(right, Is.EqualTo(t.ToGully > t.FromGully));
                Assert.That(CourseMap.TryGetGully(t.Seed, x, z, out CouloirGully g) && g.OnFloor && g.Index == t.FromGully, Name(in t, z));
                Assert.That(z, Is.LessThan(t.TopZ));
                Assert.That(t.Across(x, z) * t.Dir, Is.GreaterThan(5), "on the side of the rock");

                coins.Clear();
                SnowTunnelLayout.Coins(in t, -5000, 0, 5000, 1e6, coins);
                foreach (SnowTunnelCoin c in coins.Where(c => c.Z < t.TopZ)) Assert.That(CourseMap.TryGetGully(t.Seed, c.X, c.Z, out g) && g.OnFloor, "a coin in the wall: " + Name(in t, c.Z));
            }
        }

        [Test]
        public void ARiderIsPutBack_OnItsFloor_OrBesideTheHood()
        {
            foreach (SnowTunnel t in All())
            {
                for (double z = t.TopZ + 1; z < t.FootZ; z += 7)
                {
                    SnowTunnelHood hood = SnowTunnelHood.At(in t, z);
                    for (double u = -11; u <= 11; u += 2.2)
                    {
                        double x = X(in t, u, z);
                        double inside = SnowTunnelLayout.NearestOpenX(t.Seed, S, x, z, true);
                        if (Math.Abs(u) < t.Shape.Half) Assert.That(SnowTunnelThrough.OnFloor(t.Seed, inside, z), Name(in t, z));

                        double outside = SnowTunnelLayout.NearestOpenX(t.Seed, S, x, z, false);
                        if (hood.Buried || hood.Wall * u > hood.Rock) continue;
                        Assert.That(-hood.Wall * t.Across(outside, z), Is.GreaterThan(t.Shape.Outer), Name(in t, z));
                        Assert.That(CourseMap.TryGetGully(t.Seed, outside, z, out CouloirGully g) && g.OnFloor, Name(in t, z));
                        Assert.That(SnowTunnelLayout.BlocksRider(t.Seed, S, outside, z), Is.False);
                    }
                }

                // Further down the way, for one who is in it: along it, and on in the next gully
                double from = t.MiddleZ, at = t.CentreX(from) + 1;
                for (double z = from; z < t.FootZ + 60; z += 5)
                {
                    Assert.That(SnowTunnelThrough.TryAlong(t.Seed, at, from, z, out double line));
                    if (z <= t.FootZ) Assert.That(line, Is.EqualTo(t.CentreX(z)));
                    else Assert.That(CourseMap.TryGetGully(t.Seed, line, z, out CouloirGully g) && g.OnFloor && g.Index == t.ToGully, Name(in t, z));
                }
                Assert.That(SnowTunnelThrough.TryAlong(t.Seed, CourseMap.GullyCentreX(t.Seed, t.Cycle, t.FromGully, from), from, from + 10, out _), Is.False, "not for one in the gully");
            }
        }

        #endregion

        #region What keeps clear

        [Test]
        public void Cables_KeepClearOfTheHoods()
        {
            var lines = new List<RailLineSpec>();
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 3; cycle++)
                {
                    lines.Clear();
                    CouloirRails.Lines(seed, S, -900, Start(cycle), 900, Start(cycle) + CourseMap.CouloirLength, lines);
                    Assert.That(lines, Is.Not.Empty);
                    foreach (RailLineSpec line in lines)
                    {
                        for (int k = 0; k < line.X.Length; k++)
                        {
                            CourseMap.TryGetGully(seed, line.X[k], line.Z[k], out CouloirGully g);
                            for (int ridge = g.Index - 1; ridge <= g.Index; ridge++)
                            {
                                foreach (SnowTunnel t in SnowTunnelThrough.Of(seed, cycle, ridge))
                                {
                                    if (line.Z[k] < t.TopZ || line.Z[k] > t.FootZ || line.Z[k] > t.MiddleZ != (t.ToGully == g.Index)) continue;
                                    Assert.That(SnowTunnelHood.At(in t, line.Z[k]).Buried, $"beside a hood: {Name(in t, line.Z[k])}");
                                }
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void TheOtherRiders_GoRoundTheHoods()
        {
            foreach (SnowTunnel t in All(3))
            {
                foreach (bool below in new[] { false, true })
                {
                    int gully = below ? t.ToGully : t.FromGully;
                    double z = (below ? t.EndZ - 50 : t.TopZ) - 30, end = below ? t.FootZ + 10 : t.StartZ + 50, x = CourseMap.GullyCentreX(t.Seed, t.Cycle, gully, z);
                    for (; z < end; z += 1)
                    {
                        Assert.That(NpcZones.TryGetLine(t.Seed, x, z, z + 1, out x, out float swing), Name(in t, z));
                        foreach (int side in new[] { -1, 1 })
                        {
                            double at = x + side * swing;
                            Assert.That(CourseMap.TryGetGully(t.Seed, at, z + 1, out CouloirGully g) && g.OnFloor && g.Index == gully, Name(in t, z));
                            Assert.That(t.HeapAt(at, z + 1), Is.LessThan(0.8), $"on the hood: {Name(in t, z)}, {t.Across(at, z + 1):F1} across");
                            Assert.That(SnowTunnelThrough.IsIn(in t, at, z + 1, false) && t.SideHeight(z + 1) > 0.5, Is.False, "in the mouth: " + Name(in t, z));
                        }
                    }
                }
            }
        }

        [Test]
        public void Rocks_StopAtTheHood_AndCoinRowsBeforeIt()
        {
            var coins = new List<TerrainFeatures.TrailCoin>();
            foreach (SnowTunnel t in All(3))
            {
                Assert.That(SnowTunnelThrough.StopsRock(t.Seed, t.CentreX(t.StartZ - 4), t.StartZ - 4), "nothing rolls in at the mouth");
                Assert.That(SnowTunnelThrough.StopsRock(t.Seed, t.CentreX(t.TopZ - 1), t.TopZ - 1), Is.False);
                foreach (double z in new[] { t.StartZ + 5, t.EndZ - 5 })
                {
                    int gully = z < t.MiddleZ ? t.FromGully : t.ToGully;
                    Assert.That(SnowTunnelThrough.StopsRock(t.Seed, t.CentreX(z), z));
                    double x = CourseMap.GullyCentreX(t.Seed, t.Cycle, gully, z) - (gully == t.Ridge ? 1 : -1) * 9;
                    Assert.That(SnowTunnelThrough.StopsRock(t.Seed, x, z), Is.False, "past it they roll on: " + Name(in t, z));
                }

                coins.Clear();
                TerrainFeatures.CoinTrailsInRect(t.Seed, Math.Min(t.CentreX(t.TopZ), t.CentreX(t.FootZ)) - 30, t.TopZ - 60, Math.Max(t.CentreX(t.TopZ), t.CentreX(t.FootZ)) + 30, t.FootZ + 60, coins);
                foreach (TerrainFeatures.TrailCoin c in coins) Assert.That(c.Z > t.TopZ && c.Z < t.FootZ && Math.Abs(t.Across(c.X, c.Z)) < t.Shape.Outer, Is.False, Name(in t, c.Z));
            }
        }

        [Test]
        public void TheRockOfBothGullies_IsShown_WhereOneLooksThrough()
        {
            foreach (SnowTunnel t in All(3))
            {
                foreach ((double z, int own, int other) in new[] { (t.StartZ - 60, t.FromGully, t.ToGully), (t.EndZ + 60, t.ToGully, t.FromGully) })
                {
                    double x = CourseMap.GullyCentreX(t.Seed, t.Cycle, own, z);
                    Assert.That(CouloirFaces.Shows(t.Seed, t.Cycle, other, z, z + 256, x, z), Name(in t, z));
                    Assert.That(CouloirFaces.Shows(t.Seed, t.Cycle, own, z, z + 256, x, z));
                }
                for (double z = t.StartZ; z < t.EndZ; z += 6)
                {
                    Assert.That(CouloirFaces.Shows(t.Seed, t.Cycle, t.FromGully, z, z + 256, t.CentreX(z), z) && CouloirFaces.Shows(t.Seed, t.Cycle, t.ToGully, z, z + 256, t.CentreX(z), z), Name(in t, z));
                }
            }
        }

        #endregion

        #region The chase

        private const double Dt = 1 / 30.0;

        // One step of the Sasquatch as SasquatchAI takes it, held to where it can be
        private static void Run(int seed, ref double x, ref double z, double riderX, double riderZ, bool riderUnder, double pace, string at)
        {
            bool under = Under(seed, x, z);
            if (!GullyChase.TrySteer(seed, S, x, z, under, riderX, riderZ, riderUnder, out double toX, out double toZ))
            {
                SnowTunnelLayout.TryWayRound(seed, S, x, z, under, riderX, riderZ, riderUnder, out toX, out toZ);
            }
            double dx = toX - x, dz = toZ - z, length = Math.Max(0.01, Math.Sqrt(dx * dx + dz * dz));
            x += dx / length * pace * Dt;
            z += dz / length * pace * Dt;
            if (CourseMap.SectionAt(z) != CourseSection.Couloir) return;
            if (SnowTunnelThrough.TryIn(seed, x, z, under || Under(seed, x, z), out _)) return;
            Assert.That(CourseMap.TryGetGully(seed, x, z, out CouloirGully g) && g.OnFloor, $"{at}: in the rock at {x:F0}, {z:F0}");
            if (SnowTunnelThrough.TryNearest(seed, x, z, 0, out SnowTunnel t)) Assert.That(t.HeapAt(x, z), Is.LessThan(2), $"{at}: through the hood's side, {t.Across(x, z):F1} across, {Name(in t, z)}");
        }

        // Nobody here is ever up on a hood, so who is in the hollow is under the roof
        private static bool Under(int seed, double x, double z)
        {
            return SnowTunnelThrough.TryNearest(seed, x, z, 0, out SnowTunnel t) && z > t.StartZ - 1 && z < t.EndZ + 1 && Math.Abs(t.Across(x, z)) < t.Shape.Half;
        }

        [Test]
        public void ItFollowsARider_ThroughTheMountain([Values(140.0, 60.0, 30.0)] double gap)
        {
            foreach (SnowTunnel t in All(3))
            {
                double riderZ = t.TopZ - 50, z = riderZ - gap, x = CourseMap.GullyCentreX(t.Seed, t.Cycle, t.FromGully, z);
                bool caught = false, through = false;
                for (; riderZ < t.EndZ + 220 && !caught; riderZ += 18 * Dt)
                {
                    double line = CourseMap.GullyCentreX(t.Seed, t.Cycle, riderZ < t.MiddleZ ? t.FromGully : t.ToGully, riderZ);
                    double inIt = Math.Max(0, Math.Min(1, Math.Min(riderZ - t.TopZ + 40, t.FootZ + 30 - riderZ) / 30));
                    double rider = line + (t.CentreX(riderZ) - line) * inIt;
                    if (riderZ > t.FootZ) rider = SnowTunnelThrough.PastHoods(t.Seed, line, riderZ);
                    Run(t.Seed, ref x, ref z, rider, riderZ, riderZ > t.StartZ && riderZ < t.EndZ, 26, $"{Name(in t, z)}, {gap} m behind");
                    through |= z > t.StartZ + 10 && z < t.EndZ - 10 && Math.Abs(t.Across(x, z)) < t.Shape.Half;
                    caught = Math.Sqrt((rider - x) * (rider - x) + (riderZ - z) * (riderZ - z)) < 3;
                    Assert.That(GullyChase.IsCutOff(t.Seed, S, x, z, Under(t.Seed, x, z), rider, riderZ, Under(t.Seed, rider, riderZ)), Is.False, $"{gap} m behind, the way is open: {Name(in t, z)}");
                }
                Assert.That(caught || z > t.FootZ, $"{gap} m behind: it is at {Name(in t, z)}");
                if (gap > 100) Assert.That(through, $"it went through: {Name(in t, z)}");
            }
        }

        [Test]
        public void ItFollowsARider_DownAWholeGully_PastEveryHood([Values(-1, 0, 2)] int gully, [Values(120.0, 45.0)] double gap)
        {
            foreach (int seed in Seeds)
            {
                double riderZ = Start(0) + 60, z = riderZ - gap, x = CourseMap.GullyCentreX(seed, 0, gully, riderZ);
                while (z < Start(0) + CourseMap.CouloirLength - 30)
                {
                    double rider = SnowTunnelThrough.PastHoods(seed, CourseMap.GullyCentreX(seed, 0, gully, riderZ), riderZ);
                    Run(seed, ref x, ref z, rider, riderZ, false, 24, $"seed {seed} gully {gully}, {gap} m behind");
                    riderZ = Math.Max(riderZ, z + gap);
                }
            }
        }

        [Test]
        public void BelowTheMouth_WithTheRiderGoneThrough_ItIsCutOff_UntilItIsPutBack()
        {
            foreach (SnowTunnel t in All(3))
            {
                double z = t.StartZ + 40, x = SnowTunnelThrough.PastHoods(t.Seed, CourseMap.GullyCentreX(t.Seed, t.Cycle, t.FromGully, z), z), riderZ = t.MiddleZ + 10;
                Assert.That(GullyChase.IsCutOff(t.Seed, S, x, z, false, t.CentreX(riderZ), riderZ, true), Name(in t, z));

                // Behind the rider again, in the gully they are in then
                Assert.That(GullyChase.IsCutOff(t.Seed, S, CourseMap.GullyCentreX(t.Seed, t.Cycle, t.ToGully, t.StartZ), t.StartZ, false, t.CentreX(t.FootZ), t.FootZ, false), Is.False);
            }
        }

        #endregion
    }
}
