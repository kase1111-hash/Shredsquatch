using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Props;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What a chunk builds up to its edges and over them (the tree runs' edge trees, the groomed
    /// runs' fence and light spans) keeps off the squares of ground that the props of the chunks
    /// next door keep for themselves, as it keeps off its own props'. NeighbourPropSquares finds
    /// those squares as the neighbours plan them, and plans nothing for points away from the edges.
    /// </summary>
    [TestFixture]
    public class NeighbourPropSquaresTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };
        private const float ChunkSize = 256f;

        // Chunks over the run tracks, from the top of the runs to past the glacier's edge
        private const int ChunkMinX = -6, ChunkMaxX = 6;
        private const int ChunkMinZ = 1, ChunkMaxZ = 38;

        private static TerrainFeatureSettings DefaultSettings() => new TerrainFeatureSettings();

        private struct Square
        {
            public double X, Z, R;
        }

        private static long Key(int cx, int cz) => ((long)cx << 32) | (uint)cz;

        // Every chunk's prop squares as the chunk plans them (without park features), by chunk
        private static Dictionary<long, List<Square>> PropSquares(int seed, TerrainFeatureSettings s,
            int minCx, int maxCx, int minCz, int maxCz)
        {
            var squares = new Dictionary<long, List<Square>>();
            var plans = new List<PropPlan>();
            for (int cx = minCx; cx <= maxCx; cx++)
            {
                for (int cz = minCz; cz <= maxCz; cz++)
                {
                    plans.Clear();
                    double minX = cx * (double)ChunkSize - ChunkSize * 0.5, minZ = cz * (double)ChunkSize - ChunkSize * 0.5;
                    PropLayout.Plan(seed, s, minX, minZ, minX + ChunkSize, minZ + ChunkSize, null, null, plans);

                    var list = new List<Square>();
                    foreach (PropPlan plan in plans) list.Add(new Square { X = plan.X, Z = plan.Z, R = PropLayout.ReserveRadius(plan) });
                    squares[Key(cx, cz)] = list;
                }
            }
            return squares;
        }

        private static bool InSquares(List<Square> squares, double x, double z)
        {
            foreach (Square square in squares)
            {
                if (Math.Abs(x - square.X) <= square.R && Math.Abs(z - square.Z) <= square.R) return true;
            }
            return false;
        }

        // On a square of a prop of any chunk round (cx, cz) but its own
        private static bool InNeighbourSquares(Dictionary<long, List<Square>> squares, int cx, int cz, double x, double z)
        {
            for (int nx = cx - 1; nx <= cx + 1; nx++)
            {
                for (int nz = cz - 1; nz <= cz + 1; nz++)
                {
                    if (nx == cx && nz == cz) continue;
                    if (InSquares(squares[Key(nx, nz)], x, z)) return true;
                }
            }
            return false;
        }

        [Test]
        public void Reach_CoversEveryPropsSquare()
        {
            var s = DefaultSettings();
            int props = 0;
            foreach (int seed in Seeds)
            {
                foreach (List<Square> list in PropSquares(seed, s, ChunkMinX, ChunkMaxX, 0, ChunkMaxZ).Values)
                {
                    foreach (Square square in list)
                    {
                        props++;
                        Assert.LessOrEqual(square.R, NeighbourPropSquares.Reach);
                    }
                }
            }
            Assert.Greater(props, 1000);
        }

        [Test]
        public void Contains_IsTheNeighboursOwnSquares()
        {
            // Probed in and round every square of a neighbour's prop that comes near the chunk:
            // the answer is the neighbour's own plan's, never the chunk's own props'
            var s = DefaultSettings();
            var probes = new[] { -1.3, -0.98, -0.5, 0.0, 0.5, 0.98, 1.3 };
            int hits = 0, misses = 0;
            foreach (int seed in Seeds)
            {
                Dictionary<long, List<Square>> squares = PropSquares(seed, s, -5, 5, 0, ChunkMaxZ + 1);
                var near = new NeighbourPropSquares(null);
                for (int cx = -4; cx <= 4; cx++)
                {
                    for (int cz = ChunkMinZ; cz <= ChunkMaxZ; cz++)
                    {
                        double ox = cx * (double)ChunkSize, oz = cz * (double)ChunkSize, half = ChunkSize * 0.5;
                        near.Begin(seed, s, ox - half, oz - half, ox + half, oz + half);

                        for (int nx = cx - 1; nx <= cx + 1; nx++)
                        {
                            for (int nz = cz - 1; nz <= cz + 1; nz++)
                            {
                                foreach (Square square in squares[Key(nx, nz)])
                                {
                                    foreach (double fx in probes)
                                    {
                                        foreach (double fz in probes)
                                        {
                                            double x = square.X + fx * square.R, z = square.Z + fz * square.R;

                                            // What the chunk's building asks about: up to 12 m past its edges
                                            if (x < ox - half - 12 || x > ox + half + 12 || z < oz - half - 12 || z > oz + half + 12) continue;

                                            bool expected = InNeighbourSquares(squares, cx, cz, x, z);
                                            Assert.AreEqual(expected, near.Contains(x, z),
                                                $"seed {seed} chunk ({cx}, {cz}) at ({x:F2}, {z:F2})");
                                            if (expected) hits++;
                                            else misses++;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            Assert.Greater(hits, 200, "hardly any neighbour's prop near a chunk's edge: this proves little");
            Assert.Greater(misses, 200, "every probe on a neighbour's square: the chunk's own props were never asked about");
        }

        [Test]
        public void Contains_PlansNothingAwayFromTheEdges()
        {
            var s = DefaultSettings();
            var near = new NeighbourPropSquares(null);
            Assert.IsFalse(near.Contains(0, 3000), "nothing before Begin");

            foreach (int seed in Seeds)
            {
                for (int cz = ChunkMinZ; cz <= ChunkMaxZ; cz += 3)
                {
                    double oz = cz * (double)ChunkSize, half = ChunkSize * 0.5;
                    near.Begin(seed, s, -half, oz - half, half, oz + half);

                    double inner = half - NeighbourPropSquares.Reach - 0.5;
                    for (double x = -inner; x <= inner; x += 7.5)
                    {
                        for (double z = -inner; z <= inner; z += 7.5)
                        {
                            Assert.IsFalse(near.Contains(x, oz + z));
                        }
                    }
                    Assert.AreEqual(0, near.PlannedCells, "a point away from the edges plans a neighbour's props");

                    // At a corner: the three neighbours' cells there, once each however often asked
                    for (int k = 0; k < 3; k++) near.Contains(half - 1, oz + half - 1);
                    Assert.AreEqual(3, near.PlannedCells);
                }
            }
        }

        [Test]
        public void EdgeTreesAndSpans_KeepOffTheNeighboursProps()
        {
            // Before, a chunk's edge trees and its fence and light spans kept off its own props
            // only: near an edge they could stand in a neighbour's. With the neighbours' squares
            // kept clear too, no post, span end or span middle and no edge tree stands in any
            // prop's. It is rare (a scattered prop's square never crosses a chunk edge, so only a
            // sign near an edge or a span ending on the neighbour's ground meets one), so many
            // seeds are swept to find it happening (the first eighty: about one in twenty has it).
            var s = DefaultSettings();
            var posts = new List<RunLiningArt.Post>();
            var trees = new List<TreeRunTree>();
            int before = 0, spans = 0, edgeTrees = 0;
            for (int seed = 1; seed <= 80; seed++)
            {
                Dictionary<long, List<Square>> squares = PropSquares(seed, s, ChunkMinX - 1, ChunkMaxX + 1, ChunkMinZ - 1, ChunkMaxZ + 1);
                var near = new NeighbourPropSquares(null);
                for (int cx = ChunkMinX; cx <= ChunkMaxX; cx++)
                {
                    for (int cz = ChunkMinZ; cz <= ChunkMaxZ; cz++)
                    {
                        double ox = cx * (double)ChunkSize, oz = cz * (double)ChunkSize, half = ChunkSize * 0.5;
                        List<Square> own = squares[Key(cx, cz)];
                        near.Begin(seed, s, ox - half, oz - half, ox + half, oz + half);

                        Func<float, float, bool> ownOnly = (x, z) => InSquares(own, ox + x, oz + z);
                        Func<float, float, bool> both = (x, z) => ownOnly(x, z) || near.Contains(ox + x, oz + z);

                        // As it was: the chunk's own props only
                        posts.Clear();
                        RunLiningArt.Plan(seed, s, cx, cz, ChunkSize, ownOnly, posts);
                        foreach (RunLiningArt.Post post in posts)
                        {
                            bool hit = InNeighbourSquares(squares, cx, cz, ox + post.X, oz + post.Z);
                            if (post.Spans)
                            {
                                hit |= InNeighbourSquares(squares, cx, cz, ox + post.NextX, oz + post.NextZ);
                                hit |= InNeighbourSquares(squares, cx, cz, ox + (post.X + post.NextX) * 0.5, oz + (post.Z + post.NextZ) * 0.5);
                            }
                            if (hit) before++;
                        }

                        // As it is
                        posts.Clear();
                        RunLiningArt.Plan(seed, s, cx, cz, ChunkSize, both, posts);
                        foreach (RunLiningArt.Post post in posts)
                        {
                            string at = $"seed {seed} chunk ({cx}, {cz}) {post.Kind} at ({ox + post.X:F1}, {oz + post.Z:F1})";
                            Assert.IsFalse(InSquares(own, ox + post.X, oz + post.Z)
                                || InNeighbourSquares(squares, cx, cz, ox + post.X, oz + post.Z), at);
                            if (!post.Spans) continue;

                            spans++;
                            double mx = (post.X + post.NextX) * 0.5, mz = (post.Z + post.NextZ) * 0.5;
                            Assert.IsFalse(InSquares(own, ox + post.NextX, oz + post.NextZ)
                                || InNeighbourSquares(squares, cx, cz, ox + post.NextX, oz + post.NextZ), at + " span end");
                            Assert.IsFalse(InSquares(own, ox + mx, oz + mz)
                                || InNeighbourSquares(squares, cx, cz, ox + mx, oz + mz), at + " span middle");
                        }

                        // The edge trees: the generator leaves out those on its own props' squares
                        // (reserved ground) and those near.Contains finds
                        trees.Clear();
                        RunLayout.TreeRunEdgeTrees(seed, s, ox - half, oz - half, ox + half, oz + half, trees);
                        foreach (TreeRunTree tree in trees)
                        {
                            edgeTrees++;
                            if (InSquares(own, tree.X, tree.Z) || !InNeighbourSquares(squares, cx, cz, tree.X, tree.Z)) continue;

                            before++;
                            Assert.IsTrue(near.Contains(tree.X, tree.Z), $"seed {seed} edge tree at ({tree.X:F1}, {tree.Z:F1}) in a neighbour's prop");
                        }
                    }
                }
            }
            Assert.Greater(spans, 1000);
            Assert.Greater(edgeTrees, 1000);
            Assert.Greater(before, 0, "nothing ever stood in a neighbour's prop: this proves nothing");
        }
    }
}
