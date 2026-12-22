using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The crevasses drawn (CrevasseArt): torn walls on every edge of every hole and nowhere else,
    /// facing into it and meeting the rim with no gap; collapsed bridges that nobody could take for a
    /// way across; marker wands outside the slots, each built once by the chunk its foot is in;
    /// nothing off the glacier.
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

        /// <summary>The triangles that are a wall's: steep, in the ice surfaces that hold nothing else.</summary>
        private static readonly string[] WallOnly = { CrevasseArt.WallPart, CrevasseArt.DeepPart };

        [Test]
        public void Walls_LineEveryEdgeOfEveryHole_AndFaceIntoIt()
        {
            var s = DefaultSettings();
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
                        int openCells = 0, edges = 0, floors = 0;
                        for (int j = 0; j < n; j++)
                        {
                            bool before = false;
                            double z = GlacierMesh.CellCentre(cz, ChunkSize, resolution, j);
                            for (int i = 0; i < n; i++)
                            {
                                double x = GlacierMesh.CellCentre(cx, ChunkSize, resolution, i);
                                bool open = GlacierLayout.IsCrevasse(seed, s, x, z);
                                if (open && !before) floors++;
                                before = open;
                                if (!open) continue;
                                openCells++;
                                if (!GlacierLayout.IsCrevasse(seed, s, x - spacing, z)) edges++;
                                if (!GlacierLayout.IsCrevasse(seed, s, x + spacing, z)) edges++;
                                if (!GlacierLayout.IsCrevasse(seed, s, x, z - spacing)) edges++;
                                if (!GlacierLayout.IsCrevasse(seed, s, x, z + spacing)) edges++;
                            }
                        }

                        string where = $"seed {seed} res {resolution} chunk ({cx},{cz})";
                        Assert.Greater(openCells, 0, where);
                        Assert.AreEqual(2 * CrevasseArt.WallBands * edges, Triangles(model, CrevasseArt.WallPart), $"{where}: a wall at every hole edge");
                        Assert.AreEqual(2 * CrevasseArt.DeepBands * edges, Triangles(model, CrevasseArt.DeepPart), where);
                        Assert.AreEqual(2 * CrevasseArt.AbyssBands * edges + 2 * floors, Triangles(model, CrevasseArt.AbyssPart), $"{where}: the deepest band and the floor");
                        Assert.GreaterOrEqual(Triangles(model, CrevasseArt.LipPart), 2 * CrevasseArt.LipBands * edges, where);

                        // Every wall hangs in the hole, faces into it and has solid ice close behind it
                        foreach (string band in WallOnly)
                        {
                            ArtPart part = Part(model, band);
                            for (int t = 0; t < part.Vertices.Count; t += 3)
                            {
                                Vec3 normal = part.Normals[t];
                                double flat = Math.Sqrt(normal.X * normal.X + normal.Z * normal.Z);
                                Vec3 a = part.Vertices[t], b = part.Vertices[t + 1], c = part.Vertices[t + 2];
                                double mx = (a.X + b.X + c.X) / 3.0 + ox, mz = (a.Z + b.Z + c.Z) / 3.0 + oz;
                                Assert.IsTrue(GlacierLayout.NearCrevasse(seed, s, mx, mz, 0.05), $"{where}: a {band} wall at ({mx},{mz}) in the ice");
                                Assert.Greater(flat, 0.1, $"{where}: a {band} wall at ({mx},{mz}) lies flat");     // a ledge may nearly

                                // Behind it, or a little aside of behind where the torn face turns along the edge
                                bool ice = false;
                                for (int turn = -3; turn <= 3 && !ice; turn++)
                                {
                                    double cos = Math.Cos(turn * 0.35), sin = Math.Sin(turn * 0.35);
                                    double dx = -(normal.X * cos - normal.Z * sin) / flat, dz = -(normal.X * sin + normal.Z * cos) / flat;
                                    for (double d = 0; d < 3.2 && !ice; d += 0.2) ice = !GlacierLayout.IsCrevasse(seed, s, mx + dx * d, mz + dz * d);
                                }
                                Assert.IsTrue(ice, $"{where}: a {band} wall at ({mx},{mz}) with a hole behind it");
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
                    double ox = cx * (double)ChunkSize, oz = cz * (double)ChunkSize;

                    // Every rim corner has a wall that starts at the snow's own height within a hand's
                    // breadth of it, under a cornice that covers the gap between
                    var tops = new List<Vec3>();
                    foreach (Vec3 v in Part(model, CrevasseArt.LipPart).Vertices) tops.Add(v);
                    var snow = Part(model, CrevasseArt.SnowPart).Vertices;
                    int rims = 0;
                    for (int j = 1; j < 64; j++)
                    {
                        for (int i = 1; i < 64; i++)
                        {
                            float x = i * 4f - 128f, z = j * 4f - 128f;
                            int open = 0;
                            for (int k = 0; k < 4; k++)
                            {
                                if (GlacierLayout.IsCrevasse(seed, s, x + ox + (k < 2 ? -2 : 2), z + oz + (k % 2 == 0 ? -2 : 2))) open++;
                            }
                            if (open == 0 || open == 4) continue;
                            rims++;
                            float rim = Height(x, z);
                            Assert.IsTrue(tops.Exists(v => Math.Abs(v.X - x) <= 0.35f && Math.Abs(v.Z - z) <= 0.35f && Math.Abs(v.Y - rim) < 1e-3f),
                                $"seed {seed} chunk ({cx},{cz}): no wall from the rim at ({x},{z})");
                            Assert.IsTrue(snow.Exists(v => Math.Abs(v.X - x) <= 0.21f && Math.Abs(v.Z - z) <= 0.21f && v.Y > rim + 0.1f),
                                $"seed {seed} chunk ({cx},{cz}): no cornice over the rim at ({x},{z})");
                        }
                    }
                    Assert.Greater(rims, 0);

                    // The deepest band and the floor reach down as far as the abyss does, and nothing goes further
                    float deepest = float.MaxValue;
                    foreach (Vec3 v in Part(model, CrevasseArt.AbyssPart).Vertices) deepest = Math.Min(deepest, v.Y - Height(v.X, v.Z));
                    Assert.AreEqual(-CrevasseArt.FloorDepth, deepest, 1e-3f);
                    foreach (string band in WallOnly)
                    {
                        foreach (Vec3 v in Part(model, band).Vertices) Assert.Greater(v.Y - Height(v.X, v.Z), -CrevasseArt.DeepDepth * 1.2f);
                    }
                }
            }
        }

        [Test]
        public void TornFaces_ReachIntoTheHole_ButNeverAcrossIt()
        {
            // Jagged: the walls stand out by different amounts from corner to corner. Yet the snow over the
            // lip never hides the hole: no more than MostReach of it, so a slot of two quads still shows 4 m
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                foreach ((int cx, int cz) in ChunksWithCrevasses(seed, s, 4))
                {
                    ArtModel model = CrevasseArt.Build(seed, s, cx, cz, ChunkSize, 65, Height);
                    double ox = cx * (double)ChunkSize, oz = cz * (double)ChunkSize;
                    int near = 0, far = 0;
                    foreach (Vec3 v in Part(model, CrevasseArt.SnowPart).Vertices)
                    {
                        double x = v.X + ox, z = v.Z + oz;
                        if (!GlacierLayout.IsCrevasse(seed, s, x, z) || v.Y < Height(v.X, v.Z) - 0.05f) continue;
                        double rim = double.MaxValue;
                        for (int k = 0; k < 16; k++)
                        {
                            double angle = k * Math.PI / 8;
                            for (double d = 0; d < 4; d += 0.05)
                            {
                                if (GlacierLayout.IsCrevasse(seed, s, x + Math.Cos(angle) * d, z + Math.Sin(angle) * d)) continue;
                                rim = Math.Min(rim, d);
                                break;
                            }
                        }
                        Assert.LessOrEqual(rim, CrevasseArt.MostReach + 0.06, $"seed {seed} chunk ({cx},{cz}): snow {rim} m out over the hole");
                        if (rim < 0.6) near++;
                        if (rim > 1.0) far++;
                    }
                    Assert.Greater(near, 10, "it has broken away in places");
                    Assert.Greater(far, 10, "and is built out in others");
                }
            }
        }

        [Test]
        public void CollapsedBridges_StandOnSomeCrevasses_WellInsideThem()
        {
            var s = DefaultSettings();
            var rows = new int[2];
            foreach (int seed in Seeds)
            {
                var crevasses = new List<Crevasse>();
                GlacierLayout.CrevassesInRect(seed, s, -3000, GlacierLayout.StartZ, 3000, GlacierLayout.StartZ + 2700, crevasses);
                int with = 0;
                foreach (Crevasse c in crevasses)
                {
                    int count = CrevasseArt.BridgeRows(seed, c, rows);
                    Assert.LessOrEqual(count, 2);
                    if (count > 0) with++;
                    for (int k = 0; k < count; k++)
                    {
                        Assert.GreaterOrEqual(rows[k], c.Top + 10);
                        Assert.LessOrEqual(rows[k], c.Bottom - 10);
                    }
                    if (count == 2) Assert.GreaterOrEqual(rows[1] - rows[0], 3, "room between the two");
                }
                Assert.That(with / (double)crevasses.Count, Is.InRange(0.4, 0.7));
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
                            Assert.IsTrue(GlacierLayout.NearCrevasse(seed, s, x, z, 4.9),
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
                        // Out from the edge beside it, which wanders
                        int side = k < perSide ? -1 : 1;
                        Assert.AreEqual(c.EdgeX(side, zs[k], 2.4) + side * CrevasseArt.WandOffset, xs[k], 1e-9);
                        Assert.That(c.Distance(xs[k], zs[k]), Is.InRange(CrevasseArt.WandOffset - 1e-9, 4.0));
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
