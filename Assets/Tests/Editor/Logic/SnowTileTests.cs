using System;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The snow's two patterns (SnowTile): seamless, even, and the same every time.</summary>
    [TestFixture]
    public class SnowTileTests
    {
        private static byte[] Pixels(bool grain) => grain ? SnowTile.Grain() : SnowTile.Wind();
        private static int Size(bool grain) => grain ? SnowTile.GrainSize : SnowTile.WindSize;

        [TestCase(true)]
        [TestCase(false)]
        public void EachPattern_AveragesNoChange_SoTheSnowKeepsItsColour(bool grain)
        {
            byte[] pixels = Pixels(grain);
            int size = Size(grain);
            Assert.AreEqual(4 * size * size, pixels.Length);
            for (int c = 0; c < 3; c++)
            {
                double sum = 0, squares = 0;
                for (int i = c; i < pixels.Length; i += 4)
                {
                    sum += pixels[i];
                    squares += (pixels[i] - 128.0) * (pixels[i] - 128.0);
                }
                int count = size * size;
                Assert.AreEqual(128, sum / count, 0.02, "channel " + c);
                double spread = Math.Sqrt(squares / count);
                Assert.Greater(spread, 6, "there is something to see in channel " + c);
                Assert.Less(spread, 45, "and it does not shout in channel " + c);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void EachPattern_RepeatsWithoutASeam(bool grain)
        {
            byte[] pixels = Pixels(grain);
            int size = Size(grain);
            for (int c = 0; c < 3; c++)
            {
                double seamX = 0, insideX = 0, seamY = 0, insideY = 0;
                for (int i = 0; i < size; i++)
                {
                    for (int j = 0; j < size; j++)
                    {
                        double across = Math.Abs(pixels[4 * (i * size + j) + c] - pixels[4 * (i * size + (j + 1) % size) + c]);
                        double up = Math.Abs(pixels[4 * (j * size + i) + c] - pixels[4 * ((j + 1) % size * size + i) + c]);
                        if (j == size - 1) { seamX += across; seamY += up; }
                        else { insideX += across; insideY += up; }
                    }
                }
                Assert.Less(seamX / size, 1.6 * insideX / (size * (size - 1)) + 1, "sides, channel " + c);
                Assert.Less(seamY / size, 1.6 * insideY / (size * (size - 1)) + 1, "ends, channel " + c);
            }
        }

        [Test]
        public void TheGrain_LosesItsContrastFarOff_SoItNeverCrawls()
        {
            // Eight mipmaps up, where a pixel is half a metre
            byte[] pixels = SnowTile.Grain();
            const int block = 64;
            for (int by = 0; by < SnowTile.GrainSize; by += block)
            {
                for (int bx = 0; bx < SnowTile.GrainSize; bx += block)
                {
                    double sum = 0;
                    for (int y = 0; y < block; y++)
                    {
                        for (int x = 0; x < block; x++) sum += pixels[4 * ((by + y) * SnowTile.GrainSize + bx + x)];
                    }
                    Assert.AreEqual(128, sum / (block * block), 12);
                }
            }
        }

        [Test]
        public void ACrystal_IsRare_AndPlainAsDay()
        {
            byte[] pixels = SnowTile.Grain();
            int crystals = 0;
            for (int i = 3; i < pixels.Length; i += 4)
            {
                if (pixels[i] == 0) continue;
                Assert.GreaterOrEqual(pixels[i], 160);
                crystals++;
            }
            Assert.That(crystals, Is.InRange(200, 450), "of 65,536");
        }

        [Test]
        public void TheIcesCracks_AreThinLines_AllOverTheTile_WithNoSeam()
        {
            byte[] wind = SnowTile.Wind();
            const int n = SnowTile.WindSize;
            int lit = 0, seam = 0, inside = 0;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    int here = wind[4 * (y * n + x) + 3], right = wind[4 * (y * n + (x + 1) % n) + 3];
                    if (here > 64) lit++;
                    if (x == n - 1) seam += System.Math.Abs(here - right); else inside += System.Math.Abs(here - right);
                }
            }
            Assert.That(lit / (double)(n * n), Is.InRange(0.04, 0.3));
            Assert.Less(seam / (double)n, 2.5 * inside / (n * (n - 1.0)), "no jump where the tile meets itself");
        }

        [Test]
        public void ThePatterns_AreTheSameEveryTime()
        {
            CollectionAssert.AreEqual(SnowTile.Grain(), SnowTile.Grain());
            CollectionAssert.AreEqual(SnowTile.Wind(), SnowTile.Wind());
        }

        [Test]
        public void ThePatterns_StayPutWhenTheWorldIsShifted()
        {
            // The world moves under the rider by 4096 m down the hill: both must come round exactly,
            // the wind's in u (2x + z) and in v (2z - x)
            const double shift = 4096;
            Assert.AreEqual(0, shift / SnowTile.GrainMetres % 1);
            Assert.AreEqual(0, shift / SnowTile.WindSpan % 1);
            Assert.AreEqual(0, 2 * shift / SnowTile.WindSpan % 1);
        }

        [Test]
        public void AGroomedRun_IsToldByU_InTheSameColour()
        {
            // From the first texel's centre down to the palette's edge, which is clamped to that texel
            Assert.AreEqual(GroundTint.PlainU, GroundTint.Combed(GroundTint.PlainU, 0));
            Assert.AreEqual(0f, GroundTint.Combed(GroundTint.PlainU, 1));
            Assert.AreEqual(0f, GroundTint.Combed(GroundTint.PlainU, 9));
            Assert.AreEqual(GroundTint.PlainU, GroundTint.Combed(GroundTint.PlainU, double.NaN));
            Assert.Greater(GroundTint.V(0), 0.1f, "and the shader knows a mesh with no UVs by its V of 0");
        }
    }
}
