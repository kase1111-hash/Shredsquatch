using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The little birds' model: a body and two wings, one model per bone in that bone's own
    /// space, three dark-and-pale surfaces that read against the snow, and few enough
    /// triangles that a whole flock is one cheap skinned mesh.
    /// </summary>
    [TestFixture]
    public class BirdArtTests
    {
        private static readonly HashSet<string> Surfaces = new HashSet<string> { BirdArt.Plumage, BirdArt.Hood, BirdArt.Belly };

        private static int Triangles(ArtModel[] bones)
        {
            int count = 0;
            foreach (ArtModel bone in bones) count += bone.TriangleCount;
            return count;
        }

        [Test]
        public void ABird_IsABodyAndTwoWings_EachWithItsOwnModel()
        {
            ArtModel[] bones = BirdArt.BuildBones();
            Assert.AreEqual(BirdRig.BonesPerBird, bones.Length);
            foreach (ArtModel bone in bones) Assert.Greater(bone.TriangleCount, 0, bone.Name);
            Assert.AreEqual(BirdRig.BonesPerBird * BirdRig.MaxBirds, BirdRig.BoneCount);
            Assert.AreEqual(BirdRules.MaxFlock, BirdRig.MaxBirds);
        }

        [Test]
        public void AFlock_IsCheap()
        {
            int bird = Triangles(BirdArt.BuildBones());
            Assert.LessOrEqual(bird, 160, "one bird");
            Assert.LessOrEqual(bird * BirdRig.MaxBirds, 1300, "a whole flock in one mesh");
        }

        [Test]
        public void ThreeSurfaces_WithOneFinishEach()
        {
            var finishes = new Dictionary<string, ArtPart>();
            foreach (ArtModel bone in BirdArt.BuildBones())
            {
                foreach (ArtPart part in bone.Parts)
                {
                    if (part.Vertices.Count == 0) continue;
                    Assert.IsTrue(Surfaces.Contains(part.Name), part.Name);
                    Assert.AreEqual(part.Vertices.Count, part.Normals.Count);
                    Assert.AreEqual(0, part.Vertices.Count % 3);

                    if (!finishes.TryGetValue(part.Name, out ArtPart first))
                    {
                        finishes.Add(part.Name, part);
                        continue;
                    }
                    Assert.AreEqual(first.Color.R, part.Color.R, 1e-6f, part.Name);
                    Assert.AreEqual(first.Color.G, part.Color.G, 1e-6f, part.Name);
                    Assert.AreEqual(first.Color.B, part.Color.B, 1e-6f, part.Name);
                    Assert.AreEqual(first.Smoothness, part.Smoothness, 1e-6f, part.Name);
                }
            }
            Assert.AreEqual(3, finishes.Count);
        }

        [Test]
        public void SmallDarkBirds_WithAPaleBelly_ReadAgainstTheSnow()
        {
            const float snow = 0.95f;
            Assert.Less(Luminance(BirdArt.PlumageColor), 0.45f);
            Assert.Less(Luminance(BirdArt.HoodColor), 0.3f);
            Assert.Greater(Luminance(BirdArt.BellyColor), 0.75f);
            Assert.Greater(snow - Luminance(BirdArt.PlumageColor), 0.5f, "a grey bird on white snow");

            foreach (ArtModel bone in BirdArt.BuildBones())
            {
                foreach (ArtPart part in bone.Parts)
                {
                    Assert.IsTrue(part.Emission.IsBlack, part.Name + ": animals do not glow");
                    Assert.That(part.Smoothness, Is.InRange(0.35f, 0.5f), part.Name);
                    Assert.AreEqual(0f, part.Metallic, part.Name);
                }
            }
        }

        [Test]
        public void TheBody_IsHalfAMetreFromBillToTail_WithTheBillInFront()
        {
            ArtModel body = BirdArt.Body();
            Assert.IsTrue(body.Bounds(out Vec3 min, out Vec3 max));
            Assert.That(max.Z - min.Z, Is.InRange(0.38f, 0.5f), "bill to tail");
            Assert.That(max.Y - min.Y, Is.InRange(0.12f, 0.25f), "belly to crown");
            Assert.That(max.X - min.X, Is.InRange(0.1f, 0.2f), "across");
            Assert.Greater(max.Z, 0.18f, "the bill reaches forward");
            Assert.Less(min.Z, -0.18f, "the tail reaches back");

            // Its belly is the lowest part: the bird sits on it, its centre PerchHeight up
            Assert.That(-min.Y, Is.InRange(BirdRig.PerchHeight - 0.02f, BirdRig.PerchHeight + 0.02f));

            // The furthest forward point is the pale bill
            float billTip = float.MinValue;
            foreach (ArtPart part in body.Parts)
            {
                if (part.Name != BirdArt.Belly) continue;
                foreach (Vec3 v in part.Vertices) billTip = Math.Max(billTip, v.Z);
            }
            Assert.AreEqual(max.Z, billTip, 1e-5f);
        }

        [Test]
        public void AWing_IsAThinBlade_ReachingOutAlongItsBone()
        {
            ArtModel wing = BirdArt.Wing();
            Assert.IsTrue(wing.Bounds(out Vec3 min, out Vec3 max));
            Assert.LessOrEqual(max.X - min.X, 0.02f, "flat across X");
            Assert.AreEqual(BirdArt.WingLength, max.Y, 0.01f, "out along +Y");
            Assert.GreaterOrEqual(min.Y, -1e-4f, "it starts at the shoulder");
            Assert.Less(min.Z, -0.05f);
            Assert.Greater(max.Z, 0.01f, "its leading edge toward +Z");

            float span = 2f * (MathF.Abs(BirdRig.ShoulderLeft.X) + BirdArt.WingLength);
            Assert.That(span, Is.InRange(0.6f, 0.8f), "wingspan");
            Assert.AreEqual(-BirdRig.ShoulderLeft.X, BirdRig.ShoulderRight.X, 1e-6f);
        }

        [Test]
        public void TheBird_IsTheSameEveryTime()
        {
            ArtModel[] a = BirdArt.BuildBones();
            ArtModel[] b = BirdArt.BuildBones();
            for (int bone = 0; bone < a.Length; bone++)
            {
                Assert.AreEqual(a[bone].Parts.Count, b[bone].Parts.Count);
                for (int p = 0; p < a[bone].Parts.Count; p++)
                {
                    List<Vec3> va = a[bone].Parts[p].Vertices;
                    List<Vec3> vb = b[bone].Parts[p].Vertices;
                    Assert.AreEqual(va.Count, vb.Count);
                    for (int i = 0; i < va.Count; i++)
                    {
                        Assert.AreEqual(va[i].X, vb[i].X);
                        Assert.AreEqual(va[i].Y, vb[i].Y);
                        Assert.AreEqual(va[i].Z, vb[i].Z);
                    }
                }
            }
        }

        private static float Luminance(ArtColor color)
        {
            return 0.2126f * color.R + 0.7152f * color.G + 0.0722f * color.B;
        }
    }
}
