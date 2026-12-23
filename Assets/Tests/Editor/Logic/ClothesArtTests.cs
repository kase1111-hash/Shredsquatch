using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The player's jackets and pants: every one sound, the same on both sides, of a shape of its own, within
    /// its budget with whatever it is worn with, and the Classic ones nothing but the body.
    /// </summary>
    [TestFixture]
    public class ClothesArtTests
    {
        private static readonly RiderSocket[] Left = { RiderSocket.Torso, RiderSocket.UpperArmLeft, RiderSocket.ForearmLeft, RiderSocket.ThighLeft, RiderSocket.ShinLeft };
        private static readonly RiderSocket[] Right = { RiderSocket.Torso, RiderSocket.UpperArmRight, RiderSocket.ForearmRight, RiderSocket.ThighRight, RiderSocket.ShinRight };

        private static IEnumerable<RiderClothes> All()
        {
            foreach (JacketDefinition jacket in Gear.Jackets)
            {
                foreach (PantsDefinition pants in Gear.Pants) yield return new RiderClothes(jacket.Type, pants.Type);
            }
        }

        /// <summary>Every garment there is, by its key.</summary>
        private static Dictionary<string, RiderGarment> Garments()
        {
            var all = new Dictionary<string, RiderGarment>();
            foreach (RiderClothes clothes in All())
            {
                foreach (RiderSocket socket in Enum.GetValues(typeof(RiderSocket)))
                {
                    RiderGarment garment = ClothesArt.Garment(clothes, socket);
                    if (garment != null) all[garment.Key] = garment;
                }
            }
            return all;
        }

        [Test]
        public void TheClassicOnes_AreTheBodyItself()
        {
            foreach (RiderSocket socket in Enum.GetValues(typeof(RiderSocket)))
            {
                Assert.IsNull(ClothesArt.Garment(default, socket), socket.ToString());
            }
            Assert.IsNull(ClothesArt.Seat(default));

            // A jacket leaves the legs as they are, and pants the arms
            Assert.IsNull(ClothesArt.Garment(new RiderClothes(JacketStyle.Puffer, PantsStyle.Classic), RiderSocket.ThighLeft));
            Assert.IsNull(ClothesArt.Garment(new RiderClothes(JacketStyle.Classic, PantsStyle.Bibs), RiderSocket.Torso));
            Assert.AreEqual(default(RiderClothes), RiderGearArt.Outfit(RiderLook.Classic, ArtColor.Black, ArtColor.Black).Clothes, "nothing said is nothing new");
        }

        [Test]
        public void EveryGarment_IsSound()
        {
            Dictionary<string, RiderGarment> garments = Garments();
            // Five pieces a pair of pants or a jacket has, less the seat; and a trunk to go under the bibs
            Assert.AreEqual(7 * 6 + 7 * 4, garments.Count);
            foreach (RiderGarment garment in garments.Values)
            {
                BodyMesh mesh = garment.Build();
                string where = garment.Key;
                Assert.Greater(mesh.TriangleCount, 0, where);
                Assert.AreEqual(0, mesh.Triangles.Count % 3, where);
                Assert.AreEqual(mesh.Vertices.Count, mesh.Normals.Count, where);
                Assert.AreEqual(mesh.Vertices.Count, mesh.Uvs.Count, where + ": its place on the cloth");
                foreach (Vec2 uv in mesh.Uvs)
                {
                    Assert.That(uv.X, Is.InRange(0f, 1f), where);
                    Assert.That(uv.Y, Is.InRange(0f, 1f), where);
                }
                foreach (Vec3 n in mesh.Normals) Assert.AreEqual(1f, n.Length, 0.001f, where);

                for (int i = 0; i < mesh.Triangles.Count; i += 3)
                {
                    Vec3 a = mesh.Vertices[mesh.Triangles[i]], b = mesh.Vertices[mesh.Triangles[i + 1]], c = mesh.Vertices[mesh.Triangles[i + 2]];
                    Vec3 face = Vec3.Cross(b - a, c - a);
                    Assert.Greater(face.Length, 0f, where + " has a degenerate triangle");
                    Assert.Less(Math.Max(a.Length, Math.Max(b.Length, c.Length)), 0.9f, where + " size");

                    // Lit from the side it is seen from; at the foot of a pocket the corners' may lean far
                    Vec3 lit = mesh.Normals[mesh.Triangles[i]] + mesh.Normals[mesh.Triangles[i + 1]] + mesh.Normals[mesh.Triangles[i + 2]];
                    Assert.Greater(Vec3.Dot(face.Normalized(), lit), 0f, where + " winding, at " + a.X + ", " + a.Y + ", " + a.Z);
                }
            }
        }

        [Test]
        public void TheRightSide_IsTheLeftOnesMirrorImage()
        {
            foreach (RiderClothes clothes in All())
            {
                for (int i = 1; i < Left.Length; i++)
                {
                    RiderGarment left = ClothesArt.Garment(clothes, Left[i]), right = ClothesArt.Garment(clothes, Right[i]);
                    Assert.AreEqual(left == null, right == null);
                    if (left == null || (i < 3 ? clothes.Pants : 0) != 0 || (i >= 3 ? clothes.Jacket : 0) != 0) continue;
                    Assert.AreNotEqual(left.Key, right.Key);
                    BodyMesh a = left.Build(), b = right.Build();
                    Assert.AreEqual(a.Vertices.Count, b.Vertices.Count);
                    for (int v = 0; v < a.Vertices.Count; v++)
                    {
                        Assert.AreEqual(-a.Vertices[v].X, b.Vertices[v].X, 1e-6f, right.Key);
                        Assert.AreEqual(a.Vertices[v].Y, b.Vertices[v].Y, 1e-6f, right.Key);
                        Assert.AreEqual(a.Vertices[v].Z, b.Vertices[v].Z, 1e-6f, right.Key);
                    }
                }
            }
        }

        [Test]
        public void OneKey_IsOneMesh()
        {
            // Meshes are kept by key: whatever a piece's shape depends on has to be in it
            var sizes = new Dictionary<string, (int Vertices, float Sum)>();
            foreach (RiderClothes clothes in All())
            {
                foreach (RiderSocket socket in Left)
                {
                    RiderGarment garment = ClothesArt.Garment(clothes, socket);
                    if (garment == null || clothes.Pants != PantsStyle.Bibs && clothes.Pants != PantsStyle.Baggy && clothes.Jacket != JacketStyle.Classic) continue;
                    Same(sizes, garment.Key, garment.Build().Vertices);
                }
                ArtModel seat = ClothesArt.Seat(clothes);
                if (seat != null) Same(sizes, ClothesArt.SeatKey(clothes), seat.Parts[0].Vertices);
            }
        }

        private static void Same(Dictionary<string, (int, float)> sizes, string key, List<Vec3> vertices)
        {
            float sum = 0f;
            foreach (Vec3 v in vertices) sum += Math.Abs(v.X) + 2f * v.Y + 3f * v.Z;
            if (sizes.TryGetValue(key, out (int, float) first)) Assert.AreEqual(first, (vertices.Count, sum), key);
            else sizes[key] = (vertices.Count, sum);
        }

        [Test]
        public void AllTogether_IsNoMoreThanTheBudget()
        {
            foreach (RiderClothes clothes in All())
            {
                int triangles = 0;
                foreach (RiderSocket[] side in new[] { Left, Right })
                {
                    for (int i = side == Left ? 0 : 1; i < side.Length; i++)
                    {
                        RiderGarment garment = ClothesArt.Garment(clothes, side[i]);
                        if (garment != null) triangles += garment.Build().TriangleCount;
                    }
                }
                ArtModel seat = ClothesArt.Seat(clothes);
                if (seat != null)
                {
                    Assert.AreEqual(1, seat.Parts.Count, "one thing more to draw, and no more");
                    Assert.AreEqual(ClothesArt.PantsPart, seat.Parts[0].Name);
                    triangles += seat.TriangleCount;
                }
                Assert.LessOrEqual(triangles, ClothesArt.TriangleBudget, clothes.ToString());
            }
        }

        [Test]
        public void TheBibs_GoOverTheJacket_WhicheverItIs()
        {
            // The panel at the front lies in front of the coat it covers, at the same height
            foreach (JacketDefinition jacket in Gear.Jackets)
            {
                var clothes = new RiderClothes(jacket.Type, PantsStyle.Bibs);
                Assert.IsTrue(ClothesArt.Seat(clothes).Bounds(out Vec3 min, out Vec3 max));
                Assert.Greater(max.Y, 0.45f, jacket.Name + ": straps over the shoulders");
                Assert.Less(min.Y, -0.05f, jacket.Name);
                if (jacket.Type == JacketStyle.Classic) continue;

                Extent(ClothesArt.Garment(clothes, RiderSocket.Torso).Build().Vertices, 0.2f, out _, out float coat);
                var panel = new List<Vec3>();
                foreach (ArtPart part in ClothesArt.Seat(clothes).Parts) panel.AddRange(part.Vertices);
                Extent(panel, 0.2f, out _, out float bib);
                Assert.Greater(bib, coat - 0.004f, jacket.Name);
            }
        }

        // How far back and forward things reach near a height, in the middle
        private static void Extent(List<Vec3> vertices, float y, out float back, out float front)
        {
            back = float.MaxValue;
            front = float.MinValue;
            foreach (Vec3 v in vertices)
            {
                if (Math.Abs(v.Y - y) > 0.06f || Math.Abs(v.X) > 0.08f) continue;
                back = Math.Min(back, v.Z);
                front = Math.Max(front, v.Z);
            }
        }

        [Test]
        public void TheGoldSkis_LieOverTheThickestCoat()
        {
            var keys = new HashSet<string>();
            foreach (RiderClothes clothes in All())
            {
                RiderOutfitArt outfit = RiderGearArt.Outfit(RiderLook.Classic, ArtColor.Black, ArtColor.Black, clothes);
                Assert.IsTrue(keys.Add(RiderGearArt.GoldSkisKey(outfit)), clothes + ": as far off as these clothes ask for");
                RiderGarment coat = outfit.Garment(RiderSocket.Torso);
                if (coat == null) continue;

                Extent(coat.Build().Vertices, 0.35f, out float back, out _);
                float front = float.MinValue;
                foreach (ArtPart part in RiderGearArt.GoldSkis(outfit).Parts)
                {
                    foreach (Vec3 v in part.Vertices) front = Math.Max(front, v.Z);
                }
                Assert.Less(front, back, clothes + ": behind the back");
            }
        }

        [Test]
        public void OnlyTheClassicOutfit_WearsThem()
        {
            var clothes = new RiderClothes(JacketStyle.Puffer, PantsStyle.Cargo);
            foreach (RiderLook look in Enum.GetValues(typeof(RiderLook)))
            {
                RiderOutfitArt outfit = RiderGearArt.Outfit(look, ArtColor.Black, ArtColor.Black, clothes);
                bool classic = look == RiderLook.Classic;
                Assert.AreEqual(classic, outfit.TakesClothes, look.ToString());
                Assert.AreEqual(classic, outfit.Garment(RiderSocket.Torso) != null, look.ToString());
                Assert.AreEqual(classic, outfit.TryGetCloth(RiderSlot.Torso, out _), look.ToString());
                Assert.IsFalse(outfit.TryGetCloth(RiderSlot.Hand, out _), "gloves are gloves");
            }
        }
    }
}
