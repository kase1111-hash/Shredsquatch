using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The glacier's chunk meshes: ice where the ice is, holes exactly where the crevasses are
    /// (in the drawn mesh and the collider alike, which share the triangle list), seamless across
    /// chunk edges, and every other chunk built exactly as before.
    /// </summary>
    [TestFixture]
    public class GlacierMeshTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };
        private static readonly int[] Resolutions = { 65, 129 };    // the scene's 4 m grid and the class default 2 m
        private const float ChunkSize = 256f;

        private static TerrainFeatureSettings DefaultSettings() => new TerrainFeatureSettings();

        private static int FirstGlacierRow => (int)Math.Floor(GlacierLayout.FieldStart(0) / ChunkSize);

        /// <summary>The chunk's triangle list exactly as TerrainChunk has always built it.</summary>
        private static int[] LegacyTriangles(int width)
        {
            var triangles = new int[(width - 1) * (width - 1) * 6];
            int t = 0;
            int v = 0;
            for (int y = 0; y < width; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (x < width - 1 && y < width - 1)
                    {
                        triangles[t] = v;
                        triangles[t + 1] = v + width;
                        triangles[t + 2] = v + width + 1;
                        triangles[t + 3] = v + width + 1;
                        triangles[t + 4] = v + 1;
                        triangles[t + 5] = v;
                        t += 6;
                    }
                    v++;
                }
            }
            return triangles;
        }

        private static int QuadOf(double coordinate) => (int)Math.Floor(coordinate / GlacierLayout.Quad);

        [Test]
        public void Holes_AreExactlyTheCrevasseQuads()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                foreach (int resolution in Resolutions)
                {
                    int n = resolution - 1;
                    int holes = 0;

                    for (int cz = FirstGlacierRow; cz < FirstGlacierRow + 8; cz++)
                    {
                        for (int cx = -1; cx <= 1; cx++)
                        {
                            GlacierCell[] plan = GlacierMesh.Plan(seed, s, cx, cz, ChunkSize, resolution);
                            for (int j = 0; j < n; j++)
                            {
                                double z = GlacierMesh.CellCentre(cz, ChunkSize, resolution, j);
                                for (int i = 0; i < n; i++)
                                {
                                    double x = GlacierMesh.CellCentre(cx, ChunkSize, resolution, i);
                                    bool expected = GlacierLayout.IsCrevasseQuad(seed, s, QuadOf(x), QuadOf(z));
                                    bool hole = plan != null && plan[j * n + i] == GlacierCell.Hole;
                                    Assert.AreEqual(expected, hole, $"seed {seed} res {resolution} chunk ({cx},{cz}) cell ({i},{j})");
                                    if (hole) holes++;
                                }
                            }
                        }
                    }

                    Assert.Greater(holes, 0, $"seed {seed} res {resolution}: no crevasse in the chunks looked at");
                }
            }
        }

        [Test]
        public void Triangles_KeepEveryCellButTheHoles()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                foreach (int resolution in Resolutions)
                {
                    int n = resolution - 1;
                    for (int cz = FirstGlacierRow; cz < FirstGlacierRow + 6; cz++)
                    {
                        GlacierCell[] plan = GlacierMesh.Plan(seed, s, 0, cz, ChunkSize, resolution);
                        if (plan == null) continue;

                        GlacierMesh.Triangles(plan, resolution, out int[] snow, out int[] ice, out int[] thin);

                        int snowCells = 0, iceCells = 0;
                        foreach (GlacierCell cell in plan)
                        {
                            if (cell == GlacierCell.Snow) snowCells++;
                            else if (cell == GlacierCell.Ice) iceCells++;
                        }
                        Assert.AreEqual(snowCells * 6, snow.Length);
                        Assert.AreEqual(iceCells * 6, ice.Length);
                        Assert.AreEqual(0, thin.Length, "thin ice is the lake's alone");

                        CheckQuads(snow, plan, resolution, GlacierCell.Snow);
                        CheckQuads(ice, plan, resolution, GlacierCell.Ice);
                    }
                }
            }
        }

        /// <summary>Every quad in the list is one cell of the wanted kind, wound like the chunk's own, each cell once.</summary>
        private static void CheckQuads(int[] list, GlacierCell[] plan, int resolution, GlacierCell kind)
        {
            int n = resolution - 1;
            var seen = new HashSet<int>();
            for (int t = 0; t < list.Length; t += 6)
            {
                int v = list[t];
                int x = v % resolution;
                int y = v / resolution;
                Assert.Less(x, n);
                Assert.Less(y, n);
                Assert.AreEqual(kind, plan[y * n + x]);
                Assert.IsTrue(seen.Add(y * n + x), "a cell drawn twice");

                Assert.AreEqual(v + resolution, list[t + 1]);
                Assert.AreEqual(v + resolution + 1, list[t + 2]);
                Assert.AreEqual(v + resolution + 1, list[t + 3]);
                Assert.AreEqual(v + 1, list[t + 4]);
                Assert.AreEqual(v, list[t + 5]);
            }
        }

        [Test]
        public void AllSnowPlan_IsTheChunksOwnTriangleList()
        {
            foreach (int resolution in Resolutions)
            {
                int n = resolution - 1;
                var plan = new GlacierCell[n * n];
                GlacierMesh.Triangles(plan, resolution, out int[] snow, out int[] ice, out int[] thin);

                CollectionAssert.AreEqual(LegacyTriangles(resolution), snow);
                Assert.AreEqual(0, ice.Length + thin.Length);
            }
        }

        [Test]
        public void ChunksOffTheGlacier_GetNoPlan()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                // Everything above the glacier is built exactly as before
                for (int cz = -2; cz < FirstGlacierRow; cz++)
                {
                    for (int cx = -2; cx <= 2; cx++)
                    {
                        Assert.IsNull(GlacierMesh.Plan(seed, s, cx, cz, ChunkSize, 65), $"chunk ({cx},{cz})");
                    }
                }

                // The snow between two ice fields too, but for the boulder field, whose creeks are ice, and the frozen lake
                double gapStart = GlacierLayout.FieldEnd(seed, 0) + 1;
                double gapEnd = GlacierLayout.FieldStart(1) - 1;
                for (int cz = (int)Math.Ceiling((gapStart + ChunkSize / 2) / ChunkSize);
                     (cz + 0.5) * ChunkSize <= gapEnd; cz++)
                {
                    if (BoulderFieldLayout.Reaches((cz - 0.5) * ChunkSize, (cz + 0.5) * ChunkSize)
                        || LakeLayout.Reaches((cz - 0.5) * ChunkSize, (cz + 0.5) * ChunkSize)) continue;
                    Assert.IsNull(GlacierMesh.Plan(seed, s, 0, cz, ChunkSize, 65), $"chunk (0,{cz}) between fields");
                }
            }
        }

        [Test]
        public void GlacierSwitchedOff_NoPlanAnywhere()
        {
            var noGlacier = new TerrainFeatureSettings { Glacier = false };
            var noFeatures = new TerrainFeatureSettings { Enabled = false };
            for (int cz = FirstGlacierRow; cz < FirstGlacierRow + 10; cz++)
            {
                Assert.IsNull(GlacierMesh.Plan(42, noGlacier, 0, cz, ChunkSize, 65));
                Assert.IsNull(GlacierMesh.Plan(42, noFeatures, 0, cz, ChunkSize, 65));
                Assert.IsNull(GlacierMesh.Plan(42, null, 0, cz, ChunkSize, 65));
            }
        }

        [Test]
        public void Seams_EveryCrevasseQuadIsOpenOnce_AcrossChunkEdges()
        {
            var s = DefaultSettings();
            const int resolution = 65;      // one cell per quad
            const int n = resolution - 1;

            foreach (int seed in Seeds)
            {
                int cz0 = FirstGlacierRow, cz1 = FirstGlacierRow + 5;
                int cx0 = -2, cx1 = 2;
                var open = new HashSet<long>();

                for (int cz = cz0; cz <= cz1; cz++)
                {
                    for (int cx = cx0; cx <= cx1; cx++)
                    {
                        GlacierCell[] plan = GlacierMesh.Plan(seed, s, cx, cz, ChunkSize, resolution);
                        if (plan == null) continue;
                        for (int j = 0; j < n; j++)
                        {
                            for (int i = 0; i < n; i++)
                            {
                                if (plan[j * n + i] != GlacierCell.Hole) continue;
                                long key = Key(QuadOf(GlacierMesh.CellCentre(cx, ChunkSize, resolution, i)),
                                    QuadOf(GlacierMesh.CellCentre(cz, ChunkSize, resolution, j)));
                                Assert.IsTrue(open.Add(key), $"seed {seed}: a quad left open by two chunks");
                            }
                        }
                    }
                }

                // Every quad of every crevasse inside the block is open, and nothing else is
                double minX = GlacierMesh.VertexCoord(cx0, ChunkSize, resolution, 0);
                double maxX = GlacierMesh.VertexCoord(cx1, ChunkSize, resolution, n);
                double minZ = GlacierMesh.VertexCoord(cz0, ChunkSize, resolution, 0);
                double maxZ = GlacierMesh.VertexCoord(cz1, ChunkSize, resolution, n);
                var crevasses = new List<Crevasse>();
                GlacierLayout.CrevassesInRect(seed, s, minX, minZ, maxX, maxZ, crevasses);

                int expected = 0;
                foreach (Crevasse c in crevasses)
                {
                    for (int qb = c.Top; qb < c.Bottom; qb++)
                    {
                        Assert.IsTrue(c.TryGetSpan(qb, out int first, out int end));
                        for (int qa = first; qa < end; qa++)
                        {
                            double x = qa * GlacierLayout.Quad, z = qb * GlacierLayout.Quad;
                            if (x < minX || x >= maxX || z < minZ || z >= maxZ) continue;
                            expected++;
                            Assert.IsTrue(open.Contains(Key(qa, qb)), $"seed {seed}: quad ({qa},{qb}) of a crevasse is not open");
                        }
                    }
                }

                Assert.AreEqual(expected, open.Count, $"seed {seed}: open quads that are not a crevasse's");
                Assert.Greater(expected, 0, $"seed {seed}: no crevasse in the block");
            }
        }

        private static long Key(int qa, int qb) => ((long)qa << 32) ^ (uint)qb;

        [Test]
        public void IceCells_AreTheIce_AndHolesOnlyOnFullIce()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                foreach (int resolution in Resolutions)
                {
                    int n = resolution - 1;
                    for (int cz = FirstGlacierRow; cz < FirstGlacierRow + 8; cz++)
                    {
                        GlacierCell[] plan = GlacierMesh.Plan(seed, s, 1, cz, ChunkSize, resolution);
                        for (int j = 0; j < n; j++)
                        {
                            double z = GlacierMesh.CellCentre(cz, ChunkSize, resolution, j);
                            for (int i = 0; i < n; i++)
                            {
                                double x = GlacierMesh.CellCentre(1, ChunkSize, resolution, i);
                                double amount = GlacierLayout.IceAmount(seed, s, x, z);     // creek by creek in the boulder field
                                GlacierCell cell = plan == null ? GlacierCell.Snow : plan[j * n + i];

                                if (cell == GlacierCell.Hole)
                                {
                                    Assert.AreEqual(1.0, amount, 1e-12, "a crevasse off the full ice");
                                    continue;
                                }

                                Assert.AreEqual(GlacierMesh.IsIce(seed, s, x, z), cell == GlacierCell.Ice,
                                    $"seed {seed} res {resolution} at ({x},{z})");
                                if (GlacierLayout.OnBridge(seed, s, x, z))
                                {
                                    Assert.AreEqual(GlacierCell.Snow, cell, "a bridge over a crevasse is snow");
                                    continue;
                                }
                                if (SnowTunnelLayout.OnSnow(seed, s, x, z))
                                {
                                    Assert.AreEqual(GlacierCell.Snow, cell, "so is a snow tunnel's floor");
                                    continue;
                                }
                                if (amount >= 1) Assert.AreEqual(GlacierCell.Ice, cell);
                                if (amount <= 0) Assert.AreEqual(GlacierCell.Snow, cell);
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void IceEdge_IsRagged_AndFollowsTheIceAmount()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                // Down the fade into the first field: cells by how icy their row is
                int[] ice = new int[3], all = new int[3];
                double start = GlacierLayout.FieldStart(0);
                for (double z = start + 0.5; z < start + GlacierLayout.Edge; z += 1)
                {
                    double amount = GlacierLayout.IceAmount(seed, s, 0, z);
                    int bin = amount < 0.15 ? 0 : (amount > 0.4 && amount < 0.6 ? 1 : (amount > 0.85 ? 2 : -1));
                    if (bin < 0) continue;

                    for (double x = -2000; x < 2000; x += GlacierLayout.Quad)
                    {
                        all[bin]++;
                        if (GlacierMesh.IsIce(seed, s, x + 2, z)) ice[bin]++;
                    }
                }

                double low = ice[0] / (double)all[0];
                double middle = ice[1] / (double)all[1];
                double high = ice[2] / (double)all[2];
                Assert.Less(low, 0.1, $"seed {seed}: too much ice where there is hardly any");
                Assert.Greater(middle, 0.25, $"seed {seed}: the edge is not ragged");
                Assert.Less(middle, 0.75, $"seed {seed}: the edge is not ragged");
                Assert.Greater(high, 0.9, $"seed {seed}: too little ice where it is nearly full");
            }
        }

        [Test]
        public void CellCentreAt_IsTheCentreOfTheCellAPointIsIn()
        {
            foreach (int resolution in Resolutions)
            {
                int n = resolution - 1;
                double spacing = ChunkSize / n;
                foreach (int coord in new[] { -3, -1, 0, 2, FirstGlacierRow, FirstGlacierRow + 9 })
                {
                    for (int i = 0; i < n; i++)
                    {
                        double corner = GlacierMesh.VertexCoord(coord, ChunkSize, resolution, i);
                        double centre = GlacierMesh.CellCentre(coord, ChunkSize, resolution, i);
                        foreach (double across in new[] { 0.01, 0.5, 0.99 })
                        {
                            // To the bit, so a point is judged on exactly the numbers its cell was
                            Assert.AreEqual(centre, GlacierMesh.CellCentreAt(corner + across * spacing, ChunkSize, resolution),
                                $"res {resolution} chunk {coord} cell {i} at {across}");
                        }
                    }
                }
            }
        }

        [Test]
        public void IceUnder_AnyPointOfACell_IsHowTheCellIsDrawn()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                foreach (int resolution in Resolutions)
                {
                    var tally = new FadeTally();

                    // The fades at both ends of the first two ice fields, where the edge is ragged
                    for (int band = 0; band < 2; band++)
                    {
                        CheckFade(seed, s, resolution, GlacierLayout.FieldStart(band), ref tally);
                        CheckFade(seed, s, resolution, GlacierLayout.FieldEnd(seed, band) - GlacierLayout.Edge, ref tally);
                    }

                    string where = $"seed {seed} res {resolution}";
                    Assert.Greater(tally.IceCells, 0, where + ": no ice in the fades");
                    Assert.Greater(tally.SnowCells, 0, where + ": no snow in the fades");

                    // The ice amount changes across a cell in the fades: judged where a mark is rather than
                    // at the cell's centre, some marks would not match the cell drawn under them
                    Assert.Greater(tally.WrongAtThePoint, 0, where + ": no cell the ice amount turns inside");
                }
            }
        }

        /// <summary>How the cells looked at were drawn, and how often the ice at the point itself said otherwise.</summary>
        private struct FadeTally
        {
            public int IceCells, SnowCells, WrongAtThePoint;
        }

        /// <summary>Shares of the way across a cell, each way: near either edge and in the middle.</summary>
        private static readonly double[] Across = { 0.02, 0.5, 0.98 };

        /// <summary>Every cell of chunk column 0 in the fade that starts at fadeTop: IsIceUnder says how it is drawn.</summary>
        private static void CheckFade(int seed, TerrainFeatureSettings s, int resolution, double fadeTop, ref FadeTally tally)
        {
            int n = resolution - 1;
            double spacing = ChunkSize / n;
            int firstRow = (int)Math.Round(fadeTop / ChunkSize);
            int lastRow = (int)Math.Round((fadeTop + GlacierLayout.Edge) / ChunkSize);
            for (int cz = firstRow; cz <= lastRow; cz++)
            {
                GlacierCell[] plan = GlacierMesh.Plan(seed, s, 0, cz, ChunkSize, resolution);
                for (int j = 0; j < n; j++)
                {
                    double top = GlacierMesh.VertexCoord(cz, ChunkSize, resolution, j);
                    if (top + spacing < fadeTop || top > fadeTop + GlacierLayout.Edge) continue;

                    for (int i = 0; i < n; i++)
                    {
                        GlacierCell cell = plan == null ? GlacierCell.Snow : plan[j * n + i];
                        if (cell == GlacierCell.Hole) continue;
                        if (cell == GlacierCell.Ice) tally.IceCells++;
                        else tally.SnowCells++;

                        double left = GlacierMesh.VertexCoord(0, ChunkSize, resolution, i);
                        CheckCell(seed, s, resolution, left, top, cell == GlacierCell.Ice, ref tally);
                    }
                }
            }
        }

        /// <summary>Nine points of the cell that starts at (left, top), a grid spacing each way.</summary>
        private static void CheckCell(int seed, TerrainFeatureSettings s, int resolution, double left, double top,
            bool drawnIce, ref FadeTally tally)
        {
            double spacing = ChunkSize / (resolution - 1);
            foreach (double down in Across)
            {
                foreach (double side in Across)
                {
                    double x = left + side * spacing;
                    double z = top + down * spacing;
                    Assert.AreEqual(drawnIce, GlacierMesh.IsIceUnder(seed, s, x, z, ChunkSize, resolution),
                        $"seed {seed} res {resolution} at ({x}, {z})");
                    if (GlacierMesh.IsIce(seed, s, x, z) != drawnIce) tally.WrongAtThePoint++;
                }
            }
        }

        [Test]
        public void EdgeThreshold_StaysInsideTheFade()
        {
            foreach (int seed in Seeds)
            {
                for (double x = -300; x < 300; x += 3.7)
                {
                    for (double z = GlacierLayout.StartZ; z < GlacierLayout.StartZ + 2600; z += 41.3)
                    {
                        double t = GlacierMesh.EdgeThreshold(seed, x, z);
                        Assert.GreaterOrEqual(t, 0.05 - 1e-9);
                        Assert.LessOrEqual(t, 0.95 + 1e-9);
                    }
                }
            }
        }

        [Test]
        public void Plan_IsTheSameEveryTime()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                for (int cz = FirstGlacierRow; cz < FirstGlacierRow + 6; cz++)
                {
                    GlacierCell[] a = GlacierMesh.Plan(seed, s, -1, cz, ChunkSize, 65);
                    GlacierCell[] b = GlacierMesh.Plan(seed, s, -1, cz, ChunkSize, 65);
                    if (a == null)
                    {
                        Assert.IsNull(b);
                        continue;
                    }
                    CollectionAssert.AreEqual(a, b);
                }
            }
        }

        [Test]
        public void VertexCoords_MatchTheChunkLayout_AndMeetAtChunkEdges()
        {
            foreach (int resolution in Resolutions)
            {
                int n = resolution - 1;
                for (int coord = -3; coord <= 40; coord++)
                {
                    // Chunk centre at coord * size, vertices from -size/2 to +size/2 around it
                    Assert.AreEqual(coord * (double)ChunkSize - ChunkSize / 2, GlacierMesh.VertexCoord(coord, ChunkSize, resolution, 0), 1e-9);
                    Assert.AreEqual(coord * (double)ChunkSize + ChunkSize / 2, GlacierMesh.VertexCoord(coord, ChunkSize, resolution, n), 1e-9);

                    // The last vertex of one chunk is the first of the next, to the bit
                    Assert.AreEqual(GlacierMesh.VertexCoord(coord, ChunkSize, resolution, n),
                        GlacierMesh.VertexCoord(coord + 1, ChunkSize, resolution, 0));
                }
            }
        }
    }
}
