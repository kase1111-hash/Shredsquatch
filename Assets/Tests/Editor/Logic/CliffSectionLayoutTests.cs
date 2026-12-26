using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The cliff section's markers, kept ground, calm air and long rails (CliffSectionLayout): a rider can choose a
    /// landing before the lip, by day or night, and what they are shown is true.
    /// </summary>
    [TestFixture]
    public class CliffSectionLayoutTests
    {
        private static readonly int[] Seeds = { 1, 7, 42, 2026 };
        private static readonly TerrainFeatureSettings On = new TerrainFeatureSettings();
        private static readonly double Start = CourseMap.SectionStart(CourseSection.Cliffs, 0);
        private static readonly double End = Start + CourseMap.CliffsLength;

        private static List<CliffWay> Ways(int seed)
        {
            var ways = new List<CliffWay>();
            CliffSectionLayout.WaysInRect(seed, On, -600, Start, 600, End, ways);
            Assert.Greater(ways.Count, 60);
            return ways;
        }

        [Test]
        public void EveryWay_HasThreePairsOfPoles_AsWideAsItsLane_OnItsLine()
        {
            foreach (int seed in Seeds)
            {
                foreach (CliffWay at in Ways(seed))
                {
                    CliffWay way = at;
                    var poles = new List<CliffPole>();
                    CliffSectionLayout.Poles(in way, poles);
                    Assert.AreEqual(6, poles.Count);
                    foreach (CliffPole p in poles)
                    {
                        Assert.AreEqual(CliffTerraces.LaneAtLip * 0.5, (p.X - way.X) * p.Side, 1e-9);
                        Assert.Less(p.Z, way.LipZ);
                        Assert.IsFalse(CliffSectionLayout.Blocks(seed, On, p.X, p.Z), "a pole in a boulder, a tree or a face: way " + way.Index + " row " + way.Row);
                    }
                    if (way.Kind != CliffWayKind.Jump) continue;
                    Assert.AreEqual(way.LipZ - 100, poles[0].Z, 1e-9);
                    Assert.AreEqual(way.LipZ - 60, poles[2].Z, 1e-9);
                    Assert.AreEqual(way.LipZ - 20, poles[4].Z, 1e-9);
                }
            }
        }

        [Test]
        public void ARunDownTheLane_IsClearFromItsPolesToTheNextApproach()
        {
            foreach (int seed in Seeds)
            {
                foreach (CliffWay at in Ways(seed))
                {
                    CliffWay way = at;
                    bool jump = SkiJumpLayout.Is(seed, in way);
                    double first = way.LipZ - (way.Kind == CliffWayKind.Jump ? 100 : 48);
                    for (double z = first; z < way.EdgeZ + 118; z += 2)
                    {
                        bool face = z > way.LipZ - 4 && z < way.LipZ + 10;
                        if (face) continue;
                        // A ski jump's own table and rails: SkiJumpLayoutTests has the way between them
                        if (jump && z > way.LipZ - SkiJumpSite.RailLength - 5 && z < way.LipZ) continue;
                        double half = z < way.EdgeZ ? (way.Kind == CliffWayKind.Jump ? 7 : 3) : CliffTerraces.LaneWidth(z - way.EdgeZ) * 0.5 - 1;
                        for (double x = -half; x <= half; x += half * 0.5)
                        {
                            // Under a jump lane the edge of the face runs a little further out either side
                            if (Math.Abs(x) > 8 && z < way.EdgeZ + 26) continue;
                            Assert.IsFalse(CliffSectionLayout.Blocks(seed, On, way.X + x, z),
                                "seed " + seed + " row " + way.Row + " way " + way.Index + " " + (z - way.EdgeZ) + " out, " + x + " across");
                        }
                    }
                }
            }
        }

        [Test]
        public void Markers_AndPieces_BelongToOneChunkEach()
        {
            var poles = new List<CliffPole>();
            var coins = new List<TerrainFeatures.TrailCoin>();
            var trees = new List<TreeLineTree>();
            var boulders = new List<CliffBoulder>();
            var cabins = new List<CliffCabin>();
            int first = CourseRows.First(CourseSection.Cliffs), last = CourseRows.Last(CourseSection.Cliffs);
            CliffSectionLayout.MarkersInRect(42, On, -384, first * 256 - 128, 384, last * 256 + 128, poles, coins);
            CliffSectionLayout.PiecesInRect(42, On, -384, first * 256 - 128, 384, last * 256 + 128, trees, boulders, cabins);

            var allPoles = new List<CliffPole>();
            var allCoins = new List<TerrainFeatures.TrailCoin>();
            var allTrees = new List<TreeLineTree>();
            var allBoulders = new List<CliffBoulder>();
            var allCabins = new List<CliffCabin>();
            for (int cz = first; cz <= last; cz++)
            {
                for (int cx = -1; cx <= 1; cx++)
                {
                    CliffSectionLayout.MarkersInRect(42, On, cx * 256 - 128, cz * 256 - 128, cx * 256 + 128, cz * 256 + 128, allPoles, allCoins);
                    CliffSectionLayout.PiecesInRect(42, On, cx * 256 - 128, cz * 256 - 128, cx * 256 + 128, cz * 256 + 128, allTrees, allBoulders, allCabins);
                }
            }
            Assert.Greater(poles.Count, 100);
            Assert.Greater(coins.Count, 100);
            CollectionAssert.AreEquivalent(poles, allPoles);
            CollectionAssert.AreEquivalent(coins, allCoins);
            CollectionAssert.AreEquivalent(trees, allTrees);
            CollectionAssert.AreEquivalent(boulders, allBoulders);
            CollectionAssert.AreEquivalent(cabins, allCabins);
        }

        [Test]
        public void Nothing_WithoutTheSection()
        {
            var off = new TerrainFeatureSettings { Sections = false };
            foreach (TerrainFeatureSettings s in new[] { null, off, new TerrainFeatureSettings { Enabled = false } })
            {
                var ways = new List<CliffWay>();
                var poles = new List<CliffPole>();
                var rails = new List<RailLineSpec>();
                var trees = new List<TreeLineTree>();
                CliffSectionLayout.WaysInRect(42, s, -600, Start, 600, End, ways);
                CliffSectionLayout.MarkersInRect(42, s, -600, Start, 600, End, poles, null);
                CliffSectionLayout.PiecesInRect(42, s, -600, Start, 600, End, trees, new List<CliffBoulder>(), new List<CliffCabin>());
                CliffSectionLayout.RailLines(42, s, -600, Start, 600, End, rails);
                Assert.AreEqual(0, ways.Count + poles.Count + rails.Count + trees.Count);
                Assert.IsFalse(CliffSectionLayout.NearLip(42, s, 0, Start + 150));
            }
            foreach (double z in new[] { 0.0, -50, Start - 1, End + 1, double.NaN })
            {
                Assert.IsFalse(CliffSectionLayout.IsReserved(42, On, 0, z));
                Assert.IsFalse(CliffSectionLayout.Blocks(42, On, 0, z));
                Assert.IsFalse(CliffSectionLayout.NearLip(42, On, 0, z));
            }
        }

        [Test]
        public void Air_IsCalm_FromWellAboveALipToItsFoot()
        {
            foreach (CliffWay way in Ways(42))
            {
                for (double z = way.LipZ - 119; z < way.EdgeZ + 8; z += 3) Assert.IsTrue(CliffSectionLayout.NearLip(42, On, way.X, z), (z - way.LipZ).ToString());
                Assert.IsFalse(CliffSectionLayout.NearLip(42, On, way.X, way.EdgeZ + 30), "a gust may blow on the landing");
            }
        }

        // ---- The broken fence ------------------------------------------------------------------

        [Test]
        public void Fences_RunDownToALane_AndEndAtItsLip()
        {
            foreach (int seed in Seeds)
            {
                int fences = 0;
                var scene = new CliffScene(seed);
                foreach (CliffWay at in Ways(seed))
                {
                    CliffWay way = at;
                    if (!CliffSectionLayout.TryGetFence(seed, in way, out RailLineSpec spec)) continue;
                    fences++;
                    Assert.IsFalse(SkiJumpLayout.Is(seed, in way), "no fence across a ski jump's tracks");
                    Assert.AreEqual(CliffWayKind.Jump, way.Kind);
                    Assert.AreEqual(RailLineLook.SplitRailFence, spec.Look);
                    Assert.IsTrue(spec.High);
                    int end = spec.X.Length - 1;
                    double dx = spec.X[end] - spec.X[0], dz = spec.Z[end] - spec.Z[0];
                    Assert.LessOrEqual(Math.Abs(dx) / dz, Math.Tan(30 * Math.PI / 180), "within 30 degrees of the fall line");
                    Assert.AreEqual(way.LipZ, spec.Z[end], 1e-9, "it ends at the edge");
                    Assert.LessOrEqual(Math.Abs(spec.X[end] - way.X), 6, "over the lane's landing");
                    Assert.That(Math.Sqrt(dx * dx + dz * dz), Is.InRange(80.0, 110.0));

                    spec.Ground = scene.Snow;
                    RailLinePlan plan = RailLinePlan.Make(in spec);
                    Assert.IsNotNull(plan, "it can be built");
                    Assert.That(plan.Length, Is.InRange(80.0, 120.0));

                    // Clear of the marks of its own lane and of the fields under the lip before it
                    var poles = new List<CliffPole>();
                    CliffSectionLayout.Poles(in way, poles);
                    for (double t = 0; t <= 1; t += 0.01)
                    {
                        double x = spec.X[0] + dx * t, z = spec.Z[0] + dz * t;
                        foreach (CliffPole p in poles) Assert.Greater(Math.Sqrt((p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z)), 1.5);
                        if (z < way.LipZ - 4) Assert.IsFalse(CliffSectionLayout.Blocks(seed, On, x, z));
                    }
                }
                Assert.Greater(fences, 12);
            }
        }

        [Test]
        public void ARiderHoldingAStraightLine_HasAFenceNear_OrTheSkiJump()
        {
            foreach (int seed in Seeds)
            {
                var all = new List<RailLineSpec>();
                RailLineLayout.LinesInRect(seed, On, -900, Start, 900, End, all);
                all.RemoveAll(r => r.Look != RailLineLook.SplitRailFence);
                for (double x = -400; x <= 400; x += 20)
                {
                    foreach (double from in new[] { Start, Start + 480 })
                    {
                        double nearest = double.MaxValue;
                        foreach (RailLineSpec r in all)
                        {
                            if (r.Z[0] >= from && r.Z[0] < from + 500) nearest = Math.Min(nearest, Math.Abs(r.X[0] - x));
                        }
                        // The lane of a ski jump has its table in a fence's place
                        for (int lane = -2; lane <= 2; lane++)
                        {
                            SkiJumpPlace jump = SkiJumpLayout.At(seed, 0, lane);
                            if (jump.GateZ >= from && jump.GateZ < from + 500) nearest = Math.Min(nearest, Math.Abs(jump.X - x));
                        }
                        Assert.LessOrEqual(nearest, 110, "seed " + seed + " x " + x + " from " + (from - Start));
                    }
                }
            }
        }
    }
}
