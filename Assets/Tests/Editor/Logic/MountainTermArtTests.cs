using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The cornice and the loose stones (MountainTermArt): what they cost, that every face looks out, that the snow curls out over the gully from the left
    /// wall's lip only, that two chunks' halves of it meet, and that the big stones of the scree lie at the bottom.
    /// </summary>
    [TestFixture]
    public class MountainTermArtTests
    {
        private static readonly int[] Seeds = { 42, 7, 1234 };
        private static readonly TerrainFeatureSettings S = new TerrainFeatureSettings();
        private const double Chunk = 256;

        private static double Couloir => CourseMap.SectionStart(CourseSection.Couloir, 0);
        private static double From => Couloir + MountainTermArt.CorniceFrom;
        private static double To => Couloir + MountainTermArt.CorniceTo;     // where no tunnel shortens it

        // The snow with nothing but the couloir on the course's own slope, about 0 at its top
        private static Func<double, double, double> Snow(int seed)
        {
            double top = CourseMap.Drop(Couloir);
            return (x, z) => top - CourseMap.Drop(z) + CourseMap.CouloirWall(seed, x, z);
        }

        // A gully's cornice between two places down the slope, about an origin
        private static ArtModel Cornice(int seed, int gully, double minZ, double maxZ, double ox, double oz, bool light, out RockFaceSpec wall)
        {
            var model = new ArtModel { Name = "cornice" };
            wall = CouloirFaces.Line(seed, 0, gully, -1, 1, minZ, maxZ, ox, oz, Snow(seed), light);
            MountainTermArt.AddCornice(model, wall, minZ, maxZ, From, To, light);
            return model;
        }

        private static void Sound(ArtModel model)
        {
            foreach (ArtPart part in model.Parts)
            {
                Assert.AreEqual(part.Vertices.Count, part.Normals.Count);
                for (int i = 0; i < part.Vertices.Count; i += 3)
                {
                    Vec3 cross = Vec3.Cross(part.Vertices[i + 1] - part.Vertices[i], part.Vertices[i + 2] - part.Vertices[i]);
                    Assert.Greater(cross.Length, 0f);
                    for (int k = 0; k < 3; k++) Assert.Greater(Vec3.Dot(cross.Normalized(), part.Normals[i + k]), 0.99f, part.Name);
                }
            }
        }

        [Test]
        public void ACornice_StaysInsideItsBudget_InTwoParts()
        {
            foreach (int seed in Seeds)
            {
                for (int g = -2; g <= 2; g++)
                {
                    ArtModel full = Cornice(seed, g, From, To, 0, Couloir, false, out _), light = Cornice(seed, g, From, To, 0, Couloir, true, out _);
                    Assert.That(full.TriangleCount, Is.InRange(380, 460));
                    Assert.That(light.TriangleCount, Is.InRange(140, 190));
                    foreach (ArtModel model in new[] { full, light })
                    {
                        CollectionAssert.AreEquivalent(new[] { MountainTermArt.SnowPart, MountainTermArt.ShadePart }, model.Parts.ConvertAll(p => p.Name));
                        Sound(model);
                        model.Release();
                    }
                }
            }
        }

        [Test]
        public void ItCurlsOutOverTheGully_FromTheLipOfTheLeftWall()
        {
            foreach (int seed in Seeds)
            {
                for (int g = -2; g <= 2; g++)
                {
                    ArtModel model = Cornice(seed, g, From, To, 0, Couloir, false, out RockFaceSpec wall);
                    double furthest = 0, highest = 0;
                    foreach (ArtPart part in model.Parts)
                    {
                        foreach (Vec3 v in part.Vertices)
                        {
                            double z = Couloir + v.Z;
                            Assert.That(z, Is.InRange(From - 1.5, To + 1.5));

                            // Against the rock's own line, a couple of metres either way since it is square to that and not to the course
                            double foot = ScreeLayout.FootX(seed, 0, g, -1, v.Z), lip = LipAt(wall, v.Z);
                            Assert.That(v.X - foot, Is.InRange(-3.2, 4.0), $"seed {seed}, gully {g}");
                            Assert.That(v.Y - lip, Is.InRange(-2.4, 2.4));
                            furthest = Math.Max(furthest, v.X - foot);
                            highest = Math.Max(highest, v.Y - lip);

                            // High over whoever rides below it
                            Assert.Greater(v.Y - Snow(seed)(foot + 4.5, z), 7, "over the floor");
                        }
                    }
                    Assert.Greater(furthest, 1.4, "it stands out over the drop");
                    Assert.Greater(highest, 0.5);

                    // At its nose it has air under it: the shaded side looks down
                    ArtPart shade = model.Parts.Find(p => p.Name == MountainTermArt.ShadePart);
                    int down = 0;
                    for (int i = 0; i < shade.Normals.Count; i += 3) if (shade.Normals[i].Y < 0f) down++;
                    Assert.Greater(down, 0.8 * shade.Normals.Count / 3);
                }
            }
        }

        private static double LipAt(RockFaceSpec wall, double z)
        {
            for (int i = 0; i + 1 < wall.Line.Count; i++)
            {
                RockFaceSpec.Point a = wall.Line[i], b = wall.Line[i + 1];
                if (z < a.Z || z > b.Z || b.Z - a.Z < 1e-4) continue;
                return a.LipY + (b.LipY - a.LipY) * (z - a.Z) / (b.Z - a.Z);
            }
            return z < wall.Line[0].Z ? wall.Line[0].LipY : wall.Line[wall.Line.Count - 1].LipY;
        }

        [Test]
        public void TheHalvesOfTwoChunks_MeetInOneCurl()
        {
            foreach (bool light in new[] { false, true })
            {
                double seam = (Math.Floor(0.5 * (From + To) / Chunk) + 0.5) * Chunk;
                if (seam < From + 20 || seam > To - 20) seam = Math.Floor(0.5 * (From + To) / 8) * 8;
                foreach (int seed in Seeds)
                {
                    ArtModel above = Cornice(seed, 0, From, seam, 0, Couloir, light, out _), below = Cornice(seed, 0, seam, To, 100, Couloir + 300, light, out _), whole = Cornice(seed, 0, From, To, 0, Couloir, light, out _);
                    Assert.AreEqual(whole.TriangleCount, above.TriangleCount + below.TriangleCount);
                    HashSet<(int, int, int)> Edge(ArtModel m, double ox, double oz)
                    {
                        var on = new HashSet<(int, int, int)>();
                        foreach (ArtPart part in m.Parts) foreach (Vec3 v in part.Vertices) if (Math.Abs(v.Z + oz - seam) < 1.6) on.Add(((int)Math.Round((v.X + ox) * 50), (int)Math.Round(v.Y * 50), (int)Math.Round((v.Z + oz) * 50)));
                        return on;
                    }
                    HashSet<(int, int, int)> up = Edge(above, 0, Couloir), low = Edge(below, 100, Couloir + 300);
                    Assert.Greater(up.Count, 4);
                    foreach ((int x, int y, int z) in up) Assert.IsTrue(Near(low, x, y, z), $"seed {seed}: a gap at the seam");
                }
            }

            static bool Near(HashSet<(int, int, int)> on, int x, int y, int z)
            {
                for (int k = 0; k < 27; k++) if (on.Contains((x + k % 3 - 1, y + k / 3 % 3 - 1, z + k / 9 - 1))) return true;
                return false;
            }
        }

        [Test]
        public void NoTunnel_ComesThroughTheWallUnderIt_AndNearlyEveryGullyHasOne()
        {
            int gullies = 0, some = 0, whole = 0;
            for (int seed = 1; seed <= 60; seed++)
            {
                for (int cycle = 0; cycle < 2; cycle++)
                {
                    double start = CourseMap.SectionStart(CourseSection.Couloir, cycle);
                    for (int g = -3; g <= 3; g++)
                    {
                        gullies++;
                        if (!MountainTermArt.TryCornice(seed, cycle, g, out double from, out double to)) continue;
                        some++;
                        if (to - from > MountainTermArt.CorniceTo - MountainTermArt.CorniceFrom - 0.1) whole++;
                        Assert.GreaterOrEqual(from, start + MountainTermArt.CorniceFrom);
                        Assert.LessOrEqual(to, start + MountainTermArt.CorniceTo);
                        Assert.GreaterOrEqual(to - from, MountainTermArt.CorniceLeast);
                        Assert.AreEqual(0, Math.IEEERemainder(from, MountainTermArt.CorniceStep), 1e-6);
                        for (double z = from; z <= to; z += 1)
                        {
                            double foot = ScreeLayout.FootX(seed, cycle, g, -1, z - start);
                            for (int k = 0; k <= 12; k += 2) Assert.IsFalse(SnowTunnelThrough.InSlot(seed, foot - k, z), $"seed {seed}, gully {g}: a tunnel under it {z - start:F0} m down the couloir");
                        }
                    }
                }
            }
            Assert.Greater(some, 0.9 * gullies);
            Assert.Greater(whole, 0.3 * gullies);

            // On the first mountain a rider sees it is all there
            Assert.IsTrue(MountainTermArt.TryCornice(42, 0, 0, out double a, out double b));
            Assert.AreEqual(From, a, 1e-6);
            Assert.AreEqual(To, b, 1e-6);
        }

        [Test]
        public void TheScreesStones_AreFew_AndTheBigOnesLieAtTheBottom()
        {
            foreach (int seed in Seeds)
            {
                var fans = new List<ScreeLayout.Fan>();
                ScreeLayout.InRect(seed, S, -500, Couloir, 500, Couloir + CourseMap.CouloirLength, fans);
                Assert.IsNotEmpty(fans);
                Func<double, double, double> snow = Snow(seed);
                foreach (ScreeLayout.Fan fan in fans)
                {
                    foreach (bool light in new[] { false, true })
                    {
                        var model = new ArtModel { Name = "scree" };
                        MountainTermArt.AddScree(model, seed, in fan, fan.X, fan.Z, snow, light);
                        int heap = 2 * MountainTermArt.HeapStrips * (int)Math.Round(2 * ScreeLayout.HalfLong / (light ? MountainTermArt.HeapStepLight : MountainTermArt.HeapStep));
                        Assert.AreEqual((light ? MountainTermArt.ScreeStonesLight : MountainTermArt.ScreeStones) * MountainTermArt.ScreeStoneTriangles + heap, model.TriangleCount);
                        Assert.AreEqual(2, model.Parts.Count, "the stones, and the gravel of the heap");
                        Sound(model);

                        double nearWall = 0, atTheBottom = 0;
                        int near = 0, far = 0;
                        // The heap in its two greys, then the stones in theirs
                        var skin = new ArtModel { Name = "heap" };
                        MountainTermArt.AddHeap(skin, seed, in fan, fan.X, fan.Z, snow, light);
                        Assert.AreEqual(heap, skin.TriangleCount);
                        var v = new List<Vec3>();
                        foreach (ArtPart part in skin.Parts) v.AddRange(part.Vertices);
                        foreach (ArtPart part in model.Parts) v.AddRange(part.Vertices.GetRange(skin.Parts.Find(p => p.Name == part.Name).Vertices.Count, part.Vertices.Count - skin.Parts.Find(p => p.Name == part.Name).Vertices.Count));

                        // The heap is high against the wall, and out where a board gets to it is hardly over the snow
                        for (int i = 0; i < 3 * heap; i++)
                        {
                            double course = fan.Z + v[i].Z, footX = ScreeLayout.FootX(seed, 0, fan.Gully, fan.Side, course - Couloir), off = fan.Side * (footX - (fan.X + v[i].X));
                            double up = v[i].Y - snow(fan.X + v[i].X, course);
                            Assert.LessOrEqual(off, MountainTermArt.HeapOut + 0.26);
                            if (off > 5.2) Assert.Less(up, 0);
                            else if (off > CouloirFaces.Guide + 0.7) Assert.LessOrEqual(up, 0.26, $"{off} m out, where a rider gets to");
                            else if (off < 0.8 && Math.Abs(v[i].Z) < 4) Assert.Greater(up, 0.6, $"{off} m out");
                        }
                        for (double off = CouloirFaces.Guide + 0.5; off < 10; off += 0.1) Assert.LessOrEqual(MountainTermArt.Heap(off, 0) - 0.1, 0.26, $"{off} m out, where a rider gets to");
                        Assert.AreEqual(0, ScreeLayout.DriftShare(seed, S, 0, fan.Gully, fan.Side, fan.Z + 0.9 * ScreeLayout.HalfLong), "no drift lies over it");
                        Assert.AreEqual(1, ScreeLayout.DriftShare(seed, S, 0, fan.Gully, fan.Side, fan.Z + 20), "and past it there is one");
                        for (int i = 3 * heap; i < v.Count; i += 3 * MountainTermArt.ScreeStoneTriangles)
                        {
                            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
                            double over = double.MinValue;
                            for (int k = i; k < i + 3 * MountainTermArt.ScreeStoneTriangles; k++)
                            {
                                minX = Math.Min(minX, v[k].X);
                                maxX = Math.Max(maxX, v[k].X);
                                minZ = Math.Min(minZ, v[k].Z);
                                maxZ = Math.Max(maxZ, v[k].Z);
                            }
                            double x = 0.5 * (minX + maxX), z = 0.5 * (minZ + maxZ), size = Math.Max(maxX - minX, maxZ - minZ);
                            double middle = snow(fan.X + x, fan.Z + z);
                            for (int k = i; k < i + 3 * MountainTermArt.ScreeStoneTriangles; k++) over = Math.Max(over, v[k].Y - middle);
                            Assert.That(size, Is.InRange(0.06, 0.47));
                            double o = fan.Side * (ScreeLayout.FootX(seed, 0, fan.Gully, fan.Side, fan.Z + z - Couloir) - (fan.X + x));
                            Assert.That(over - MountainTermArt.Heap(o, z / ScreeLayout.HalfLong), Is.InRange(-0.12, 0.42), "it lies in the snow or on the heap, and is no rock to stop at");
                            Assert.That(o, Is.InRange(0.2, ScreeLayout.Out + 0.1));
                            Assert.LessOrEqual(Math.Abs(z), ScreeLayout.HalfLong);
                            if (o < 3) { nearWall += size; near++; }
                            else if (o > 6) { atTheBottom += size; far++; }
                        }
                        Assert.Greater(atTheBottom / far, 1.4 * nearWall / near, "the big ones roll furthest");
                    }
                }
            }
        }

        [Test]
        public void TheMorainesStones_LieAlongItsCrest_AndEachBelongsToOneChunk()
        {
            foreach (int seed in Seeds)
            {
                double end = GlacierLayout.FieldEnd(seed, 0), row = Math.Round((end + MoraineLayout.Middle) / Chunk) * Chunk;
                Func<double, double, double> snow = (x, z) => 0;
                foreach (bool light in new[] { false, true })
                {
                    var whole = new ArtModel();
                    MountainTermArt.AddMoraineStones(whole, seed, S, -128, row - 384, 384, row + 384, 0, row, snow, light);
                    int parts = 0;
                    for (int cx = 0; cx < 2; cx++)
                    {
                        for (int cz = -1; cz <= 1; cz++)
                        {
                            var one = new ArtModel();
                            MountainTermArt.AddMoraineStones(one, seed, S, cx * Chunk - 128, row + cz * Chunk - 128, cx * Chunk + 128, row + cz * Chunk + 128, cx * Chunk, row + cz * Chunk, snow, light);
                            Assert.LessOrEqual(one.Parts.Count, 2);
                            Assert.LessOrEqual(one.TriangleCount, light ? 1500 : 4500);
                            Sound(one);
                            parts += one.TriangleCount;
                        }
                    }
                    Assert.AreEqual(whole.TriangleCount, parts);
                    Assert.Greater(whole.TriangleCount, 2 * (light ? 1350 : 4100));
                    foreach (ArtPart part in whole.Parts)
                    {
                        foreach (Vec3 v in part.Vertices)
                        {
                            Assert.Less(Math.Abs(row + v.Z - MoraineLayout.Crest(seed, 0, v.X)), MountainTermArt.StonesReach + 0.5);
                            Assert.Less(v.Y, 0.25f, "nothing that looks as if it would stop a board");
                        }
                    }
                }

                var none = new ArtModel();
                MountainTermArt.AddMoraineStones(none, seed, new TerrainFeatureSettings { Moraine = false }, -128, row - 384, 384, row + 384, 0, row, snow, false);
                Assert.AreEqual(0, none.TriangleCount);
            }
        }
    }
}
