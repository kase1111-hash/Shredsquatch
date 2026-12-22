using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;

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

            GearSettings.Top = BoardTop.Sunrise;
            Assert.AreNotSame(first, Shown(GearSurface.BoardTop));
            Assert.IsTrue(first == null, "the old picture is not kept");
        }

        [Test]
        public void ThePicture_ShowsWhenItIsThereAndAskedFor()
        {
            Texture alibi = Shown(GearSurface.BoardBase);
            GearSettings.Base = BoardBase.Picture;
            Assert.AreSame(alibi, Shown(GearSurface.BoardBase), "none yet: ALIBI stays");
            Assert.IsFalse(GearLook.HasPicture(false));

            GearLook.SetPicture(false, Pixels(GearLook.FaceWidth, GearLook.FaceHeight, 200));
            Assert.IsTrue(GearLook.HasPicture(false));
            Assert.IsFalse(GearLook.HasPicture(true), "the top has none");
            Texture picture = Shown(GearSurface.BoardBase);
            Assert.AreNotSame(alibi, picture);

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
            Assert.IsFalse(GearLook.TryGetSurface(HatArt.ShellPart, out _), "the helmet's shell keeps its own colour");
        }
    }
}
