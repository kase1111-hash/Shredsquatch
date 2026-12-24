using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The goggles the player picks: over the eyes, under a hat's brim, in two colours and cheap enough.</summary>
    [TestFixture]
    public class GoggleArtTests
    {
        private static IEnumerable<GoggleStyle> Worn()
        {
            foreach (GoggleStyle style in Enum.GetValues(typeof(GoggleStyle)))
            {
                if (style != GoggleStyle.OutfitsOwn && style != GoggleStyle.None) yield return style;
            }
        }

        [Test]
        public void OutfitsOwnAndNone_AreEmpty()
        {
            Assert.AreEqual(0, GoggleArt.Build(GoggleStyle.OutfitsOwn).TriangleCount);
            Assert.AreEqual(0, GoggleArt.Build(GoggleStyle.None).TriangleCount);
        }

        [TestCaseSource(nameof(Worn))]
        public void Goggles_AreAFrameAndALens_InTheirBudget(GoggleStyle style)
        {
            ArtModel model = GoggleArt.Build(style);
            CollectionAssert.AreEquivalent(new[] { GoggleArt.FramePart, GoggleArt.LensPart }, model.Parts.ConvertAll(p => p.Name));
            Assert.LessOrEqual(model.TriangleCount, GoggleArt.TriangleBudget);
            WornArt.AssertSound(model);
        }

        [TestCaseSource(nameof(Worn))]
        public void Goggles_SitOnTheFace(GoggleStyle style)
        {
            ArtModel model = GoggleArt.Build(style);
            model.Bounds(out Vec3 min, out Vec3 max);
            Assert.AreEqual(0f, min.X + max.X, 0.004f, "the same on both sides");
            Assert.That(max.Z, Is.InRange(RiderProportions.HeadRadius, 0.17f), "in front of the face, and not far");
            Assert.Less(max.Y, 0.05f, "under any brim");
            Assert.Greater(min.Y, -0.06f, "over the mouth");

            // Out of the head everywhere, and over both eyes
            foreach (ArtPart part in model.Parts)
            {
                foreach (Vec3 v in part.Vertices) Assert.Greater(v.Length, RiderProportions.HeadRadius, part.Name);
            }
            ArtPart lens = model.Parts.Find(p => p.Name == GoggleArt.LensPart);
            foreach (float x in new[] { -0.041f, 0.041f })
            {
                float nearest = float.MaxValue;
                foreach (Vec3 v in lens.Vertices) nearest = MathF.Min(nearest, MathF.Abs(v.X - x) + MathF.Abs(v.Y - 0.0075f));
                Assert.Less(nearest, 0.025f, "a lens over the eye at " + x);
            }
        }

        [Test]
        public void Goggles_AreToldApart()
        {
            var seen = new HashSet<string>();
            foreach (GoggleStyle style in Worn())
            {
                ArtModel model = GoggleArt.Build(style);
                model.Bounds(out Vec3 min, out Vec3 max);
                Assert.IsTrue(seen.Add(min.Y.ToString("0.0000") + "/" + max.Y.ToString("0.0000") + "/" + max.Z.ToString("0.0000")), style.ToString());
            }
        }
    }

    /// <summary>What every model worn on the rider has to be.</summary>
    internal static class WornArt
    {
        /// <summary>No sliver, normals of one length and on the side that is drawn.</summary>
        public static void AssertSound(ArtModel model)
        {
            foreach (ArtPart part in model.Parts)
            {
                string where = model.Name + "/" + part.Name;
                Assert.Greater(part.TriangleCount, 0, where);
                Assert.Greater(part.CreaseDegrees, 0f, where + " is soft");
                Assert.AreEqual(part.Vertices.Count, part.Normals.Count, where);
                if (part.Uvs.Count > 0) Assert.AreEqual(part.Vertices.Count, part.Uvs.Count, where);
                for (int i = 0; i < part.Vertices.Count; i += 3)
                {
                    Vec3 a = part.Vertices[i], face = Vec3.Cross(part.Vertices[i + 1] - a, part.Vertices[i + 2] - a);
                    Assert.Greater(face.Length, 1e-9f, where + " has a degenerate triangle at " + a.X + ", " + a.Y + ", " + a.Z);
                    for (int k = 0; k < 3; k++)
                    {
                        Vec3 n = part.Normals[i + k];
                        Assert.AreEqual(1f, n.Length, 1e-3f, where);
                        Assert.Greater(Vec3.Dot(face.Normalized(), n), 0.5f, where + " is lit from its own side at " + a.X + ", " + a.Y + ", " + a.Z);
                    }
                }
            }
        }

        /// <summary>
        /// How much a closed model holds, in litres: less than nothing when it is wound inside out.
        /// </summary>
        public static float Litres(ArtModel model)
        {
            float sum = 0f;
            foreach (ArtPart part in model.Parts)
            {
                for (int i = 0; i < part.Vertices.Count; i += 3)
                {
                    sum += Vec3.Dot(part.Vertices[i], Vec3.Cross(part.Vertices[i + 1], part.Vertices[i + 2])) / 6f;
                }
            }
            return sum * 1000f;
        }
    }
}
