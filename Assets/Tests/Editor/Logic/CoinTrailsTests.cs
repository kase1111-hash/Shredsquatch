using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Shredsquatch.Props;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The course's coin trails (TerrainFeatures.CoinTrailsInRect): rows of coins 10 m apart down
    /// the middle of the couloir's gully floors and along the tree line's tunnels, placed by hashes
    /// alone so every chunk agrees on them, never on a wall or beside a trunk, and nowhere else.
    /// </summary>
    [TestFixture]
    public class CoinTrailsTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };
        private const double Chunk = 256;

        // A coin in a tunnel stands at least this far from any trunk's foot: half the narrowest
        // corridor (CourseMap.CorridorMin) and the edge trees' setback, less their jitter and the sway
        private const double TrunkClear = 5.0;

        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();

        private static List<TerrainFeatures.TrailCoin> Coins(int seed, double minX, double minZ, double maxX, double maxZ)
        {
            var coins = new List<TerrainFeatures.TrailCoin>();
            int added = TerrainFeatures.CoinTrailsInRect(seed, minX, minZ, maxX, maxZ, coins);
            Assert.AreEqual(coins.Count, added, "the count it returns");
            return coins;
        }

        private static string Key(TerrainFeatures.TrailCoin c) => c.X.ToString("R") + "|" + c.Z.ToString("R");

        [Test]
        public void Salts_AreTheirOwn()
        {
            Assert.AreEqual(164, TerrainFeatures.SaltCourseCoins);
            Assert.AreEqual(165, TerrainFeatures.SaltCourseCoinPhase);

            var types = new[]
            {
                typeof(TerrainFeatures), typeof(CourseMap), typeof(RunLayout), typeof(GlacierLayout), typeof(GlacierMesh),
                typeof(StructureLayout), typeof(ForestLayout), typeof(GroundItemsLayout), typeof(PropLayout)
            };
            int ours = 0;
            foreach (Type type in types)
            {
                foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
                {
                    if (!field.IsLiteral || field.FieldType != typeof(int) || !field.Name.StartsWith("Salt", StringComparison.Ordinal)) continue;
                    int value = (int)field.GetRawConstantValue();
                    if (value != 164 && value != 165) continue;

                    bool trail = type == typeof(TerrainFeatures)
                        && (field.Name == nameof(TerrainFeatures.SaltCourseCoins) || field.Name == nameof(TerrainFeatures.SaltCourseCoinPhase));
                    Assert.IsTrue(trail, $"{type.Name}.{field.Name} uses the coin trails' salt {value}");
                    ours++;
                }
            }
            Assert.AreEqual(2, ours);
        }

        [Test]
        public void Trails_AreTheSameEveryTime_AndChunksAgreeWithOneBigArea()
        {
            // From the light show's first chunks to the resort's last, two rows at a time, in the first two cycles
            var places = new List<double>();
            for (int cycle = 0; cycle < 2; cycle++)
            {
                for (int row = CourseRows.First(CourseSection.LightShow, cycle); row <= CourseRows.Last(CourseSection.Resort, cycle); row += 2) places.Add((row - 0.5) * Chunk);
            }
            foreach (int seed in Seeds)
            {
                foreach (double z0 in places)
                {
                    List<TerrainFeatures.TrailCoin> whole = Coins(seed, -640, z0, 640, z0 + 512);
                    List<TerrainFeatures.TrailCoin> again = Coins(seed, -640, z0, 640, z0 + 512);
                    Assert.AreEqual(whole.Count, again.Count);
                    for (int i = 0; i < whole.Count; i++) Assert.AreEqual(Key(whole[i]), Key(again[i]));

                    var pieces = new List<TerrainFeatures.TrailCoin>();
                    for (int i = 0; i < 5; i++)
                    {
                        for (int j = 0; j < 2; j++)
                        {
                            double x = -640 + i * Chunk, z = z0 + j * Chunk;
                            TerrainFeatures.CoinTrailsInRect(seed, x, z, x + Chunk, z + Chunk, pieces);
                        }
                    }

                    var a = new List<string>();
                    var b = new List<string>();
                    foreach (TerrainFeatures.TrailCoin c in whole) a.Add(Key(c));
                    foreach (TerrainFeatures.TrailCoin c in pieces) b.Add(Key(c));
                    a.Sort(StringComparer.Ordinal);
                    b.Sort(StringComparer.Ordinal);
                    Assert.AreEqual(a, b, $"seed {seed} at z {z0}: each coin belongs to the chunk it stands in");

                    foreach (TerrainFeatures.TrailCoin c in whole)
                    {
                        Assert.That(c.X, Is.GreaterThanOrEqualTo(-640.0).And.LessThan(640.0));
                        Assert.That(c.Z, Is.GreaterThanOrEqualTo(z0).And.LessThan(z0 + 512));
                    }
                }
            }
        }

        [Test]
        public void CouloirTrails_RunDownTheMiddleOfTheGullyFloors()
        {
            int coins = 0, inRamps = 0, inLandings = 0;
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle <= 2; cycle++)
                {
                    double start = CourseMap.SectionStart(CourseSection.Couloir, cycle);
                    double end = CourseMap.SectionEnd(CourseSection.Couloir, cycle);
                    foreach (TerrainFeatures.TrailCoin c in Coins(seed, -1500, start, 1500, end))
                    {
                        string what = $"seed {seed}: the coin at ({c.X:F1}, {c.Z:F1})";
                        Assert.AreEqual(CourseSection.Couloir, CourseMap.SectionAt(c.Z), what);
                        Assert.GreaterOrEqual(CourseMap.Presence(CourseSection.Couloir, c.Z), TerrainFeatures.CoinTrailPresence, what);
                        Assert.AreEqual(0.0, CourseMap.CouloirWall(seed, c.X, c.Z), what + " is on a wall");
                        Assert.IsTrue(CourseMap.TryGetGully(seed, c.X, c.Z, out CouloirGully gully), what + " is in a gully");
                        Assert.AreEqual(gully.CentreX, c.X, 0.5, what + " is in the middle of the floor");
                        Assert.AreEqual(CourseMap.GullyCentreX(seed, cycle, gully.Index, c.Z), c.X, 1e-9, what);
                        // A jump gap's ramp may stand on a trail: its run-in is open snow, and it takes only the coins inside it and inside what stands past it
                        Assert.IsFalse(TerrainFeatures.IsReservedApartFromGaps(seed, Settings, c.X, c.Z), what + " is on reserved ground");
                        if (JumpGapLips.BlocksLanding(seed, Settings, c.X, c.Z, 0.6)) inLandings++;
                        else if (TerrainFeatures.KeepsTrailOff(seed, Settings, c.X, c.Z)) inRamps++;
                        coins++;
                    }
                }
            }
            Assert.Greater(coins, 300, "the couloirs have coin trails");
            Assert.Less(inRamps, coins / 12, "nearly all of them are laid");
            // What stands past the ramps to land on is in the middle of the floor too, some 25 m of every 150
            Assert.That(inLandings, Is.InRange(coins / 20, coins / 6), "and only the landings leave a gap in them");
        }

        [Test]
        public void TunnelTrails_KeepToTheClearLine()
        {
            var trees = new List<TreeLineTree>();
            int coins = 0, inRamps = 0;
            double closest = double.MaxValue;
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle <= 2; cycle++)
                {
                    double start = CourseMap.SectionStart(CourseSection.TreeLine, cycle);
                    double end = CourseMap.SectionEnd(CourseSection.TreeLine, cycle);
                    foreach (TerrainFeatures.TrailCoin c in Coins(seed, -1500, start, 1500, end))
                    {
                        string what = $"seed {seed}: the coin at ({c.X:F1}, {c.Z:F1})";
                        Assert.AreEqual(CourseSection.TreeLine, CourseMap.SectionAt(c.Z), what);
                        Assert.IsTrue(CourseMap.TryGetLane(seed, c.X, c.Z, out TreeLineLane lane), what);
                        Assert.AreEqual(TreeLineLaneKind.Tunnel, lane.Kind, what + " is in a tunnel");
                        Assert.AreEqual(lane.ClearX, c.X, 1e-9, what + " is on the tunnel's clear line");

                        double trunk = CourseMap.NearestTree(seed, c.X, c.Z, 10, trees);
                        closest = Math.Min(closest, trunk);
                        Assert.GreaterOrEqual(trunk, TrunkClear, what + " is beside a trunk");
                        // A jump gap's ramp may stand on a trail: its run-in is open snow, and it takes only the coins inside it and inside what stands past it
                        Assert.IsFalse(TerrainFeatures.IsReservedApartFromGaps(seed, Settings, c.X, c.Z), what + " is on reserved ground");
                        if (TerrainFeatures.KeepsTrailOff(seed, Settings, c.X, c.Z)) inRamps++;
                        coins++;
                    }
                }
            }
            Assert.Greater(coins, 300, "the tree lines have coin trails");
            Assert.Less(inRamps, coins / 12, "nearly all of them are laid");
            Assert.Less(closest, 10, "trunks line the tunnels");
        }

        // Where the line a coin is on has got to dz further down: round the couloir's bends, and the light show's drive's
        private static double Along(int seed, TerrainFeatures.TrailCoin c, double dz)
        {
            return CourseMap.SectionAt(c.Z) == CourseSection.LightShow && CourseMap.SectionAt(c.Z + dz) == CourseSection.LightShow
                ? c.X + LightShowLayout.DriveX(seed, c.X, c.Z + dz) - LightShowLayout.DriveX(seed, c.X, c.Z)
                : CourseMap.AlongGully(seed, c.X, c.Z, c.Z + dz);
        }

        [Test]
        public void Trails_AreRowsOfCoinsTenMetresApart()
        {
            foreach (int seed in Seeds)
            {
                List<TerrainFeatures.TrailCoin> coins = Coins(seed, -1500, CourseMap.HighCountryZ, 1500, CourseMap.CycleStart(3));
                var byZ = new Dictionary<long, List<TerrainFeatures.TrailCoin>>();
                foreach (TerrainFeatures.TrailCoin c in coins)
                {
                    long key = (long)Math.Round(c.Z * 1000);
                    if (!byZ.TryGetValue(key, out List<TerrainFeatures.TrailCoin> list)) byZ[key] = list = new List<TerrainFeatures.TrailCoin>();
                    list.Add(c);
                }

                // Nearly every coin has the next or the one before it 10 m down or up the same line
                int partnered = 0;
                foreach (TerrainFeatures.TrailCoin c in coins)
                {
                    bool found = false;
                    foreach (double dz in new[] { -TerrainFeatures.CoinTrailSpacing, TerrainFeatures.CoinTrailSpacing })
                    {
                        if (!byZ.TryGetValue((long)Math.Round((c.Z + dz) * 1000), out List<TerrainFeatures.TrailCoin> near)) continue;
                        double line = Along(seed, c, dz);
                        if (near.Exists(o => Math.Abs(o.X - line) < 2)) found = true;
                    }
                    if (found) partnered++;
                }
                Assert.Greater(coins.Count, 300, $"seed {seed}: trails in three cycles");
                Assert.GreaterOrEqual(partnered, coins.Count * 0.95, $"seed {seed}: {partnered} of {coins.Count} coins are in a row");

                // No two coins on the same spot, and never more than a trail's length in a row
                var seen = new HashSet<string>();
                foreach (TerrainFeatures.TrailCoin c in coins) Assert.IsTrue(seen.Add(Key(c)), $"seed {seed}: two coins at ({c.X}, {c.Z})");
                foreach (TerrainFeatures.TrailCoin c in coins)
                {
                    int run = 1;
                    while (byZ.TryGetValue((long)Math.Round((c.Z + run * TerrainFeatures.CoinTrailSpacing) * 1000), out List<TerrainFeatures.TrailCoin> next)
                        && next.Exists(o => Math.Abs(o.X - Along(seed, c, run * TerrainFeatures.CoinTrailSpacing)) < 2 * run))
                    {
                        run++;
                    }
                    Assert.LessOrEqual(run, TerrainFeatures.CoinTrailLength, $"seed {seed}: a row of {run} from ({c.X:F1}, {c.Z:F1})");
                }
            }
        }

        [Test]
        public void Trails_OnlyInTheCouloirAndTheTreeLine_AndWhereASectionLaysItsOwn()
        {
            foreach (int seed in Seeds)
            {
                double couloirAt = CourseMap.SectionStart(CourseSection.Couloir, 0) + 360;

                // Nothing above the high country, whatever the rectangle
                Assert.AreEqual(0, Coins(seed, -2000, -500, 2000, CourseMap.HighCountryZ).Count);
                Assert.AreEqual(0, Coins(seed, 100, couloirAt, 100, couloirAt + 1000).Count, "an empty rectangle");
                Assert.AreEqual(0, TerrainFeatures.CoinTrailsInRect(seed, -100, couloirAt, 100, couloirAt + 500, null), "nowhere to put them");

                int lake = 0, couloir = 0, treeLine = 0;
                foreach (TerrainFeatures.TrailCoin c in Coins(seed, -1000, 0, 1000, CourseMap.CycleStart(2) + 9000))
                {
                    CourseSection section = CourseMap.SectionAt(c.Z);
                    if (section == CourseSection.Couloir) couloir++;
                    else if (section == CourseSection.TreeLine) treeLine++;
                    else if (section == CourseSection.Lake) lake++;
                    else if (!TerrainFeatures.LaysOwnCoins(section)) Assert.Fail($"seed {seed}: a trail coin in the {section} at ({c.X:F1}, {c.Z:F1})");
                }
                Assert.Greater(couloir, 100, $"seed {seed}: couloir coins");
                Assert.Greater(lake, 100, $"seed {seed}: coins on the lake");
                Assert.Greater(treeLine, 100, $"seed {seed}: tree-line coins");
            }
        }
    }
}
