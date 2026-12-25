using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The rider's smooth body: every piece closed and facing out, about 6,000 triangles in all,
    /// the rider's size; gear refitted from the old capsules stays on the new surface; and the
    /// gold skis lie on the back, clear of the body and of whatever each outfit carries there.
    /// </summary>
    [TestFixture]
    public class RiderBodyArtTests
    {
        private static readonly RiderSocket[] Fitted =
        {
            RiderSocket.Torso, RiderSocket.UpperArmLeft, RiderSocket.UpperArmRight, RiderSocket.ForearmLeft,
            RiderSocket.ForearmRight, RiderSocket.ThighLeft, RiderSocket.ThighRight, RiderSocket.ShinLeft, RiderSocket.ShinRight
        };

        private static readonly RiderBodyPiece[] Lofted =
        {
            RiderBodyPiece.Torso, RiderBodyPiece.UpperArm, RiderBodyPiece.Forearm, RiderBodyPiece.Thigh, RiderBodyPiece.Shin
        };

        private static IEnumerable<RiderBodyPiece> Pieces()
        {
            foreach (RiderBodyPiece piece in Enum.GetValues(typeof(RiderBodyPiece))) yield return piece;
        }

        private static int CountOf(RiderBodyPiece piece)
        {
            return piece == RiderBodyPiece.Torso || piece == RiderBodyPiece.Head ? 1 : 2;
        }

        private static void Bounds(BodyMesh mesh, out Vec3 min, out Vec3 max)
        {
            min = new Vec3(float.MaxValue, float.MaxValue, float.MaxValue);
            max = new Vec3(float.MinValue, float.MinValue, float.MinValue);
            foreach (Vec3 v in mesh.Vertices)
            {
                min = new Vec3(Math.Min(min.X, v.X), Math.Min(min.Y, v.Y), Math.Min(min.Z, v.Z));
                max = new Vec3(Math.Max(max.X, v.X), Math.Max(max.Y, v.Y), Math.Max(max.Z, v.Z));
            }
        }

        // The old capsule under a socket, as RiderGearArt's gear was modelled round it
        private static void OldCapsule(RiderSocket socket, out float length, out float thickness)
        {
            switch (RiderBodyArt.SlotOf(socket))
            {
                case RiderSlot.Torso: length = RiderProportions.NeckHeight; thickness = RiderProportions.TorsoThickness; break;
                case RiderSlot.UpperArm: length = RiderProportions.UpperArmLength; thickness = RiderProportions.UpperArmThickness; break;
                case RiderSlot.Forearm: length = RiderProportions.ForearmLength; thickness = RiderProportions.ForearmThickness; break;
                case RiderSlot.Thigh: length = RiderProportions.ThighLength; thickness = RiderProportions.ThighThickness; break;
                default: length = RiderProportions.ShinLength; thickness = RiderProportions.ShinThickness; break;
            }
        }

        [Test]
        public void EveryPiece_IsClosedSmoothAndFacesOut()
        {
            foreach (RiderBodyPiece piece in Pieces())
            {
                BodyMesh mesh = RiderBodyArt.Build(piece);
                string where = piece.ToString();
                Assert.AreEqual(0, mesh.Triangles.Count % 3, where);
                Assert.AreEqual(mesh.Vertices.Count, mesh.Normals.Count, where);

                // Closed: every edge is shared by exactly two faces, running opposite ways
                var edges = new Dictionary<(int, int), int>();
                double volume = 0;
                for (int i = 0; i < mesh.Triangles.Count; i += 3)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        var edge = (mesh.Triangles[i + k], mesh.Triangles[i + (k + 1) % 3]);
                        edges[edge] = edges.TryGetValue(edge, out int n) ? n + 1 : 1;
                    }
                    Vec3 a = mesh.Vertices[mesh.Triangles[i]], b = mesh.Vertices[mesh.Triangles[i + 1]], c = mesh.Vertices[mesh.Triangles[i + 2]];
                    Assert.Greater(Vec3.Cross(b - a, c - a).Length, 0f, where + " has a degenerate triangle");
                    volume += Vec3.Dot(a, Vec3.Cross(b, c)) / 6.0;
                }
                foreach (KeyValuePair<(int, int), int> edge in edges)
                {
                    Assert.AreEqual(1, edge.Value, where + " edge used twice the same way");
                    Assert.IsTrue(edges.ContainsKey((edge.Key.Item2, edge.Key.Item1)), where + " has a hole");
                }

                // Faces out (Unity draws the side cross(b - a, c - a) points to): a positive volume
                Assert.Greater(volume, 0.0, where + " is inside out");
                foreach (Vec3 n in mesh.Normals)
                {
                    Assert.IsFalse(float.IsNaN(n.X + n.Y + n.Z), where);
                    Assert.AreEqual(1f, n.Length, 0.001f, where + " normal length");
                }

                // Indexed: shared vertices, far fewer than three a triangle
                Assert.Less(mesh.Vertices.Count, mesh.TriangleCount, where + " shares its vertices");
            }
        }

        [Test]
        public void EveryLoftedFace_FacesAwayFromItsAxis()
        {
            foreach (RiderBodyPiece piece in Lofted)
            {
                BodyLoft loft = RiderBodyArt.Loft(piece);
                BodyMesh mesh = RiderBodyArt.Build(piece);
                for (int i = 0; i < mesh.Triangles.Count; i += 3)
                {
                    Vec3 a = mesh.Vertices[mesh.Triangles[i]], b = mesh.Vertices[mesh.Triangles[i + 1]], c = mesh.Vertices[mesh.Triangles[i + 2]];
                    Vec3 middle = (a + b + c) * (1f / 3f);
                    BodySection s = RiderBodyArt.At(loft, middle.Y, 1f);
                    Vec3 away = middle - new Vec3(s.Cx, middle.Y, s.Cz);
                    if (away.Length < 1e-5f) continue;
                    Assert.Greater(Vec3.Dot(Vec3.Cross(b - a, c - a), away), 0f, piece + " face " + i / 3 + " faces in");
                }
            }
        }

        [Test]
        public void EveryPiece_HasClothWithoutASeam()
        {
            foreach (RiderBodyPiece piece in Enum.GetValues(typeof(RiderBodyPiece)))
            {
                BodyMesh mesh = RiderBodyArt.Build(piece);
                Assert.AreEqual(mesh.Vertices.Count, mesh.Uvs.Count, piece.ToString());

                // A seam would be an edge with a whole width of cloth squeezed into it; the thumb is small
                // and the poles gather theirs, so it is what most of the piece has that has to be right
                var stretch = new List<float>();
                var corners = new int[mesh.Vertices.Count];     // how many triangles meet there: a dozen at a pole
                foreach (int index in mesh.Triangles) corners[index]++;
                for (int i = 0; i < mesh.Triangles.Count; i += 3)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        int a = mesh.Triangles[i + k], b = mesh.Triangles[i + (k + 1) % 3];
                        float length = (mesh.Vertices[a] - mesh.Vertices[b]).Length;
                        float du = mesh.Uvs[a].X - mesh.Uvs[b].X, dv = mesh.Uvs[a].Y - mesh.Uvs[b].Y;
                        if (corners[a] <= 8 && corners[b] <= 8) Assert.LessOrEqual(MathF.Abs(du), 0.45f, piece + " has a seam at " + mesh.Vertices[a].Y);
                        stretch.Add(MathF.Sqrt(du * du + dv * dv) * RiderBodyArt.ClothTile / length);
                    }
                }
                stretch.Sort();
                Assert.That(stretch[stretch.Count / 2], Is.InRange(0.75f, 1.35f), piece + " cloth to body");
                Assert.Less(stretch[stretch.Count * 9 / 10], 3f, piece + " cloth to body");
            }
        }

        [Test]
        public void TheClosedMitten_IsTheMittenRoundWhatItHolds()
        {
            BodyMesh open = RiderBodyArt.Build(RiderBodyPiece.Hand), closed = RiderBodyArt.ClosedMitten();
            Assert.AreEqual(open.TriangleCount, closed.TriangleCount);
            Assert.AreEqual(open.Uvs.Count, closed.Uvs.Count, "the knit lies on it as it did");
            Bounds(open, out Vec3 min, out Vec3 max);
            Bounds(closed, out Vec3 low, out Vec3 high);
            Assert.AreEqual(min.Y, low.Y, 1e-4f, "the arm end has not moved");
            Assert.AreEqual(max.X, high.X, 1e-3f);
            Assert.Less(high.Y, max.Y, "shorter by what is bent");
            Assert.Less(low.Z, HandGrip.HeldZ - 0.02f, "the fingers are over what is held");

            for (int i = 0; i < closed.Vertices.Count; i++)
            {
                Vec3 v = closed.Vertices[i];
                Assert.AreEqual(1f, Vec3.Dot(closed.Normals[i], closed.Normals[i]), 0.01f);
                float y = v.Y - HandGrip.HeldY, z = v.Z - HandGrip.HeldZ;
                Assert.Greater(MathF.Sqrt(y * y + z * z), 0.012f, "nothing goes through the middle");
            }
        }

        [Test]
        public void TheBody_IsAboutSixThousandTriangles()
        {
            int triangles = 0;
            foreach (RiderBodyPiece piece in Pieces()) triangles += RiderBodyArt.Build(piece).TriangleCount * CountOf(piece);
            Assert.AreEqual(6032, triangles, "torso 816, head 624, and two each of arm 352, forearm 352, mitten 316, thigh 396, shin 396, boot 484");
            Assert.LessOrEqual(triangles, RiderBodyArt.TriangleBudget);
            Assert.GreaterOrEqual(triangles, 6000, "smooth enough to read as round from the chase view");
        }

        [Test]
        public void Pieces_AreTheRidersSize()
        {
            Bounds(RiderBodyArt.Build(RiderBodyPiece.Torso), out Vec3 min, out Vec3 max);
            Assert.AreEqual(0.166f, max.X, 0.002f, "shoulders to chest half-width");
            Assert.AreEqual(-max.X, min.X, 0.001f, "symmetric");
            Assert.AreEqual(-0.12f, min.Y, 0.002f, "the seat below the hip joints");
            Assert.AreEqual(0.65f, max.Y, 0.002f, "the neck up into the head");
            Assert.AreEqual(-RiderBodyArt.TorsoBackDepth, min.Z, 0.001f, "the back");
            Assert.AreEqual(0.14f, max.Z, 0.002f, "the chest");

            Bounds(RiderBodyArt.Build(RiderBodyPiece.Head), out min, out max);
            Assert.AreEqual(RiderProportions.HeadRadius, max.Y, 1e-4f);
            Assert.AreEqual(-RiderProportions.HeadRadius, min.Y, 1e-4f);

            // Limbs run joint to joint along +Y, their rounded ends past both joints
            var lengths = new Dictionary<RiderBodyPiece, float>
            {
                { RiderBodyPiece.UpperArm, RiderProportions.UpperArmLength },
                { RiderBodyPiece.Forearm, RiderProportions.ForearmLength },
                { RiderBodyPiece.Thigh, RiderProportions.ThighLength },
                { RiderBodyPiece.Shin, RiderProportions.ShinLength },
            };
            foreach (KeyValuePair<RiderBodyPiece, float> limb in lengths)
            {
                Bounds(RiderBodyArt.Build(limb.Key), out min, out max);
                Assert.Less(min.Y, -0.03f, limb.Key + " reaches over its upper joint");
                Assert.Greater(max.Y, limb.Value + 0.03f, limb.Key + " reaches over its lower joint");
                Assert.That(max.X, Is.InRange(0.04f, 0.08f), limb.Key + " thickness");
            }

            // The mitten round the hand point, the thumb towards -Z
            Bounds(RiderBodyArt.Build(RiderBodyPiece.Hand), out min, out max);
            Assert.AreEqual(0.05f, max.X, 0.002f);
            Assert.AreEqual(0.095f, max.Y, 0.002f);
            Assert.AreEqual(-0.095f, min.Y, 0.002f);
            Assert.AreEqual(-0.048f, min.Z, 0.002f, "the thumb");

            // The boot: the sole flat on the board's top, 8 cm under the ankle, toes along +Z,
            // centred BootCentre towards the toes
            BodyMesh boot = RiderBodyArt.Build(RiderBodyPiece.Foot);
            Bounds(boot, out min, out max);
            Assert.AreEqual(-RiderBodyArt.SoleDepth, min.Y, 0.001f, "the sole on the board");
            Assert.AreEqual(RiderProportions.AnkleHeight - RiderProportions.BoardThickness * 0.5f, RiderBodyArt.SoleDepth, 1e-5f);
            Assert.AreEqual(RiderBodyArt.BootCentre, (min.Z + max.Z) * 0.5f, 0.01f, "toes ahead of the ankle");
            Assert.That(max.Z - min.Z, Is.InRange(0.28f, 0.31f), "boot length");
            Assert.That(max.X - min.X, Is.InRange(0.11f, 0.13f), "boot width");
            Assert.That(max.Y, Is.InRange(0.09f, 0.12f), "the shaft round the ankle");
            float heel = float.MaxValue, toe = float.MinValue;
            foreach (Vec3 v in boot.Vertices)
            {
                if (v.Y > -RiderBodyArt.SoleDepth + 0.002f) continue;
                heel = Math.Min(heel, v.Z);
                toe = Math.Max(toe, v.Z);
            }
            Assert.Greater(toe - heel, 0.2f, "the sole lies flat on the board from heel to toe");
        }

        [Test]
        public void Conform_PutsWhatHuggedTheCapsuleOnTheNewSurface()
        {
            foreach (RiderSocket socket in Fitted)
            {
                OldCapsule(socket, out float length, out float thickness);
                foreach (float girth in new[] { 1f, 1.25f })
                {
                    float low = socket == RiderSocket.Torso ? 0f : 0.05f * length;
                    float high = socket == RiderSocket.Torso ? 0.6f : 0.95f * length;
                    for (int i = 0; i <= 10; i++)
                    {
                        float y = low + (high - low) * i / 10f;
                        float r = RiderBodyArt.OldRadius(length, thickness, girth, y);
                        for (int j = 0; j < 16; j++)
                        {
                            float angle = j * MathF.PI / 8f;
                            var onCapsule = new Vec3(MathF.Sin(angle) * r, y, MathF.Cos(angle) * r);
                            Vec3 fitted = RiderBodyArt.ConformPoint(socket, onCapsule, girth);
                            float outside = RiderBodyArt.Outside(socket, fitted, girth);
                            string where = socket + " girth " + girth + " at " + y.ToString("0.000") + ", " + j;
                            Assert.GreaterOrEqual(outside, 0f, where + " sinks into the body");
                            Assert.LessOrEqual(outside, RiderBodyArt.ConformMargin + 0.001f, where + " floats off the body");
                            Assert.AreEqual(y, fitted.Y, 1e-6f, where + " keeps its height");
                        }
                    }
                }
            }
        }

        [Test]
        public void Conform_KeepsTheGapUnderGearThatStandsOff()
        {
            // A pouch or a pack 5 cm off a limb is still about 5 cm off it
            foreach (RiderSocket socket in Fitted)
            {
                if (socket == RiderSocket.Torso) continue;
                OldCapsule(socket, out float length, out float thickness);
                for (int i = 1; i < 10; i++)
                {
                    float y = length * i / 10f;
                    float r = RiderBodyArt.OldRadius(length, thickness, 1f, y);
                    for (int j = 0; j < 8; j++)
                    {
                        float angle = j * MathF.PI / 4f;
                        var off = new Vec3(MathF.Sin(angle) * (r + 0.05f), y, MathF.Cos(angle) * (r + 0.05f));
                        float gap = RiderBodyArt.Outside(socket, RiderBodyArt.ConformPoint(socket, off, 1f), 1f);
                        Assert.That(gap, Is.InRange(0.045f, 0.055f), socket + " at " + y.ToString("0.00") + ", " + j);
                    }
                }
            }
        }

        [Test]
        public void Conform_TurnsNoFaceOver()
        {
            // A band round each limb and the torso, and a box on its front: every face keeps facing
            // the way it did, and none is squashed flat
            foreach (RiderSocket socket in Fitted)
            {
                OldCapsule(socket, out float length, out float thickness);
                float r = thickness * 0.5f;
                var b = new ModelBuilder("Probe");
                b.Paint("Band", new ArtColor(0.5f, 0.5f, 0.5f), 0.2f);
                b.Tube(new Vec3(0f, length * 0.4f, 0f), new Vec3(0f, length * 0.5f, 0f), r + 0.004f, r + 0.004f, 12, false, false);
                b.Push().Translate(0f, length * 0.6f, r + 0.02f).Box(0.06f, 0.06f, 0.04f).Pop();
                ArtModel model = b.Build();
                ArtModel fitted = RiderBodyArt.Conform(model, socket, 1f);

                Assert.AreEqual(model.Name, fitted.Name);
                Assert.AreEqual(model.Parts.Count, fitted.Parts.Count);
                ArtPart before = model.Parts[0], after = fitted.Parts[0];
                Assert.AreEqual(before.Name, after.Name);
                Assert.AreEqual(before.Smoothness, after.Smoothness);
                Assert.AreEqual(before.Vertices.Count, after.Vertices.Count, socket + ": no face squashed flat");
                for (int i = 0; i < before.Vertices.Count; i += 3)
                {
                    Assert.Greater(Vec3.Dot(before.Normals[i], after.Normals[i]), 0.5f, socket + " face " + i / 3);
                    Vec3 face = Vec3.Cross(after.Vertices[i + 1] - after.Vertices[i], after.Vertices[i + 2] - after.Vertices[i]);
                    Assert.Greater(Vec3.Dot(face.Normalized(), after.Normals[i]), 0.999f, socket + " winding");
                }
            }
        }

        [Test]
        public void OnlyTheTorsoAndLimbs_AreRefitted()
        {
            var b = new ModelBuilder("Probe");
            b.Box(0.1f, 0.1f, 0.1f);
            ArtModel model = b.Build();
            foreach (RiderSocket socket in Enum.GetValues(typeof(RiderSocket)))
            {
                bool fitted = Array.IndexOf(Fitted, socket) >= 0;
                Assert.AreEqual(fitted, RiderBodyArt.Conforms(socket), socket.ToString());
                if (!fitted) Assert.AreSame(model, RiderBodyArt.Conform(model, socket, 1f), socket + " comes back as it was");
            }
            Assert.AreEqual(RiderSlot.Hand, RiderBodyArt.SlotOf(RiderSocket.Weapon));
            Assert.AreEqual(RiderSlot.Board, RiderBodyArt.SlotOf(RiderSocket.Board));
            Assert.AreEqual(RiderSlot.Foot, RiderBodyArt.SlotOf(RiderSocket.FootRight));
        }

        private static IEnumerable<RiderOutfitArt> Outfits()
        {
            var green = new ArtColor(0.3f, 0.45f, 0.2f);
            var shade = new ArtColor(0.2f, 0.3f, 0.12f);
            foreach (RiderLook look in Enum.GetValues(typeof(RiderLook))) yield return RiderGearArt.Outfit(look, green, shade);
        }

        [Test]
        public void GoldSkis_CrossOnTheBackClearOfTheBodyAndItsGear()
        {
            var keys = new HashSet<string>();
            foreach (RiderOutfitArt outfit in Outfits())
            {
                string look = outfit.Look.ToString();
                string key = RiderGearArt.GoldSkisKey(outfit.Look);
                Assert.IsTrue(key.StartsWith("Rider/", StringComparison.Ordinal), key);
                Assert.IsTrue(keys.Add(key), key + " is one look's");

                ArtModel skis = RiderGearArt.GoldSkis(outfit);
                Assert.AreEqual(2, skis.Parts.Count, look);
                Assert.AreEqual("Gold", skis.Parts[0].Name, look);
                Assert.AreEqual("Binding", skis.Parts[1].Name, look);
                Assert.AreEqual(72, skis.TriangleCount, look + ": two skis, two tips, two bindings");

                ArtPart gold = skis.Parts[0];
                Assert.AreEqual(1f, gold.Color.R, 1e-5f);
                Assert.AreEqual(0.8f, gold.Color.G, 1e-5f);
                Assert.AreEqual(0.22f, gold.Color.B, 1e-5f);
                Assert.AreEqual(0.3f * 0.8f, gold.Emission.G, 1e-5f, "a soft glow");
                Assert.AreEqual(0.55f, gold.Smoothness, 1e-5f);
                Assert.AreEqual(0.4f, gold.Metallic, 1e-5f);

                // Furthest back the skis could lie over: the back itself, or gear on it
                float back = RiderBodyArt.TorsoBackDepth * outfit.Girth(RiderSlot.Torso);
                var gear = new List<Vec3>();
                foreach (RiderGear g in outfit.Gear)
                {
                    if (g.Socket != RiderSocket.Torso) continue;
                    foreach (ArtPart part in g.Build().Parts) gear.AddRange(part.Vertices);
                }

                skis.Bounds(out Vec3 min, out Vec3 max);
                Assert.AreEqual(0f, min.X + max.X, 0.01f, look + " symmetric");
                Assert.Greater(max.Y, 0.85f, look + ": tips up past the shoulders");
                Assert.Less(min.Y, -0.35f, look + ": tails below the seat");

                float girth = outfit.Girth(RiderSlot.Torso);
                Vec3 helmet = new Vec3(0f, RiderProportions.NeckHeight + 0.12f, 0.02f);
                foreach (ArtPart part in skis.Parts)
                {
                    for (int i = 0; i < part.Vertices.Count; i += 3)
                    {
                        Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], c = part.Vertices[i + 2];
                        Vec3 face = Vec3.Cross(b - a, c - a);
                        Assert.Greater(Vec3.Dot(face.Normalized(), part.Normals[i]), 0.999f, look + " winding");
                        foreach (Vec3 v in new[] { a, b, c })
                        {
                            Assert.Less(v.Length, 1.1f, look + " size");
                            Assert.Greater(RiderBodyArt.Outside(RiderSocket.Torso, v, girth), 0.03f, look + " clear of the body");
                            Assert.Greater((v - helmet).Length - 0.141f, 0.1f, look + " clear of the head and helmet");
                            Assert.Less(v.Z, -back - 0.01f, look + " behind the back");
                        }
                    }
                }

                // Over the gear on the back: no gear point the skis pass over is behind their front
                foreach (Vec3 v in gear)
                {
                    if (Math.Abs(v.X) > 0.3f || v.Y < min.Y || v.Y > max.Y) continue;
                    Assert.Greater(v.Z, max.Z + 0.01f, look + ": gear at " + v.Y.ToString("0.00") + " pokes through the skis");
                }
            }
        }
    }
}
