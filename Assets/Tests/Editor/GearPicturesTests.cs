using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.UI;
using Object = UnityEngine.Object;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A player's picture from a file to the board: decoded the right way up and solid, kept in the
    /// game's folder, and there again the next time. In a folder of its own, never the player's.
    /// </summary>
    [TestFixture]
    public class GearPicturesTests
    {
        private GearPrefsKeeper _kept;
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _kept = new GearPrefsKeeper();
            _folder = Path.Combine(Application.temporaryCachePath, "GearPicturesTests");
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
            GearFiles.Root = _folder;
        }

        [TearDown]
        public void TearDown()
        {
            GearLook.EndShowFace();
            GearLook.ClearPicture(true);
            GearLook.ClearPicture(false);
            GearFiles.Root = null;
            _kept.Restore();
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        // The left half red and the right half blue, the top quarter white
        private static byte[] File(int width, int height, bool png, float alpha = 1f)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                Color c = y >= height * 3 / 4 ? Color.white : x < width / 2 ? Color.red : Color.blue;
                c.a = alpha;
                texture.SetPixel(x, y, c);
            }
            byte[] file = png ? texture.EncodeToPNG() : texture.EncodeToJPG(95);
            Object.DestroyImmediate(texture);
            return file;
        }

        private static Color32 At(BoardPicture p, float x, float y)
        {
            int at = ((int)(y * p.Height) * p.Width + (int)(x * p.Width)) * 4;
            return new Color32(p.Pixels[at], p.Pixels[at + 1], p.Pixels[at + 2], p.Pixels[at + 3]);
        }

        // A camera's note of which way up it was held, put in after the start of a JPG
        private static byte[] Held(byte[] jpg, byte orientation)
        {
            byte[] note =
            {
                0xFF, 0xE1, 0, 34, (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0, 0, (byte)'M', (byte)'M', 0, 42, 0, 0, 0, 8,
                0, 1, 0x01, 0x12, 0, 3, 0, 0, 0, 1, 0, orientation, 0, 0, 0, 0, 0, 0
            };
            var held = new byte[jpg.Length + note.Length];
            Array.Copy(jpg, 0, held, 0, 2);
            Array.Copy(note, 0, held, 2, note.Length);
            Array.Copy(jpg, 2, held, 2 + note.Length, jpg.Length - 2);
            return held;
        }

        [Test]
        public void APicture_IsReadSolidAndSmall()
        {
            BoardPicture big = BoardPicture.Read(File(2000, 1000, false), false, out PictureState state);
            Assert.AreEqual(PictureState.Ready, state);
            Assert.AreEqual(BoardPicture.Longest, big.Width);
            Assert.AreEqual(BoardPicture.Longest / 2, big.Height);
            Assert.Greater(At(big, 0.2f, 0.3f).r, 200);
            Assert.Greater(At(big, 0.8f, 0.3f).b, 200);
            Assert.Greater(At(big, 0.8f, 0.9f).g, 200, "the top is up");

            BoardPicture clear = BoardPicture.Read(File(64, 64, true, 0f), false, out state);
            Assert.AreEqual(255, At(clear, 0.2f, 0.3f).a);
            Assert.Greater(At(clear, 0.2f, 0.3f).g, 250, "white where there is nothing");

            BoardPicture again = BoardPicture.Read(big.File, true, out state);
            Assert.AreEqual(PictureState.Ready, state);
            Assert.AreSame(big.File, again.File, "the game's own is not pressed once more");
        }

        [Test]
        public void APhoneHeldOnItsSide_ComesOutUpright()
        {
            // Stored lying; 6 says its left side is the top
            BoardPicture p = BoardPicture.Read(Held(File(400, 200, false), 6), false, out PictureState state);
            Assert.AreEqual(PictureState.Ready, state);
            Assert.AreEqual(200, p.Width);
            Assert.AreEqual(400, p.Height);
            Assert.Greater(At(p, 0.3f, 0.8f).r, 200, "red, the left, is up");
            Assert.Greater(At(p, 0.3f, 0.2f).b, 200);
            Assert.Greater(At(p, 0.95f, 0.2f).g, 200, "white, the top, is at the right");
            Assert.AreEqual(1, PictureFile.Inspect(p.File).Orientation, "and the kept file needs no note");
        }

        [Test]
        public void WhatIsNoPicture_IsSaidToBeNone()
        {
            Assert.IsNull(BoardPicture.Read(new byte[] { 1, 2, 3, 4 }, false, out PictureState state));
            Assert.AreEqual(PictureState.NotAPicture, state);
            Assert.IsNull(BoardPicture.Read(null, false, out state));
            Assert.AreEqual(PictureState.NotAPicture, state);
            byte[] png = File(64, 64, true);
            var cut = new byte[40];
            Array.Copy(png, cut, cut.Length);
            Assert.IsNull(BoardPicture.Read(cut, false, out state), "cut short");
        }

        [Test]
        public void AUsedPicture_IsKept_AndLaidAgainAsItWas()
        {
            Assert.IsFalse(GearPictures.Has(true));
            Assert.IsFalse(GearPictures.Load(true));

            BoardPicture p = BoardPicture.Read(File(300, 600, false), false, out _);
            BoardFit fit = BoardFit.Default(p.Width, p.Height).WithZoomShare(p.Width, p.Height, 0.5f).WithAcrossShare(p.Width, p.Height, 1f);
            Assert.IsTrue(GearPictures.Use(true, p, fit));
            Assert.AreEqual(BoardTop.Picture, GearSettings.Top);
            Assert.AreEqual(Gear.DefaultBase, GearSettings.Base);
            Assert.IsTrue(GearLook.HasPicture(true));
            Assert.IsFalse(GearPictures.Has(false));

            // The next time the game starts
            GearLook.ClearPicture(true);
            Assert.IsTrue(GearPictures.Has(true), "the file says so");
            Assert.IsTrue(GearPictures.Load(true));
            Assert.IsTrue(GearLook.HasPicture(true));
            BoardPicture kept = GearPictures.Open(true);
            BoardFit again = GearPictures.Fit(true, kept);
            Assert.AreEqual(fit.Zoom, again.Zoom, 1e-3f);
            Assert.AreEqual(fit.X, again.X, 1e-3f);
        }

        [Test]
        public void APictureThatCannotBeKept_IsRiddenAsItWasFitted_AndTheKeptOneStaysAsItWas()
        {
            BoardPicture old = BoardPicture.Read(File(300, 600, false), false, out _);
            Assert.IsTrue(GearPictures.Use(true, old, BoardFit.Default(old.Width, old.Height)));
            string oldFit = GearSettings.TopFit;

            // No folder can be made below a file
            string blocked = Path.Combine(_folder, "blocked");
            System.IO.File.WriteAllText(blocked, "no");
            GearFiles.Root = Path.Combine(blocked, "below");
            BoardPicture fresh = BoardPicture.Read(File(500, 400, false), false, out _);
            BoardFit fit = BoardFit.Default(fresh.Width, fresh.Height).WithZoomShare(fresh.Width, fresh.Height, 0.5f).WithAcrossShare(fresh.Width, fresh.Height, 1f);
            Assert.IsFalse(GearPictures.Use(true, fresh, fit));
            Assert.AreEqual(BoardTop.Picture, GearSettings.Top);
            Assert.AreEqual(oldFit, GearSettings.TopFit, "the fit on record is the kept picture's");

            // Opened again, with the old file in sight, it is the one on the board
            GearFiles.Root = _folder;
            Assert.AreSame(fresh, GearPictures.Open(true));
            Assert.AreEqual(fit.Save(), GearPictures.Fit(true, fresh).Save());

            // Kept after all, it is the file's from then on
            Assert.IsTrue(GearPictures.Use(true, fresh, fit));
            Assert.AreEqual(fit.Save(), GearSettings.TopFit);
            BoardPicture kept = GearPictures.Open(true);
            Assert.AreNotSame(fresh, kept);
            Assert.AreEqual(fresh.Width, kept.Width);
        }

        [Test]
        public void ASpoiledFile_IsNoPictureToChoose()
        {
            GearFiles.Write(false, new byte[] { 9, 9, 9 });
            Assert.IsTrue(GearPictures.Has(false));
            Assert.IsFalse(GearPictures.Load(false));
            Assert.IsFalse(GearPictures.Has(false), "looked at once, and not offered again");
            GearPictures.Use(false, BoardPicture.Read(File(50, 50, false), false, out _), BoardFit.Default(50, 50));
            Assert.IsTrue(GearPictures.Has(false), "until there is a good one");
        }

        [Test]
        public void TheFolder_IsSteppedThroughByName_AndLeavesTheGamesOwnOut()
        {
            GearFiles.Write(true, File(10, 10, false));
            System.IO.File.WriteAllBytes(Path.Combine(_folder, "b.png"), File(20, 10, true));
            System.IO.File.WriteAllBytes(Path.Combine(_folder, "A.JPG"), File(10, 20, false));
            System.IO.File.WriteAllText(Path.Combine(_folder, "notes.txt"), "no");

            var source = new PicturePicker.FolderPictures();
            source.Refresh();
            Assert.IsTrue(source.HasMore);
            Assert.IsNull(source.Name);
            source.Step(1);
            Assert.AreEqual("A", source.Name);
            Assert.AreEqual(PictureState.Ready, source.State);
            Assert.IsTrue(source.TryTake(out byte[] file));
            Assert.AreEqual(20, BoardPicture.Read(file, false, out _).Height);
            Assert.AreEqual(PictureState.Idle, source.State);
            source.Step(1);
            Assert.AreEqual("b", source.Name);
            source.Step(1);
            Assert.AreEqual("A", source.Name, "round and round, the game's own never among them");
            source.Disarm();
            Assert.IsNull(source.Name);
            source.Step(-1);
            Assert.AreEqual("b", source.Name, "back from none is the last");
        }

        [Test]
        public void AnEmptyFolder_IsMade_AndSaysNothingWrong()
        {
            var source = new PicturePicker.FolderPictures();
            source.Step(1);
            Assert.IsNull(source.Name);
            Assert.AreEqual(PictureState.Idle, source.State);
            Assert.IsTrue(Directory.Exists(_folder), "for the player to put pictures in");
        }
    }
}
