using System;
using NUnit.Framework;
using Shredsquatch.Art;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The snow bike's model: sound, cheap enough to ride past a phone's eye, on its skis, and the same on either side.</summary>
    [TestFixture]
    public class SnowBikeArtTests
    {
        private static ArtModel[] Parts() => new[] { SnowBikeArt.BuildFrame(), SnowBikeArt.BuildFront(), SnowBikeArt.BuildFootSki() };

        [Test]
        public void EveryPiece_IsSoundAllRound()
        {
            foreach (ArtModel model in Parts()) ArtProbe.AssertSound(model);
        }

        [Test]
        public void TheWholeBike_IsWithinItsBudget()
        {
            int triangles = SnowBikeArt.BuildFrame().TriangleCount + SnowBikeArt.BuildFront().TriangleCount + 2 * SnowBikeArt.BuildFootSki().TriangleCount;
            Assert.That(triangles, Is.InRange(400, 2600));
        }

        [Test]
        public void ItsPieces_AreNamedForTheColoursThePlayerPicks()
        {
            foreach (string part in new[] { SnowBikeArt.FramePart, SnowBikeArt.SeatPart, SnowBikeArt.SkiPart })
            {
                Assert.IsNotNull(ArtProbe.Part(SnowBikeArt.BuildFrame(), part), part);
            }
            Assert.IsNotNull(ArtProbe.Part(SnowBikeArt.BuildFront(), SnowBikeArt.SkiPart), "the front ski too");
        }

        [Test]
        public void BothSides_AreAlike()
        {
            foreach (ArtModel model in Parts())
            {
                Assert.IsTrue(model.Bounds(out Vec3 min, out Vec3 max));
                Assert.AreEqual(-min.X, max.X, 0.03f);
            }
        }

        [Test]
        public void TheRearSki_LiesOnTheSnow_FromTailTowardsTheMiddle()
        {
            Assert.IsTrue(SnowBikeArt.BuildFrame().Bounds(out Vec3 min, out Vec3 max));
            Assert.AreEqual(0f, min.Y, 0.01f, "on the snow, not in it");
            Assert.AreEqual(SnowBikeArt.TailZ, min.Z, 0.06f);
            Assert.Less(max.X, 0.35f, "no wider than the bars");
        }

        [Test]
        public void ARider_FitsOnIt()
        {
            // Knee room between the seat and the bars, the seat at a sitting height, and nothing near the eyes (1.4 m up)
            Assert.That(SnowBikeArt.GripZ - SnowBikeArt.SeatZ, Is.InRange(0.5f, 0.8f));
            Assert.That(SnowBikeArt.SeatY, Is.InRange(0.5f, 0.75f));
            foreach (ArtModel model in Parts())
            {
                Assert.IsTrue(model.Bounds(out _, out Vec3 max));
                Assert.Less(max.Y, 1.25f);
            }
            Assert.That(SnowBikeArt.TipZ - SnowBikeArt.TailZ, Is.InRange(1.7f, 2.1f), "about as long as the board and a bit");
        }
    }
}
