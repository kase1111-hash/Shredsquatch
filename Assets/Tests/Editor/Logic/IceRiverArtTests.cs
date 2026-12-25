using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The ice river as it is built, chunk by chunk: smooth where it is ridden, whole from one chunk to the next, open where its holes are,
    /// nothing in the way under its signs, and no more triangles than a phone can take.
    /// </summary>
    [TestFixture]
    public class IceRiverArtTests
    {
        private static readonly int[] Seeds = { 42, 777 };

        private static IEnumerable<RiverStretch> Chunks(int seed, bool light, int cycle = 0)
        {
            double start = IceRiverLayout.Start(cycle), end = start + CourseMap.IceRiverLength;
            for (double z = Math.Floor((start + 128) / 256) * 256 - 128; z < end; z += 256) yield return new RiverStretch(seed, cycle, 0, z, z + 256, light);
        }

        private static IEnumerable<ArtPart> Parts(RiverIce ice)
        {
            return new[] { ice.Ice, ice.Packed, ice.Rims, ice.Under, ice.Bends, ice.Falls, ice.Wedges };
        }

        private static void Sound(ArtPart part, string what)
        {
            Assert.AreEqual(0, part.Vertices.Count % 3, what);
            Assert.AreEqual(part.Vertices.Count, part.Normals.Count, what);
            if (part.Uvs.Count > 0) Assert.AreEqual(part.Vertices.Count, part.Uvs.Count, what);
            for (int i = 0; i < part.Vertices.Count; i++)
            {
                Vec3 v = part.Vertices[i], n = part.Normals[i];
                Assert.IsFalse(float.IsNaN(v.X + v.Y + v.Z) || float.IsInfinity(v.X + v.Y + v.Z), what);
                Assert.AreEqual(1f, n.Length, 0.01f, what + ": a normal");
            }
        }

        [Test]
        public void EveryChunksPiece_IsSound_AndSmallEnough([Values(false, true)] bool light)
        {
            foreach (int seed in Seeds)
            {
                foreach (RiverStretch s in Chunks(seed, light))
                {
                    RiverStretch stretch = s;
                    string what = $"seed {seed}, from {s.From}";
                    RiverIce ice = IceRiverArt.Ice(in stretch);
                    int triangles = 0;
                    foreach (ArtPart part in Parts(ice))
                    {
                        Sound(part, what + " " + part.Name);
                        triangles += part.TriangleCount;
                    }
                    Assert.Less(triangles, 10000, what);

                    ArtModel dressing = IceRiverArt.Dressing(in stretch);
                    foreach (ArtPart part in dressing.Parts) Sound(part, what + " " + part.Name);
                    Assert.Less(dressing.TriangleCount, light ? 5500 : 8000, what);
                    Assert.LessOrEqual(dressing.Parts.Count, 12, what + ": so many draws");

                    var soft = new SoftMesh(IceRiverArt.GlowPoints, IceRiverArt.GlowCorners);
                    IceRiverArt.Glow(in stretch, soft, 1f);
                    Assert.IsTrue(soft.HasRoom(1, 6), what + ": all of the light fits");
                }
            }
        }

        [Test]
        public void ItsNormals_AreOnTheSideItIsSeenFrom()
        {
            foreach (RiverStretch s in Chunks(42, false))
            {
                RiverStretch stretch = s;
                foreach (ArtPart part in Parts(IceRiverArt.Ice(in stretch)))
                {
                    for (int i = 0; i < part.Vertices.Count; i += 3)
                    {
                        Vec3 face = Vec3.Cross(part.Vertices[i + 1] - part.Vertices[i], part.Vertices[i + 2] - part.Vertices[i]);
                        if (face.Length < 1e-4f) continue;
                        Assert.Greater(Vec3.Dot(face.Normalized(), (part.Normals[i] + part.Normals[i + 1] + part.Normals[i + 2]).Normalized()), 0f, $"{part.Name} from {s.From}");
                    }
                }
            }
        }

        // Every triangle's three corners in the section's own measure: x from the lane's middle, height over the plain slope, v
        private static IEnumerable<(Vec3 a, Vec3 b, Vec3 c)> Laid(RiverStretch s, ArtPart part)
        {
            double middle = s.Middle - IceRiverLayout.Start(s.Cycle);
            Vec3 In(Vec3 p)
            {
                double v = p.Z + middle;
                return new Vec3(p.X, p.Y - s.At(0, 0, v).Y, (float)v);
            }
            for (int i = 0; i < part.Vertices.Count; i += 3) yield return (In(part.Vertices[i]), In(part.Vertices[i + 1]), In(part.Vertices[i + 2]));
        }

        [Test]
        public void TheTop_IsOneLevelSheet_WithNothingMissingButItsHoles()
        {
            foreach (int seed in Seeds)
            {
                double area = 0;
                foreach (RiverStretch s in Chunks(seed, false))
                {
                    RiverStretch stretch = s;
                    RiverIce ice = IceRiverArt.Ice(in stretch);
                    foreach (ArtPart part in new[] { ice.Ice, ice.Packed })
                    {
                        foreach (var (a, b, c) in Laid(s, part))
                        {
                            foreach (Vec3 p in new[] { a, b, c }) Assert.AreEqual(-IceRiverArt.TopUnder, p.Y, 0.002f, "level with the banks, no seam to trip on");
                            area += 0.5 * Math.Abs((b.X - a.X) * (c.Z - a.Z) - (b.Z - a.Z) * (c.X - a.X));
                            float u = (a.X + b.X + c.X) / 3, v = (a.Z + b.Z + c.Z) / 3;
                            Assert.IsTrue(IceRiverLayout.OnSheet(seed, 0, 0, u - s.Mid(v), v), "no ice where the layout has none");
                            Assert.AreEqual(part == ice.Packed, v > IceRiverLayout.GauntletFrom && v < IceRiverLayout.GauntletTo, "packed snow for the gauntlet, ice elsewhere");
                        }
                    }
                }
                double whole = 0;
                for (int j = 0; j < CourseMap.IceRiverLength; j += 2)
                    for (int i = -40; i < 40; i += 2)
                        if (IceRiverLayout.OnSheet(seed, 0, 0, i + 1, j + 1)) whole += 4;
                Assert.AreEqual(whole, area, whole * 0.002, "all of it, once");
            }
        }

        [Test]
        public void TheVault_HangsNoLowerThanTheTunnelsZonesSay()
        {
            foreach (RiverStretch s in Chunks(42, false))
            {
                RiverStretch stretch = s;
                foreach (var (a, b, c) in Laid(s, IceRiverArt.Ice(in stretch).Under))
                {
                    foreach (Vec3 p in new[] { a, b, c }) Assert.That(p.Y, Is.InRange(-IceRiverArt.VaultLow - 0.002f, -IceRiverLayout.SheetThick + 0.002f));
                }
            }
        }

        [Test]
        public void OneChunksPiece_EndsWhereTheNextBegins()
        {
            RiverStretch before = default;
            HashSet<(int, int)> last = null;
            foreach (RiverStretch s in Chunks(42, false))
            {
                RiverStretch stretch = s;
                RiverIce ice = IceRiverArt.Ice(in stretch);
                HashSet<(int, int)> Edge(double v)
                {
                    var at = new HashSet<(int, int)>();
                    foreach (ArtPart part in new[] { ice.Ice, ice.Packed, ice.Under, ice.Bends, ice.Falls })
                        foreach (var (a, b, c) in Laid(stretch, part))
                            foreach (Vec3 p in new[] { a, b, c })
                                if (Math.Abs(p.Z - v) < 0.01) at.Add(((int)Math.Round(p.X * 50), (int)Math.Round(p.Y * 50)));
                    return at;
                }
                if (last != null && s.From > IceRiverLayout.SheetFrom && s.From < 1980)
                {
                    HashSet<(int, int)> here = Edge(s.From);
                    int same = 0;
                    foreach (var (x, y) in last)
                    {
                        bool met = false;
                        for (int dx = -1; dx <= 1 && !met; dx++)
                            for (int dy = -1; dy <= 1 && !met; dy++) met = here.Contains((x + dx, y + dy));
                        if (met) same++;
                    }
                    Assert.Greater(last.Count, 40);
                    Assert.AreEqual(last.Count, same, $"at {s.From} (before it from {before.From})");
                }
                last = Edge(s.To);
                before = s;
            }
        }

        [Test]
        public void NothingStandsInTheWay_UnderTheSigns_OrOnTheIce()
        {
            foreach (int seed in Seeds)
            {
                foreach (RiverStretch s in Chunks(seed, false))
                {
                    RiverStretch stretch = s;
                    foreach (ArtPart part in IceRiverArt.Dressing(in stretch).Parts)
                    {
                        if (!part.Name.StartsWith("RiverBoard") && part.Name != "RiverWhite") continue;
                        foreach (var (a, _, _) in Laid(s, part))
                        {
                            double snow = Math.Max(0, IceRiverLayout.BedOffset(seed, 0, a.X, a.Z));
                            Assert.Greater(a.Y - IceRiverLayout.BedOffset(seed, 0, a.X, a.Z), IceRiverArt.SignRoom - 0.4, $"{part.Name} over the snow ({snow})");
                        }
                    }
                }
            }
        }

        [Test]
        public void TheSnowAtALogsFoot_LiftsABoardOnToIt_WithoutAStep()
        {
            foreach (int seed in Seeds)
            {
                foreach (RiverStretch s in Chunks(seed, false))
                {
                    RiverStretch stretch = s;
                    ArtPart part = IceRiverArt.Ice(in stretch).Wedges;
                    for (int i = 0; i < IceRiverLayout.Logs(seed, 0, 0); i++)
                    {
                        RiverLog log = IceRiverLayout.Log(seed, 0, 0, i);
                        if (log.FootV < s.From || log.FootV >= s.To) continue;
                        float last = 0f;
                        bool any = false;
                        for (float v = log.FootV - IceRiverArt.WedgeBefore + 0.2f; v < log.FootV + IceRiverArt.WedgePast; v += 0.2f)
                        {
                            if (!TryOver(s, part, log.X, v, out float height)) continue;
                            float over = height + (float)IceRiverLayout.DepthAt(v);
                            if (any) Assert.Less(Math.Abs(over - last), 0.075f, "no step");
                            last = over;
                            any = true;
                            if (v >= log.FootV) Assert.That(log.HeightAt(v) - height, Is.InRange(-0.02f, 0.12f), "its end is just under the log's line");
                        }
                        Assert.IsTrue(any, "there is snow at its foot");
                    }
                }
            }
        }

        // The height of a part over (x, v), both from the lane's middle and the section's first metre
        private static bool TryOver(RiverStretch s, ArtPart part, float x, float v, out float height)
        {
            foreach (var (a, b, c) in Laid(s, part))
            {
                float d = (b.X - a.X) * (c.Z - a.Z) - (c.X - a.X) * (b.Z - a.Z);
                if (Math.Abs(d) < 1e-6f) continue;
                float p = ((x - a.X) * (c.Z - a.Z) - (c.X - a.X) * (v - a.Z)) / d, q = ((b.X - a.X) * (v - a.Z) - (x - a.X) * (b.Z - a.Z)) / d;
                if (p < 0 || q < 0 || p + q > 1) continue;
                height = a.Y + p * (b.Y - a.Y) + q * (c.Y - a.Y);
                return true;
            }
            height = 0;
            return false;
        }

        [Test]
        public void AWeldedPart_IsTheSame_WithItsSharedCornersKeptOnce()
        {
            var s = new RiverStretch(42, 0, 0, IceRiverLayout.Start(0) + 800, IceRiverLayout.Start(0) + 1056, false);
            RiverIce ice = IceRiverArt.Ice(in s);
            foreach (ArtPart part in Parts(ice))
            {
                var weld = new RiverWeld(part);
                Assert.AreEqual(part.Vertices.Count, weld.Triangles.Length);
                for (int i = 0; i < weld.Triangles.Length; i++)
                {
                    int at = weld.Triangles[i];
                    Assert.AreEqual(0f, (weld.Vertices[at] - part.Vertices[i]).Length);
                    Assert.AreEqual(0f, (weld.Normals[at] - part.Normals[i]).Length);
                    if (part.Uvs.Count > 0) Assert.AreEqual(part.Uvs[i].X, weld.Uvs[at].X);
                }
            }
            Assert.Less(new RiverWeld(ice.Under).Vertices.Count, ice.Under.Vertices.Count / 3);
            Assert.Less(new RiverWeld(ice.Falls).Vertices.Count, ice.Falls.Vertices.Count / 3);
        }

        [Test]
        public void ThePictures_TileAlongTheRiver_AndAreSlowlyPainted([Values(false, true)] bool wall)
        {
            const int size = IceRiverTile.Size;
            var whole = new byte[size * size * 4];
            var inBits = new byte[size * size * 4];
            IceRiverTile.Paint(whole, wall, 0, size);
            for (int row = 0; row < size; row += 48) IceRiverTile.Paint(inBits, wall, row, 48);
            CollectionAssert.AreEqual(whole, inBits);

            // The step over its edge is no greater than the steps within it are at the most
            int Off(int x, int y, int x2, int y2) => Math.Abs(whole[(y * size + x) * 4 + 1] - whole[(y2 * size + x2) * 4 + 1]);
            long seam = 0, inside = 0;
            for (int n = 0; n < size; n++)
            {
                seam += Off(size - 1, n, 0, n);
                inside += Off(99, n, 100, n);
                if (wall) continue;
                seam += Off(n, size - 1, n, 0);
                inside += Off(n, 99, n, 100);
            }
            Assert.Less(seam, 2 * inside + size, "no seam");
        }
    }
}
