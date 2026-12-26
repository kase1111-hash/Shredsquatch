using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The gloves the player picks: a whole hand each, in place of the body's mitten.</summary>
    [TestFixture]
    public class GloveArtTests
    {
        private static IEnumerable<GloveStyle> Worn()
        {
            foreach (GloveStyle style in Enum.GetValues(typeof(GloveStyle)))
            {
                if (style != GloveStyle.OutfitsOwn) yield return style;
            }
        }

        [Test]
        public void OutfitsOwn_IsEmpty()
        {
            Assert.AreEqual(0, GloveArt.Build(GloveStyle.OutfitsOwn, false).TriangleCount);
        }

        [TestCaseSource(nameof(Worn))]
        public void Glove_IsMadeOfItsNamedParts_InItsBudget(GloveStyle style)
        {
            foreach (bool left in new[] { false, true })
            {
                ArtModel hand = GloveArt.Build(style, left);
                var names = new List<string> { GloveArt.GlovePart, GloveArt.CuffPart };
                if (style == GloveStyle.Fingerless) names.Add(GloveArt.SkinPart);
                CollectionAssert.AreEquivalent(names, hand.Parts.ConvertAll(p => p.Name));
                Assert.LessOrEqual(hand.TriangleCount, GloveArt.TriangleBudget);
                WornArt.AssertSound(hand);
                Assert.Greater(WornArt.Litres(hand), 0.1f, "not inside out");
            }
        }

        // The closed hand: the same glove as far as the wrist, its fingers over what lies across the palm
        [TestCaseSource(nameof(Worn))]
        public void AClosedGlove_IsRoundWhatItHolds(GloveStyle style)
        {
            ArtModel open = GloveArt.Build(style, false), closed = GloveArt.Build(style, false, true);
            Assert.AreNotEqual(open.Name, closed.Name);
            CollectionAssert.AreEquivalent(open.Parts.ConvertAll(p => p.Name), closed.Parts.ConvertAll(p => p.Name));
            Assert.LessOrEqual(closed.TriangleCount, GloveArt.TriangleBudget);
            WornArt.AssertSound(closed);
            Assert.Greater(WornArt.Litres(closed), 0.1f, "not inside out");

            open.Bounds(out Vec3 min, out Vec3 max);
            closed.Bounds(out Vec3 low, out Vec3 high);
            Assert.Less(high.Y, max.Y + 0.002f, "no longer than it was");
            Assert.AreEqual(min.Y, low.Y, 1e-4f, "the cuff has not moved");
            Assert.Less(low.Z, HandGrip.HeldZ - 0.03f, "the fingers are over what is held");

            // Fingers above it and the thumb below it, and room for it between them
            bool above = false, below = false;
            foreach (ArtPart part in closed.Parts)
            {
                if (part.Name == GloveArt.CuffPart) continue;
                foreach (Vec3 v in part.Vertices)
                {
                    float y = v.Y - HandGrip.HeldY, z = v.Z - HandGrip.HeldZ;
                    above |= z < 0f && y > 0.02f;
                    below |= z < 0f && y < -0.02f;
                    Assert.Greater(MathF.Sqrt(y * y + z * z), 0.012f, "nothing goes through the middle");
                }
            }
            Assert.IsTrue(above, "fingers");
            Assert.IsTrue(below, "thumb");
        }

        [TestCaseSource(nameof(Worn))]
        public void TheLeftHand_IsTheRightOneInAMirror(GloveStyle style)
        {
            ArtModel right = GloveArt.Build(style, false), left = GloveArt.Build(style, true);
            Assert.AreEqual(right.TriangleCount, left.TriangleCount);
            right.Bounds(out Vec3 min, out Vec3 max);
            left.Bounds(out Vec3 low, out Vec3 high);
            Assert.AreEqual(-max.X, low.X, 1e-4f);
            Assert.AreEqual(-min.X, high.X, 1e-4f);
            Assert.AreEqual(max.Y, high.Y, 1e-4f);
            Assert.AreEqual(min.Z, low.Z, 1e-4f);

            float thumb = 0f, edge = 0f;
            foreach (Vec3 v in right.Parts.Find(p => p.Name == GloveArt.GlovePart).Vertices)
            {
                thumb = MathF.Max(thumb, v.X);
                edge = MathF.Max(edge, -v.X);
            }
            Assert.Greater(thumb, edge + 0.01f, "the thumb of the right hand is on the side of +X");
        }

        [TestCaseSource(nameof(Worn))]
        public void Glove_CoversTheEndOfTheArm_AndFitsTheSleeves(GloveStyle style)
        {
            ArtModel hand = GloveArt.Build(style, false);
            hand.Bounds(out Vec3 min, out Vec3 max);
            Assert.That(max.Y, Is.InRange(0.09f, 0.14f), "as long as a hand");
            Assert.Less(min.Y, -0.04f, "up into the sleeve");

            // The forearm's end is up to 3.6 cm wide to y 0: round it on every side there
            foreach (int side in new[] { -1, 1 })
            {
                float wide = 0f, deep = 0f;
                foreach (ArtPart part in hand.Parts)
                {
                    foreach (Vec3 v in part.Vertices)
                    {
                        if (MathF.Abs(v.Y) > 0.03f) continue;
                        wide = MathF.Max(wide, v.X * side);
                        deep = MathF.Max(deep, v.Z * side);
                    }
                }
                Assert.Greater(wide, 0.042f);
                Assert.Greater(deep, 0.036f);
            }

            // In a sleeve slimmer than its mouth, or over all of it
            bool over = style == GloveStyle.Gauntlets;
            float widest = 0f;
            foreach (ArtPart part in hand.Parts)
            {
                foreach (Vec3 v in part.Vertices)
                {
                    if (v.Y < -0.04f) widest = MathF.Max(widest, MathF.Sqrt(v.X * v.X + v.Z * v.Z));
                }
            }
            if (over) Assert.Greater(widest, 0.064f, "over a padded sleeve");
            else Assert.Less(widest, 0.045f);
        }
    }
}
