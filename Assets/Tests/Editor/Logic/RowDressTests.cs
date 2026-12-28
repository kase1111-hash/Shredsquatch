using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The snow and the hair on the menus' rows: seen, off the words at every size of screen, only on what is a row
    /// or a panel of a menu, and never cut off in the middle of a repeat.
    /// </summary>
    [TestFixture]
    public class RowDressTests
    {
        // A capital's height and how far a line's letters hang, as shares of the font's size
        private const float HalfCapital = 0.37f;

        private static IEnumerable<UiScreen> Menus(UiFormat format, bool phone)
        {
            var pages = new Func<UiFormat, bool, UiScreen>[]
            {
                MenuLayout.BuildTitle, MenuLayout.BuildPause, MenuLayout.BuildGameOver, MenuLayout.BuildSettings, MenuLayout.BuildDisplay,
                MenuLayout.BuildReceipt, MenuLayout.BuildCredits, MenuLayout.BuildGear, MenuLayout.BuildHat, MenuLayout.BuildClothes,
                MenuLayout.BuildTint, MenuLayout.BuildPicture, MenuLayout.BuildCurling, MenuLayout.BuildRide, MenuLayout.BuildShop,
                MenuLayout.BuildFilm, MenuLayout.BuildHair, MenuLayout.BuildGoggle, MenuLayout.BuildGlove, MenuLayout.BuildBoots, MenuLayout.BuildMiniGame,
                MenuLayout.BuildGlossary, MenuLayout.BuildCard, MenuLayout.BuildSledCamp
            };
            foreach (Func<UiFormat, bool, UiScreen> page in pages) yield return page(format, phone);
            yield return MenuLayout.BuildTitle(format, phone, true);
        }

        private static readonly (UiFormat Format, bool Phone, float W, float H)[] Screens =
        {
            (UiFormat.Wide, false, 1920f, 1080f), (UiFormat.Wide, false, 2560f, 1080f), (UiFormat.Tall, false, 768f, 1024f),
            (UiFormat.Wide, true, 640f, 360f), (UiFormat.Wide, true, 932f, 430f), (UiFormat.Tall, true, 360f, 640f), (UiFormat.Tall, true, 430f, 932f)
        };

        [Test]
        public void SnowAndHair_KeepOffTheWords()
        {
            float drip = ToySprites.SnowEdge - LowestRow(ToySprites.Render(ToySprites.SnowStrip));
            foreach ((UiFormat format, bool phone, float w, float h) in Screens)
            {
                UiLayoutSolver.CanvasSize(w, h, out float width, out float height, out _);
                foreach (UiScreen screen in Menus(format, phone))
                {
                    Dictionary<string, UiRect> rects = UiLayoutSolver.Solve(screen, width, height);
                    foreach (UiNode node in screen.Nodes)
                    {
                        if (node.Kind != UiKind.Button) continue;
                        UiRect row = rects[node.Id];
                        float scale = RowDress.Scale(row.H, false);
                        float letters = node.FontSize * HalfCapital, middle = row.H * 0.5f;
                        string at = $"{screen.Name}/{node.Id} {w}x{h}";
                        Assert.Greater(row.H - drip * scale, middle + letters, at + ": snow on the words");

                        UiRect hair = RowDress.Hair(row.W, row.H, scale);
                        Assert.Less(hair.Top, middle - letters, at + ": hair over the words");
                        Assert.Greater(hair.Top, 0f, at + ": hair that has come off its row");
                    }
                }
            }
        }

        [Test]
        public void OnAPhone_TheSnowIsSeen()
        {
            // The smallest phone draws a unit at a third of a pixel: over three pixels of snow there
            UiLayoutSolver.CanvasSize(640f, 360f, out _, out _, out float pixels);
            SpriteImage strip = ToySprites.Render(ToySprites.SnowStrip);
            int middle = strip.Width / 2, thick = 0;
            for (int y = 0; y < strip.Height; y++) thick += strip.Alpha(middle, y) > 200 ? 1 : 0;
            Assert.Greater(thick * RowDress.Scale(110f, false) * pixels, 3f);
            Assert.AreEqual(1f, RowDress.Scale(66f, false), 1e-4f, "the desktop's row is what it is drawn for");
        }

        [Test]
        public void TheScale_IsNeverSillyOrNone()
        {
            foreach (float height in new[] { float.NaN, -5f, 0f, 10f, 56f, 124f, 5000f, float.PositiveInfinity })
            {
                Assert.That(RowDress.Scale(height, false), Is.InRange(0.5f, 2f), height.ToString());
            }
        }

        [Test]
        public void PanelsWearIt_AndDimsStripsAndPaperDoNot()
        {
            UiScreen title = MenuLayout.BuildTitle();
            Assert.IsTrue(RowDress.WearsIt(title.Find("titleRecordsPanel")));
            Assert.IsTrue(RowDress.WearsIt(title.Find(MenuLayout.TitlePlay)));
            Assert.IsFalse(RowDress.WearsIt(title.Find("titleDim")));
            Assert.IsFalse(RowDress.WearsIt(title.Find("titleLogo")));
            Assert.IsFalse(RowDress.WearsIt(MenuLayout.BuildReceipt(UiFormat.Wide).Find(MenuLayout.ReceiptPaper)));
            Assert.IsFalse(RowDress.WearsIt(MenuLayout.BuildFilm(UiFormat.Wide).Find(MenuLayout.FilmFoot)));
            Assert.IsTrue(HudLayout.Build(UiFormat.Wide).Plain, "the HUD is read at a glance");
            Assert.IsTrue(HudLayout.Build(UiFormat.Tall, true).Plain);
            Assert.IsFalse(title.Plain);
        }

        [Test]
        public void AStrip_IsWholeRepeats_AndHardlyPulledOutOfShape()
        {
            foreach (int picture in new[] { ToySprites.Render(ToySprites.SnowStrip).Width, ToySprites.Render(ToySprites.HairStrip).Width })
            {
                float turn = picture - 2f * ToySprites.StripEnd;
                foreach (float width in new[] { 273f, 340f, 440f, 560f, 640f, 760f, 1180f })
                foreach (float scale in new[] { 0.85f, 1f, 1.65f })
                {
                    float length = RowDress.StripLength(width, scale, picture);
                    float turns = (length / scale - 2f * ToySprites.StripEnd) / turn;
                    Assert.AreEqual(Math.Round(turns), turns, 1e-3, $"{width} at {scale}");
                    Assert.GreaterOrEqual(turns, 0.999f);
                    Assert.That(width / length, Is.InRange(0.6f, 1.5f), $"{width} at {scale}");
                }
            }
        }

        private static float LowestRow(SpriteImage image)
        {
            for (int y = 0; y < image.Height; y++)
            for (int x = 0; x < image.Width; x++)
            {
                if (image.Alpha(x, y) > 60) return y;
            }
            return image.Height;
        }
    }
}
