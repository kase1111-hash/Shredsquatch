using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>What a picture file says of itself is read without trust: size, kind and way up, or nothing at all.</summary>
    [TestFixture]
    public class PictureFileTests
    {
        private static byte[] Png(uint width, uint height)
        {
            var f = new List<byte> { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, (byte)'I', (byte)'H', (byte)'D', (byte)'R' };
            foreach (uint v in new[] { width, height })
            {
                for (int s = 24; s >= 0; s -= 8) f.Add((byte)(v >> s));
            }
            f.AddRange(new byte[] { 8, 2, 0, 0, 0, 0, 0, 0, 0 });
            return f.ToArray();
        }

        private static byte[] Jpeg(int width, int height, int orientation, bool little)
        {
            var f = new List<byte> { 0xFF, 0xD8, 0xFF, 0xE0, 0, 4, 1, 2 };
            if (orientation > 0)
            {
                byte[] tiff = little
                    ? new byte[] { (byte)'I', (byte)'I', 42, 0, 8, 0, 0, 0, 1, 0, 0x12, 0x01, 3, 0, 1, 0, 0, 0, (byte)orientation, 0, 0, 0 }
                    : new byte[] { (byte)'M', (byte)'M', 0, 42, 0, 0, 0, 8, 0, 1, 0x01, 0x12, 0, 3, 0, 0, 0, 1, 0, (byte)orientation, 0, 0 };
                int length = 2 + 6 + tiff.Length;
                f.AddRange(new byte[] { 0xFF, 0xE1, (byte)(length >> 8), (byte)length, (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0, 0 });
                f.AddRange(tiff);
            }
            f.AddRange(new byte[] { 0xFF, 0xC4, 0, 3, 0, 0xFF, 0xFF, 0xC2, 0, 11, 8, (byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width, 1, 1, 0x11, 0 });
            return f.ToArray();
        }

        [Test]
        public void ItReadsTheSize_AndTheWayUp()
        {
            PictureInfo png = PictureFile.Inspect(Png(640, 480));
            Assert.AreEqual(PictureKind.Png, png.Kind);
            Assert.AreEqual(640, png.Width);
            Assert.AreEqual(480, png.Height);
            Assert.AreEqual(1, png.Orientation);

            for (int o = 0; o <= 8; o++)
            foreach (bool little in new[] { true, false })
            {
                PictureInfo jpg = PictureFile.Inspect(Jpeg(4000, 3000, o, little));
                Assert.AreEqual(PictureKind.Jpeg, jpg.Kind);
                Assert.AreEqual(4000, jpg.Width);
                Assert.AreEqual(3000, jpg.Height);
                Assert.AreEqual(Math.Max(1, o), jpg.Orientation);
            }
        }

        [Test]
        public void AFileThatIsNone_OrCutShort_IsNone_AndNeverThrows()
        {
            Assert.AreEqual(PictureKind.None, PictureFile.Inspect(null).Kind);
            Assert.AreEqual(PictureKind.None, PictureFile.Inspect(new byte[0]).Kind);
            Assert.AreEqual(PictureKind.None, PictureFile.Inspect(new byte[] { 1, 2, 3 }).Kind);
            Assert.AreEqual(PictureKind.None, PictureFile.Inspect(Png(0, 10)).Kind);

            byte[] whole = Jpeg(100, 200, 6, true);
            for (int n = 0; n < whole.Length; n++)
            {
                var cut = new byte[n];
                Array.Copy(whole, cut, n);
                Assert.DoesNotThrow(() => PictureFile.Inspect(cut), n.ToString());
            }

            var random = new Random(11);
            for (int i = 0; i < 20000; i++)
            {
                byte[] f = i % 2 == 0 ? Jpeg(100, 200, 6, i % 4 == 0) : Png(30, 40);
                for (int k = 0; k < 3; k++) f[random.Next(2, f.Length)] = (byte)random.Next(256);
                Assert.DoesNotThrow(() => PictureFile.Inspect(f));
            }
        }

        [Test]
        public void APictureTooBigForTheMemory_IsTurnedAway()
        {
            Assert.IsTrue(PictureFile.Fits(PictureFile.Inspect(Png(6000, 4000))), "a good camera's");
            Assert.IsFalse(PictureFile.Fits(PictureFile.Inspect(Png(30000, 30000))));
            Assert.IsFalse(PictureFile.Fits(PictureFile.Inspect(Png(100000, 1))));
            Assert.AreEqual(PictureKind.None, PictureFile.Inspect(Png(0xFFFFFFFF, 0xFFFFFFFF)).Kind);
        }

        [Test]
        public void EachWayUp_PutsTheCornersRight()
        {
            // Three wide, two high, numbered along the rows from the top left
            const int W = 3, H = 2;
            var p = new byte[W * H * 4];
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++) p[((H - 1 - y) * W + x) * 4] = (byte)(y * W + x);

            // What is at the top left, and right of it, for each of a camera's eight
            int[][] expected = { new[] { 0, 1 }, new[] { 2, 1 }, new[] { 5, 4 }, new[] { 3, 4 }, new[] { 0, 3 }, new[] { 3, 0 }, new[] { 5, 2 }, new[] { 2, 5 } };
            for (int o = 1; o <= 8; o++)
            {
                int w = W, h = H;
                byte[] up = PictureFile.Upright(p, ref w, ref h, o);
                Assert.AreEqual(o >= 5 ? H : W, w, o.ToString());
                Assert.AreEqual(o >= 5 ? W : H, h, o.ToString());
                Assert.AreEqual(expected[o - 1][0], up[(h - 1) * w * 4], o + " at the top left");
                Assert.AreEqual(expected[o - 1][1], up[((h - 1) * w + 1) * 4], o + " beside it");
            }
        }

        [Test]
        public void Shrinking_KeepsTheShapeAndTheMean()
        {
            const int W = 301, H = 100;
            var p = new byte[W * H * 4];
            for (int i = 0; i < p.Length; i += 4)
            {
                p[i] = (byte)(i / 4 % 2 == 0 ? 0 : 200);
                p[i + 3] = 255;
            }
            int w = W, h = H;
            byte[] small = PictureFile.Shrink(p, ref w, ref h, 75);
            Assert.AreEqual(75, w);
            Assert.AreEqual(24, h);
            for (int i = 0; i < small.Length; i += 4)
            {
                Assert.AreEqual(100, small[i], 24);
                Assert.AreEqual(255, small[i + 3]);
            }

            w = W;
            h = H;
            Assert.AreSame(p, PictureFile.Shrink(p, ref w, ref h, 400), "small enough is left alone");
            w = 5000;
            h = 1;
            PictureFile.Shrink(new byte[5000 * 4], ref w, ref h, 100);
            Assert.AreEqual(1, h, "never nothing high");
        }
    }
}
