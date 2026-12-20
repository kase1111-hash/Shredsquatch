using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using Shredsquatch.Props;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where the cabins and lodges stand: the same every time and in every chunk, inside their
    /// cells and rows, off the terrain's features and the runs, apart from each other, often
    /// enough along a rider's line, and with the relief kept off their ground.
    /// </summary>
    [TestFixture]
    public class StructureLayoutTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };
        private const double Chunk = 256;

        // The test mountain of PropLayoutTests: seven chunks across, 48 down
        private const int ColumnsEachSide = 3;
        private const int Rows = 48;

        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();
        private static readonly Dictionary<int, List<Structure>> _mountains = new Dictionary<int, List<Structure>>();

        private static double MinX => -ColumnsEachSide * Chunk - Chunk * 0.5;
        private static double MaxX => ColumnsEachSide * Chunk + Chunk * 0.5;
        private static double MinZ => -Chunk * 0.5;
        private static double MaxZ => Rows * Chunk - Chunk * 0.5;

        // Every structure of the test mountain, chunk by chunk
        private static List<Structure> Mountain(int seed)
        {
            if (_mountains.TryGetValue(seed, out List<Structure> all)) return all;

            all = new List<Structure>();
            for (int cz = 0; cz < Rows; cz++)
            {
                for (int cx = -ColumnsEachSide; cx <= ColumnsEachSide; cx++)
                {
                    double minX = cx * Chunk - Chunk * 0.5, minZ = cz * Chunk - Chunk * 0.5;
                    StructureLayout.StructuresInRect(seed, Settings, minX, minZ, minX + Chunk, minZ + Chunk, all);
                }
            }
            _mountains[seed] = all;
            return all;
        }

        // Settings that place exactly what the defaults place, under a key the memo has not seen
        // (park lines and relief play no part in where structures stand)
        private static TerrainFeatureSettings Fresh(int n)
        {
            return new TerrainFeatureSettings { ParkLineChance = 0.7f + 0.001f * n, Relief = n % 2 == 0 };
        }

        private static string Key(Structure s)
        {
            return s.Kind + "|" + s.X.ToString("R") + "|" + s.Z.ToString("R") + "|" + s.Yaw.ToString("R") + "|"
                + s.CellA + "|" + s.CellB + "|" + s.Side + "|" + s.Variant;
        }

        #region Geometry

        // A cabin's frame: t along its heading from the lip, a across it
        private static void World(in Structure c, double a, double t, out double x, out double z)
        {
            double yaw = c.Yaw * Math.PI / 180.0;
            x = c.X + Math.Sin(yaw) * t + Math.Cos(yaw) * a;
            z = c.Z + Math.Cos(yaw) * t - Math.Sin(yaw) * a;
        }

        private static void Local(in Structure c, double x, double z, out double a, out double t)
        {
            double yaw = c.Yaw * Math.PI / 180.0;
            double ex = x - c.X, ez = z - c.Z;
            t = ex * Math.Sin(yaw) + ez * Math.Cos(yaw);
            a = ex * Math.Cos(yaw) - ez * Math.Sin(yaw);
        }

        private const double BodyTop = -(StructureLayout.CabinZLip + StructureLayout.CabinRunUp);
        private const double BodyHalf = StructureLayout.CabinBodyHalfWidth + StructureLayout.CabinBodyMargin;

        // The ground a cabin reserves above its lip: from CabinRunUp above the entry to the lip
        private static bool InCabinBody(in Structure c, double x, double z, double grow = 0)
        {
            Local(c, x, z, out double a, out double t);
            return t >= BodyTop - grow && t <= grow && Math.Abs(a) <= BodyHalf + grow;
        }

        // The landing fan: from the lip, CabinAfter long, widening as it goes
        private static bool InCabinFan(in Structure c, double x, double z, double grow = 0)
        {
            Local(c, x, z, out double a, out double t);
            return t >= -grow && t <= StructureLayout.CabinAfter + grow
                && Math.Abs(a) <= StructureLayout.CabinFanNearHalf + StructureLayout.CabinFanSpread * Math.Max(0, t) + grow;
        }

        // Grid points over a cabin's body (or the drift's landing strip), in its own frame
        private static IEnumerable<(double x, double z)> CabinGrid(Structure c, double a0, double a1, double t0, double t1, double step)
        {
            for (double t = t0; t <= t1 + 1e-9; t += step)
            {
                for (double a = a0; a <= a1 + 1e-9; a += step)
                {
                    World(c, a, t, out double x, out double z);
                    yield return (x, z);
                }
            }
        }

        private static IEnumerable<(double x, double z)> Grid(double minX, double minZ, double maxX, double maxZ, double step)
        {
            for (double z = minZ; z <= maxZ + 1e-9; z += step)
            {
                for (double x = minX; x <= maxX + 1e-9; x += step)
                {
                    yield return (x, z);
                }
            }
        }

        private static IEnumerable<(double x, double z)> LodgeFootprint(Structure l, double grow, double step)
        {
            return Grid(l.X - StructureLayout.LodgeHalfAcross - grow, l.Z - StructureLayout.LodgeHalfAlong - grow,
                l.X + StructureLayout.LodgeHalfAcross + grow, l.Z + StructureLayout.LodgeHalfAlong + grow, step);
        }

        // The run's centre line beside a lodge
        private static double RunCentre(int seed, Structure lodge, double z)
        {
            return RunLayout.CentreX(seed, lodge.CellA, z);
        }

        private static bool IsGroomed(RunKind kind)
        {
            return kind == RunKind.Open || kind == RunKind.Fenced || kind == RunKind.Lit;
        }

        private static bool OnTreeRun(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return RunLayout.ClearsTrees(seed, s, x, z)
                && RunLayout.KindOf(seed, s, RunLayout.TrackOf(x), RunLayout.SegmentOf(z)) == RunKind.TreeRun;
        }

        private static double Distance(Structure a, Structure b)
        {
            double dx = a.X - b.X, dz = a.Z - b.Z;
            return Math.Sqrt(dx * dx + dz * dz);
        }

        // True when no structure stands within reach of (x, z) (looked for beyond the test
        // mountain's edges too)
        private static bool NothingWithin(int seed, double x, double z, double reach)
        {
            var near = new List<Structure>();
            double r = reach + 2 * StructureLayout.CabinZLip;
            StructureLayout.StructuresInRect(seed, Settings, x - r, z - r, x + r, z + r, near);
            return near.All(o => Math.Sqrt((o.X - x) * (o.X - x) + (o.Z - z) * (o.Z - z)) > reach);
        }

        // True when no structure but this one stands within reach of it (looked for beyond the
        // test mountain's edges too)
        private static bool Alone(int seed, Structure s, double reach)
        {
            var near = new List<Structure>();
            double r = reach + 2 * StructureLayout.CabinZLip;
            StructureLayout.StructuresInRect(seed, Settings, s.X - r, s.Z - r, s.X + r, s.Z + r, near);
            return near.All(o => Key(o) == Key(s) || Distance(o, s) > reach);
        }

        #endregion

        [Test]
        public void Mountain_HasCabinsAndLodges()
        {
            foreach (int seed in Seeds)
            {
                List<Structure> all = Mountain(seed);
                int cabins = all.Count(s => s.Kind == StructureKind.Cabin);
                int lodges = all.Count(s => s.Kind == StructureKind.Lodge);
                Assert.Greater(cabins, 20, $"seed {seed}: cabins");
                Assert.Greater(lodges, 20, $"seed {seed}: lodges");

                foreach (Structure s in all)
                {
                    Assert.That(s.Variant, Is.InRange(0, StructureLayout.Variants - 1), Key(s));
                    Assert.IsFalse(double.IsNaN(s.X) || double.IsNaN(s.Z) || float.IsNaN(s.Yaw), Key(s));
                }
            }
        }

        [Test]
        public void Placement_IsDeterministic()
        {
            int n = 0;
            foreach (int seed in Seeds)
            {
                List<string> first = Mountain(seed).Select(Key).OrderBy(k => k, StringComparer.Ordinal).ToList();

                // The same seed again, worked out afresh and asked for in the opposite order
                TerrainFeatureSettings s = Fresh(++n);
                var again = new List<Structure>();
                for (int cz = Rows - 1; cz >= 0; cz--)
                {
                    for (int cx = ColumnsEachSide; cx >= -ColumnsEachSide; cx--)
                    {
                        double minX = cx * Chunk - Chunk * 0.5, minZ = cz * Chunk - Chunk * 0.5;
                        StructureLayout.StructuresInRect(seed, s, minX, minZ, minX + Chunk, minZ + Chunk, again);
                    }
                }
                CollectionAssert.AreEqual(first, again.Select(Key).OrderBy(k => k, StringComparer.Ordinal).ToList(), $"seed {seed}");

                // And cell by cell
                foreach (Structure st in Mountain(seed))
                {
                    Structure got;
                    bool found = st.Kind == StructureKind.Cabin
                        ? StructureLayout.TryGetCabin(seed, Fresh(++n), st.CellA, st.CellB, out got)
                        : StructureLayout.TryGetLodge(seed, Fresh(++n), st.CellA, st.CellB, out got);
                    Assert.IsTrue(found, Key(st));
                    Assert.AreEqual(Key(st), Key(got));
                }
            }
        }

        [Test]
        public void Placement_IsTheSameFromManyThreads()
        {
            const int seed = 42;
            TerrainFeatureSettings s = Fresh(101);
            int chunks = (2 * ColumnsEachSide + 1) * Rows;
            var found = new List<Structure>[chunks];
            var reserved = new int[chunks];
            Parallel.For(0, chunks, k =>
            {
                int cz = k / (2 * ColumnsEachSide + 1);
                int cx = k % (2 * ColumnsEachSide + 1) - ColumnsEachSide;
                double minX = cx * Chunk - Chunk * 0.5, minZ = cz * Chunk - Chunk * 0.5;
                var list = new List<Structure>();
                StructureLayout.StructuresInRect(seed, s, minX, minZ, minX + Chunk, minZ + Chunk, list);
                found[k] = list;
                for (double z = minZ; z < minZ + Chunk; z += 16)
                {
                    for (double x = minX; x < minX + Chunk; x += 16)
                    {
                        if (StructureLayout.IsReserved(seed, s, x, z)) reserved[k]++;
                    }
                }
            });

            CollectionAssert.AreEquivalent(Mountain(seed).Select(Key).ToList(), found.SelectMany(l => l).Select(Key).ToList());
            for (int k = 0; k < chunks; k++)
            {
                int cz = k / (2 * ColumnsEachSide + 1);
                int cx = k % (2 * ColumnsEachSide + 1) - ColumnsEachSide;
                double minX = cx * Chunk - Chunk * 0.5, minZ = cz * Chunk - Chunk * 0.5;
                int count = 0;
                for (double z = minZ; z < minZ + Chunk; z += 16)
                {
                    for (double x = minX; x < minX + Chunk; x += 16)
                    {
                        if (StructureLayout.IsReserved(seed, Settings, x, z)) count++;
                    }
                }
                Assert.AreEqual(count, reserved[k], $"chunk ({cx}, {cz})");
            }
        }

        [Test]
        public void Disabled_PlacesNothing_AndLeavesTheTerrainsAnswers()
        {
            var off = new TerrainFeatureSettings { Structures = false };
            var allOff = new TerrainFeatureSettings { Enabled = false };
            foreach (TerrainFeatureSettings s in new[] { off, allOff, null })
            {
                foreach (int seed in Seeds)
                {
                    var list = new List<Structure>();
                    Assert.AreEqual(0, StructureLayout.StructuresInRect(seed, s, MinX, MinZ, MaxX, MaxZ, list));
                    Assert.AreEqual(0, list.Count);

                    foreach (Structure st in Mountain(seed))
                    {
                        Assert.IsFalse(st.Kind == StructureKind.Cabin
                            ? StructureLayout.TryGetCabin(seed, s, st.CellA, st.CellB, out _)
                            : StructureLayout.TryGetLodge(seed, s, st.CellA, st.CellB, out _), Key(st));

                        for (int k = 0; k < 40; k++)
                        {
                            double x = st.X + (TerrainFeatures.U01(seed, k, 1, 7) - 0.5) * 120;
                            double z = st.Z + (TerrainFeatures.U01(seed, k, 2, 7) - 0.5) * 120;
                            Assert.IsFalse(StructureLayout.IsReserved(seed, s, x, z));
                            Assert.IsFalse(StructureLayout.BlocksPark(seed, s, x, z));
                            Assert.IsFalse(StructureLayout.Blocks(seed, s, x, z));
                            Assert.AreEqual(1.0, StructureLayout.ReliefKeep(seed, s, x, z));
                            if (s == null) continue;
                            Assert.AreEqual(TerrainFeatures.IsReservedByTerrain(seed, s, x, z), TerrainFeatures.IsReserved(seed, s, x, z));
                            Assert.AreEqual(TerrainFeatures.BlocksParkByTerrain(seed, s, x, z), TerrainFeatures.BlocksPark(seed, s, x, z));
                        }
                    }
                }
            }
        }

        [Test]
        public void SpawnAndStartLane_StayClear()
        {
            foreach (int seed in Seeds)
            {
                for (double x = -2000; x <= 2000; x += 25)
                {
                    for (double z = -500; z <= 319; z += 7)
                    {
                        Assert.IsFalse(StructureLayout.IsReserved(seed, Settings, x, z), $"reserved at ({x}, {z})");
                        Assert.IsFalse(StructureLayout.BlocksPark(seed, Settings, x, z), $"blocks park at ({x}, {z})");
                        Assert.AreEqual(1.0, StructureLayout.ReliefKeep(seed, Settings, x, z), $"keep at ({x}, {z})");
                    }
                }

                // Every solid keeps out of the spawn and the start lane (its ground reaches no
                // nearer than its solids, so this holds for the whole structure)
                foreach (Structure st in Mountain(seed))
                {
                    double x, z, r;
                    if (st.Kind == StructureKind.Lodge)
                    {
                        x = st.X;
                        z = st.Z;
                        r = Math.Sqrt(StructureLayout.LodgeHalfAcross * StructureLayout.LodgeHalfAcross
                            + StructureLayout.LodgeHalfAlong * StructureLayout.LodgeHalfAlong);
                    }
                    else
                    {
                        World(st, 0, StructureLayout.CabinEave * 0.5, out x, out z);
                        r = Math.Sqrt(StructureLayout.CabinEave * StructureLayout.CabinEave * 0.25
                            + StructureLayout.CabinRoofHalfWidth * StructureLayout.CabinRoofHalfWidth);
                    }
                    Assert.GreaterOrEqual(z - r, PropLayout.SpawnZ, Key(st));
                    if (z - r < PropLayout.StartLaneZ) Assert.GreaterOrEqual(Math.Abs(x), PropLayout.StartLaneHalfWidth + r, Key(st));
                }
            }
        }

        [Test]
        public void Structures_KeepOffTheTerrainsFeatures()
        {
            foreach (int seed in Seeds)
            {
                foreach (Structure st in Mountain(seed))
                {
                    if (st.Kind == StructureKind.Cabin)
                    {
                        // The body: off the runs, the chutes' floors, the drops' and cliffs' fans, the ice
                        foreach ((double x, double z) in CabinGrid(st, -BodyHalf, BodyHalf, BodyTop, 0, 1))
                        {
                            string at = $"{Key(st)} body at ({x:F1}, {z:F1})";
                            Assert.IsFalse(RunLayout.ClearsTrees(seed, Settings, x, z), at + ": run");
                            Assert.IsFalse(TerrainFeatures.IsReservedByTerrain(seed, Settings, x, z), at + ": terrain's");
                            Assert.AreEqual(0.0, GlacierLayout.IceAmount(seed, Settings, z), at + ": ice");
                            Assert.IsFalse(GlacierLayout.NearCrevasse(seed, Settings, x, z, GlacierLayout.KeepOut), at + ": crevasse");
                        }

                        // The landing strip: off the chutes' floors, the drops' and cliffs' fans and the tree runs
                        double half = StructureLayout.CabinBodyHalfWidth;
                        foreach ((double x, double z) in CabinGrid(st, -half, half, 0, StructureLayout.CabinAfter, 1))
                        {
                            string at = $"{Key(st)} landing at ({x:F1}, {z:F1})";
                            Assert.IsFalse(TerrainFeatures.IsReservedByTerrain(seed, Settings, x, z), at + ": terrain's");
                            Assert.IsFalse(OnTreeRun(seed, Settings, x, z), at + ": tree run");
                        }
                    }
                    else
                    {
                        foreach ((double x, double z) in LodgeFootprint(st, 0, 0.5))
                        {
                            string at = $"{Key(st)} footprint at ({x:F1}, {z:F1})";
                            Assert.IsFalse(RunLayout.ClearsTrees(seed, Settings, x, z), at + ": run");
                            Assert.IsFalse(TerrainFeatures.IsReservedByTerrain(seed, Settings, x, z), at + ": terrain's");
                            Assert.AreEqual(0.0, GlacierLayout.IceAmount(seed, Settings, z), at + ": ice");
                            Assert.IsFalse(GlacierLayout.NearCrevasse(seed, Settings, x, z, GlacierLayout.KeepOut), at + ": crevasse");
                            Assert.IsFalse(GlacierLayout.BlocksFeatures(Settings, z), at + ": glacier margin");
                        }
                    }
                }
            }
        }

        [Test]
        public void Cabins_StayInsideTheirCellsAndRows()
        {
            foreach (int seed in Seeds)
            {
                foreach (Structure c in Mountain(seed).Where(s => s.Kind == StructureKind.Cabin))
                {
                    double top = c.CellB * StructureLayout.CabinCellZ;
                    double bottom = top + StructureLayout.CabinCellZ;
                    Assert.GreaterOrEqual(top, StructureLayout.CabinStartZ, Key(c));
                    Assert.LessOrEqual(Math.Abs(c.X - c.CellA * StructureLayout.CabinCellX), StructureLayout.CabinSpread + 1e-9, Key(c));
                    Assert.LessOrEqual(Math.Abs(c.Yaw), StructureLayout.CabinMaxYaw, Key(c));
                    Assert.AreEqual(0, c.Side, Key(c));

                    // The run-up's and the landing fan's corners stay inside the row, and the fan
                    // ends by CabinEndZ
                    double far = StructureLayout.CabinFanFarHalf;
                    var corners = new[]
                    {
                        (-BodyHalf, BodyTop), (BodyHalf, BodyTop), (-BodyHalf, 0.0), (BodyHalf, 0.0),
                        (-far, StructureLayout.CabinAfter), (far, StructureLayout.CabinAfter)
                    };
                    foreach ((double a, double t) in corners)
                    {
                        World(c, a, t, out _, out double z);
                        Assert.GreaterOrEqual(z, top + StructureLayout.CabinRowMargin - 1e-9, $"{Key(c)} corner ({a}, {t})");
                        Assert.LessOrEqual(z, bottom - StructureLayout.CabinRowMargin + 1e-9, $"{Key(c)} corner ({a}, {t})");
                        Assert.LessOrEqual(z, StructureLayout.CabinEndZ, $"{Key(c)} corner ({a}, {t})");
                    }

                    // The entry is the lip moved back along the heading
                    StructureLayout.CabinEntry(c, out double ex, out double ez);
                    World(c, 0, -StructureLayout.CabinZLip, out double wx, out double wz);
                    Assert.AreEqual(wx, ex, 1e-9, Key(c));
                    Assert.AreEqual(wz, ez, 1e-9, Key(c));
                }
            }
        }

        [Test]
        public void Lodges_StandBesideGroomedRuns()
        {
            foreach (int seed in Seeds)
            {
                foreach (Structure l in Mountain(seed).Where(s => s.Kind == StructureKind.Lodge))
                {
                    int segment = RunLayout.SegmentOf(l.Z);
                    double top = segment * RunLayout.SegmentLength;
                    Assert.AreEqual(l.CellB, (int)Math.Floor(segment / (double)StructureLayout.LodgeCellSegments), Key(l));
                    Assert.IsTrue(IsGroomed(RunLayout.KindOf(seed, Settings, l.CellA, segment)), Key(l));
                    Assert.GreaterOrEqual(l.Z, top + StructureLayout.LodgeTopGap, Key(l));
                    Assert.LessOrEqual(l.Z, top + RunLayout.SegmentLength - StructureLayout.LodgeBottomGap, Key(l));

                    // The deck edge LodgeNear from the run's centre line, on the side it says, facing it
                    double centre = RunCentre(seed, l, l.Z);
                    Assert.AreEqual(Math.Sign(l.X - centre), l.Side, Key(l));
                    Assert.AreEqual(l.Side > 0 ? -90f : 90f, l.Yaw, Key(l));
                    Assert.GreaterOrEqual(Math.Abs(l.X - centre) - StructureLayout.LodgeHalfAcross, StructureLayout.LodgeNear - 1e-9, Key(l));

                    // The run wanders a little along the footprint, never onto it
                    for (double z = l.Z - StructureLayout.LodgeHalfAlong; z <= l.Z + StructureLayout.LodgeHalfAlong; z += 0.5)
                    {
                        double edge = Math.Abs(l.X - RunCentre(seed, l, z)) - StructureLayout.LodgeHalfAcross;
                        Assert.Greater(edge, RunLayout.HalfWidth + RunLayout.TreeClearance + 2, $"{Key(l)} at z {z}");
                    }
                }
            }
        }

        [Test]
        public void EachStructure_HasOneOwner()
        {
            foreach (int seed in Seeds)
            {
                var whole = new List<Structure>();
                StructureLayout.StructuresInRect(seed, Settings, MinX, MinZ, MaxX, MaxZ, whole);
                List<string> byChunk = Mountain(seed).Select(Key).ToList();
                Assert.AreEqual(byChunk.Count, byChunk.Distinct().Count(), $"seed {seed}: a structure in two chunks");
                CollectionAssert.AreEquivalent(whole.Select(Key).ToList(), byChunk, $"seed {seed}");

                // A cabin belongs to the chunk holding its entry, a lodge to the one holding its centre
                for (int cz = 0; cz < Rows; cz++)
                {
                    for (int cx = -ColumnsEachSide; cx <= ColumnsEachSide; cx++)
                    {
                        double minX = cx * Chunk - Chunk * 0.5, minZ = cz * Chunk - Chunk * 0.5;
                        var list = new List<Structure>();
                        StructureLayout.StructuresInRect(seed, Settings, minX, minZ, minX + Chunk, minZ + Chunk, list);
                        foreach (Structure st in list)
                        {
                            double x = st.X, z = st.Z;
                            if (st.Kind == StructureKind.Cabin) StructureLayout.CabinEntry(st, out x, out z);
                            Assert.IsTrue(x >= minX && x < minX + Chunk && z >= minZ && z < minZ + Chunk, $"{Key(st)} in chunk ({cx}, {cz})");
                        }
                    }
                }
            }
        }

        [Test]
        public void Structures_KeepTheirDistance()
        {
            foreach (int seed in Seeds)
            {
                List<Structure> all = Mountain(seed);
                List<Structure> cabins = all.Where(s => s.Kind == StructureKind.Cabin).ToList();
                List<Structure> lodges = all.Where(s => s.Kind == StructureKind.Lodge).ToList();

                for (int a = 0; a < lodges.Count; a++)
                {
                    for (int b = a + 1; b < lodges.Count; b++)
                    {
                        Assert.GreaterOrEqual(Distance(lodges[a], lodges[b]), StructureLayout.LodgeSpacing, $"{Key(lodges[a])} and {Key(lodges[b])}");
                    }
                }

                for (int a = 0; a < cabins.Count; a++)
                {
                    for (int b = 0; b < cabins.Count; b++)
                    {
                        if (a == b) continue;
                        Structure c = cabins[a], o = cabins[b];
                        if (a < b) Assert.GreaterOrEqual(Distance(c, o), StructureLayout.CabinSpacing, $"{Key(c)} and {Key(o)}");
                        if (Distance(c, o) > 400) continue;

                        // Neither stands in the other's landing fan
                        foreach ((double x, double z) in CabinGrid(o, -BodyHalf, BodyHalf, BodyTop, 0, 2))
                        {
                            Assert.IsFalse(InCabinFan(c, x, z), $"{Key(o)} body in the fan of {Key(c)} at ({x:F1}, {z:F1})");
                        }
                    }
                }

                // No lodge within LodgeCabinMargin of a cabin's body or landing fan
                foreach (Structure l in lodges)
                {
                    foreach (Structure c in cabins)
                    {
                        if (Distance(l, c) > 300) continue;
                        foreach ((double x, double z) in LodgeFootprint(l, StructureLayout.LodgeCabinMargin, 0.5))
                        {
                            Assert.IsFalse(InCabinBody(c, x, z) || InCabinFan(c, x, z), $"{Key(l)} near {Key(c)} at ({x:F1}, {z:F1})");
                        }
                    }
                }
            }
        }

        [Test]
        public void Cadence_MeetsTheFloors()
        {
            foreach (int seed in Seeds)
            {
                List<Structure> all = Mountain(seed);
                int lines = 0, minLodges = int.MaxValue, minCabins = int.MaxValue;
                double sumLodges = 0, sumCabins = 0, longestGap = 0;
                for (double x0 = -600; x0 <= 600; x0 += 24)
                {
                    List<Structure> near = all.Where(s => Math.Abs(s.X - x0) <= 150).ToList();
                    int lodges = near.Count(s => s.Kind == StructureKind.Lodge && s.Z >= 0 && s.Z <= 8800);
                    int cabins = near.Count(s => s.Kind == StructureKind.Cabin && s.Z >= 3000 && s.Z <= 8800);
                    lines++;
                    sumLodges += lodges;
                    sumCabins += cabins;
                    minLodges = Math.Min(minLodges, lodges);
                    minCabins = Math.Min(minCabins, cabins);

                    List<double> zs = near.Where(s => s.Z <= 8800).Select(s => s.Z).OrderBy(z => z).ToList();
                    for (int k = 1; k < zs.Count; k++) longestGap = Math.Max(longestGap, zs[k] - zs[k - 1]);

                    Assert.GreaterOrEqual(lodges, 3, $"seed {seed}: lodges along the line x = {x0}");
                    Assert.GreaterOrEqual(cabins, 3, $"seed {seed}: cabins along the line x = {x0}");
                }

                // The rule set's simulation measured the mean line: 5.6-6.7 lodges, 6.2-7.4 cabins
                Assert.GreaterOrEqual(sumLodges / lines, 5, $"seed {seed}: lodges along the mean line");
                Assert.GreaterOrEqual(sumCabins / lines, 5, $"seed {seed}: cabins along the mean line");

                int tracks = 0, lodgesOnTracks = 0;
                for (int track = RunLayout.TrackOf(MinX); track <= RunLayout.TrackOf(MaxX - 1); track++)
                {
                    if (RunLayout.BaseX(track) < MinX || RunLayout.BaseX(track) >= MaxX) continue;
                    tracks++;
                    lodgesOnTracks += all.Count(s => s.Kind == StructureKind.Lodge && s.CellA == track);
                }
                int lanes = 0, cabinsInLanes = 0;
                for (int lane = -ColumnsEachSide; lane <= ColumnsEachSide; lane++)
                {
                    lanes++;
                    cabinsInLanes += all.Count(s => s.Kind == StructureKind.Cabin && s.CellA == lane);
                }
                TestContext.WriteLine($"seed {seed}: {lodgesOnTracks / (tracks * 8.8):F2} lodges per track-km, "
                    + $"{cabinsInLanes / (lanes * 14 * StructureLayout.CabinCellZ / 1000):F2} cabins per lane-km; a +-150 m line sees "
                    + $"{sumLodges / lines:F1} lodges (fewest {minLodges}) and {sumCabins / lines:F1} cabins (fewest {minCabins}); "
                    + $"longest gap {longestGap:F0} m");
            }
        }

        [Test]
        public void Salts_AreUniqueAndInTheirBlock()
        {
            List<FieldInfo> salts = typeof(StructureLayout).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.IsLiteral && f.FieldType == typeof(int) && f.Name.StartsWith("Salt", StringComparison.Ordinal))
                .ToList();
            List<int> values = salts.Select(f => (int)f.GetRawConstantValue()).ToList();
            Assert.AreEqual(9, values.Count);
            Assert.AreEqual(values.Count, values.Distinct().Count(), "a salt used twice");
            foreach (int v in values) Assert.That(v, Is.InRange(91, 99));

            // Nothing else in the game claims the block
            foreach (Type type in typeof(StructureLayout).Assembly.GetTypes())
            {
                if (type == typeof(StructureLayout)) continue;
                foreach (FieldInfo f in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
                {
                    if (!f.IsLiteral || f.FieldType != typeof(int) || !f.Name.StartsWith("Salt", StringComparison.Ordinal)) continue;
                    int v = (int)f.GetRawConstantValue();
                    Assert.IsFalse(v >= 91 && v <= 99, $"{type.Name}.{f.Name} = {v} is in the structures' block");
                }
            }
        }

        [Test]
        public void IsReserved_FollowsTheShapes()
        {
            foreach (int seed in Seeds)
            {
                int cabins = 0, lodges = 0;
                foreach (Structure st in Mountain(seed))
                {
                    if (!Alone(seed, st, 260)) continue;
                    if (st.Kind == StructureKind.Cabin) cabins++;
                    else lodges++;

                    if (st.Kind == StructureKind.Lodge)
                    {
                        // The run's side stops at the deck edge; the margin round the rest
                        double runSide = st.X - st.Side * StructureLayout.LodgeHalfAcross;
                        double farSide = st.X + st.Side * StructureLayout.LodgeHalfAcross;
                        Assert.IsTrue(StructureLayout.IsReserved(seed, Settings, runSide + st.Side * 0.2, st.Z), Key(st));
                        Assert.IsFalse(StructureLayout.IsReserved(seed, Settings, runSide - st.Side * 0.2, st.Z), Key(st));
                        Assert.IsTrue(StructureLayout.IsReserved(seed, Settings, farSide + st.Side * (StructureLayout.LodgeReserveMargin - 0.2), st.Z), Key(st));
                        Assert.IsFalse(StructureLayout.IsReserved(seed, Settings, farSide + st.Side * (StructureLayout.LodgeReserveMargin + 0.2), st.Z), Key(st));
                        double along = StructureLayout.LodgeHalfAlong + StructureLayout.LodgeReserveMargin;
                        Assert.IsTrue(StructureLayout.IsReserved(seed, Settings, st.X, st.Z + along - 0.2), Key(st));
                        Assert.IsFalse(StructureLayout.IsReserved(seed, Settings, st.X, st.Z + along + 0.2), Key(st));
                        Assert.IsTrue(StructureLayout.IsReserved(seed, Settings, st.X, st.Z - along + 0.2), Key(st));
                        Assert.IsFalse(StructureLayout.IsReserved(seed, Settings, st.X, st.Z - along - 0.2), Key(st));
                    }
                    else
                    {
                        var inside = new[] { (0.0, BodyTop + 0.2), (BodyHalf - 0.2, -5.0), (-BodyHalf + 0.2, -5.0), (0.0, StructureLayout.CabinAfter - 0.2), (36.8, 50.0), (-36.8, 50.0) };
                        var outside = new[] { (0.0, BodyTop - 0.2), (BodyHalf + 0.2, -5.0), (-BodyHalf - 0.2, -5.0), (0.0, StructureLayout.CabinAfter + 0.2), (37.2, 50.0), (-37.2, 50.0) };
                        foreach ((double a, double t) in inside)
                        {
                            World(st, a, t, out double x, out double z);
                            Assert.IsTrue(StructureLayout.IsReserved(seed, Settings, x, z), $"{Key(st)} at ({a}, {t})");
                        }
                        foreach ((double a, double t) in outside)
                        {
                            World(st, a, t, out double x, out double z);
                            Assert.IsFalse(StructureLayout.IsReserved(seed, Settings, x, z), $"{Key(st)} at ({a}, {t})");
                        }
                    }
                }

                // Enough of each stand alone for the shapes to be checked
                Assert.Greater(cabins, 4, $"seed {seed}: cabins checked");
                Assert.Greater(lodges, 4, $"seed {seed}: lodges checked");
            }
        }

        [Test]
        public void BlocksAndBlocksPark_FitAroundTheReservedGround()
        {
            foreach (int seed in Seeds)
            {
                int margins = 0;
                foreach (Structure st in Mountain(seed))
                {
                    double reach = st.Kind == StructureKind.Lodge ? 40 : 120;
                    foreach ((double x, double z) in Grid(st.X - reach, st.Z - reach, st.X + reach, st.Z + reach, 1.5))
                    {
                        bool reserved = StructureLayout.IsReserved(seed, Settings, x, z);
                        if (StructureLayout.Blocks(seed, Settings, x, z)) Assert.IsTrue(reserved, $"{Key(st)}: solid off the reserved ground at ({x:F1}, {z:F1})");
                        if (reserved) Assert.IsTrue(StructureLayout.BlocksPark(seed, Settings, x, z), $"{Key(st)}: park line on reserved ground at ({x:F1}, {z:F1})");
                    }

                    if (st.Kind == StructureKind.Lodge)
                    {
                        Assert.IsTrue(StructureLayout.Blocks(seed, Settings, st.X, st.Z), Key(st));
                        Assert.IsTrue(StructureLayout.Blocks(seed, Settings, st.X + StructureLayout.LodgeHalfAcross - 0.2, st.Z + StructureLayout.LodgeHalfAlong - 0.2), Key(st));
                        Assert.IsFalse(StructureLayout.Blocks(seed, Settings, st.X + StructureLayout.LodgeHalfAcross + 0.2, st.Z), Key(st));
                        if (!Alone(seed, st, 200)) continue;
                        margins++;

                        // Park lines keep LodgeParkMargin off the footprint all round
                        double across = StructureLayout.LodgeHalfAcross + StructureLayout.LodgeParkMargin;
                        double along = StructureLayout.LodgeHalfAlong + StructureLayout.LodgeParkMargin;
                        foreach (int side in new[] { -1, 1 })
                        {
                            Assert.IsTrue(StructureLayout.BlocksPark(seed, Settings, st.X + side * (across - 0.2), st.Z), Key(st));
                            Assert.IsFalse(StructureLayout.BlocksPark(seed, Settings, st.X + side * (across + 0.2), st.Z), Key(st));
                            Assert.IsTrue(StructureLayout.BlocksPark(seed, Settings, st.X, st.Z + side * (along - 0.2)), Key(st));
                            Assert.IsFalse(StructureLayout.BlocksPark(seed, Settings, st.X, st.Z + side * (along + 0.2)), Key(st));
                        }
                    }
                    else
                    {
                        // The walls stand under the downhill roof: from the lip to the eave
                        var solid = new[] { (0.0, 0.2), (0.0, StructureLayout.CabinEave - 0.2), (StructureLayout.CabinRoofHalfWidth - 0.2, 1.5), (-StructureLayout.CabinRoofHalfWidth + 0.2, 1.5) };
                        var open = new[] { (0.0, -0.2), (0.0, -5.0), (0.0, StructureLayout.CabinEave + 0.2), (StructureLayout.CabinRoofHalfWidth + 0.2, 1.5), (-StructureLayout.CabinRoofHalfWidth - 0.2, 1.5) };
                        foreach ((double a, double t) in solid)
                        {
                            World(st, a, t, out double x, out double z);
                            Assert.IsTrue(StructureLayout.Blocks(seed, Settings, x, z), $"{Key(st)} at ({a}, {t})");
                        }
                        foreach ((double a, double t) in open)
                        {
                            World(st, a, t, out double x, out double z);
                            Assert.IsFalse(StructureLayout.Blocks(seed, Settings, x, z), $"{Key(st)} at ({a}, {t})");
                        }
                    }
                }
                Assert.Greater(margins, 4, $"seed {seed}: lodges whose park margins were checked");
            }
        }

        [Test]
        public void ReliefKeep_IsZeroOnReservedGround_AndRisesToOne()
        {
            foreach (int seed in Seeds)
            {
                int ones = 0;
                foreach (Structure st in Mountain(seed))
                {
                    double reachX = st.Kind == StructureKind.Lodge ? 80 : 200;
                    double reachZ = st.Kind == StructureKind.Lodge ? 130 : 230;
                    foreach ((double x, double z) in Grid(st.X - reachX, st.Z - reachZ, st.X + reachX, st.Z + reachZ, 3.7))
                    {
                        double keep = StructureLayout.ReliefKeep(seed, Settings, x, z);
                        Assert.That(keep, Is.InRange(0.0, 1.0), $"({x}, {z})");
                        if (StructureLayout.IsReserved(seed, Settings, x, z)) Assert.AreEqual(0.0, keep, $"{Key(st)} reserved at ({x:F1}, {z:F1})");
                    }

                    // Out of every structure's reach (a cabin's keep ends within 210 m of its lip),
                    // the keep is exactly 1
                    foreach ((double x, double z) in new[] { (st.X - 260, st.Z), (st.X + 260, st.Z), (st.X, st.Z - 260), (st.X, st.Z + 260) })
                    {
                        if (!NothingWithin(seed, x, z, 230)) continue;
                        ones++;
                        Assert.AreEqual(1.0, StructureLayout.ReliefKeep(seed, Settings, x, z), $"{Key(st)}: ({x:F1}, {z:F1})");
                    }
                }
                Assert.Greater(ones, 10, $"seed {seed}: points out of reach checked");
            }
        }

        [Test]
        public void ReliefKeep_ChangesNoFasterThanItsRamps()
        {
            const double h = 0.5;
            double maxX = 1.5 / StructureLayout.KeepAcross;
            double maxZ = 1.5 / StructureLayout.KeepAlong;
            foreach (int seed in Seeds)
            {
                double steepestX = 0, steepestZ = 0;
                foreach (Structure st in Mountain(seed))
                {
                    double reachX = st.Kind == StructureKind.Lodge ? 80 : 200;
                    double reachZ = st.Kind == StructureKind.Lodge ? 130 : 230;
                    foreach ((double x, double z) in Grid(st.X - reachX, st.Z - reachZ, st.X + reachX, st.Z + reachZ, 4.7))
                    {
                        double k = StructureLayout.ReliefKeep(seed, Settings, x, z);
                        double dx = Math.Abs(StructureLayout.ReliefKeep(seed, Settings, x + h, z) - k) / h;
                        double dz = Math.Abs(StructureLayout.ReliefKeep(seed, Settings, x, z + h) - k) / h;
                        steepestX = Math.Max(steepestX, dx);
                        steepestZ = Math.Max(steepestZ, dz);
                        Assert.LessOrEqual(dx, maxX * (1 + 1e-6), $"{Key(st)}: across at ({x:F1}, {z:F1})");
                        Assert.LessOrEqual(dz, maxZ * (1 + 1e-6), $"{Key(st)}: along at ({x:F1}, {z:F1})");
                    }
                }

                // The keep does fall: steepest close to its bound
                Assert.Greater(steepestX, maxX * 0.8, $"seed {seed}");
                Assert.Greater(steepestZ, maxZ * 0.8, $"seed {seed}");
            }
        }

        [Test]
        public void Questions_NeverThrow_OnOddInput()
        {
            double[] odd = { double.NaN, double.PositiveInfinity, double.NegativeInfinity, 1e300, -1e300 };
            foreach (double v in odd)
            {
                Assert.IsFalse(StructureLayout.IsReserved(42, Settings, v, 5000));
                Assert.IsFalse(StructureLayout.IsReserved(42, Settings, 0, v));
                Assert.IsFalse(StructureLayout.BlocksPark(42, Settings, v, v));
                Assert.IsFalse(StructureLayout.Blocks(42, Settings, v, 5000));
                Assert.AreEqual(1.0, StructureLayout.ReliefKeep(42, Settings, 0, v));
                Assert.DoesNotThrow(() => StructureLayout.StructuresInRect(42, Settings, v, 0, 256, 256, new List<Structure>()));
                Assert.DoesNotThrow(() => StructureLayout.StructuresInRect(42, Settings, 0, 0, 256, v, new List<Structure>()));
            }
            Assert.AreEqual(0, StructureLayout.StructuresInRect(42, Settings, double.NaN, 3000, 256, 3256, new List<Structure>()));
            Assert.AreEqual(0, StructureLayout.StructuresInRect(42, Settings, 0, 3000, 256, 3256, null));
        }
    }
}
