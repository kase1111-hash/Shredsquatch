using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The bindings hold the boots: on the deck, under the soles, their straps on the boots' skin, their
    /// ratchets on the outside; and all of the player's gear together stays within what it may cost.
    /// </summary>
    [TestFixture]
    public class BindingArtTests
    {
        [Test]
        public void Bindings_AreSoundAllRound()
        {
            ArtProbe.AssertSound(BindingArt.Build());
        }

        [Test]
        public void Bindings_StandOnTheDeck_OneEitherSide()
        {
            Assert.IsTrue(BindingArt.Build().Bounds(out Vec3 min, out Vec3 max));
            Assert.AreEqual(BoardArt.HalfThickness, min.Y, 0.0005f);
            Assert.AreEqual(-min.Z, max.Z, 0.001f);
            Assert.Less(max.Z, BoardArt.HalfLength - 0.3f);
        }

        [Test]
        public void ThePlates_CarryTheSoles()
        {
            // The middle of either sole has the plate's top right under it
            foreach (int side in new[] { -1, 1 })
            {
                var sole = new Vec3(-RiderProportions.BindingHeelward, BoardArt.HalfThickness + BindingArt.PlateThickness, side * RiderProportions.StanceHalfLength);
                Assert.Less(ArtProbe.Distance(sole, ArtProbe.Part(BindingArt.Build(), "Binding")), 0.001f);
                Assert.Less(ArtProbe.Distance(sole, ArtProbe.Part(BootArt.BuildPair(), "BootTrim")), 0.001f);
            }
        }

        [Test]
        public void TheStraps_LieOnTheBoots()
        {
            ArtPart boot = ArtProbe.Part(BootArt.BuildPair(), "Boot");
            foreach (Vec3 v in ArtProbe.Part(BindingArt.Build(), "Strap").Vertices)
            {
                Assert.Less(ArtProbe.Distance(v, boot), 0.02f, "a strap stands off the boot");
            }
        }

        [Test]
        public void TheRatchets_AreOnTheOutsideOfEachFoot()
        {
            // The highest steel is the ankle strap's lever: further from the board's middle than the ankle is
            var highest = new[] { new Vec3(0f, -1f, 0f), new Vec3(0f, -1f, 0f) };
            foreach (Vec3 v in ArtProbe.Part(BindingArt.Build(), "Metal").Vertices)
            {
                int foot = v.Z > 0f ? 0 : 1;
                if (v.Y > highest[foot].Y) highest[foot] = v;
            }
            Assert.Greater(highest[0].Z, RiderProportions.StanceHalfLength + 0.005f);
            Assert.Less(highest[1].Z, -RiderProportions.StanceHalfLength - 0.005f);
        }

        [Test]
        public void TheHighbacks_StandBehindTheHeels()
        {
            Assert.IsTrue(BindingArt.Build().Bounds(out Vec3 min, out Vec3 max));
            Assert.IsTrue(BootArt.BuildPair().Bounds(out Vec3 bootMin, out Vec3 bootMax));
            Assert.Less(min.X, bootMin.X, "round the heel");
            Assert.Greater(max.Y, bootMax.Y + 0.04f, "higher than the boot's shell");
        }

        [Test]
        public void TheWholeRider_StaysWithinHisTriangles()
        {
            int gear = BoardArt.Build().TriangleCount + BindingArt.Build().TriangleCount + BootArt.BuildPair().TriangleCount;
            Assert.LessOrEqual(gear + 2 * BootArt.BuildShaft(1f).TriangleCount, 3200);

            int body = 0;
            foreach (RiderBodyPiece piece in new[]
            {
                RiderBodyPiece.Torso, RiderBodyPiece.Head, RiderBodyPiece.UpperArm, RiderBodyPiece.UpperArm, RiderBodyPiece.Forearm,
                RiderBodyPiece.Forearm, RiderBodyPiece.Hand, RiderBodyPiece.Hand, RiderBodyPiece.Thigh, RiderBodyPiece.Thigh,
                RiderBodyPiece.Shin, RiderBodyPiece.Shin
            })
            {
                body += RiderBodyArt.Build(piece).TriangleCount;
            }

            foreach (RiderLook look in new[] { RiderLook.Classic, RiderLook.SpikyMerc, RiderLook.SnowBunny, RiderLook.LostHiker, RiderLook.NeonRad, RiderLook.YuleGrump, RiderLook.Scrooge })
            {
                RiderOutfitArt outfit = RiderGearArt.Outfit(look, ArtColor.Black, ArtColor.Black);
                int worn = body + gear + 2 * BootArt.BuildShaft(outfit.Girth(RiderSlot.Shin)).TriangleCount;
                int own = 0;
                foreach (RiderGear piece in outfit.Gear)
                {
                    if (piece.Show == RiderGearShow.Slung) continue;    // the same cane that is in his hand
                    if (piece.Socket == RiderSocket.Board || piece.Socket == RiderSocket.FootLeft || piece.Socket == RiderSocket.FootRight) continue;
                    if (piece.Layer == RiderLayer.Hat) own += piece.Build().TriangleCount;
                    else worn += piece.Build().TriangleCount;
                }

                if (outfit.HasCape) worn += CapeArt.Build().TriangleCount;

                int hat = own;
                if (outfit.TakesHat)
                {
                    foreach (HatStyle style in (HatStyle[])Enum.GetValues(typeof(HatStyle)))
                    {
                        int triangles = HatArt.Build(style).TriangleCount;
                        ArtModel pom = HatArt.Pom(style), ties = HatArt.Ties(style);
                        if (pom != null) triangles += pom.TriangleCount;
                        if (ties != null) triangles += ties.TriangleCount;
                        hat = Math.Max(hat, triangles);
                    }
                }
                TestContext.Out.WriteLine(look + ": " + (worn + hat));
                Assert.LessOrEqual(worn + hat, 11700, look.ToString());
            }
        }
    }
}
