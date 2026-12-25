using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Procedural;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The gear's materials: one a surface for good, changed in place, a face painted again only when
    /// its design changes, and the player's picture shown when it is there and asked for.
    /// </summary>
    [TestFixture]
    public class GearLookTests
    {
        private GearPrefsKeeper _kept;

        [SetUp]
        public void SetUp()
        {
            _kept = new GearPrefsKeeper();
        }

        [TearDown]
        public void TearDown()
        {
            GearLook.EndShowFace();
            GearLook.ClearPicture(true);
            GearLook.ClearPicture(false);
            _kept.Restore();
        }

        private static Texture Shown(GearSurface surface) => GearLook.For(surface).GetTexture("_BaseMap");

        private static byte[] Pixels(int width, int height, byte red)
        {
            var pixels = new byte[width * height * 4];
            for (int i = 0; i < pixels.Length; i += 4)
            {
                pixels[i] = red;
                pixels[i + 3] = 255;
            }
            return pixels;
        }

        [Test]
        public void EverySurface_HasAMaterialOfItsOwn()
        {
            foreach (GearSurface a in System.Enum.GetValues(typeof(GearSurface)))
            {
                Assert.IsNotNull(GearLook.For(a), a.ToString());
                Assert.AreSame(GearLook.For(a), GearLook.For(a), a.ToString());
                foreach (GearSurface b in System.Enum.GetValues(typeof(GearSurface)))
                {
                    if (a != b) Assert.AreNotSame(GearLook.For(a), GearLook.For(b), a + " and " + b);
                }
            }
        }

        [Test]
        public void AColour_ChangesTheMaterialInPlace()
        {
            Material straps = GearLook.For(GearSurface.Straps);
            GearSettings.SetColor(GearSlot.Straps, 0xFF0000);
            Assert.AreSame(straps, GearLook.For(GearSurface.Straps));
            Assert.AreEqual(1f, straps.color.r, 0.01f);
            Assert.AreEqual(0f, straps.color.g, 0.01f);
        }

        [Test]
        public void Boots_AreTheOutfitsUntilPicked()
        {
            Material boots = GearLook.For(GearSurface.Boots);
            GearLook.SetOutfitBoots(new Color(0.2f, 0.4f, 0.6f));
            Assert.AreEqual(0.4f, boots.color.g, 0.01f);
            GearSettings.SetColor(GearSlot.Boots, 0xFFFFFF);
            Assert.AreEqual(1f, boots.color.g, 0.01f);
            GearSettings.ClearColor(GearSlot.Boots);
            Assert.AreEqual(0.4f, boots.color.g, 0.01f);
        }

        [Test]
        public void TheHat_IsKnit_AndNotDarkerForIt()
        {
            GearSettings.SetColor(GearSlot.Hat, 0x804020);
            Material hat = GearLook.For(GearSurface.Hat);
            Assert.IsNotNull(hat.GetTexture("_BaseMap"));
            Assert.IsNotNull(Shown(GearSurface.HatTrim));
            ArtColor lifted = ArtTextureArt.Lift(new ArtColor(0x80 / 255f, 0x40 / 255f, 0x20 / 255f), ArtTexture.Knit);
            Assert.AreEqual(lifted.R, hat.color.r, 0.01f);
        }

        // One style of gloves is knit and another is not: their material follows, and the hat's never does
        [Test]
        public void TheClothOfWhatIsWorn_IsItsModels()
        {
            GearLook.SetCloth(GearSurface.Glove, ArtTexture.None);
            GearSettings.SetColor(GearSlot.Glove, 0x804020);
            Material glove = GearLook.For(GearSurface.Glove);
            Assert.IsNull(glove.GetTexture("_BaseMap"));
            Assert.AreEqual(0x80 / 255f, glove.color.r, 0.01f);

            GearLook.SetCloth(GearSurface.Glove, ArtTexture.Knit);
            Assert.AreSame(glove, GearLook.For(GearSurface.Glove));
            Assert.IsNotNull(glove.GetTexture("_BaseMap"));
            ArtColor lifted = ArtTextureArt.Lift(new ArtColor(0x80 / 255f, 0x40 / 255f, 0x20 / 255f), ArtTexture.Knit);
            Assert.AreEqual(lifted.R, glove.color.r, 0.01f, "no darker for it");

            Texture hat = Shown(GearSurface.HatTrim);
            GearLook.SetCloth(GearSurface.HatTrim, ArtTexture.None);
            Assert.AreSame(hat, Shown(GearSurface.HatTrim));

            GearLook.SetCloth(GearSurface.Glove, ArtTexture.None);
            Assert.IsNull(glove.GetTexture("_BaseMap"));
            Assert.AreEqual(0x80 / 255f, glove.color.r, 0.01f);
        }

        [Test]
        public void ThePartsOfHisHeadAndHands_AreSurfaces()
        {
            AssertSurface(GoggleArt.FramePart, GearSurface.GoggleFrame);
            AssertSurface(GoggleArt.LensPart, GearSurface.GoggleLens);
            AssertSurface(GloveArt.GlovePart, GearSurface.Glove);
            AssertSurface(GloveArt.CuffPart, GearSurface.GloveTrim);
            AssertSurface(HairArt.HairPart, GearSurface.Hair);
            AssertSurface(HairArt.TiePart, GearSurface.HatTrim);
            AssertSurface(GloveArt.SkinPart, GearSurface.Skin);

            // The names of a face's parts are a costume's too: they are only asked for of a face that takes a tone
            Assert.IsFalse(GearLook.TryGetSurface(RiderGearArt.SkinPart, out _));
            Assert.IsFalse(GearLook.TryGetSurface(RiderGearArt.LipsPart, out _));
            Assert.IsTrue(GearLook.TryGetFaceSurface(RiderGearArt.SkinPart, out GearSurface surface));
            Assert.AreEqual(GearSurface.Skin, surface);
            Assert.IsTrue(GearLook.TryGetFaceSurface(RiderGearArt.LipsPart, out surface));
            Assert.AreEqual(GearSurface.Lips, surface);
            Assert.IsFalse(GearLook.TryGetFaceSurface("Eyes", out _));
        }

        [Test]
        public void ASkinTone_ChangesTheFaceAndTheLipsInPlace()
        {
            Material skin = GearLook.For(GearSurface.Skin), lips = GearLook.For(GearSurface.Lips);
            Assert.AreEqual(0xF0 / 255f, skin.color.r, 0.01f);
            float red = lips.color.r;
            GearSettings.SetColor(GearSlot.Skin, Gear.SkinTones[7]);
            Assert.AreSame(skin, GearLook.For(GearSurface.Skin));
            Assert.AreEqual(CosmeticColor.FromHex(Gear.SkinTones[7]).R, skin.color.r, 0.01f);
            Assert.Less(lips.color.r, red, "the lips go with it");
        }

        private static void AssertSurface(string part, GearSurface expected)
        {
            Assert.IsTrue(GearLook.TryGetSurface(part, out GearSurface surface), part);
            Assert.AreEqual(expected, surface, part);
        }

        [Test]
        public void AFace_IsPaintedAgainOnlyForAnotherDesign()
        {
            Texture first = Shown(GearSurface.BoardTop);
            Assert.AreEqual(GearLook.FaceWidth, first.width);
            Assert.AreEqual(GearLook.FaceHeight, first.height);
            Assert.Greater(first.mipmapCount, 1);

            GearSettings.SetColor(GearSlot.Bindings, 0x00FF00);
            GearSettings.Base = BoardBase.Waves;
            Assert.AreSame(first, Shown(GearSurface.BoardTop), "nothing of the top changed");

            GearSettings.Top = BoardTop.Pines;
            Assert.AreNotSame(first, Shown(GearSurface.BoardTop));
            Assert.IsTrue(first == null, "the old picture is not kept");
        }

        [Test]
        public void ThePicture_ShowsWhenItIsThereAndAskedFor()
        {
            Texture plain = Shown(GearSurface.BoardBase);
            GearSettings.Base = BoardBase.Picture;
            Assert.AreSame(plain, Shown(GearSurface.BoardBase), "none yet: the default stays");
            Assert.IsFalse(GearLook.HasPicture(false));

            GearLook.SetPicture(false, Pixels(GearLook.FaceWidth, GearLook.FaceHeight, 200));
            Assert.IsTrue(GearLook.HasPicture(false));
            Assert.IsFalse(GearLook.HasPicture(true), "the top has none");
            Texture picture = Shown(GearSurface.BoardBase);
            Assert.AreNotSame(plain, picture);

            GearSettings.SetColor(GearSlot.Straps, 0x445566);
            Assert.AreSame(picture, Shown(GearSurface.BoardBase));
            GearSettings.Base = BoardBase.Dots;
            Assert.IsTrue(GearLook.HasPicture(false), "it is kept for later");
        }

        [Test]
        public void Fitting_ShowsTheAttemptAndPutsTheFaceBack()
        {
            Texture before = Shown(GearSurface.BoardTop);
            GearLook.ShowFace(true, Pixels(128, 640, 100));
            var attempt = Shown(GearSurface.BoardTop) as Texture2D;
            Assert.IsNotNull(attempt);
            Assert.AreEqual(128, attempt.width);
            Assert.AreEqual(100, attempt.GetPixels32()[0].r);

            GearLook.ShowFace(true, Pixels(128, 640, 150));
            Assert.AreSame(attempt, Shown(GearSurface.BoardTop), "the same texture, over and over");
            Assert.AreEqual(150, attempt.GetPixels32()[0].r);

            GearSettings.SetColor(GearSlot.Straps, 0x0000FF);
            Assert.AreSame(attempt, Shown(GearSurface.BoardTop), "a colour does not end it");
            GearLook.EndShowFace();
            Assert.AreSame(before, Shown(GearSurface.BoardTop));
            Assert.IsTrue(attempt == null);
        }

        [Test]
        public void PixelsOfTheWrongSize_AreNotTaken()
        {
            Texture before = Shown(GearSurface.BoardTop);
            GearLook.SetPicture(true, new byte[100]);
            GearLook.SetPicture(true, null);
            GearLook.ShowFace(true, new byte[100]);
            GearLook.ShowFace(true, null);
            Assert.IsFalse(GearLook.HasPicture(true));
            Assert.AreSame(before, Shown(GearSurface.BoardTop));
        }

        [Test]
        public void PartNames_LeadToTheirSurfaces()
        {
            foreach (ArtModel model in new[] { BoardArt.Build(), BindingArt.Build(), BootArt.Build(true), HatArt.Build(HatStyle.Bobble) })
            {
                foreach (ArtPart part in model.Parts) Assert.IsTrue(GearLook.TryGetSurface(part.Name, out _), part.Name);
            }
            Assert.IsTrue(GearLook.TryGetSurface(HatArt.ShellPart, out _), "the helmet takes the hat's colour");

            foreach (PantsDefinition pants in Gear.Pants)
            {
                RiderOutfitArt outfit = RiderGearArt.Outfit(RiderLook.Classic, ArtColor.Black, ArtColor.Black, new RiderClothes(JacketStyle.Classic, pants.Type));
                foreach (RiderGear gear in outfit.Gear)
                {
                    if (gear.Layer != RiderLayer.Clothes) continue;
                    foreach (ArtPart part in gear.Build().Parts) Assert.IsTrue(GearLook.TryGetSurface(part.Name, out _), gear.Key + "/" + part.Name);
                }
            }
        }

        [Test]
        public void TheClassicClothes_AreTheirClothInTheirOwnColours()
        {
            Texture knit = ArtTextureCache.Get(ArtTexture.Knit), weave = ArtTextureCache.Get(ArtTexture.Weave);
            Assert.AreSame(knit, Shown(GearSurface.Jacket));
            Assert.AreSame(weave, Shown(GearSurface.Pants));
            ArtColor lifted = ArtTextureArt.Lift(new ArtColor(0.95f, 0.4f, 0.1f), ArtTexture.Knit);
            Color jacket = GearLook.For(GearSurface.Jacket).color;
            Assert.AreEqual(lifted.R, jacket.r, 0.01f);
            Assert.AreEqual(lifted.G, jacket.g, 0.01f);
            Assert.AreEqual(lifted.B, jacket.b, 0.01f);
        }

        [Test]
        public void ClothesWithAPattern_AreDyedInPlace_AndUndressedAgain()
        {
            Material jacket = GearLook.For(GearSurface.Jacket);
            Texture knit = Shown(GearSurface.Jacket);
            GearSettings.SetColor(GearSlot.Jacket, 0xFFFFFF);
            GearSettings.SetColor(GearSlot.JacketTrim, 0xFF0000);
            GearSettings.Jacket = JacketStyle.ColorBlock;
            Assert.AreSame(jacket, GearLook.For(GearSurface.Jacket));
            Assert.AreEqual(Color.white, jacket.color, "the colours are in the picture");
            var cloth = Shown(GearSurface.Jacket) as Texture2D;
            Assert.IsNotNull(cloth);
            Assert.AreNotSame(knit, cloth);
            Assert.Greater(cloth.mipmapCount, 1);
            Assert.IsTrue(Has(cloth, 255, 0), "the trim's red");
            Assert.IsTrue(Has(cloth, 255, 255), "the jacket's white");

            GearSettings.SetColor(GearSlot.JacketTrim, 0x00FF00);
            Assert.AreSame(cloth, Shown(GearSurface.Jacket), "the same texture, over and over");
            Assert.IsFalse(Has(cloth, 255, 0), "no red left");
            GearSettings.Jacket = JacketStyle.Flannel;
            Assert.AreSame(cloth, Shown(GearSurface.Jacket), "for another style too");
            GearSettings.Jacket = JacketStyle.Classic;
            Assert.AreSame(knit, Shown(GearSurface.Jacket));
        }

        // A pixel with this much red and green, and as much blue as green
        private static bool Has(Texture2D cloth, int red, int green)
        {
            foreach (Color32 c in cloth.GetPixels32())
            {
                if (Mathf.Abs(c.r - red) < 4 && Mathf.Abs(c.g - green) < 4 && Mathf.Abs(c.b - green) < 4) return true;
            }
            return false;
        }
    }
}
