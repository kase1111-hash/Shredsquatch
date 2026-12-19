using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The colours of the words in the world and of the crosshair: one per kind of target, pale
    /// bubbles with dark words, edges that show on the bubble, and a crosshair that shows at night
    /// whatever colour the pellets are.
    /// </summary>
    [TestFixture]
    public class UiLabelStyleTests
    {
        [Test]
        public void EveryTargetKind_HasItsOwnSolidColour()
        {
            var seen = new HashSet<uint>();
            foreach (ScoreTargetKind kind in Enum.GetValues(typeof(ScoreTargetKind)))
            {
                uint color = LabelStyle.KindColor(kind);
                Assert.AreEqual(0xFFu, color & 0xFF, kind + " is opaque");
                Assert.IsTrue(seen.Add(color), kind + " shares a colour");

                // Bright enough to read over the snow at night, under its dark outline
                Assert.Greater(Luminance(color), 0.3f, kind.ToString());
            }
        }

        [Test]
        public void Extrusion_IsADarkerShadeOfTheSameColour()
        {
            uint color = LabelStyle.KindColor(ScoreTargetKind.Balloon);
            uint shade = LabelStyle.Extrusion(color);
            Assert.AreEqual(0xFFu, shade & 0xFF);
            for (int shift = 8; shift <= 24; shift += 8)
            {
                Assert.Less((shade >> shift) & 0xFF, (color >> shift) & 0xFF);
            }
            Assert.Less(Luminance(shade), Luminance(color) * 0.5f);
        }

        [Test]
        public void Bubbles_ArePaleWithDarkWords()
        {
            foreach (BubbleMood mood in Enum.GetValues(typeof(BubbleMood)))
            {
                float fill = RelativeLuminance(LabelStyle.BubbleFill(mood));
                float ink = RelativeLuminance(LabelStyle.BubbleInk(mood));
                Assert.Greater(fill, 0.7f, mood + " fill");
                Assert.Less(ink, 0.05f, mood + " ink");

                // Comfortably past the contrast body text wants (7:1)
                Assert.Greater((fill + 0.05f) / (ink + 0.05f), 7f, mood.ToString());
            }
        }

        [Test]
        public void Edge_DarkensPaleSpeakerColoursOnly()
        {
            // A rider in white still gets an edge that shows against the pale fill
            LabelStyle.Edge(1f, 1f, 1f, out float r, out float g, out float b);
            Assert.LessOrEqual(LabelStyle.Luminance(r, g, b), LabelStyle.MaxEdgeLuminance);
            Assert.AreEqual(r, g, 1e-5f);
            Assert.AreEqual(g, b, 1e-5f);

            // A strong colour is left as it is
            LabelStyle.Edge(0.8f, 0.1f, 0.1f, out r, out g, out b);
            Assert.AreEqual(0.8f, r, 1e-5f);
            Assert.AreEqual(0.1f, g, 1e-5f);

            // Out-of-range channels are clamped
            LabelStyle.Edge(float.NaN, 2f, -1f, out r, out g, out b);
            Assert.IsFalse(float.IsNaN(r));
            Assert.LessOrEqual(LabelStyle.Luminance(r, g, b), LabelStyle.MaxEdgeLuminance);
            Assert.GreaterOrEqual(b, 0f);
        }

        [Test]
        public void Reticle_ShowsAtNightWhateverTheAmmoColour()
        {
            // White snowballs: a white crosshair
            LabelStyle.Reticle(1f, 1f, 1f, out float r, out float g, out float b);
            Assert.AreEqual(1f, r, 1e-5f);
            Assert.AreEqual(1f, g, 1e-5f);
            Assert.AreEqual(1f, b, 1e-5f);

            // Every toy colour, black plastic included, comes out light enough to see
            foreach (ToyColorDefinition toy in Cosmetics.ToyColors)
            {
                LabelStyle.Reticle(toy.Plastic.R, toy.Plastic.G, toy.Plastic.B, out r, out g, out b);
                Assert.GreaterOrEqual(LabelStyle.Luminance(r, g, b), LabelStyle.MinReticleLuminance - 1e-4f, toy.Name);
            }

            // ...and a colour that is already light keeps its hue untouched
            LabelStyle.Reticle(0.9f, 0.7f, 0.2f, out r, out g, out b);
            Assert.AreEqual(0.9f, r, 1e-5f);
            Assert.AreEqual(0.7f, g, 1e-5f);
            Assert.AreEqual(0.2f, b, 1e-5f);
        }

        private static float Luminance(uint rgba)
        {
            return LabelStyle.Luminance(((rgba >> 24) & 0xFF) / 255f, ((rgba >> 16) & 0xFF) / 255f, ((rgba >> 8) & 0xFF) / 255f);
        }

        /// <summary>Luminance of the light itself (sRGB decoded), as contrast ratios are measured.</summary>
        private static float RelativeLuminance(uint rgba)
        {
            return LabelStyle.Luminance(Linear((rgba >> 24) & 0xFF), Linear((rgba >> 16) & 0xFF), Linear((rgba >> 8) & 0xFF));
        }

        private static float Linear(uint channel)
        {
            double c = channel / 255.0;
            return (float)(c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4));
        }
    }
}
