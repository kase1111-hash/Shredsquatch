using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The hair the player picks: what lies on the head, and the strands that swing.</summary>
    [TestFixture]
    public class HairArtTests
    {
        private static IEnumerable<HairStyle> Worn()
        {
            foreach (HairStyle style in Enum.GetValues(typeof(HairStyle)))
            {
                if (style != HairStyle.OutfitsOwn) yield return style;
            }
        }

        private static Vec3 Place(IReadOnlyList<HairStrand> strands, int i)
        {
            return strands[i].Parent < 0 ? strands[i].Anchor : Place(strands, strands[i].Parent) + strands[i].Anchor;
        }

        [Test]
        public void OutfitsOwn_IsEmpty()
        {
            Assert.AreEqual(0, HairArt.Build(HairStyle.OutfitsOwn).TriangleCount);
            Assert.AreEqual(0, HairArt.Strands(HairStyle.OutfitsOwn).Count);
        }

        [TestCaseSource(nameof(Worn))]
        public void Hair_IsSound_AndInItsBudget(HairStyle style)
        {
            var models = new List<ArtModel> { HairArt.Build(style) };
            foreach (HairStrand strand in HairArt.Strands(style)) models.Add(strand.Model);

            int triangles = 0;
            foreach (ArtModel model in models)
            {
                Assert.LessOrEqual(model.Parts.Count, 2, model.Name);
                foreach (ArtPart part in model.Parts) Assert.IsTrue(part.Name == HairArt.HairPart || part.Name == HairArt.TiePart, model.Name + "/" + part.Name);
                WornArt.AssertSound(model);
                triangles += model.TriangleCount;
            }
            Assert.LessOrEqual(triangles, HairArt.TriangleBudget);
        }

        [TestCaseSource(nameof(Worn))]
        public void Strands_AreAListTheGhostCanBuildBonesOf(HairStyle style)
        {
            IReadOnlyList<HairStrand> strands = HairArt.Strands(style);
            Assert.That(strands.Count, Is.InRange(1, HairArt.MostStrands));
            Assert.AreSame(strands, HairArt.Strands(style), "the same list every time");

            var names = new HashSet<string>();
            var models = new HashSet<string>();
            for (int i = 0; i < strands.Count; i++)
            {
                HairStrand strand = strands[i];
                Assert.IsTrue(names.Add(strand.Name), strand.Name);
                Assert.IsTrue(models.Add(strand.Model.Name), strand.Model.Name);
                Assert.Less(strand.Parent, i, "parents first");
                Assert.Greater(strand.Length, 0.05f);
                Assert.That(strand.Stiff, Is.InRange(0f, 0.9f));
                if (strand.Parent >= 0) Assert.AreEqual(strands[strand.Parent].Length, strand.Anchor.Length, 0.002f, "hangs on the end of its parent");
                else Assert.That(strand.Anchor.Length, Is.InRange(0.12f, 0.16f), "comes out of the hair on the head");

                // Downwards from where it hangs, and no longer than it says by much
                strand.Model.Bounds(out Vec3 min, out Vec3 max);
                Assert.Less(max.Y, 0.05f, strand.Name);
                Assert.Less(min.Y, -0.04f, strand.Name);
                Assert.Greater(min.Y, -strand.Length - 0.07f, strand.Name);
            }
        }

        [TestCaseSource(nameof(Worn))]
        public void Hair_IsTheSameOnBothSides_AndOffTheFace(HairStyle style)
        {
            HairArt.Build(style).Bounds(out Vec3 min, out Vec3 max);
            Assert.AreEqual(0f, min.X + max.X, 0.004f);
            Assert.Less(max.Z, 0.03f, "behind the ears");

            float sum = 0f;
            IReadOnlyList<HairStrand> strands = HairArt.Strands(style);
            for (int i = 0; i < strands.Count; i++) sum += Place(strands, i).X;
            Assert.AreEqual(0f, sum, 1e-4f);
        }

        [Test]
        public void EachStyle_IsWhatItIsCalled()
        {
            IReadOnlyList<HairStrand> tail = HairArt.Strands(HairStyle.Ponytail), sides = HairArt.Strands(HairStyle.Pigtails), flowing = HairArt.Strands(HairStyle.Long);
            Assert.Less(Place(tail, tail.Count - 1).Z, -0.12f, "one, behind");
            Assert.AreEqual(0f, Place(tail, tail.Count - 1).X, 1e-4f);

            float out1 = 0f, down = 0f;
            for (int i = 0; i < sides.Count; i++) out1 = MathF.Max(out1, MathF.Abs(Place(sides, i).X));
            Assert.Greater(out1, 0.155f, "they stand out from the head");

            for (int i = 0; i < flowing.Count; i++) down = MathF.Min(down, Place(flowing, i).Y - flowing[i].Length);
            Assert.Less(down, -0.33f, "down to the shoulder blades");
            Assert.AreEqual(HairArt.MostStrands, flowing.Count);
        }

        [Test]
        public void UnderTheFurHat_APonytailIsTiedLower_WithTheSameModels()
        {
            IReadOnlyList<HairStrand> usual = HairArt.Strands(HairStyle.Ponytail, HatStyle.Bobble), low = HairArt.Strands(HairStyle.Ponytail, HatStyle.Trapper);
            Assert.AreSame(HairArt.Strands(HairStyle.Ponytail), usual);
            Assert.AreSame(low, HairArt.Strands(HairStyle.Ponytail, HatStyle.Trapper));
            Assert.AreEqual(usual.Count, low.Count);
            Assert.Less(low[0].Anchor.Y, usual[0].Anchor.Y - 0.03f);
            for (int i = 0; i < low.Count; i++)
            {
                Assert.AreSame(usual[i].Model, low[i].Model);
                Assert.AreEqual(usual[i].Name, low[i].Name);
            }
            Assert.AreSame(HairArt.Strands(HairStyle.Long), HairArt.Strands(HairStyle.Long, HatStyle.Trapper));
        }
    }
}
