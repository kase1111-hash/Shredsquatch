using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The way down with every fence and rail solid: riders sent down the whole mountain and the first
    /// cycle of sections, who may turn at most 45 degrees off straight down and never hop, get to every
    /// place there is and are never shut in, and the runs, the slaloms' gates and the ways onto the runs are open.
    /// </summary>
    [TestFixture]
    public class FenceWaysTests
    {
        private static readonly int[] Seeds = { 42, 2026 };
        private const float ChunkSize = 256f;
        private const double Side = 896;

        // A body's radius and half a thin fence, with a little over
        private const double Body = 0.65;

        private struct Wall
        {
            public double X0, Z0, X1, Z1, Half;
            public bool Rail;
        }

        private static readonly Dictionary<int, List<Wall>> Known = new Dictionary<int, List<Wall>>();

        private static double Bottom => CourseMap.HighCountryZ + CourseMap.CycleLength;

        // Every solid fence and long rail down to the end of the first cycle, all their length taken as solid
        private static List<Wall> Walls(int seed)
        {
            if (Known.TryGetValue(seed, out List<Wall> walls)) return walls;
            walls = new List<Wall>();
            var s = new TerrainFeatureSettings();
            var posts = new List<RunLiningArt.Post>();
            var items = new List<GroundItemsLayout.Item>();
            int across = (int)(Side / ChunkSize) + 1;
            for (int cz = 0; cz <= (int)(Bottom / ChunkSize); cz++)
            {
                for (int cx = -across; cx <= across; cx++)
                {
                    double ox = cx * (double)ChunkSize, oz = cz * (double)ChunkSize;
                    posts.Clear();
                    RunLiningArt.Plan(seed, s, cx, cz, ChunkSize, (x, z) => TerrainFeatures.IsReserved(seed, s, ox + x, oz + z), posts);
                    foreach (RunLiningArt.Post p in posts)
                    {
                        if (p.Kind == RunLiningArt.PostKind.Fence && p.Spans) Add(ox + p.X, oz + p.Z, ox + p.NextX, oz + p.NextZ, Body, false);
                    }
                    items.Clear();
                    GroundItemsLayout.Plan(seed, s, cx, cz, ChunkSize, (x, z) => 0, null, items);
                    foreach (GroundItemsLayout.Item i in items)
                    {
                        if (i.Kind == GroundItemsLayout.ItemKind.Post && i.Spans) Add(i.X, i.Z, i.NextX, i.NextZ, Body, false);
                    }
                }
            }
            foreach (RailLineSpec line in Rails(seed))
            {
                double half = RailLineLooks.BodyHalf(line.Look);
                if (line.High || line.Tops != null || half <= 0) continue;
                for (int i = 1; i < line.X.Length; i++) Add(line.X[i - 1], line.Z[i - 1], line.X[i], line.Z[i], half + 0.55, true);
            }
            Known[seed] = walls;
            return walls;

            void Add(double x0, double z0, double x1, double z1, double half, bool rail)
            {
                if (z1 < z0) (x0, z0, x1, z1) = (x1, z1, x0, z0);
                walls.Add(new Wall { X0 = x0, Z0 = z0, X1 = x1, Z1 = z1, Half = half, Rail = rail });
            }
        }

        private static List<RailLineSpec> Rails(int seed)
        {
            var lines = new List<RailLineSpec>();
            RailLineLayout.LinesInRect(seed, new TerrainFeatureSettings(), -Side - 128, 0, Side + 128, Bottom, lines);
            return lines;
        }

        private static double Off(in Wall w, double x, double z)
        {
            double dx = w.X1 - w.X0, dz = w.Z1 - w.Z0;
            double t = Math.Max(0, Math.Min(1, ((x - w.X0) * dx + (z - w.Z0) * dz) / Math.Max(1e-9, dx * dx + dz * dz)));
            double ox = x - w.X0 - dx * t, oz = z - w.Z0 - dz * t;
            return Math.Sqrt(ox * ox + oz * oz) - w.Half;
        }

        // Rows of half a metre, cells of half a metre: whether a body fits there
        private const double Cell = 0.5;
        private static readonly int Cells = (int)(2 * Side / Cell);

        private static List<Wall>[] ByRow(List<Wall> walls, int rows, double top)
        {
            var at = new List<Wall>[rows / 32 + 2];
            foreach (Wall w in walls)
            {
                int a = (int)((w.Z0 - w.Half - top) / Cell) / 32, b = (int)((w.Z1 + w.Half - top) / Cell) / 32 + 1;
                for (int i = Math.Max(0, a); i <= b && i < at.Length; i++) (at[i] ?? (at[i] = new List<Wall>())).Add(w);
            }
            return at;
        }

        private static void Block(List<Wall> near, double z, bool[] blocked)
        {
            Array.Clear(blocked, 0, blocked.Length);
            if (near == null) return;
            foreach (Wall w in near)
            {
                if (z < w.Z0 - w.Half || z > w.Z1 + w.Half) continue;
                double t = Math.Max(0, Math.Min(1, (z - w.Z0) / Math.Max(1e-6, w.Z1 - w.Z0)));
                double x = w.X0 + (w.X1 - w.X0) * t, reach = w.Half * 1.6 + 0.5;
                int a = Math.Max(0, (int)((x - reach + Side) / Cell)), b = Math.Min(Cells - 1, (int)((x + reach + Side) / Cell));
                for (int i = a; i <= b; i++) blocked[i] |= Off(w, -Side + (i + 0.5) * Cell, z) < 0;
            }
        }

        [Test]
        public void ARiderWhoNeverHops_GetsEverywhere_AndIsNeverShutIn()
        {
            foreach (int seed in Seeds)
            {
                List<Wall> walls = Walls(seed);
                Assert.Greater(walls.Count, 500, "there are fences");
                Assert.Greater(walls.Count(w => w.Rail), 80, "and rails");
                Sweep(seed, walls, true);
                Sweep(seed, walls, false);
            }
        }

        // From the top down (what can be reached) or from the bottom up (what is not a dead end): every free
        // cell must be reached, but for the few beside a fence that the grid itself rounds off
        private static void Sweep(int seed, List<Wall> walls, bool down)
        {
            const double Top = 300;
            int rows = (int)((Bottom - Top) / Cell);
            List<Wall>[] near = ByRow(walls, rows, Top);
            bool[] reached = new bool[Cells], next = new bool[Cells], blocked = new bool[Cells];
            for (int i = 0; i < Cells; i++) reached[i] = !down || Math.Abs(-Side + i * Cell) < 2;
            for (int r = 0; r < rows; r++)
            {
                int row = down ? r : rows - 1 - r;
                double z = Top + (row + 0.5) * Cell;
                Block(near[row / 32], z, blocked);
                int missed = 0;
                for (int i = 0; i < Cells; i++)
                {
                    next[i] = !blocked[i] && (reached[i] || i > 0 && reached[i - 1] || i < Cells - 1 && reached[i + 1]);
                    if (next[i] || blocked[i]) missed = 0;
                    else if (++missed > 6 && (!down || r > Cells + 400))
                    {
                        Assert.Fail($"seed {seed}: ({-Side + i * Cell:F0}, {z:F0}) is {(down ? "shut off" : "a dead end")}");
                    }
                }
                (reached, next) = (next, reached);

                // The mountain goes on past the strip looked at, and riders come and go over its sides
                if (r > Cells) reached[0] = reached[Cells - 1] = true;
            }
        }

        [Test]
        public void TheRuns_AreOpenDownTheirMiddle_AndSoIsEverySlalomGate()
        {
            var s = new TerrainFeatureSettings();
            foreach (int seed in Seeds)
            {
                List<Wall> walls = Walls(seed);
                var courses = new List<SlalomCourse>();
                foreach (Wall w in walls)
                {
                    for (double z = w.Z0; z <= w.Z1; z += 2)
                    {
                        double x = w.X0 + (w.X1 - w.X0) * (z - w.Z0) / Math.Max(1e-6, w.Z1 - w.Z0);
                        int track = RunLayout.TrackOf(x);
                        if (!RunLayout.IsOnGroomedRun(seed, s, x, z)) continue;
                        Assert.Greater(Math.Abs(x - RunLayout.CentreX(seed, track, z)), RunLayout.HalfWidth - 0.5, $"seed {seed}: a fence stands on a run at ({x:F0}, {z:F0})");
                    }
                }

                SlalomLayout.CoursesInRect(seed, s, -Side, 0, Side, CourseMap.HighCountryZ, courses);
                Assert.Greater(courses.Count, 5);
                foreach (SlalomCourse course in courses)
                {
                    for (int k = 0; k < SlalomCourse.Gates; k++)
                    {
                        for (double x = -SlalomLayout.GateHalfWidth; x <= SlalomLayout.GateHalfWidth; x += 1)
                        {
                            double gx = course.GateX(k) + x, gz = course.GateZ(k);
                            Assert.IsFalse(walls.Any(w => gz > w.Z0 - 2 && gz < w.Z1 + 2 && Off(w, gx, gz) < 0), $"seed {seed}: a fence in gate {k} at ({gx:F0}, {gz:F0})");
                        }
                    }
                }
            }
        }

        [Test]
        public void NoRunsEdge_IsFencedForLong_WithoutAWayIn()
        {
            const double Way = 20;      // a gap a rider sees and steers into
            foreach (int seed in Seeds)
            {
                List<Wall> walls = Walls(seed);
                for (int track = -3; track <= 3; track++)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        // What stands along this edge, in order down it
                        var along = walls.Where(w => w.Z0 < CourseMap.HighCountryZ && Beside(w)).OrderBy(w => w.Z0).ToList();
                        bool Beside(in Wall w)
                        {
                            double off = side * ((w.X0 + w.X1) * 0.5 - RunLayout.CentreX(seed, track, (w.Z0 + w.Z1) * 0.5));
                            return off > RunLayout.HalfWidth - 1 && off < RunLayout.HalfWidth + 6;
                        }

                        double from = double.NaN, to = double.NaN;
                        bool rail = false;
                        foreach (Wall w in along)
                        {
                            if (!(w.Z0 - to < Way))
                            {
                                from = w.Z0;
                                to = w.Z1;
                                rail = false;
                            }
                            to = Math.Max(to, w.Z1);
                            rail |= w.Rail;
                            Assert.LessOrEqual(to - from, rail ? LongRailSupers.MaxRun * 1.06 + 130 : 125, $"seed {seed}: the {(side < 0 ? "left" : "right")} edge of run {track} from {from:F0}");
                        }
                    }
                }
            }
        }

        [Test]
        public void SectionsBorders_AreCrossedByNothing()
        {
            foreach (int seed in Seeds)
            {
                List<Wall> walls = Walls(seed);
                foreach (CourseSection section in Enum.GetValues(typeof(CourseSection)))
                {
                    if (section == CourseSection.Mountain) continue;
                    double z = CourseMap.SectionStart(section, 0);
                    Assert.IsFalse(walls.Any(w => w.Rail && w.Z0 < z && w.Z1 > z), $"seed {seed}: a rail over the top of {section}");
                }
            }
        }
    }
}
