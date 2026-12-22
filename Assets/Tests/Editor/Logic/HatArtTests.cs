using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Every hat can be built, its parts carry the names the materials go by, and it sits on the head.</summary>
    [TestFixture]
    public class HatArtTests
    {
        private static IEnumerable<HatStyle> Hats()
        {
            foreach (HatDefinition hat in Gear.Hats)
            {
                if (hat.Type != HatStyle.OutfitsOwn) yield return hat.Type;
            }
        }

        [Test]
        public void OutfitsOwn_IsNoHatOfItsOwn()
        {
            Assert.AreEqual(0, HatArt.Build(HatStyle.OutfitsOwn).TriangleCount);
            Assert.IsNull(HatArt.Pom(HatStyle.OutfitsOwn));
            Assert.IsNull(HatArt.Ties(HatStyle.OutfitsOwn));
        }

        [TestCaseSource(nameof(Hats))]
        public void Hat_IsMadeOfItsNamedParts(HatStyle style)
        {
            ArtModel hat = HatArt.Build(style);
            Assert.Greater(hat.TriangleCount, 0);
            bool body = false;
            foreach (ArtPart part in hat.Parts)
            {
                CollectionAssert.Contains(new[] { "Hat", "HatTrim", "Shell" }, part.Name);
                body |= part.Name == "Hat" || part.Name == "Shell";
                CheckCloth(part);
            }
            Assert.IsTrue(body, "a crown");

            foreach (ArtModel loose in new[] { HatArt.Pom(style), HatArt.Ties(style) })
            {
                if (loose == null) continue;
                Assert.Greater(loose.TriangleCount, 0);
                foreach (ArtPart part in loose.Parts)
                {
                    CollectionAssert.Contains(new[] { "Hat", "HatTrim", "HatPom" }, part.Name);
                    CheckCloth(part);
                }
            }
        }

        // GearLook's knit and rib show nothing on a mesh without UVs, and the paint's texture is what makes them
        private static void CheckCloth(ArtPart part)
        {
            if (part.Name == "Shell") return;
            Assert.IsTrue(part.Texture != ArtTexture.None || part.Uvs.Count == part.Vertices.Count, part.Name + " has UVs");
        }

        [TestCaseSource(nameof(Hats))]
        public void Hat_SitsOnTheHead(HatStyle style)
        {
            Assert.IsTrue(HatArt.Build(style).Bounds(out Vec3 min, out Vec3 max));
            Assert.Greater(max.Y, RiderProportions.HeadRadius, "over the head's top");
            Assert.Less(max.Y, 0.4f);
            Assert.Greater(min.Y, -0.2f);
            Assert.Less(MathF.Max(max.X, -min.X), 0.3f);

            if (HatArt.Pom(style) != null) Assert.Greater(HatArt.PomAnchor(style).Y, RiderProportions.HeadRadius);
            if (HatArt.Ties(style) != null) Assert.That(HatArt.TiesAnchor(style).Y, Is.InRange(-0.15f, 0.1f));
        }

        [Test]
        public void Outfits_SayWhetherTheyTakeAHat()
        {
            var shade = new ArtColor(0.2f, 0.3f, 0.1f);
            foreach (RiderLook look in Enum.GetValues(typeof(RiderLook)))
            {
                RiderOutfitArt outfit = RiderGearArt.Outfit(look, shade, shade);
                bool takes = look == RiderLook.Classic || look == RiderLook.LostHiker || look == RiderLook.NeonRad;
                Assert.AreEqual(takes, outfit.TakesHat, look.ToString());
                Assert.AreEqual(outfit.Surface(RiderSlot.Foot).Color, outfit.BootColor, look.ToString());
                foreach (RiderGear gear in outfit.Gear)
                {
                    Assert.AreEqual(gear.Socket == RiderSocket.Head, gear.Layer != RiderLayer.Body, gear.Key);
                }
            }
        }
    }
}
