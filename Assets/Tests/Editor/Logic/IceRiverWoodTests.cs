using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Npc;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The wood on the ice river's banks: thick enough to be one, and open where it has to be: the shoulders beside the
    /// ice, the head of the section, the chutes and the line between every two rows. Checked over many rivers.
    /// </summary>
    [TestFixture]
    public class IceRiverWoodTests
    {
        private static readonly int[] Seeds = { 1, 42, 777, 2026 };
        private static readonly TerrainFeatureSettings On = new TerrainFeatureSettings();
        private const double Chunk = 256;

        private static List<TreeLineTree> Trees(int seed, double minX, double minZ, double maxX, double maxZ)
        {
            var trees = new List<TreeLineTree>();
            int added = IceRiverWood.TreesInRect(seed, On, minX, minZ, maxX, maxZ, trees);
            Assert.AreEqual(added, trees.Count);
            return trees;
        }

        // Five lanes' wood, a section long and somewhat over
        private static List<TreeLineTree> Section(int seed, int cycle)
        {
            double start = IceRiverLayout.Start(cycle);
            return Trees(seed, -1280, start - 100, 1280, start + 2500);
        }

        private static double FromRiver(int seed, int cycle, double x, double v)
        {
            double nearest = double.MaxValue;
            int lane = IceRiverLayout.LaneOf(x);
            for (int l = lane - 1; l <= lane + 1; l++) nearest = Math.Min(nearest, Math.Abs(x - IceRiverLayout.CentreX(seed, cycle, l, (float)v)));
            return nearest;
        }

        [Test]
        public void TheShoulders_AndTheHead_HoldNoTrunk()
        {
            foreach (int seed in Seeds)
            for (int cycle = 0; cycle < 3; cycle++)
            {
                double start = IceRiverLayout.Start(cycle), first = double.MaxValue, last = 0;
                foreach (TreeLineTree tree in Section(seed, cycle))
                {
                    double v = tree.Z - start;
                    string where = $"seed {seed} cycle {cycle}: a trunk at x {tree.X:F1}, v {v:F1}";
                    Assert.GreaterOrEqual(FromRiver(seed, cycle, tree.X, v), IceRiverWood.Shoulder, where);
                    Assert.That(v, Is.InRange(60.0, 2170.0), where);

                    // The head opens on to the river like a funnel
                    double inland = Math.Abs(Math.Abs(tree.X - IceRiverLayout.LaneOf(tree.X) * IceRiverLayout.LanePitch) - 256);
                    Assert.GreaterOrEqual(v, IceRiverWood.HeadFrom + IceRiverWood.HeadSlope * (inland - IceRiverWood.Sway - IceRiverWood.JitterX), where);
                    first = Math.Min(first, v);
                    last = Math.Max(last, v);
                }
                Assert.Less(first, 90, "it begins high up between two rivers");
                Assert.Greater(last, 2140, "and goes on to the section's foot");
            }
        }

        [Test]
        public void ATree_IsInOneChunk_AndTheSameWhoeverAsks()
        {
            foreach (int seed in Seeds)
            {
                double start = IceRiverLayout.Start(0);
                var whole = new HashSet<(double, double)>();
                foreach (TreeLineTree tree in Trees(seed, -640, start - 200, 640, start + 2360)) Assert.IsTrue(whole.Add((tree.X, tree.Z)), "two trees on one spot");

                int parts = 0;
                for (double x = -640; x < 640; x += Chunk)
                {
                    for (double z = start - 200; z < start + 2360; z += Chunk)
                    {
                        foreach (TreeLineTree tree in Trees(seed, x, z, x + Chunk, z + Chunk))
                        {
                            Assert.IsTrue(whole.Contains((tree.X, tree.Z)), $"seed {seed}: a tree only the chunk has");
                            Assert.IsTrue(tree.X >= x && tree.X < x + Chunk && tree.Z >= z && tree.Z < z + Chunk);
                            parts++;
                        }
                    }
                }
                Assert.AreEqual(whole.Count, parts, $"seed {seed}");
            }
        }

        [Test]
        public void ItIsHeavilyWooded_OnBothSidesOfEveryLane()
        {
            foreach (int seed in Seeds)
            for (int cycle = 0; cycle < 2; cycle++)
            {
                double start = IceRiverLayout.Start(cycle);
                for (double v = 500; v + Chunk <= 2050; v += Chunk)
                {
                    for (int column = -3; column <= 3; column++)
                    {
                        // The column of a river has its two banks; the one between two rivers is wood right across
                        int trees = Trees(seed, column * Chunk - 128, start + v, column * Chunk + 128, start + v + Chunk).Count;
                        Assert.That(trees, column % 2 != 0 ? Is.InRange(540, 720) : Is.InRange(320, 460), $"seed {seed} column {column} v {v}");
                    }
                }
            }
        }

        [Test]
        public void SeenFromTheShoulder_TheWoodIsAWall()
        {
            // Level looks from the shoulder straight into the wood, from v to v: nine in ten and more end in the first 60 m, but where a chute comes out
            foreach (int seed in Seeds)
            {
                double start = IceRiverLayout.Start(0);
                int looks = 0, through = 0;
                for (double v = 500; v < 2000; v += 3)
                {
                    double centre = IceRiverLayout.CentreX(seed, 0, 0, (float)v);
                    foreach (int side in new[] { -1, 1 })
                    {
                        bool chute = false, met = false;
                        for (double u = 60; u < 117; u += 3) chute |= IceRiverWood.FloorShare(seed, On, centre + side * u, start + v) < 0.1;
                        if (chute) continue;
                        double from = Math.Min(centre + side * 57, centre + side * 117);
                        foreach (TreeLineTree tree in Trees(seed, from, start + v - 4, from + 60, start + v + 4))
                        {
                            // Its boughs a rider's height up, or its trunk where it has none so low
                            double wide = tree.Role == TreeLineRole.Bank ? 2.6 : tree.Role == TreeLineRole.Thicket ? 1.8 : 0.5;
                            met |= Math.Abs(tree.Z - start - v) < wide;
                        }
                        looks++;
                        if (!met) through++;
                    }
                }
                Assert.Greater(looks, 500);
                Assert.Less(through, looks / 12, $"seed {seed}: {through} of {looks} looks went through");
            }
        }

        [Test]
        public void AChute_IsOpenAllTheWay_FromBetweenTwoRiversToBothBanks()
        {
            foreach (int seed in Seeds)
            for (int cycle = 0; cycle < 2; cycle++)
            for (int i = 0; i < IceRiverWood.Chutes; i++)
            {
                double start = IceRiverLayout.Start(cycle), from = IceRiverWood.ChuteAt(seed, cycle, i);
                if (i > 0) Assert.That(from - IceRiverWood.ChuteAt(seed, cycle, i - 1), Is.InRange(200.0, 260.0));
                foreach (int side in new[] { -1, 1 })
                {
                    for (double down = 0; down < 200; down += 1)
                    {
                        double v = from + IceRiverWood.ChuteSlope * down;
                        if (v >= IceRiverWood.FootTo) break;
                        double x = 256 + side * down + IceRiverWood.SwayAt(seed, cycle, v);
                        Assert.IsFalse(IceRiverWood.NearTrunk(seed, On, x, start + v, IceRiverWood.ChuteHalf - 1.5), $"seed {seed} chute {i} side {side}, {down} m down");
                        Assert.AreEqual(0, IceRiverWood.FloorShare(seed, On, x, start + v), 1e-9, "open snow in it");
                    }
                }
            }
        }

        [Test]
        public void BetweenEveryTwoRows_ARiderGetsStraightThrough()
        {
            foreach (int seed in Seeds)
            for (int cycle = 0; cycle < 2; cycle++)
            {
                double start = IceRiverLayout.Start(cycle);
                for (double x0 = -300; x0 < 300; x0 += 41)
                {
                    double line = double.NaN;
                    bool inside = false;
                    for (double v = 60; v < 2170; v += 2)
                    {
                        double x = double.IsNaN(line) ? x0 : line, z = start + v, open = IceRiverWood.NearestOpenX(seed, x, z);
                        Assert.IsFalse(IceRiverWood.NearTrunk(seed, On, open, z, RiderRelocation.TreeClear), $"seed {seed}: a trunk by the way at x {open:F1}, v {v}");
                        bool before = inside;
                        inside = IceRiverWood.Covers(seed, On, x, z);
                        if (!inside) continue;
                        Assert.LessOrEqual(Math.Abs(open - x), IceRiverWood.RowWidth, "the line beside the rider");

                        // Once on a line it is ridden to the next open snow without a jump
                        if (before) Assert.Less(Math.Abs(open - line), 0.15, $"seed {seed} v {v}");
                        line = open;
                    }
                }
            }
        }

        [Test]
        public void OffTheWood_TheNearestOpenPlaceIsTheRivers()
        {
            foreach (int seed in Seeds)
            {
                double start = IceRiverLayout.Start(0);
                for (double v = -40; v < 2300; v += 17)
                {
                    for (double u = -50; u <= 50; u += 5)
                    {
                        double x = IceRiverLayout.CentreX(seed, 0, 0, (float)Math.Max(0, v)) + u;
                        Assert.AreEqual(IceRiverLayout.NearestOpenX(seed, x, start + v), IceRiverWood.NearestOpenX(seed, x, start + v), $"u {u} v {v}");
                    }
                }
                Assert.AreEqual(77.0, IceRiverWood.NearestOpenX(seed, 77, 3000), "a place elsewhere on the mountain");
            }
        }

        [Test]
        public void NearTrunk_KnowsTheSameTrees()
        {
            var random = new Random(3);
            foreach (int seed in Seeds)
            {
                double start = IceRiverLayout.Start(1);
                int near = 0;
                for (int n = 0; n < 3000; n++)
                {
                    double x = random.NextDouble() * 1200 - 600, z = start - 20 + random.NextDouble() * 2300, reach = 0.5 + random.NextDouble() * 6;
                    bool any = false;
                    foreach (TreeLineTree tree in Trees(seed, x - 8, z - 8, x + 8, z + 8))
                    {
                        any |= (tree.X - x) * (tree.X - x) + (tree.Z - z) * (tree.Z - z) < reach * reach;
                    }
                    Assert.AreEqual(any, IceRiverWood.NearTrunk(seed, On, x, z, reach), $"seed {seed} at x {x:F1}, v {z - start:F1}, reach {reach:F1}");
                    if (any) near++;
                }
                Assert.Greater(near, 300);
            }
        }

        [Test]
        public void ItsFloor_IsUnderTheTrees_AndNotOnTheShoulders()
        {
            foreach (int seed in Seeds)
            {
                double start = IceRiverLayout.Start(0);
                foreach (TreeLineTree tree in Trees(seed, -300, start + 60, 300, start + 2100))
                {
                    Assert.Greater(IceRiverWood.FloorShare(seed, On, tree.X, tree.Z), 0.05, $"seed {seed} at x {tree.X:F1}, v {tree.Z - start:F1}");
                }
                for (double v = 0; v < 2300; v += 7)
                {
                    for (double u = -53; u <= 53; u += 4)
                    {
                        Assert.AreEqual(0, IceRiverWood.FloorShare(seed, On, IceRiverLayout.CentreX(seed, 0, 0, (float)v) + u, start + v), 1e-9, $"u {u} v {v}");
                    }
                }
                double most = 0;
                for (double x = 130; x < 380; x += 3) most = Math.Max(most, IceRiverWood.FloorShare(seed, On, x, start + 1000));
                Assert.That(most, Is.InRange(0.6, 1.0));
            }
        }

        [Test]
        public void ItKeepsOffWhatIsReserved()
        {
            foreach (int seed in Seeds)
            {
                foreach (TreeLineTree tree in Section(seed, 0))
                {
                    Assert.IsFalse(TerrainFeatures.IsReserved(seed, On, tree.X, tree.Z), $"seed {seed}: a tree on reserved ground at x {tree.X:F1}, z {tree.Z:F1}");
                }
            }
        }

        [Test]
        public void NothingIsDrawnShort_InFullOrLight()
        {
            foreach (int seed in Seeds)
            {
                int row = (int)Math.Floor(IceRiverLayout.Start(0) / Chunk + 0.5);
                for (int cz = row; cz <= row + 9; cz++)
                for (int cx = -1; cx <= 0; cx++)
                {
                    List<TreeLineTree> trees = Trees(seed, (cx - 0.5) * Chunk, (cz - 0.5) * Chunk, (cx + 0.5) * Chunk, (cz + 0.5) * Chunk);
                    foreach (bool light in new[] { false, true })
                    {
                        TreeLineArt.ChunkTrees built = TreeLineArt.Build(trees, cx * Chunk, cz * Chunk, (x, z) => 0f, light ? TreeLineArt.LowMaxTriangles : TreeLineArt.MaxTriangles, light);
                        string where = $"seed {seed} chunk ({cx}, {cz}), light {light}: {built.TriangleCount} triangles";
                        Assert.AreEqual(0, built.LeftOut, where);
                        Assert.AreEqual(trees.Count, built.Trunks.Count, where);
                        Assert.Less(built.TriangleCount, light ? 10500 : 18000, where);
                        built.Canopy.Release();
                        built.Understorey.Release();
                    }
                }
            }
        }

        [Test]
        public void TheBoughsAreClearOfTheRiversRiders()
        {
            // The lowest boughs of the wood's edge end short of where the riders on the bank swing to
            double widest = 0;
            for (int variant = 0; variant < TreeLineArt.Variants; variant++)
            {
                foreach (TreeLineRole role in new[] { TreeLineRole.Bank, TreeLineRole.Thicket })
                {
                    Assert.IsTrue(TreeLineArt.Model(role, variant).Bounds(out Vec3 min, out Vec3 max));
                    double tall = role == TreeLineRole.Bank ? IceRiverWood.EdgeMax : IceRiverWood.YoungMax;
                    widest = Math.Max(widest, Math.Max(Math.Max(max.X, -min.X), Math.Max(max.Z, -min.Z)) * tall / TreeLineArt.ReferenceHeight);
                }
            }
            Assert.Less(widest, 4.0);
            Assert.Greater(IceRiverWood.Shoulder - widest, NpcZones.RiverBank + NpcZones.RiverSwing - 0.5);
        }

        [Test]
        public void WithTheRiverOff_ThereIsNoWood()
        {
            double start = IceRiverLayout.Start(0);
            var trees = new List<TreeLineTree>();
            foreach (TerrainFeatureSettings off in new[] { null, new TerrainFeatureSettings { Enabled = false }, new TerrainFeatureSettings { Sections = false } })
            {
                Assert.AreEqual(0, IceRiverWood.TreesInRect(42, off, -200, start + 500, 200, start + 900, trees));
                Assert.IsFalse(IceRiverWood.NearTrunk(42, off, 150, start + 700, 20));
                Assert.IsFalse(IceRiverWood.Covers(42, off, 150, start + 700));
                Assert.AreEqual(0, IceRiverWood.FloorShare(42, off, 150, start + 700));
            }
            Assert.AreEqual(0, IceRiverWood.TreesInRect(42, On, -200, start + 500, 200, start + 900, null));
            Assert.AreEqual(0, IceRiverWood.TreesInRect(42, On, 200, start + 500, -200, start + 900, trees));
            Assert.AreEqual(0, IceRiverWood.TreesInRect(42, On, -200, 3000, 200, 3400, trees), "nowhere else on the mountain");
            Assert.IsFalse(IceRiverWood.NearTrunk(42, On, 0, double.NaN, 5));
            Assert.AreEqual(0, trees.Count);
        }
    }
}
