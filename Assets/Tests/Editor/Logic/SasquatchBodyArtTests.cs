using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The Sasquatch's body: sound geometry, few enough triangles and draw calls for a phone, hands and feet of
    /// the right size with five fingers and toes, and a head, a neck and feet that what the film puts on them fits.
    /// </summary>
    [TestFixture]
    public class SasquatchBodyArtTests
    {
        private const int MostRenderers = 25;

        private static IEnumerable<SasquatchPiece> Pieces()
        {
            foreach (SasquatchPiece piece in Enum.GetValues(typeof(SasquatchPiece))) yield return piece;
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

        // How many separate things of one of the coat's plain strips there are on a piece: claws, teeth
        private static int Islands(BodyMesh mesh, float strip)
        {
            var group = new int[mesh.Vertices.Count];
            for (int i = 0; i < group.Length; i++) group[i] = i;
            int Root(int i)
            {
                while (group[i] != i) i = group[i];
                return i;
            }
            var places = new Dictionary<(int, int, int), int>();
            for (int i = 0; i < group.Length; i++)
            {
                Vec3 v = mesh.Vertices[i];
                var place = ((int)MathF.Round(v.X * 1e4f), (int)MathF.Round(v.Y * 1e4f), (int)MathF.Round(v.Z * 1e4f));
                if (places.TryGetValue(place, out int first)) group[Root(i)] = Root(first);
                else places[place] = i;
            }
            var roots = new HashSet<int>();
            for (int i = 0; i < mesh.Triangles.Count; i += 3)
            {
                int a = Root(mesh.Triangles[i]);
                group[Root(mesh.Triangles[i + 1])] = a;
                group[Root(mesh.Triangles[i + 2])] = a;
            }
            for (int i = 0; i < group.Length; i++)
            {
                if (MathF.Abs(mesh.Uvs[i].X - strip) < 0.004f) roots.Add(Root(i));
            }
            return roots.Count;
        }

        [Test]
        public void AllOfIt_KeepsToTheBudget()
        {
            int triangles = 0, renderers = 0;
            foreach (SasquatchPiece piece in Pieces())
            {
                triangles += SasquatchBodyArt.Build(piece).TriangleCount * SasquatchBodyArt.Count(piece);
                renderers += SasquatchBodyArt.Count(piece);
            }
            Assert.LessOrEqual(triangles, SasquatchBodyArt.TriangleBudget);
            Assert.LessOrEqual(renderers, MostRenderers);
        }

        [Test]
        public void EveryPiece_IsSoundGeometry_OnThePicture()
        {
            foreach (SasquatchPiece piece in Pieces())
            {
                BodyMesh mesh = SasquatchBodyArt.Build(piece);
                string where = piece.ToString();
                Assert.AreEqual(mesh.Vertices.Count, mesh.Normals.Count, where);
                Assert.AreEqual(mesh.Vertices.Count, mesh.Uvs.Count, where);
                for (int i = 0; i < mesh.Vertices.Count; i++)
                {
                    Vec3 v = mesh.Vertices[i];
                    Assert.IsTrue(float.IsFinite(v.X + v.Y + v.Z), where + " vertex " + i);
                    Assert.AreEqual(1f, mesh.Normals[i].Length, 0.001f, where + " normal " + i);
                    // Across, both pictures stop at their edges; the back of an eyeball lies a little past its own
                    float past = piece == SasquatchPiece.Eyes ? 0.1f : 0f;
                    Assert.That(mesh.Uvs[i].X, Is.InRange(-past, 1f + past), where + " uv " + i);
                    Assert.IsTrue(float.IsFinite(mesh.Uvs[i].Y), where + " uv " + i);
                }

                // Unity draws the side cross(b - a, c - a) points to: the side the normals are on. The thin
                // edges of a lock of fur, whose normals are those of its broad face, may differ
                int against = 0;
                for (int i = 0; i < mesh.Triangles.Count; i += 3)
                {
                    int a = mesh.Triangles[i], b = mesh.Triangles[i + 1], c = mesh.Triangles[i + 2];
                    Vec3 face = Vec3.Cross(mesh.Vertices[b] - mesh.Vertices[a], mesh.Vertices[c] - mesh.Vertices[a]);
                    Assert.Greater(face.Length, 0f, where + " has a degenerate triangle");
                    if (Vec3.Dot(face, mesh.Normals[a] + mesh.Normals[b] + mesh.Normals[c]) <= 0f) against++;
                }
                Assert.Less(against, 0.3f * mesh.TriangleCount, where + " is inside out");
                Assert.Less(mesh.Vertices.Count, mesh.TriangleCount, where + " shares its vertices");
            }
        }

        [Test]
        public void EveryPiece_IsTheSameEveryTime()
        {
            foreach (SasquatchPiece piece in Pieces())
            {
                CollectionAssert.AreEqual(SasquatchBodyArt.Build(piece).Vertices, SasquatchBodyArt.Build(piece).Vertices, piece.ToString());
            }
        }

        [Test]
        public void HandsAndFeet_HaveFiveClawsEach_AndMirrorOneAnother()
        {
            foreach (SasquatchPiece piece in new[] { SasquatchPiece.HandLeft, SasquatchPiece.HandRight, SasquatchPiece.FootLeft, SasquatchPiece.FootRight })
            {
                Assert.AreEqual(5, Islands(SasquatchBodyArt.Build(piece), SasquatchCoat.Claw), piece.ToString());
            }

            Bounds(SasquatchBodyArt.Build(SasquatchPiece.HandRight), out Vec3 min, out Vec3 max);
            Bounds(SasquatchBodyArt.Build(SasquatchPiece.HandLeft), out Vec3 minLeft, out Vec3 maxLeft);
            Assert.AreEqual(max.X, -minLeft.X, 1e-5f);
            Assert.AreEqual(min.X, -maxLeft.X, 1e-5f);
            Assert.Greater(max.X, -min.X + 0.03f, "the right hand's thumb is on +X");
            Assert.That(min.Y, Is.InRange(-0.36f, -0.24f), "the fingers go on down the arm");
        }

        [Test]
        public void TheFeet_StandOnTheirSoles_AndFillThePrintTheyLeave()
        {
            Bounds(SasquatchBodyArt.Build(SasquatchPiece.FootRight), out Vec3 min, out Vec3 max);
            Assert.AreEqual(-SasquatchBodyArt.SoleDepth, min.Y, 0.012f);

            // SasquatchAnimator prints 0.32 by 0.56, its middle 0.12 ahead of the ankle; the claws may show at the end
            Assert.That(max.X - min.X, Is.InRange(0.26f, 0.34f));
            Assert.That(min.Z, Is.InRange(-0.20f, -0.12f));
            Assert.That(max.Z, Is.InRange(0.36f, 0.47f));
        }

        [Test]
        public void TheFace_HasTeeth_AndEyesThatLookOutOfIt()
        {
            BodyMesh head = SasquatchBodyArt.Build(SasquatchPiece.Head), jaw = SasquatchBodyArt.Build(SasquatchPiece.Jaw);
            Assert.GreaterOrEqual(Islands(head, SasquatchCoat.Ivory), 6);
            Assert.GreaterOrEqual(Islands(jaw, SasquatchCoat.Ivory), 4);

            // Nothing stands before the middle of an eye
            Vec3 eye = SasquatchBodyArt.Eye;
            foreach (Vec3 v in head.Vertices)
            {
                float dx = MathF.Abs(v.X) - eye.X, dy = v.Y - eye.Y;
                if (dx * dx + dy * dy > 0.018f * 0.018f) continue;
                Assert.Less(v.Z, eye.Z + SasquatchBodyArt.EyeRadius, "something covers an eye");
            }
        }

        [Test]
        public void WhatTheFilmPutsOnItsHead_GoesRoundIt()
        {
            BodyMesh head = SasquatchBodyArt.Build(SasquatchPiece.Head);

            // The strap (SasquatchFilmArt.Head) lies round the skull: only tips of fur may come through it
            int inBand = 0, through = 0;
            foreach (Vec3 v in head.Vertices)
            {
                if (v.Y < 0.03f || v.Y > 0.12f || v.Z > 0.2f) continue;
                inBand++;
                float x = v.X / 0.35f, z = v.Z / 0.366f;
                if (x * x + z * z > 1f) through++;
            }
            Assert.Greater(inBand, 30);
            Assert.Less(through, 0.12f * inBand, "the strap is lost in the fur");

            // The goggles' glasses end 0.43 ahead, the hat's top at some 0.57 over the middle: all of the head is inside
            Bounds(head, out Vec3 min, out Vec3 max);
            Assert.Less(max.Z, 0.43f);
            Assert.Less(max.Y, 0.42f);

            // The eyes look into the glasses, not through them
            Vec3 eye = SasquatchBodyArt.Eye;
            Assert.AreEqual(0.142f, eye.X, 0.05f);
            Assert.AreEqual(0.075f, eye.Y, 0.05f);
            Assert.Less(eye.Z + SasquatchBodyArt.EyeRadius, 0.36f);
        }

        [Test]
        public void TheGrin_LiesOverTheMouth()
        {
            foreach (SasquatchPiece piece in new[] { SasquatchPiece.Head, SasquatchPiece.Jaw })
            {
                BodyMesh mesh = SasquatchBodyArt.Build(piece);
                Vec3 hinge = piece == SasquatchPiece.Jaw ? SasquatchBodyArt.JawHinge : Vec3.Zero;
                for (int i = 0; i < mesh.Vertices.Count; i++)
                {
                    Vec3 v = mesh.Vertices[i] + hinge;
                    // The lips where the grin is; its teeth stick out through it, and are meant to
                    bool lip = MathF.Abs(mesh.Uvs[i].X - SasquatchCoat.Lip) < 0.004f;
                    if (!lip || MathF.Abs(v.X) > 0.15f) continue;
                    Assert.Less(v.Z, SasquatchBodyArt.MouthFront(v.X) + 0.035f, piece + " at " + v.X);
                }
            }
        }

        [Test]
        public void TheScarf_GoesRoundTheNeck()
        {
            // A ring 0.40 by 0.34 as thick as 0.105, 1.17 up the spine (SasquatchFilmSasquatch): it shows in front
            // and at the sides. Behind, the mane falls over it
            int inside = 0, outside = 0;
            foreach (Vec3 v in SasquatchBodyArt.Build(SasquatchPiece.Torso).Vertices)
            {
                if (v.Y < 1.14f || v.Y > 1.22f || v.Z < -0.2f) continue;
                float x = v.X / 0.50f, z = (v.Z - 0.07f) / 0.44f;
                if (x * x + z * z < 1f) inside++;
                else outside++;
            }
            Assert.Greater(inside, 20);
            Assert.Less(outside, 0.1f * inside);
        }
    }
}
