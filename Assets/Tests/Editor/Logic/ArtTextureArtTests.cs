using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The tiling surface textures: the right size, light enough to keep a colour's look, the same every
    /// time, no seam where a tile meets the next, and a mean that gives the colour back.
    /// </summary>
    [TestFixture]
    public class ArtTextureArtTests
    {
        private const int Size = ArtTextureArt.Size;

        private static IEnumerable<ArtTexture> Kinds()
        {
            foreach (ArtTexture kind in Enum.GetValues(typeof(ArtTexture)))
            {
                if (kind != ArtTexture.None) yield return kind;
            }
        }

        private static float Linear(float s) => s <= 0.04045f ? s / 12.92f : MathF.Pow((s + 0.055f) / 1.055f, 2.4f);

        [TestCaseSource(nameof(Kinds))]
        public void Shades_StayLight(ArtTexture kind)
        {
            byte[] shades = ArtTextureArt.Build(kind);
            Assert.AreEqual(Size * Size, shades.Length);
            int darkest = 255, lightest = 0;
            double sum = 0;
            foreach (byte s in shades)
            {
                darkest = Math.Min(darkest, s);
                lightest = Math.Max(lightest, s);
                sum += s / 255.0;
            }
            Assert.GreaterOrEqual(darkest / 255f, 0.698f);
            Assert.That(sum / shades.Length, Is.InRange(0.85, 0.96), "mean");
            Assert.Greater(lightest - darkest, 20, "there is a pattern");
        }

        [TestCaseSource(nameof(Kinds))]
        public void Build_IsTheSameEveryTime(ArtTexture kind)
        {
            CollectionAssert.AreEqual(ArtTextureArt.Build(kind), ArtTextureArt.Build(kind));
        }

        // Stepping over the edge of a tile changes no more than the sharpest step inside it
        [TestCaseSource(nameof(Kinds))]
        public void Edges_MeetTheNextTile(ArtTexture kind)
        {
            byte[] shades = ArtTextureArt.Build(kind);
            float sharpestU = 0f, sharpestV = 0f;
            for (int i = 0; i + 1 < Size; i++)
            {
                sharpestU = Math.Max(sharpestU, Step(shades, i, i + 1, true));
                sharpestV = Math.Max(sharpestV, Step(shades, i, i + 1, false));
            }
            Assert.LessOrEqual(Step(shades, Size - 1, 0, true), sharpestU * 1.15f + 1f, "left to right");
            Assert.LessOrEqual(Step(shades, Size - 1, 0, false), sharpestV * 1.15f + 1f, "top to bottom");
        }

        // The mean change from one column (or row) to another
        private static float Step(byte[] shades, int from, int to, bool columns)
        {
            float sum = 0f;
            for (int k = 0; k < Size; k++)
            {
                int a = columns ? k * Size + from : from * Size + k;
                int b = columns ? k * Size + to : to * Size + k;
                sum += Math.Abs(shades[a] - shades[b]);
            }
            return sum / Size;
        }

        [TestCaseSource(nameof(Kinds))]
        public void Lift_GivesTheColourBack(ArtTexture kind)
        {
            float mean = ArtTextureArt.LinearMean(kind);
            Assert.That(mean, Is.InRange(0.6f, 0.99f));

            var color = new ArtColor(0.5f, 0.2f, 0.05f);
            ArtColor lifted = ArtTextureArt.Lift(color, kind);
            Assert.AreEqual(Linear(color.R), Linear(lifted.R) * mean, 1e-3f);
            Assert.AreEqual(Linear(color.G), Linear(lifted.G) * mean, 1e-3f);
            Assert.AreEqual(Linear(color.B), Linear(lifted.B) * mean, 1e-3f);

            ArtColor white = ArtTextureArt.Lift(new ArtColor(1f, 1f, 1f), kind);
            Assert.AreEqual(1f, white.R, 1e-4f, "no brighter than white");
        }

        [Test]
        public void None_ChangesNothing()
        {
            Assert.AreEqual(1f, ArtTextureArt.LinearMean(ArtTexture.None));
            var color = new ArtColor(0.3f, 0.6f, 0.9f);
            Assert.AreEqual(color, ArtTextureArt.Lift(color, ArtTexture.None));
            foreach (byte s in ArtTextureArt.Build(ArtTexture.None)) Assert.AreEqual(255, s);
        }

        [Test]
        public void Tiles_HaveASize([ValueSource(nameof(Kinds))] ArtTexture kind)
        {
            Assert.That(ArtTextureArt.Metres(kind), Is.InRange(0.02f, 8f));
        }
    }
}
