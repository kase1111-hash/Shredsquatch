using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests
{
    /// <summary>A snow tunnel's shape and its triangles: what is ridden, what is run into, what is seen.</summary>
    public class SnowTunnelArtTests
    {
        private static readonly TerrainFeatureSettings S = new TerrainFeatureSettings();

        private static SnowTunnel One(SnowTunnelPlace place, int seed = 42)
        {
            CourseSection section = place == SnowTunnelPlace.Glacier ? CourseSection.Glacier : place == SnowTunnelPlace.Ridge ? CourseSection.Couloir : CourseSection.TreeLine;
            var found = new List<SnowTunnel>();
            SnowTunnelLayout.InRect(seed, S, -900, CourseMap.SectionStart(section, 0), 900, CourseMap.SectionEnd(section, 0), found);
            return found.OrderBy(t => Math.Abs(t.CentreX(t.StartZ))).First();
        }

        private static Func<double, double, double> Snow(int seed, double originX, double originZ)
        {
            return new DrawnSnow(originX, originZ, 4, 0, (x, z) => TerrainFeatures.HeightOffset(seed, S, x, z) - CourseMap.Drop(z)).At;
        }

        private static double Chunk(double at) => Math.Round(at / 256) * 256;

        [Test]
        public void TheShape_BanksThenWallThenVault_UnderEnoughSnow([Values] SnowTunnelPlace place)
        {
            SnowTunnelShape shape = SnowTunnelShape.Of(place);
            double last = 0;
            for (int k = 1; k < SnowTunnelShape.InnerPoints; k++)
            {
                double du = shape.InnerU[k] - shape.InnerU[k - 1], dy = shape.InnerY[k] - shape.InnerY[k - 1], angle = Math.Atan2(dy, du) * 180 / Math.PI;
                Assert.That(angle, Is.GreaterThan(last), "it curves one way only");
                last = angle;
                if (k <= SnowTunnelShape.BankTop) Assert.That(angle, Is.LessThanOrEqualTo(40), "a bank is ground");
                else Assert.That(angle, Is.GreaterThan(45), "a wall is not");
            }
            for (double u = 0; u <= shape.Half; u += 0.05)
            {
                Assert.That(shape.HumpAt(u) - shape.RoofAt(u), Is.GreaterThan(0.25), $"snow over the vault at {u}");
                Assert.That(shape.RoofAt(u) - shape.BankRise(u), Is.GreaterThan(u < shape.BankU ? 2.5 : 1), $"headroom at {u}");
            }
            for (double u = 0; u < shape.Outer; u += 0.1) Assert.That((shape.HumpAt(u) - shape.HumpAt(u + 0.1)) / 0.1, Is.LessThan(0.9), "the hump can be ridden up");
        }

        [Test]
        public void EveryTriangleFacesOut_AndNoneIsHugeOrBroken([Values] SnowTunnelPlace place)
        {
            SnowTunnel t = One(place);
            double ox = Chunk(t.CentreX(t.StartZ)), oz = Chunk(t.StartZ);
            Func<double, double, double> snow = Snow(t.Seed, ox, oz);
            for (double from = t.TopZ; from < t.FootZ; from += 48)
            {
                double to = Math.Min(from + 48, t.FootZ);
                SnowTunnelArt.Solid solid = SnowTunnelArt.BuildSolid(in t, from, to, ox, oz, snow);
                Assert.That(solid.Banks.TriangleCount, Is.GreaterThan(0));
                Check(solid.Banks);
                Check(solid.Walls);
                Check(solid.Hump);
                ArtModel look = SnowTunnelArt.NewModel();
                SnowTunnelArt.AppendLook(look, in t, from, to, ox, oz, snow, false);
                foreach (ArtPart part in look.Parts) Check(part);
                Assert.That(look.Parts[0].Uvs.Count, Is.EqualTo(look.Parts[0].Vertices.Count));
                Assert.That(look.Parts[0].Uvs.All(uv => uv.X >= 0 && uv.X <= 1 && uv.Y >= 0 && uv.Y <= 1));

                // A bank and the vault look into the hollow, the hump up and out
                Looks(in t, solid.Banks, ox, oz, false);
                Looks(in t, solid.Walls, ox, oz, false);
            }
        }

        private static void Check(ArtPart part)
        {
            Assert.That(part.Vertices.Count % 3, Is.EqualTo(0));
            Assert.That(part.Normals.Count, Is.EqualTo(part.Vertices.Count));
            for (int i = 0; i < part.Vertices.Count; i += 3)
            {
                Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], c = part.Vertices[i + 2], n = Vec3.Cross(b - a, c - a);
                Assert.That((b - a).Length + (c - a).Length, Is.LessThan(25), part.Name);
                Vec3 sum = part.Normals[i] + part.Normals[i + 1] + part.Normals[i + 2];
                Assert.That(sum.Length, Is.InRange(0.5f, 3.01f), part.Name);
                // A rim is a sharp edge, with one normal for both its sides
                if (n.Length > 0.01f) Assert.That(Vec3.Dot(n, sum) / n.Length, Is.GreaterThan(part.Name == "Hump" || part.Name == GroundScatter.SnowPart || part.Uvs.Count > 0 ? -1f : 0f), part.Name + " " + a.X + " " + a.Y + " " + a.Z);
            }
        }

        private static void Looks(in SnowTunnel t, ArtPart part, double ox, double oz, bool outward)
        {
            for (int i = 0; i < part.Vertices.Count; i += 3)
            {
                Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], c = part.Vertices[i + 2], n = Vec3.Cross(b - a, c - a), m = (a + b + c) * (1f / 3f);
                double across = t.Across(m.X + ox, m.Z + oz);
                if (Math.Abs(n.X) > 0.3f * n.Length && Math.Abs(across) > 1) Assert.That(Math.Sign(n.X) == Math.Sign(across), Is.EqualTo(outward), part.Name + " " + across);
            }
        }

        [Test]
        public void TheBanksAreWhereTheLayoutSays([Values] SnowTunnelPlace place)
        {
            // What the coins, the other riders and the rockfall reckon with, against the collider itself
            SnowTunnel t = One(place);
            double ox = Chunk(t.CentreX(t.StartZ)), oz = Chunk(t.StartZ + 40);
            Func<double, double, double> snow = Snow(t.Seed, ox, oz);
            foreach (Vec3 v in SnowTunnelArt.BuildSolid(in t, t.StartZ + 40, t.StartZ + 88, ox, oz, snow).Banks.Vertices)
            {
                double x = v.X + ox, z = v.Z + oz, rise = v.Y - snow(x, z), u = Math.Abs(t.Across(x, z));
                if (u < t.Shape.Flat + 0.05) Assert.That(rise, Is.EqualTo(-SnowTunnelShape.Toe).Within(0.01));
                else Assert.That(rise, Is.EqualTo(t.Shape.BankRise(u)).Within(0.45), $"{place} {u}");
            }
        }

        [Test]
        public void TwoChunksPieces_MeetWithoutAGap([Values] SnowTunnelPlace place)
        {
            SnowTunnel t = One(place);
            double at = t.StartZ + (place == SnowTunnelPlace.Ridge ? 16 : 48), x = Chunk(t.CentreX(at)), z = Chunk(at);     // where one goes through the rock it has no hump further in
            Func<double, double, double> first = Snow(t.Seed, x, z), second = Snow(t.Seed, x, z + 256);
            ArtPart above = SnowTunnelArt.BuildSolid(in t, at - 24, at, x, z, first).Hump, below = SnowTunnelArt.BuildSolid(in t, at, at + 24, x, z + 256, second).Hump;
            List<Vec3> a = above.Vertices.Where(v => Math.Abs(v.Z + z - at) < 0.01).ToList(), b = below.Vertices.Where(v => Math.Abs(v.Z + z + 256 - at) < 0.01).ToList();
            Assert.That(a, Is.Not.Empty);

            // Each has the heights of its own chunk
            float up = (float)(second(x, at) - first(x, at));
            foreach (Vec3 v in a) Assert.That(b.Any(w => Math.Abs(w.X - v.X) < 0.01 && Math.Abs(w.Y - v.Y - up) < 0.01), $"{v.X} {v.Y}");
        }

        [Test]
        public void TheUphillEnd_IsNoWall([Values] SnowTunnelPlace place)
        {
            // Who misses the mouth rides up a ridge: nowhere does it rise faster than a hump's side
            SnowTunnel t = One(place);
            for (double z = t.TopZ; z < t.StartZ - 1; z += 0.5)
            {
                double a = t.SideHeight(z), b = t.SideHeight(z + 0.5);
                Assert.That(b, Is.GreaterThanOrEqualTo(a));
                Assert.That((b - a) / 0.5, Is.LessThan(place == SnowTunnelPlace.Glacier ? 0.6 : 0.7));
            }
            Assert.That(t.SideHeight(t.TopZ + (place == SnowTunnelPlace.Ridge ? 0.5 : 4)), Is.LessThan(0.15), "it begins with nothing");
            Assert.That(t.SideHeight(t.StartZ), Is.EqualTo(t.Shape.High));
        }

        [Test]
        public void SkylightsEveryFiftyMetres_AndDuskBetween([Values] SnowTunnelPlace place)
        {
            SnowTunnel t = One(place);
            if (place == SnowTunnelPlace.Ridge)
            {
                // There is a mountain on it: light comes in at its ends alone
                Assert.That(t.Holes, Is.EqualTo(0));
                Assert.That(t.Dark(0.5 * (t.StartZ + t.EndZ)), Is.EqualTo(1));
                return;
            }
            Assert.That(t.Holes, Is.InRange(8, 11));
            for (int k = 1; k < t.Holes; k++) Assert.That(t.HoleAt(k).Z - t.HoleAt(k - 1).Z, Is.InRange(30, 75));
            Assert.That(t.OpenAt(t.HoleAt(2).Z), Is.LessThan(SnowTunnelShape.InnerPoints - 1));
            for (double z = t.StartZ; z <= t.EndZ; z++) Assert.That(t.Dark(z), Is.InRange(0, 1));
            Assert.That(t.Dark(t.HoleAt(2).Z), Is.LessThan(0.5));
            Assert.That(t.Dark(0.5 * (t.HoleAt(2).Z + t.HoleAt(3).Z)), Is.GreaterThan(0.9));
        }

        [Test]
        public void AChunkOfIt_IsWithinItsBudget([Values] SnowTunnelPlace place, [Values] bool light)
        {
            SnowTunnel t = One(place);
            double ox = Chunk(t.CentreX(t.StartZ)), oz = Chunk(t.StartZ);
            ArtModel look = SnowTunnelArt.NewModel();
            SnowTunnelArt.AppendLook(look, in t, t.TopZ, t.TopZ + 256, ox, oz, Snow(t.Seed, ox, oz), light);
            Assert.That(look.TriangleCount, Is.InRange(3000, light ? 9000 : 11000));
        }

        [Test]
        public void TheRooms_HoldWhoIsInThere_AndNobodyOnTop([Values] SnowTunnelPlace place, [Values(42, 7, 1234)] int seed)
        {
            SnowTunnel t = One(place, seed);
            double ox = Chunk(t.CentreX(t.StartZ)), oz = Chunk(t.StartZ);
            Func<double, double, double> snow = Snow(t.Seed, ox, oz);
            var rooms = new List<SnowTunnelRoom>();
            double longest = SnowTunnelRoom.Long;
            for (double z = t.StartZ; z < t.EndZ; z += longest)
            {
                double to = Math.Min(z + longest, t.EndZ);
                rooms.Add(new SnowTunnelRoom(in t, z, to, false, snow));
                rooms.Add(new SnowTunnelRoom(in t, z, to, true, snow));
            }
            Assert.That(rooms.All(r => r.Length <= 32));

            // The first and the last few metres are under the arches, open to the sky on one side where the way slants
            for (double z = t.StartZ + 3; z < t.EndZ - 3; z += 3.7)
            {
                double wide = SnowTunnel.Widen(t.Drift(z)), middle = t.CentreX(z), floor = snow(middle, z);
                for (double u = -t.Shape.BankU + 0.3; u < t.Shape.BankU; u += 0.6)
                {
                    double x = middle + u * wide;
                    Assert.That(In(rooms, x, snow(x, z) + t.Shape.BankRise(u) + 0.9, z), $"riding at {u}, {z - t.StartZ:F0} m in");
                }
                for (double y = 1; y < t.Shape.High - 0.9; y += 0.8) Assert.That(In(rooms, middle, floor + y, z), $"{y} m up, {z - t.StartZ:F0} m in");
                for (double u = -t.Shape.Outer; u <= t.Shape.Outer; u += 0.5)
                {
                    double x = middle + u * wide, y = Math.Max(snow(x, z), 0.5 * (snow(x, z) + floor)) + t.Shape.HumpAt(u) + 0.9;
                    Assert.That(In(rooms, x, y, z), Is.False, $"on the hump at {u}, {z - t.StartZ:F0} m in");
                }
            }
        }

        // As IndoorZone turns a box: about its own z (Roll), then about the upright (Yaw)
        private static bool In(List<SnowTunnelRoom> rooms, double x, double y, double z)
        {
            foreach (SnowTunnelRoom r in rooms)
            {
                if (Math.Abs(z - r.Z) > 25) continue;
                double yaw = r.Yaw * Math.PI / 180, roll = r.Roll * Math.PI / 180, dx = x - r.X, dy = y - r.Floor, dz = z - r.Z;
                double lx = dx * Math.Cos(yaw) - dz * Math.Sin(yaw), lz = dx * Math.Sin(yaw) + dz * Math.Cos(yaw);
                double ax = lx * Math.Cos(roll) + dy * Math.Sin(roll), ay = -lx * Math.Sin(roll) + dy * Math.Cos(roll);
                double height = r.Top + SnowTunnelRoom.Under, centre = 0.5 * (r.Top - SnowTunnelRoom.Under);
                if (RoofLine.Holds((float)ax, (float)(ay - centre), (float)lz, (float)(r.Width / 2), (float)(height / 2), (float)(r.Length / 2), (float)r.Grade)) return true;
            }
            return false;
        }

        [Test]
        public void ThePalette_IsInRange_AndLanternsAreWarm()
        {
            for (int cell = 0; cell < SnowTunnelPalette.Cells; cell++)
            {
                foreach (ArtColor c in new[] { SnowTunnelPalette.Color(cell), SnowTunnelPalette.Light(cell) })
                {
                    Assert.That(Math.Min(c.R, Math.Min(c.G, c.B)), Is.GreaterThanOrEqualTo(0));
                    Assert.That(Math.Max(c.R, Math.Max(c.G, c.B)), Is.LessThanOrEqualTo(1));
                }
            }
            Assert.That(CellAt(SnowTunnelPalette.Of(SnowTunnelPaint.Lamp, 0.5f)).R, Is.GreaterThan(0.9f));
            ArtColor pool = CellAt(SnowTunnelPalette.Wall(0.3f, 1f)), shade = CellAt(SnowTunnelPalette.Wall(0.3f, 0f)), ice = CellAt(SnowTunnelPalette.Of(SnowTunnelPaint.Ice, 0.8f));
            Assert.That(pool.R, Is.GreaterThan(pool.B));
            Assert.That(shade.B, Is.GreaterThan(shade.R));
            Assert.That(ice.B, Is.GreaterThan(ice.R));
        }

        private static ArtColor CellAt(Vec2 uv) => SnowTunnelPalette.Light((int)(uv.Y * SnowTunnelPalette.Size) * SnowTunnelPalette.Size + (int)(uv.X * SnowTunnelPalette.Size));
    }
}
