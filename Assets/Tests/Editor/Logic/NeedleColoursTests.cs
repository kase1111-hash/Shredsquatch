using System;
using NUnit.Framework;
using Shredsquatch.Art;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The small picture all the evergreens' needles are coloured from: a column a kind that stays its own
    /// in the smaller copies too, the old greens as they were, the blue spruce blue, silver at the tips and
    /// dark inside, and room for every kind there is.
    /// </summary>
    [TestFixture]
    public class NeedleColoursTests
    {
        private static readonly NeedleTone[] Tones = (NeedleTone[])Enum.GetValues(typeof(NeedleTone));

        private static float Light(ArtColor c) => 0.3f * c.R + 0.59f * c.G + 0.11f * c.B;

        [Test]
        public void EveryKind_HasAColumn_WithItsColours()
        {
            Assert.AreEqual(Tones.Length, NeedleColours.Count);
            Assert.LessOrEqual(NeedleColours.Count * NeedleColours.Column, NeedleColours.Width);

            byte[] rgba = NeedleColours.Build();
            Assert.AreEqual(NeedleColours.Width * NeedleColours.Height * 4, rgba.Length);
            foreach (NeedleTone tone in Tones)
            {
                for (int y = 0; y < NeedleColours.Height; y++)
                {
                    ArtColor c = NeedleColours.Of(tone, y / (NeedleColours.Height - 1f));
                    for (int k = 0; k < NeedleColours.Column; k++)
                    {
                        int at = (y * NeedleColours.Width + (int)tone * NeedleColours.Column + k) * 4;
                        Assert.AreEqual(c.R * 255f, rgba[at], 0.51f, tone + " red");
                        Assert.AreEqual(c.G * 255f, rgba[at + 1], 0.51f, tone + " green");
                        Assert.AreEqual(c.B * 255f, rgba[at + 2], 0.51f, tone + " blue");
                        Assert.AreEqual(255, rgba[at + 3], tone + " is solid");
                    }
                }
            }
            CollectionAssert.AreEqual(rgba, NeedleColours.Build(), "the same every time");
        }

        [Test]
        public void InTheSmallestCopy_AColumnIsStillAPixelOfItsOwn_AndItsPlaceTheMiddleOfIt()
        {
            int across = NeedleColours.Width >> (NeedleColours.Mips - 1);
            Assert.AreEqual(1, NeedleColours.Column >> (NeedleColours.Mips - 1));
            foreach (NeedleTone tone in Tones)
            {
                Vec2 at = NeedleColours.At(tone, 0.5f);
                Assert.AreEqual((int)tone + 0.5f, at.X * across, 1e-4f, tone.ToString());
                Assert.AreEqual(0f, NeedleColours.At(tone, -3f).Y);
                Assert.AreEqual(1f, NeedleColours.At(tone, 3f).Y);
            }
        }

        [Test]
        public void TheOldGreens_AreOneColour_TheNewKindsDarkenInward_AndTheBlueOnesAreBlue()
        {
            foreach (NeedleTone tone in Tones)
            {
                ArtColor tip = NeedleColours.Of(tone, 0f), half = NeedleColours.Of(tone, 0.5f), deep = NeedleColours.Of(tone, 1f);
                if (tone <= NeedleTone.Fir)
                {
                    Assert.AreEqual(Light(tip), Light(deep), 1e-6f, tone.ToString());
                    continue;
                }

                Assert.Greater(Light(tip), Light(half) + 0.08f, tone.ToString());
                Assert.Greater(Light(half), Light(deep) + 0.08f, tone.ToString());
                if (tone == NeedleTone.Ponderosa) Assert.Greater(half.G, half.B + 0.15f, "a warm green");
                else Assert.Greater(half.B, half.R + 0.12f, tone + " is blue");
            }
        }
    }
}
