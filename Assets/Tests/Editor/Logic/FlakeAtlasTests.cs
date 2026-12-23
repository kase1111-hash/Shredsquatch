using System;
using NUnit.Framework;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The flakes' pictures: stars with six arms alike, soft clumps, round grains, and none that spills into the next.</summary>
    [TestFixture]
    public class FlakeAtlasTests
    {
        private static readonly byte[][] Levels = FlakeAtlas.BuildAll();
        private const int Cells = 11;

        private static float Alpha(int level, int cell, int x, int y) => Channel(level, cell, x, y, 3);

        private static float Channel(int level, int cell, int x, int y, int channel)
        {
            int size = FlakeAtlas.Size >> level, wide = FlakeAtlas.CellSize >> level;
            int px = cell % FlakeAtlas.CellsAcross * wide + x, py = cell / FlakeAtlas.CellsAcross * wide + y;
            return Levels[level][(py * size + px) * 4 + channel] / 255f;
        }

        // The mean of a cell's alpha
        private static float Cover(int level, int cell)
        {
            int wide = FlakeAtlas.CellSize >> level;
            float sum = 0f;
            for (int y = 0; y < wide; y++)
                for (int x = 0; x < wide; x++) sum += Alpha(level, cell, x, y);
            return sum / (wide * wide);
        }

        // Alpha between pixels, by angle from straight up and distance from the middle (1 the edge of what is drawn)
        private static float At(int cell, float degrees, float r)
        {
            float half = FlakeAtlas.CellSize * 0.5f - FlakeAtlas.Gutter, a = degrees * MathF.PI / 180f;
            float x = FlakeAtlas.CellSize * 0.5f + MathF.Sin(a) * r * half - 0.5f, y = FlakeAtlas.CellSize * 0.5f + MathF.Cos(a) * r * half - 0.5f;
            int ix = (int)x, iy = (int)y;
            float fx = x - ix, fy = y - iy;
            return (Alpha(0, cell, ix, iy) * (1f - fx) + Alpha(0, cell, ix + 1, iy) * fx) * (1f - fy)
                + (Alpha(0, cell, ix, iy + 1) * (1f - fx) + Alpha(0, cell, ix + 1, iy + 1) * fx) * fy;
        }

        [Test]
        public void EveryPicture_KeepsToItsCell()
        {
            Assert.AreEqual(FlakeAtlas.Levels, Levels.Length);
            for (int level = 0; level < Levels.Length; level++)
            {
                int size = FlakeAtlas.Size >> level;
                Assert.AreEqual(size * size * 4, Levels[level].Length);
                Assert.AreEqual(Levels[level], FlakeAtlas.Build(level), "the same each time");
            }
            for (int cell = 0; cell < Cells; cell++)
            {
                for (int i = 0; i < FlakeAtlas.CellSize; i++)
                {
                    for (int edge = 0; edge < FlakeAtlas.Gutter; edge++)
                    {
                        int far = FlakeAtlas.CellSize - 1 - edge;
                        Assert.AreEqual(0f, Alpha(0, cell, i, edge) + Alpha(0, cell, i, far) + Alpha(0, cell, edge, i) + Alpha(0, cell, far, i));
                    }
                }
            }
            Assert.AreEqual(0f, Cover(0, Cells), "the rest is empty");
        }

        [Test]
        public void AStar_HasSixArmsAlike()
        {
            for (int i = 0; i < FlakeAtlas.Count(SnowKind.Classic); i++)
            {
                int cell = FlakeAtlas.First(SnowKind.Classic) + i;
                for (int arm = 0; arm < 6; arm++)
                {
                    for (float r = 0f; r < 0.85f; r += 0.1f) Assert.Greater(At(cell, arm * 60f, r), 0.9f, "along an arm");
                    Assert.Less(At(cell, arm * 60f + 30f, 0.85f), 0.1f, "and clear between their tips");
                    for (float degrees = 0f; degrees < 60f; degrees += 5f)
                        for (float r = 0.1f; r < 0.95f; r += 0.1f)
                            Assert.AreEqual(At(cell, degrees, r), At(cell, degrees + arm * 60f, r), 0.45f, $"star {i}");
                }
            }
        }

        [Test]
        public void NoTwoStars_AreTheSame()
        {
            for (int a = 0; a < FlakeAtlas.Count(SnowKind.Classic); a++)
            {
                for (int b = 0; b < a; b++)
                {
                    float differ = 0f;
                    for (int y = 0; y < FlakeAtlas.CellSize; y++)
                        for (int x = 0; x < FlakeAtlas.CellSize; x++) differ += MathF.Abs(Alpha(0, a, x, y) - Alpha(0, b, x, y));
                    Assert.Greater(differ, 120f, a + " and " + b);
                }
            }
        }

        [Test]
        public void SmallCopies_StayAsStrong()
        {
            for (int cell = 0; cell < Cells; cell++)
            {
                float large = Cover(0, cell), small = Cover(FlakeAtlas.Levels - 1, cell);
                Assert.Greater(small, large);
                Assert.Less(small, large * 1.7f);
            }
            for (int i = 0; i < FlakeAtlas.Count(SnowKind.Classic); i++)
                Assert.Greater(Cover(FlakeAtlas.Levels - 1, FlakeAtlas.First(SnowKind.Classic) + i), 0.2f, "a star eight pixels across is still there");
        }

        [Test]
        public void Clumps_AreSoft_AndGrainsAreRoundAndSolid()
        {
            for (int i = 0; i < FlakeAtlas.Count(SnowKind.Clump); i++)
            {
                int cell = FlakeAtlas.First(SnowKind.Clump) + i;
                int half = 0, any = 0;
                for (int y = 0; y < FlakeAtlas.CellSize; y++)
                {
                    for (int x = 0; x < FlakeAtlas.CellSize; x++)
                    {
                        float alpha = Alpha(0, cell, x, y);
                        if (alpha > 0.03f) any++;
                        if (alpha > 0.03f && alpha < 0.85f) half++;
                    }
                }
                Assert.Greater(half, any / 3, "thin at the edges");
            }
            for (int i = 0; i < FlakeAtlas.Count(SnowKind.Pellet); i++)
            {
                int cell = FlakeAtlas.First(SnowKind.Pellet) + i;
                Assert.Greater(At(cell, 0f, 0f), 0.98f);
                for (float degrees = 0f; degrees < 360f; degrees += 15f) Assert.Greater(At(cell, degrees, 0.5f), 0.7f);
            }
        }

        [Test]
        public void EveryFlake_HasAShadySide()
        {
            // White on white snow is lost without a second tone
            for (int cell = 0; cell < Cells; cell++)
            {
                float lit = 0f, shaded = 0f;
                for (int y = 0; y < FlakeAtlas.CellSize; y++)
                {
                    for (int x = 0; x < FlakeAtlas.CellSize; x++)
                    {
                        if (Alpha(0, cell, x, y) < 0.3f) continue;
                        if (Channel(0, cell, x, y, 0) > 0.75f) lit++;
                        else if (Channel(0, cell, x, y, 0) < 0.5f) shaded++;
                    }
                }
                Assert.Greater(lit, 0.15f * (lit + shaded), "cell " + cell);
                Assert.Greater(shaded, 0.10f * (lit + shaded), "cell " + cell);
            }
        }
    }
}
