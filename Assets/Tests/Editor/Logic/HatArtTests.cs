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
            // The fur of the ear flaps is the pom-pom's cloth and colour
            ArtModel hat = HatArt.Build(style);
            Assert.Greater(hat.TriangleCount, 0);
            bool body = false;
            foreach (ArtPart part in hat.Parts)
            {
                CollectionAssert.Contains(new[] { "Hat", "HatTrim", "HatPom", "Shell" }, part.Name);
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
            Assert.AreNotEqual(ArtTexture.None, part.Texture, part.Name + " is cloth");
            if (part.Name != "HatPom") Assert.AreEqual(part.Vertices.Count, part.Uvs.Count, part.Name + " has its stitches laid");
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

        private static IEnumerable<ArtModel> Pieces(HatStyle style)
        {
            yield return HatArt.Build(style);
            if (HatArt.HasPom(style)) yield return HatArt.Pom(style);
            if (HatArt.HasTies(style)) yield return HatArt.Ties(style);
        }

        [TestCaseSource(nameof(Hats))]
        public void Hat_StaysInItsBudget_AndItsLooseEndsAreOnesOwn(HatStyle style)
        {
            int triangles = 0, draws = 0;
            foreach (ArtModel piece in Pieces(style))
            {
                triangles += piece.TriangleCount;
                draws += piece.Parts.Count;
            }
            Assert.LessOrEqual(triangles, HatArt.TriangleBudget);
            Assert.LessOrEqual(draws, 6);
            Assert.AreEqual(HatArt.HasPom(style), HatArt.Pom(style) != null);
            Assert.AreEqual(HatArt.HasTies(style), HatArt.Ties(style) != null);
        }

        [Test]
        public void TheAskedForHats_AreThere()
        {
            Assert.IsTrue(HatArt.HasPom(HatStyle.Bobble), "a ball on top");
            Assert.IsTrue(HatArt.HasTies(HatStyle.EarFlap), "braids on the ear flaps");
            HatArt.Build(HatStyle.EarFlap).Bounds(out Vec3 min, out _);
            Assert.Less(min.Y, -0.07f, "flaps over the ears");
        }

        [TestCaseSource(nameof(Hats))]
        public void Hat_IsSoftAndSound(HatStyle style)
        {
            foreach (ArtModel piece in Pieces(style))
            {
                foreach (ArtPart part in piece.Parts)
                {
                    Assert.AreEqual(part.Vertices.Count, part.Normals.Count);
                    for (int i = 0; i < part.Vertices.Count; i += 3)
                    {
                        Vec3 a = part.Vertices[i];
                        Vec3 face = Vec3.Cross(part.Vertices[i + 1] - a, part.Vertices[i + 2] - a);
                        Assert.Greater(face.Length, 0f, part.Name + " has a degenerate triangle");
                        for (int k = 0; k < 3; k++)
                        {
                            Vec3 n = part.Normals[i + k];
                            Assert.AreEqual(1f, n.Length, 1e-3f);
                            Assert.Greater(Vec3.Dot(face.Normalized(), n), 0.5f, piece.Name + "/" + part.Name + " is lit from its own side");
                        }
                    }
                }
            }
        }

        [TestCaseSource(nameof(Hats))]
        public void Hat_IsTheSameOnBothSides(HatStyle style)
        {
            foreach (ArtModel piece in Pieces(style))
            {
                piece.Bounds(out Vec3 min, out Vec3 max);
                Assert.AreEqual(0f, min.X + max.X, 0.006f, piece.Name);
            }
        }

        // How far out a ray from the middle of the head leaves the hat: the furthest side it crosses, or 0
        private static float Reach(ArtModel hat, Vec3 direction)
        {
            float reach = 0f;
            foreach (ArtPart part in hat.Parts)
            {
                for (int i = 0; i < part.Vertices.Count; i += 3)
                {
                    Vec3 a = part.Vertices[i], e1 = part.Vertices[i + 1] - a, e2 = part.Vertices[i + 2] - a;
                    Vec3 p = Vec3.Cross(direction, e2);
                    float det = Vec3.Dot(e1, p);
                    if (MathF.Abs(det) < 1e-10f) continue;

                    Vec3 s = a * -1f, q = Vec3.Cross(s, e1);
                    float u = Vec3.Dot(s, p) / det, v = Vec3.Dot(direction, q) / det;
                    if (u < -1e-4f || v < -1e-4f || u + v > 1.0001f) continue;
                    reach = MathF.Max(reach, Vec3.Dot(e2, q) / det);
                }
            }
            return reach;
        }

        // Above the ears a hat is all round: whatever it crosses there has to be outside
        private static void AssertUnder(ArtModel hat, ArtModel worn, string what)
        {
            foreach (ArtPart part in worn.Parts)
            {
                foreach (Vec3 v in part.Vertices)
                {
                    if (v.Y < 0.045f) continue;
                    float reach = Reach(hat, v.Normalized());
                    if (reach > 0f) Assert.Less(v.Length, reach + 0.001f, what + " " + part.Name + " shows through at " + v.X + ", " + v.Y + ", " + v.Z);
                }
            }
        }

        // Every outfit that takes a hat keeps its face, its hair and its goggles under every one of them, and
        // so do the goggles and the hair the player picks
        [TestCaseSource(nameof(Hats))]
        public void Hat_CoversWhatIsUnderIt(HatStyle style)
        {
            ArtModel hat = HatArt.Build(style);
            for (int azimuth = 0; azimuth < 360; azimuth += 15)
            {
                for (int elevation = 35; elevation <= 90; elevation += 11)
                {
                    float a = azimuth * MathF.PI / 180f, e = elevation * MathF.PI / 180f;
                    float reach = Reach(hat, new Vec3(MathF.Sin(a) * MathF.Cos(e), MathF.Sin(e), MathF.Cos(a) * MathF.Cos(e)));
                    Assert.Greater(reach, RiderProportions.HeadRadius + 0.002f, "the head at " + azimuth + ", " + elevation);
                }
            }

            var shade = new ArtColor(0.2f, 0.3f, 0.1f);
            foreach (RiderLook look in new[] { RiderLook.Classic, RiderLook.LostHiker, RiderLook.NeonRad })
            {
                foreach (RiderGear gear in RiderGearArt.Outfit(look, shade, shade).Gear)
                {
                    if (gear.Socket == RiderSocket.Head && gear.Layer != RiderLayer.Hat) AssertUnder(hat, gear.Build(), gear.Key);
                }
            }
            foreach (GoggleStyle goggles in Enum.GetValues(typeof(GoggleStyle))) AssertUnder(hat, GoggleArt.Build(goggles), goggles.ToString());
            foreach (HairStyle hair in Enum.GetValues(typeof(HairStyle))) AssertUnder(hat, HairArt.Build(hair), hair.ToString());
        }

        [Test]
        public void Whole_IsAllOfTheHatInItsOwnColoursAndNames()
        {
            var main = new ArtColor(0.8f, 0.1f, 0.1f);
            var trim = new ArtColor(0.9f, 0.9f, 0.8f);
            foreach (HatStyle style in Hats())
            {
                ArtModel whole = HatArt.Whole("Own", style, main, trim);
                int triangles = 0;
                foreach (ArtModel piece in Pieces(style)) triangles += piece.TriangleCount;
                Assert.AreEqual(triangles, whole.TriangleCount, style.ToString());

                var names = new HashSet<string>();
                foreach (ArtPart part in whole.Parts)
                {
                    StringAssert.StartsWith("Own", part.Name);
                    Assert.IsTrue(names.Add(part.Name), part.Name);
                    Assert.IsTrue(part.Color.Equals(main) || part.Color.Equals(trim), part.Name + " is in the colours it was given");
                    Assert.AreEqual(part.Vertices.Count, part.Normals.Count, part.Name);
                    if (part.Uvs.Count > 0) Assert.AreEqual(part.Vertices.Count, part.Uvs.Count, part.Name);
                }
            }
        }

        [Test]
        public void TheClassicRider_OwnsTheBobbleHat()
        {
            var shade = new ArtColor(0.2f, 0.3f, 0.1f);
            foreach (RiderLook look in Enum.GetValues(typeof(RiderLook)))
            {
                RiderOutfitArt outfit = RiderGearArt.Outfit(look, shade, shade);
                Assert.AreEqual(look == RiderLook.Classic ? HatStyle.Bobble : HatStyle.OutfitsOwn, outfit.OwnHat, look.ToString());
                if (outfit.OwnHat != HatStyle.OutfitsOwn) Assert.IsTrue(outfit.TakesHat, look.ToString());
            }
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
                    Assert.AreEqual(gear.Socket == RiderSocket.Head, gear.Layer != RiderLayer.Clothes && gear.Layer != RiderLayer.Body, gear.Key);
                    if (gear.Layer == RiderLayer.Clothes) Assert.IsTrue(outfit.TakesClothes, gear.Key);
                }
            }
        }
    }
}
