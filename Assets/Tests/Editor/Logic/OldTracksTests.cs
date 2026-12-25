using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Terrain;
using Shredsquatch.Tracks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The picture of old tracks on the groomed runs (OldTracks): plenty of them all over it, no seam, no change to
    /// the snow's colour as a whole, and in its place still when the world is shifted.
    /// </summary>
    [TestFixture]
    public class OldTracksTests
    {
        private const int W = OldTracks.Width, L = OldTracks.Length;
        private static byte[] _pixels;

        private static byte[] Pixels => _pixels ??= OldTracks.Pixels();

        [Test]
        public void TheyAverageNoChange_SoTheSnowKeepsItsColour()
        {
            Assert.AreEqual(2 * W * L, Pixels.Length);
            for (int c = 0; c < 2; c++)
            {
                double sum = 0, squares = 0;
                for (int i = c; i < Pixels.Length; i += 2)
                {
                    sum += Pixels[i];
                    squares += (Pixels[i] - 128.0) * (Pixels[i] - 128.0);
                }
                Assert.AreEqual(128, sum / (W * L), 0.02, "channel " + c);
                Assert.That(Math.Sqrt(squares / (W * L)), Is.InRange(5, 30), "something to see, and no more, in channel " + c);
            }
        }

        [Test]
        public void ThereArePlenty_EverywhereAcrossTheRun_WithCleanSnowBetween()
        {
            // By patches of 4 m by 16 m: every one has a cut in it, none is cut up all over
            const int across = 8, down = 8;
            int cutAll = 0;
            for (int j = 0; j < down; j++)
            {
                for (int i = 0; i < across; i++)
                {
                    int cut = 0;
                    for (int y = j * L / down; y < (j + 1) * L / down; y++)
                    {
                        for (int x = i * W / across; x < (i + 1) * W / across; x++) if (Pixels[2 * (y * W + x)] < 112) cut++;
                    }
                    double share = cut / (double)(W * L / (across * down));
                    Assert.That(share, Is.InRange(0.005, 0.35), $"patch {i}, {j}");
                    cutAll += cut;
                }
            }
            Assert.That(cutAll / (double)(W * L), Is.InRange(0.05, 0.22));
        }

        [Test]
        public void TheyRunDownTheHill()
        {
            // From pixel to pixel the picture changes far less down the hill than across it
            double across = 0, down = 0;
            for (int y = 0; y + 1 < L; y++)
            {
                for (int x = 0; x + 1 < W; x++)
                {
                    int here = Pixels[2 * (y * W + x)];
                    across += Math.Abs(here - Pixels[2 * (y * W + x + 1)]);
                    down += Math.Abs(here - Pixels[2 * ((y + 1) * W + x)]);
                }
            }
            Assert.Less(down, 0.75 * across);
        }

        [Test]
        public void TheyRepeatWithoutASeam()
        {
            for (int c = 0; c < 2; c++)
            {
                double seamX = 0, insideX = 0, seamY = 0, insideY = 0;
                for (int y = 0; y < L; y++)
                {
                    for (int x = 0; x < W; x++)
                    {
                        int here = Pixels[2 * (y * W + x) + c];
                        double across = Math.Abs(here - Pixels[2 * (y * W + (x + 1) % W) + c]), down = Math.Abs(here - Pixels[2 * ((y + 1) % L * W + x) + c]);
                        if (x == W - 1) seamX += across; else insideX += across;
                        if (y == L - 1) seamY += down; else insideY += down;
                    }
                }
                Assert.Less(seamX / L, 2 * insideX / (L * (W - 1.0)) + 1, "sides, channel " + c);
                Assert.Less(seamY / W, 2 * insideY / (W * (L - 1.0)) + 1, "ends, channel " + c);
            }
        }

        [Test]
        public void TheyAreAsWideAsARun_StayPutWhenTheWorldIsShifted_AndAreTheSameEveryTime()
        {
            Assert.AreEqual(2 * RunLayout.HalfWidth, OldTracks.MetresAcross, 1e-6, "no run shows one twice, side by side");
            Assert.AreEqual(0, CourseOriginMath.Step / OldTracks.MetresDown % 1);
            Assert.AreEqual(0.03125, 1 / OldTracks.MetresAcross, 1e-9, "as SnowGround.shader lays it");
            Assert.AreEqual(0.0078125, 1 / OldTracks.MetresDown, 1e-9, "as SnowGround.shader lays it");
            CollectionAssert.AreEqual(Pixels, OldTracks.Pixels());
        }
    }
}
