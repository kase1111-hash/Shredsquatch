using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The crevasses drawn (CrevasseArt): walls on every edge of every hole and nowhere else,
    /// facing into it and meeting the rim with no gap; marker wands outside the slots, each
    /// built once by the chunk its foot is in; nothing off the glacier.
    /// </summary>
    [TestFixture]
    public class CrevasseArtTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };
        private static readonly int[] Resolutions = { 65, 129 };
        private const float ChunkSize = 256f;

        private static TerrainFeatureSettings DefaultSettings() => new TerrainFeatureSettings();

        // A bumpy slope in chunk space, defined everywhere (the overhang looks behind the rim)
        private static float Height(float x, float z) => 3f + 0.8f * (float)Math.Sin(x * 0.07f) + 0.5f * (float)Math.Cos(z * 0.05f) - 0.12f * z;

        private static int FirstGlacierRow => (int)Math.Floor(GlacierLayout.FieldStart(0) / ChunkSize);

        /// <summary>Glacier chunks that hold at least one open quad.</summary>
        private static List<(int x, int z)> ChunksWithCrevasses(int seed, TerrainFeatureSettings s, int count)
        {
            var found = new List<(int, int)>();
            for (int cz = FirstGlacierRow; cz < FirstGlacierRow + 12 && found.Count < count; cz++)
            {
                for (int cx = -2; cx <= 2 && found.Count < count; cx++)
                {
                    GlacierCell[] plan = GlacierMesh.Plan(seed, s, cx, cz, ChunkSize, 65);
                    if (plan != null && Array.IndexOf(plan, GlacierCell.Hole) >= 0) found.Add((cx, cz));
                }
            }
            Assert.Greater(found.Count, 0, $"seed {seed}: no chunk with a crevasse");
            return found;
        }

        private static ArtPart Part(ArtModel model, string name)
        {
            foreach (ArtPart part in model.Parts)
            {
                if (part.Name == name) return part;
            }
            return null;
        }

        private static int Triangles(ArtModel model, string name)
        {
            ArtPart part = Part(model, name);
            return part == null ? 0 : part.TriangleCount;
        }

        private static bool IsHorizontal(Vec3 n) => Math.Abs(n.Y) < 1e-4f && (Math.Abs(Math.Abs(n.X) - 1f) < 1e-4f || Math.Abs(Math.Abs(n.Z) - 1f) < 1e-4f);

        [Test]
        public void Walls_LineEveryEdgeOfEveryHole_AndFaceIntoIt()
        {
            var s = DefaultSettings();
            string[] bands = { CrevasseArt.LipPart, CrevasseArt.WallPart, CrevasseArt.DeepPart, CrevasseArt.AbyssPart };

            foreach (int seed in Seeds)
            {
                foreach (int resolution in Resolutions)
                {
                    foreach ((int cx, int cz) in ChunksWithCrevasses(seed, s, 4))
                    {
                        ArtModel model = CrevasseArt.Build(seed, s, cx, cz, ChunkSize, resolution, Height);
                        double ox = cx * (double)ChunkSize, oz = cz * (double)ChunkSize;

                        // Count the hole edges independently: an open cell beside a solid one
                        int n = resolution - 1;
                        double spacing = ChunkSize / (double)n;
                        int openCells = 0, edges = 0;
                        for (int j = 0; j < n; j++)
                        {
                            double z = GlacierMesh.CellCentre(cz, ChunkSize, resolution, j);
                            for (int i = 0; i < n; i++)
                            {
                                double x = GlacierMesh.CellCentre(cx, ChunkSize, resolution, i);
                                if (!GlacierLayout.IsCrevasse(seed, s, x, z)) continue;
                                openCells++;
                                if (!GlacierLayout.IsCrevasse(seed, s, x - spacing, z)) edges++;
                                if (!GlacierLayout.IsCrevasse(seed, s, x + spacing, z)) edges++;
                                if (!GlacierLayout.IsCrevasse(seed, s, x, z - spacing)) edges++;
                                if (!GlacierLayout.IsCrevasse(seed, s, x, z + spacing)) edges++;
                            }
                        }

                        string where = $"seed {seed} res {resolution} chunk ({cx},{cz})";
                        Assert.Greater(openCells, 0, where);
                        Assert.AreEqual(2 * edges, Triangles(model, CrevasseArt.WallPart), $"{where}: one wall per hole edge");
                        Assert.AreEqual(2 * edges, Triangles(model, CrevasseArt.DeepPart), where);
                        Assert.AreEqual(2 * edges + 2 * openCells, Triangles(model, CrevasseArt.AbyssPart), $"{where}: the deepest band and the floor");

                        // Every wall faces into the hole, with solid ice behind it
                        foreach (string band in bands)
                        {
                            ArtPart part = Part(model, band);
                            Assert.IsNotNull(part, $"{where}: no {band}");
                            for (int t = 0; t < part.Vertices.Count; t += 3)
                            {
                                Vec3 normal = part.Normals[t];
                                if (!IsHorizontal(normal)) continue;     // the floor, and icicles

                                Vec3 a = part.Vertices[t], b = part.Vertices[t + 1], c = part.Vertices[t + 2];
                                double mx = (a.X + b.X + c.X) / 3.0 + ox, mz = (a.Z + b.Z + c.Z) / 3.0 + oz;
                                Assert.IsTrue(GlacierLayout.IsCrevasse(seed, s, mx + normal.X * 0.6, mz + normal.Z * 0.6),
                                    $"{where}: a {band} wall at ({mx},{mz}) faces away from the hole");
                                Assert.IsFalse(GlacierLayout.IsCrevasse(seed, s, mx - normal.X * 0.6, mz - normal.Z * 0.6),
                                    $"{where}: a {band} wall at ({mx},{mz}) with a hole behind it");
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void Walls_MeetTheRim_AndGoDownToTheFloor()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                foreach ((int cx, int cz) in ChunksWithCrevasses(seed, s, 3))
                {
                    ArtModel model = CrevasseArt.Build(seed, s, cx, cz, ChunkSize, 65, Height);

                    // The lip band runs from the rim (the surface's own height) down LipDepth
                    ArtPart lip = Part(model, CrevasseArt.LipPart);
                    int walls = 0;
                    for (int t = 0; t < lip.Vertices.Count; t += 3)
                    {
                        if (!IsHorizontal(lip.Normals[t])) continue;
                        walls++;

                        bool touchesRim = false;
                        for (int k = 0; k < 3; k++)
                        {
                            Vec3 v = lip.Vertices[t + k];
                            float rim = Height(v.X, v.Z);
                            bool atRim = Math.Abs(v.Y - rim) < 1e-3f;
                            bool atBand = Math.Abs(v.Y - (rim - CrevasseArt.LipDepth)) < 1e-3f;
                            Assert.IsTrue(atRim || atBand, $"a lip vertex at {v.Y}, rim {rim}");
                            touchesRim |= atRim;
                        }
                        Assert.IsTrue(touchesRim, "a lip triangle off the rim");
                    }
                    Assert.Greater(walls, 0);

                    // The deepest band reaches the floor
                    ArtPart abyss = Part(model, CrevasseArt.AbyssPart);
                    float deepest = float.MaxValue;
                    foreach (Vec3 v in abyss.Vertices)
                    {
                        deepest = Math.Min(deepest, v.Y - Height(v.X, v.Z));
                    }
                    Assert.AreEqual(-CrevasseArt.FloorDepth, deepest, 1e-3f);
                }
            }
        }

        [Test]
        public void Wands_StandOutsideTheSlots_AlongBothSides()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                foreach ((int cx, int cz) in ChunksWithCrevasses(seed, s, 6))
                {
                    ArtModel model = CrevasseArt.Build(seed, s, cx, cz, ChunkSize, 65, Height);
                    double ox = cx * (double)ChunkSize, oz = cz * (double)ChunkSize;

                    foreach (string name in new[] { CrevasseArt.PolePart, CrevasseArt.TipPart })
                    {
                        ArtPart part = Part(model, name);
                        if (part == null) continue;
                        foreach (Vec3 v in part.Vertices)
                        {
                            double x = v.X + ox, z = v.Z + oz;
                            Assert.IsFalse(GlacierLayout.NearCrevasse(seed, s, x, z, 2.0),
                                $"seed {seed} chunk ({cx},{cz}): a wand at ({x},{z}) within 2 m of a crevasse");
                            Assert.IsTrue(GlacierLayout.NearCrevasse(seed, s, x, z, 4.5),
                                $"seed {seed} chunk ({cx},{cz}): a wand at ({x},{z}) far from any crevasse");
                        }
                    }
                }
            }
        }

        [Test]
        public void WandFeet_EverySixteenMetres_ThreeMetresOut()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                var crevasses = new List<Crevasse>();
                GlacierLayout.CrevassesInRect(seed, s, -300, GlacierLayout.StartZ, 300, GlacierLayout.StartZ + 2600, crevasses);
                Assert.Greater(crevasses.Count, 0);

                foreach (Crevasse c in crevasses)
                {
                    var xs = new List<double>();
                    var zs = new List<double>();
                    CrevasseArt.WandFeet(c, xs, zs);

                    Assert.AreEqual(0, xs.Count % 2);
                    int perSide = xs.Count / 2;
                    Assert.GreaterOrEqual(perSide, 2);
                    for (int k = 0; k < xs.Count; k++)
                    {
                        Assert.AreEqual(k < perSide ? c.MinX - CrevasseArt.WandOffset : c.MaxX + CrevasseArt.WandOffset, xs[k], 1e-9);
                        Assert.GreaterOrEqual(zs[k], c.MinZ);
                        Assert.LessOrEqual(zs[k], c.MaxZ);
                        if (k % perSide > 0) Assert.AreEqual(CrevasseArt.WandSpacing, zs[k] - zs[k - 1], 1e-9);
                    }

                    // From one end of the slot nearly to the other: none of it unmarked for long
                    Assert.Less(zs[0] - c.MinZ, CrevasseArt.WandSpacing);
                    Assert.Less(c.MaxZ - zs[perSide - 1], CrevasseArt.WandSpacing);
                }
            }
        }

        [Test]
        public void EachWand_IsBuiltOnce_ByTheChunkItStandsIn()
        {
            var s = DefaultSettings();
            const int resolution = 65;
            foreach (int seed in Seeds)
            {
                int cz0 = FirstGlacierRow, cz1 = FirstGlacierRow + 5, cx0 = -2, cx1 = 2;
                double minX = GlacierMesh.VertexCoord(cx0, ChunkSize, resolution, 0);
                double maxX = GlacierMesh.VertexCoord(cx1, ChunkSize, resolution, resolution - 1);
                double minZ = GlacierMesh.VertexCoord(cz0, ChunkSize, resolution, 0);
                double maxZ = GlacierMesh.VertexCoord(cz1, ChunkSize, resolution, resolution - 1);

                // Where the wands should be: every foot inside the block
                var crevasses = new List<Crevasse>();
                GlacierLayout.CrevassesInRect(seed, s, minX - 10, minZ - 10, maxX + 10, maxZ + 10, crevasses);
                var feet = new List<(double x, double z)>();
                foreach (Crevasse c in crevasses)
                {
                    var xs = new List<double>();
                    var zs = new List<double>();
                    CrevasseArt.WandFeet(c, xs, zs);
                    for (int k = 0; k < xs.Count; k++)
                    {
                        if (xs[k] >= minX && xs[k] < maxX && zs[k] >= minZ && zs[k] < maxZ) feet.Add((xs[k], zs[k]));
                    }
                }
                Assert.Greater(feet.Count, 0, $"seed {seed}: no wands in the block");

                // Where they are: one cluster of glowing tip per wand, over all the block's chunks
                var tips = new List<(double x, double z)>();
                for (int cz = cz0; cz <= cz1; cz++)
                {
                    for (int cx = cx0; cx <= cx1; cx++)
                    {
                        ArtModel model = CrevasseArt.Build(seed, s, cx, cz, ChunkSize, resolution, Height);
                        ArtPart tip = Part(model, CrevasseArt.TipPart);
                        if (tip == null) continue;
                        foreach (Vec3 v in tip.Vertices)
                        {
                            double x = v.X + cx * (double)ChunkSize, z = v.Z + cz * (double)ChunkSize;
                            bool known = false;
                            foreach ((double x, double z) t in tips)
                            {
                                if ((t.x - x) * (t.x - x) + (t.z - z) * (t.z - z) < 1.5 * 1.5)
                                {
                                    known = true;
                                    break;
                                }
                            }
                            if (!known) tips.Add((x, z));
                        }
                    }
                }

                Assert.AreEqual(feet.Count, tips.Count, $"seed {seed}: wands built {tips.Count} times for {feet.Count} feet");
                foreach ((double x, double z) foot in feet)
                {
                    int near = 0;
                    foreach ((double x, double z) t in tips)
                    {
                        if ((t.x - foot.x) * (t.x - foot.x) + (t.z - foot.z) * (t.z - foot.z) < 1.5 * 1.5) near++;
                    }
                    Assert.AreEqual(1, near, $"seed {seed}: the wand at ({foot.x},{foot.z})");
                }
            }
        }

        [Test]
        public void SameChunk_SameModel()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                foreach ((int cx, int cz) in ChunksWithCrevasses(seed, s, 2))
                {
                    ArtModel a = CrevasseArt.Build(seed, s, cx, cz, ChunkSize, 65, Height);
                    ArtModel b = CrevasseArt.Build(seed, s, cx, cz, ChunkSize, 65, Height);
                    Assert.AreEqual(a.Parts.Count, b.Parts.Count);
                    for (int p = 0; p < a.Parts.Count; p++)
                    {
                        Assert.AreEqual(a.Parts[p].Name, b.Parts[p].Name);
                        CollectionAssert.AreEqual(a.Parts[p].Vertices, b.Parts[p].Vertices);
                    }
                }
            }
        }

        [Test]
        public void FitsTheFrameBudget()
        {
            // The game's chunks are on the 4 m grid (65 vertices a side); the 2 m grid has twice the edges
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                foreach (int resolution in Resolutions)
                {
                    int budget = resolution == 65 ? 16000 : 28000;
                    long total = 0;
                    int drawn = 0;
                    for (int cz = FirstGlacierRow; cz < FirstGlacierRow + 12; cz++)
                    {
                        for (int cx = -2; cx <= 2; cx++)
                        {
                            ArtModel model = CrevasseArt.Build(seed, s, cx, cz, ChunkSize, resolution, Height);
                            Assert.LessOrEqual(model.TriangleCount, budget, $"seed {seed} res {resolution} chunk ({cx},{cz})");
                            Assert.LessOrEqual(model.Parts.Count, 7, "one renderer per surface");
                            if (model.TriangleCount == 0) continue;
                            total += model.TriangleCount;
                            drawn++;
                        }
                    }

                    if (resolution == 65) Assert.Less(total / Math.Max(1, drawn), 9000, $"seed {seed}: the usual chunk");
                }
            }
        }

        [Test]
        public void Nothing_OffTheGlacier()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                for (int cz = -1; cz < FirstGlacierRow; cz++)
                {
                    Assert.AreEqual(0, CrevasseArt.Build(seed, s, 0, cz, ChunkSize, 65, Height).TriangleCount);
                }
            }

            var off = new TerrainFeatureSettings { Glacier = false };
            for (int cz = FirstGlacierRow; cz < FirstGlacierRow + 12; cz++)
            {
                Assert.AreEqual(0, CrevasseArt.Build(42, off, 0, cz, ChunkSize, 65, Height).TriangleCount);
            }
        }

        [Test]
        public void TheLook_ReadsAtNight()
        {
            // Glowing tips and lip; colours and glow within the toy palette's limits
            var s = DefaultSettings();
            (int cx, int cz) = ChunksWithCrevasses(42, s, 1)[0];
            ArtModel model = CrevasseArt.Build(42, s, cx, cz, ChunkSize, 65, Height);
            foreach (ArtPart part in model.Parts)
            {
                foreach (float channel in new[] { part.Color.R, part.Color.G, part.Color.B, part.Emission.R, part.Emission.G, part.Emission.B })
                {
                    Assert.GreaterOrEqual(channel, 0f, part.Name);
                    Assert.LessOrEqual(channel, 1f, part.Name);
                }
                Assert.AreEqual(0f, part.Metallic, part.Name);
            }

            Assert.IsFalse(Part(model, CrevasseArt.LipPart).Emission.IsBlack, "the lip glows");
            Assert.IsTrue(Part(model, CrevasseArt.AbyssPart).Emission.IsBlack, "the bottom is black");
            ArtPart tip = Part(model, CrevasseArt.TipPart);
            if (tip != null) Assert.IsFalse(tip.Emission.IsBlack, "the wand tips glow");
        }
    }
}
