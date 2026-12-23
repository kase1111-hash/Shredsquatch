using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The rabbit as a toy: one model per bone within its budget, a few flat surfaces that do not
    /// glow, grey fur with a big white scut and white soles for the rider behind it, long ears,
    /// and the same every time.
    /// </summary>
    [TestFixture]
    public class RabbitArtTests
    {
        private static ArtModel Bone(RabbitBone bone) => RabbitArt.BuildBone(bone);

        private static float Reach(ArtModel model, Func<Vec3, float> along)
        {
            float most = float.MinValue;
            foreach (ArtPart part in model.Parts)
            {
                foreach (Vec3 v in part.Vertices) most = Math.Max(most, along(v));
            }
            return most;
        }

        [Test]
        public void ItIsWithinItsBudget_AndHasAModelForEveryBone()
        {
            ArtModel[] body = RabbitArt.BuildBody();
            Assert.AreEqual(RabbitRig.BoneCount, body.Length);
            Assert.AreEqual(RabbitRig.BoneCount, Enum.GetValues(typeof(RabbitBone)).Length);
            Assert.AreEqual(RabbitRig.BoneCount, RabbitRig.BoneNames().Length);

            int triangles = 0;
            foreach (ArtModel model in body)
            {
                Assert.Greater(model.TriangleCount, 0, model.Name);
                triangles += model.TriangleCount;
            }
            Assert.LessOrEqual(triangles, RabbitArt.MaxTriangles);
        }

        [Test]
        public void ItIsFourSurfaces_WithOneFinishEach_AndNoneGlows()
        {
            var finishes = new Dictionary<string, ArtPart>();
            foreach (ArtModel model in RabbitArt.BuildBody())
            {
                foreach (ArtPart part in model.Parts)
                {
                    Assert.IsTrue(part.Emission.IsBlack, model.Name);
                    if (finishes.TryGetValue(part.Name, out ArtPart first))
                    {
                        Assert.AreEqual(first.Color.R, part.Color.R, model.Name);
                        Assert.AreEqual(first.Smoothness, part.Smoothness, model.Name);
                    }
                    else
                    {
                        finishes[part.Name] = part;
                    }
                }
            }
            Assert.AreEqual(4, finishes.Count, string.Join(", ", finishes.Keys));
            Assert.AreEqual(4, CritterSkin.Build(RabbitArt.BuildBody()).Surfaces.Count, "four draws a rabbit");

            ArtColor fur = finishes[RabbitArt.FurPart].Color;
            Assert.That(fur.G, Is.InRange(0.35f, 0.65f), "grey: dark enough on the snow, light enough in the woods");
            Assert.Less(MathF.Abs(fur.R - fur.B), 0.08f, "grey");
            ArtColor white = finishes[RabbitArt.WhitePart].Color;
            Assert.Greater(white.G, fur.G + 0.3f, "its tail shows against it");
        }

        [Test]
        public void Models_AreSoundFlatShadedSolids_NearTheirBones()
        {
            foreach (ArtModel model in RabbitArt.BuildBody())
            {
                foreach (ArtPart part in model.Parts)
                {
                    string where = model.Name + "/" + part.Name;
                    Assert.AreEqual(0, part.Vertices.Count % 3, where);
                    Assert.AreEqual(part.Vertices.Count, part.Normals.Count, where);
                    for (int i = 0; i < part.Vertices.Count; i += 3)
                    {
                        Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], c = part.Vertices[i + 2];
                        Vec3 face = Vec3.Cross(b - a, c - a);
                        Assert.Greater(face.Length, 0f, where + " has a degenerate triangle");
                        Assert.Greater(Vec3.Dot(face.Normalized(), part.Normals[i]), 0.999f, where + " winding");
                        Assert.Less(Math.Max(a.Length, Math.Max(b.Length, c.Length)), 0.25f * RabbitRig.Scale, where);
                    }
                }
            }
        }

        [Test]
        public void FromBehind_ItsTailAndSolesAreWhite()
        {
            foreach (RabbitBone bone in new[] { RabbitBone.Scut, RabbitBone.HindL, RabbitBone.HindR })
            {
                ArtModel model = Bone(bone);
                ArtPart white = null;
                foreach (ArtPart part in model.Parts) if (part.Name == RabbitArt.WhitePart) white = part;
                Assert.IsNotNull(white, bone + " shows white");
                if (bone == RabbitBone.Scut) Assert.AreEqual(1, model.Parts.Count, "all of it");
            }

            // The sole is the lowest of the foot, on the snow when it is flat
            foreach (RabbitBone bone in new[] { RabbitBone.HindL, RabbitBone.HindR })
            {
                Assert.AreEqual(0f, Reach(Bone(bone), v => -v.Y), 0.005f);
            }
            Assert.Greater(Reach(Bone(RabbitBone.Scut), v => v.X), 0.055f, "a tail to be seen from the board");
        }

        [Test]
        public void ItsEarsAreLong_AsLongAsItsHead()
        {
            float ear = Reach(Bone(RabbitBone.EarL), v => v.Y);
            Assert.AreEqual(RabbitRig.EarLength * RabbitRig.Scale, ear, 0.02f);
            ArtModel head = Bone(RabbitBone.Head);
            Assert.Greater(ear, 1.3f * Reach(head, v => v.Z) * 0.9f);
            Assert.Less(Reach(Bone(RabbitBone.EarL), v => v.X), Reach(Bone(RabbitBone.EarR), v => v.X), "a left and a right one");
        }

        [Test]
        public void TheTrigger_CoversItsBody()
        {
            float half = 0.5f * RabbitRig.HitLength;
            Assert.Greater(half, Reach(Bone(RabbitBone.Body), v => -v.Z));
            Assert.Greater(RabbitRig.HitRadius, Reach(Bone(RabbitBone.Body), v => v.X));
            Assert.GreaterOrEqual(RabbitRig.HitLength, 2f * RabbitRig.HitRadius);
        }

        [Test]
        public void TheModelIsTheSameEveryTime()
        {
            ArtModel[] a = RabbitArt.BuildBody(), b = RabbitArt.BuildBody();
            for (int i = 0; i < a.Length; i++)
            {
                Assert.AreEqual(a[i].Parts.Count, b[i].Parts.Count);
                for (int p = 0; p < a[i].Parts.Count; p++)
                {
                    List<Vec3> x = a[i].Parts[p].Vertices, y = b[i].Parts[p].Vertices;
                    Assert.AreEqual(x.Count, y.Count);
                    for (int v = 0; v < x.Count; v++) Assert.AreEqual(0f, (x[v] - y[v]).Length);
                }
            }
        }
    }
}
