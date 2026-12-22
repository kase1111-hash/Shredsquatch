using System;
using NUnit.Framework;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Laying a picture under the board: it always covers it, goes where the finger pushes it, and is drawn as it lies.</summary>
    [TestFixture]
    public class BoardFitTests
    {
        private static readonly int[][] Sizes = { new[] { 1536, 1152 }, new[] { 1152, 1536 }, new[] { 300, 1500 }, new[] { 1536, 40 }, new[] { 7, 1200 }, new[] { 1, 1 } };

        private static void Covers(BoardFit f, int w, int h, string at)
        {
            f.Window(w, h, out float across, out float along);
            Assert.That(across, Is.InRange(0f, 1f), at);
            Assert.That(along, Is.InRange(0f, 1f), at);
            Assert.GreaterOrEqual(f.X - across * 0.5f, -1e-4f, at);
            Assert.LessOrEqual(f.X + across * 0.5f, 1.0001f, at);
            Assert.GreaterOrEqual(f.Y - along * 0.5f, -1e-4f, at);
            Assert.LessOrEqual(f.Y + along * 0.5f, 1.0001f, at);
        }

        [Test]
        public void WhateverIsDone_TheBoardStaysCovered()
        {
            var random = new Random(9);
            foreach (int[] s in Sizes)
            {
                BoardFit f = BoardFit.Default(s[0], s[1]);
                Covers(f, s[0], s[1], "at first");
                for (int i = 0; i < 400; i++)
                {
                    float a = (float)random.NextDouble(), b = (float)random.NextDouble() * 6f - 3f;
                    switch (random.Next(6))
                    {
                        case 0: f = f.Turned(s[0], s[1]); break;
                        case 1: f = f.Flipped(s[0], s[1]); break;
                        case 2: f = f.Moved(s[0], s[1], b, -b, 0.5f + a, b, a); break;
                        case 3: f = f.WithZoomShare(s[0], s[1], a); break;
                        case 4: f = f.WithAcrossShare(s[0], s[1], a); break;
                        default: f = f.WithAlongShare(s[0], s[1], a); break;
                    }
                    Covers(f, s[0], s[1], s[0] + "x" + s[1] + " after " + i);
                    Assert.That(f.Zoom, Is.InRange(1f, BoardFit.MaxZoom));
                }
            }
        }

        [Test]
        public void ItFirstLies_AlongTheBoard_AndAsWideAsItCan()
        {
            BoardFit photo = BoardFit.Default(1536, 1152);
            Assert.AreEqual(1, photo.Turn, "a wide one is laid along the board");
            Assert.AreEqual(0, BoardFit.Default(1152, 1536).Turn);
            photo.Window(1536, 1152, out float across, out float along);
            Assert.AreEqual(1f, Math.Max(across, along), 1e-5f, "nothing of the longer way is lost");
        }

        [Test]
        public void FourTurnsAndTwoFlips_AreNoneAtAll()
        {
            const int W = 800, H = 1100;
            BoardFit f = BoardFit.Default(W, H).WithZoomShare(W, H, 0.6f).WithAcrossShare(W, H, 0.3f).WithAlongShare(W, H, 0.8f);
            BoardFit t = f;
            // Zoomed in far enough that no turn has to push it back over the board
            for (int i = 0; i < 4; i++) t = t.Turned(W, H);
            Assert.AreEqual(f.Turn, t.Turn);
            BoardFit m = f.Flipped(W, H).Flipped(W, H);
            Assert.AreEqual(f.X, m.X, 1e-5f);
            Assert.AreEqual(f.Flip, m.Flip);
        }

        [Test]
        public void ADrag_MovesThePictureWithTheFinger_AndAPinchHoldsItsPoint()
        {
            const int W = 1000, H = 1000;
            BoardFit f = BoardFit.Default(W, H).WithZoomShare(W, H, 0.7f);
            f.Window(W, H, out float across, out float along);
            BoardFit moved = f.Moved(W, H, 0.5f, 0.25f);
            Assert.AreEqual(f.X - 0.5f * across, moved.X, 1e-5f, "right by half a board brings what was at the left");
            Assert.AreEqual(f.Y - 0.25f * along / BoardFit.FaceAspect, moved.Y, 1e-5f);

            const float AboutX = 0.4f, AboutY = 1.5f;
            BoardFit closer = f.Moved(W, H, 0f, 0f, 1.3f, AboutX, AboutY);
            closer.Window(W, H, out float across2, out float along2);
            Assert.AreEqual(f.X + AboutX * across, closer.X + AboutX * across2, 1e-5f, "the point under the fingers stays");
            Assert.AreEqual(f.Y + AboutY * along / BoardFit.FaceAspect, closer.Y + AboutY * along2 / BoardFit.FaceAspect, 1e-5f);
        }

        [Test]
        public void TheBars_GoWhereTheySay_AndSayTheMiddleWithNoRoom()
        {
            const int W = 1200, H = 1536;
            BoardFit f = BoardFit.Default(W, H).WithZoomShare(W, H, 0.5f);
            Assert.AreEqual(0.5f, f.ZoomShare, 1e-4f);
            for (float s = 0f; s <= 1f; s += 0.25f)
            {
                Assert.AreEqual(s, f.WithAcrossShare(W, H, s).AcrossShare(W, H), 1e-4f);
                Assert.AreEqual(s, f.WithAlongShare(W, H, s).AlongShare(W, H), 1e-4f);
            }

            BoardFit whole = BoardFit.Default(W, H);
            whole.Room(W, H, out bool across, out bool along);
            Assert.IsTrue(across);
            Assert.IsFalse(along, "a photo at the least zoom is just as long as the board");
            Assert.AreEqual(0.5f, whole.AlongShare(W, H));

            // A key gets from the one end to the other, held or not
            float share = 0f;
            for (int i = 0; i < 100; i++) share = BoardFit.StepShare(share, 1, false);
            Assert.AreEqual(1f, share, 1e-4f);
        }

        // A picture whose red says how far right and whose green says how far up each pixel is
        private static byte[] Ramp(int w, int h)
        {
            var p = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int at = (y * w + x) * 4;
                p[at] = (byte)(255 * x / (w - 1));
                p[at + 1] = (byte)(255 * y / (h - 1));
                p[at + 3] = 255;
            }
            return p;
        }

        private static byte[] Draw(BoardFit f, int w, int h)
        {
            var face = new byte[64 * 320 * 4];
            f.Render(Ramp(w, h), w, h, face, 64, 320);
            for (int i = 3; i < face.Length; i += 4) Assert.AreEqual(255, face[i]);
            return face;
        }

        private static int Red(byte[] face, int x, int y) => face[(y * 64 + x) * 4];
        private static int Green(byte[] face, int x, int y) => face[(y * 64 + x) * 4 + 1];

        [Test]
        public void TheFace_IsDrawnAsThePictureLies()
        {
            const int W = 200, H = 1000;     // the board's own shape: the whole picture is under it
            BoardFit f = BoardFit.Default(W, H);
            byte[] face = Draw(f, W, H);
            Assert.Less(Red(face, 0, 0), 6);
            Assert.Greater(Red(face, 63, 0), 249);
            Assert.Less(Green(face, 0, 0), 4);
            Assert.Greater(Green(face, 0, 319), 251);

            byte[] mirrored = Draw(f.Flipped(W, H), W, H);
            Assert.Greater(Red(mirrored, 0, 0), 249);
            Assert.Less(Green(mirrored, 0, 0), 4, "the ends stay");

            byte[] over = Draw(f.Turned(W, H).Turned(W, H), W, H);
            Assert.Greater(Red(over, 0, 0), 249);
            Assert.Greater(Green(over, 0, 0), 251, "half a turn has the top at the tail");

            // A quarter turn clockwise of a wide picture: its left side comes up to the nose
            byte[] turned = Draw(BoardFit.Default(H, W), H, W);
            Assert.Greater(Red(turned, 32, 0), 249, "its right side at the tail");
            Assert.Less(Red(turned, 32, 319), 6);
            Assert.Less(Green(turned, 0, 160), 6, "its bottom at the left");
            Assert.Greater(Green(turned, 63, 160), 249);
        }

        [Test]
        public void TheFace_ShowsWhatTheWindowSays()
        {
            const int W = 900, H = 1300;
            var random = new Random(4);
            for (int i = 0; i < 40; i++)
            {
                BoardFit f = BoardFit.Default(W, H).WithZoomShare(W, H, (float)random.NextDouble())
                    .WithAcrossShare(W, H, (float)random.NextDouble()).WithAlongShare(W, H, (float)random.NextDouble());
                byte[] face = Draw(f, W, H);
                f.Window(W, H, out float across, out float along);
                Assert.AreEqual(255f * (f.X - across * 0.5f + across * (0.5f / 64f)), Red(face, 0, 9), 2.5f);
                Assert.AreEqual(255f * (f.Y - along * 0.5f + along * (319.5f / 320f)), Green(face, 9, 319), 2.5f);
            }
        }

        [Test]
        public void TheSmallAndTheBigFace_ShowTheSame()
        {
            const int W = 640, H = 480;
            byte[] picture = Ramp(W, H);
            BoardFit f = BoardFit.Default(W, H).Flipped(W, H).WithZoomShare(W, H, 0.4f).WithAcrossShare(W, H, 0.2f);
            var small = new byte[128 * 640 * 4];
            var big = new byte[512 * 2560 * 4];
            f.Render(picture, W, H, small, 128, 640);
            f.Render(picture, W, H, big, 512, 2560);
            for (int y = 0; y < 640; y += 37)
            for (int x = 0; x < 128; x += 9)
            {
                int a = (y * 128 + x) * 4, b = ((y * 4 + 2) * 512 + x * 4 + 2) * 4;
                Assert.AreEqual(small[a], big[b], 3);
                Assert.AreEqual(small[a + 1], big[b + 1], 3);
            }
        }

        [Test]
        public void ItIsKeptInALine_AndNonsenseIsTheFirstFit()
        {
            const int W = 900, H = 1300;
            BoardFit f = BoardFit.Default(W, H).WithZoomShare(W, H, 0.6f).Turned(W, H).Flipped(W, H).WithAcrossShare(W, H, 0.1f);
            BoardFit back = BoardFit.Load(f.Save(), W, H);
            Assert.AreEqual(f.Zoom, back.Zoom, 1e-3f);
            Assert.AreEqual(f.X, back.X, 1e-4f);
            Assert.AreEqual(f.Y, back.Y, 1e-4f);
            Assert.AreEqual(f.Turn, back.Turn);
            Assert.AreEqual(f.Flip, back.Flip);

            foreach (string line in new[] { null, "", "v1", "v2;1;1;1;1;1", "v1;x;0;0;0;0", "v1;NaN;0;0;0;0", "v1;1;1e30;0;0;0", "v1;;;;;" })
            {
                BoardFit first = BoardFit.Load(line, W, H);
                Assert.AreEqual(1f, first.Zoom, line);
                Assert.AreEqual(0.5f, first.X, line);
                Covers(first, W, H, line);
            }
            Covers(BoardFit.Load("v1;99;-7;12;9;0", W, H), W, H, "far off");
        }

        [Test]
        public void TheMask_IsClearOverTheBoard_AndDarkRoundIt()
        {
            const int W = 200, H = 300;
            byte[] mask = FitFrame.Render(W, H, t => 1f);
            float half = FitFrame.BoardLength(W, H) * 0.5f, side = half / BoardFit.FaceAspect;
            Assert.LessOrEqual(half * 2f, H);
            Assert.AreEqual(0, mask[(H / 2 * W + W / 2) * 4 + 3], "clear in the middle");
            Assert.AreEqual(0, mask[(H / 2 * W + W / 2 + (int)(side * 0.8f)) * 4 + 3], "and nearly to the side");
            int outside = mask[(H / 2 * W + W / 2 + (int)side + 8) * 4 + 3];
            Assert.That(outside, Is.InRange(150, 230), "dark outside, but the picture can still be seen");
            Assert.AreEqual(outside, mask[3], "to the corner");

            // A wide box is bound by the board's length all the same
            Assert.LessOrEqual(FitFrame.BoardLength(1000f, 100f), 100f);
            Assert.LessOrEqual(FitFrame.BoardLength(20f, 1000f) / BoardFit.FaceAspect, 20f);
        }
    }
}
