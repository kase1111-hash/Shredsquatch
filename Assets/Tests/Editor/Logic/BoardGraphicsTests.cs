using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The painted board faces: the size asked for, solid, the same every time, and each its own.</summary>
    [TestFixture]
    public class BoardGraphicsTests
    {
        private const int W = 64, H = 320;

        private static List<byte[]> Faces()
        {
            var faces = new List<byte[]>();
            for (int i = 0; i < Gear.Tops.Length; i++) faces.Add(BoardGraphics.PaintTop((BoardTop)i, W, H));
            for (int i = 0; i < Gear.Bases.Length; i++) faces.Add(BoardGraphics.PaintBase((BoardBase)i, W, H));
            return faces;
        }

        [Test]
        public void Faces_AreSolidAndOfTheSizeAskedFor()
        {
            foreach (byte[] face in Faces())
            {
                Assert.AreEqual(W * H * 4, face.Length);
                for (int i = 3; i < face.Length; i += 4) Assert.AreEqual(255, face[i]);
            }
        }

        [Test]
        public void Faces_AreTheSameEveryTime()
        {
            List<byte[]> first = Faces(), second = Faces();
            for (int i = 0; i < first.Count; i++) CollectionAssert.AreEqual(first[i], second[i]);
        }

        [Test]
        public void NoTwoFaces_LookAlike()
        {
            List<byte[]> faces = Faces();
            for (int a = 0; a < faces.Count; a++)
            {
                for (int b = a + 1; b < faces.Count; b++)
                {
                    double apart = 0;
                    for (int i = 0; i < faces[a].Length; i++) apart += Math.Abs(faces[a][i] - faces[b][i]);
                    Assert.Greater(apart / (W * H * 3), 6.0, "faces " + a + " and " + b);
                }
            }
        }

        [Test]
        public void Picture_IsPaintedAsTheDefault_AndAnUnknownNumberAsWhatItResolvesTo()
        {
            CollectionAssert.AreEqual(BoardGraphics.PaintTop(BoardTop.Sunrise, W, H), BoardGraphics.PaintTop(BoardTop.Picture, W, H));
            CollectionAssert.AreEqual(BoardGraphics.PaintBase(BoardBase.Racing, W, H), BoardGraphics.PaintBase(BoardBase.Picture, W, H));
            CollectionAssert.AreEqual(BoardGraphics.PaintTop(Gear.Resolve((BoardTop)57), W, H), BoardGraphics.PaintTop((BoardTop)57, W, H));
            CollectionAssert.AreEqual(BoardGraphics.PaintBase(Gear.Resolve((BoardBase)77), W, H), BoardGraphics.PaintBase((BoardBase)77, W, H));
        }

        [Test]
        public void AnySize_CanBePainted()
        {
            int[] sizes = { 1, 1, 3, 7, 40, 30, 128, 640 };
            for (int s = 0; s < sizes.Length; s += 2)
            {
                int w = sizes[s], h = sizes[s + 1];
                for (int i = 0; i < Gear.Tops.Length; i++) Assert.AreEqual(w * h * 4, BoardGraphics.PaintTop((BoardTop)i, w, h).Length);
                for (int i = 0; i < Gear.Bases.Length; i++) Assert.AreEqual(w * h * 4, BoardGraphics.PaintBase((BoardBase)i, w, h).Length);
            }
        }

        [Test]
        public void ASmallFace_IsTheLargeOneSeenFromFurtherAway()
        {
            for (int i = 0; i < Gear.Tops.Length + Gear.Bases.Length; i++)
            {
                bool top = i < Gear.Tops.Length;
                int design = top ? i : i - Gear.Tops.Length;
                byte[] small = top ? BoardGraphics.PaintTop((BoardTop)design, W, H) : BoardGraphics.PaintBase((BoardBase)design, W, H);
                byte[] large = top ? BoardGraphics.PaintTop((BoardTop)design, W * 4, H * 4) : BoardGraphics.PaintBase((BoardBase)design, W * 4, H * 4);

                double apart = 0;
                for (int y = 0; y < H; y++)
                {
                    for (int x = 0; x < W; x++)
                    {
                        for (int k = 0; k < 3; k++)
                        {
                            int sum = 0;
                            for (int n = 0; n < 16; n++) sum += large[((y * 4 + n / 4) * W * 4 + x * 4 + n % 4) * 4 + k];
                            apart += Math.Abs(small[(y * W + x) * 4 + k] - sum / 16.0);
                        }
                    }
                }
                Assert.Less(apart / (W * H * 3), 6.0, (top ? "top " : "base ") + design);
            }
        }

        [Test]
        public void EveryFace_IsAPictureFromEndToEnd()
        {
            // Cut in five along its length: no fifth is one flat colour, so nothing was left unpainted
            List<byte[]> faces = Faces();
            for (int f = 0; f < faces.Count; f++)
            {
                for (int part = 0; part < 5; part++)
                {
                    int low = 255, high = 0;
                    for (int i = W * H / 5 * part * 4; i < W * H / 5 * (part + 1) * 4; i += 4)
                    {
                        int light = (faces[f][i] + faces[f][i + 1] + faces[f][i + 2]) / 3;
                        low = Math.Min(low, light);
                        high = Math.Max(high, light);
                    }
                    Assert.Greater(high - low, 12, "face " + f + ", part " + part);
                }
            }
        }

        // ---- ALIBI: the player knows this board. Places are across and down from the nose, 0 to 1. ----------

        [Test]
        public void AlibiTop_IsBlack_WithTheEye_TheSplash_AndTheName()
        {
            byte[] face = BoardGraphics.PaintTop(BoardTop.Alibi, 256, 1280);

            Assert.Greater(Share(face, 0f, 0f, 1f, 1f, (r, g, b) => r + g + b < 230), 0.7, "black");
            Assert.Greater(Share(face, 0f, 0f, 1f, 0.18f, (r, g, b) => r + g + b < 230), 0.97, "a plain nose");
            Assert.Greater(Share(face, 0f, 0.9f, 1f, 1f, (r, g, b) => r + g + b < 230), 0.97, "a plain tail");

            Assert.Greater(Share(face, 0.15f, 0.32f, 1f, 0.445f, IsLime), 0.16, "the eye");
            Assert.Less(Share(face, 0f, 0.46f, 1f, 1f, IsLime), 0.01, "lime anywhere else");

            Assert.Greater(Share(face, 0f, 0.5f, 0.3f, 0.6f, IsBlue), 0.4, "the splash, from the left edge");
            Assert.Less(Share(face, 0.7f, 0.5f, 1f, 0.6f, IsBlue), 0.05, "no splash on the right");

            Assert.Greater(Share(face, 0.3f, 0.55f, 1f, 0.65f, IsCream), 0.3, "the name");
            // It slants: its first letter is higher than its last
            Assert.Greater(Share(face, 0.3f, 0.555f, 0.5f, 0.58f, IsCream), 0.4);
            Assert.Less(Share(face, 0.3f, 0.625f, 0.5f, 0.65f, IsCream), 0.02);
            Assert.Greater(Share(face, 0.75f, 0.61f, 0.9f, 0.64f, IsCream), 0.4);
        }

        [Test]
        public void AlibiBase_IsMintToLime_WithTheNameAcrossTheBackHalf()
        {
            byte[] face = BoardGraphics.PaintBase(BoardBase.Alibi, 256, 1280);

            Assert.Less(Share(face, 0f, 0f, 1f, 0.59f, IsInk), 0.001, "no ink on the front half");
            Assert.Greater(Share(face, 0f, 0f, 1f, 0.59f, (r, g, b) => g > r && g > b && g > 200), 0.98, "green");
            Assert.Greater(Share(face, 0f, 0.6f, 1f, 0.98f, IsInk), 0.45, "the name");

            // More yellow in the green at the tail than at the nose
            Assert.Greater(Blue(face, 0.02f) - Blue(face, 0.985f), 15.0);

            // Read from the tail: the letters' feet are on the right edge, the dots of both i's on the left one
            Assert.Greater(Share(face, 0.03f, 0.612f, 0.1f, 0.632f, IsInk), 0.6, "the last i's dot");
            // Where the gap lies depends on how slim the board is there, so it is looked for
            double clear = 1.0;
            for (float x = 0.12f; x < 0.28f; x += 0.01f) clear = Math.Min(clear, Share(face, x, 0.612f, x + 0.02f, 0.632f, IsInk));
            Assert.Less(clear, 0.02, "clear of its stem");
            Assert.Greater(Share(face, 0.4f, 0.612f, 0.9f, 0.632f, IsInk), 0.7, "its stem");
            Assert.Less(Share(face, 0.5f, 0.7f, 0.8f, 0.735f, IsInk), 0.1, "the hole in the b");
        }

        private static bool IsLime(int r, int g, int b) => g > 130 && r > 100 && b < g * 0.62f;
        private static bool IsBlue(int r, int g, int b) => b > 150 && r < b * 0.45f;
        private static bool IsCream(int r, int g, int b) => r > 200 && g > 190 && b > 165 && r > b;
        private static bool IsInk(int r, int g, int b) => r < 100 && g < 115 && b > r;

        // How much of a part of the picture looks like that: from (left, top) to (right, bottom), 0 to 1, down from the nose
        private static double Share(byte[] face, float left, float top, float right, float bottom, Func<int, int, int, bool> looks)
        {
            const int Width = 256, Height = 1280;
            int all = 0, some = 0;
            for (int row = (int)(top * Height); row < (int)(bottom * Height); row++)
            {
                for (int x = (int)(left * Width); x < (int)(right * Width); x++)
                {
                    int i = ((Height - 1 - row) * Width + x) * 4;
                    all++;
                    if (looks(face[i], face[i + 1], face[i + 2])) some++;
                }
            }
            return (double)some / all;
        }

        private static double Blue(byte[] face, float down)
        {
            int row = 1279 - (int)(down * 1280f);
            double sum = 0;
            for (int x = 0; x < 256; x++) sum += face[(row * 256 + x) * 4 + 2];
            return sum / 256;
        }
    }
}
