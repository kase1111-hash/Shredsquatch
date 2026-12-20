using System;
using NUnit.Framework;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The ambient probe written from three colours (AmbientGradient): each direction gets its
    /// own colour exactly, the light depends on how far a face is turned up or down and on
    /// nothing else, and no face of anything is left darker than the three colours allow.
    /// </summary>
    [TestFixture]
    public class AmbientGradientTests
    {
        private static readonly float[] Probe = new float[AmbientGradient.Coefficients];

        [Test]
        public void EachDirection_GetsItsOwnColour()
        {
            for (int i = 0; i < 500; i++)
            {
                float up = (float)Shredsquatch.Terrain.TerrainFeatures.U01(5, i, 0, 1);
                float side = (float)Shredsquatch.Terrain.TerrainFeatures.U01(5, i, 0, 2);
                float down = (float)Shredsquatch.Terrain.TerrainFeatures.U01(5, i, 0, 3);
                AmbientGradient.Channel(up, side, down, Probe);

                Assert.AreEqual(up, AmbientGradient.Evaluate(Probe, 0, 1, 0), 1e-5f, "from above");
                Assert.AreEqual(down, AmbientGradient.Evaluate(Probe, 0, -1, 0), 1e-5f, "from below");
                Assert.AreEqual(side, AmbientGradient.Evaluate(Probe, 1, 0, 0), 1e-5f, "from +x");
                Assert.AreEqual(side, AmbientGradient.Evaluate(Probe, -1, 0, 0), 1e-5f, "from -x");
                Assert.AreEqual(side, AmbientGradient.Evaluate(Probe, 0, 0, 1), 1e-5f, "from +z");
                Assert.AreEqual(side, AmbientGradient.Evaluate(Probe, 0, 0, -1), 1e-5f, "from -z");
            }
        }

        [Test]
        public void TheLight_DependsOnHowFarAFaceIsTurnedUp_AndOnNothingElse()
        {
            AmbientGradient.Channel(0.25f, 0.38f, 0.49f, Probe);
            for (int h = -10; h <= 10; h++)
            {
                float y = h / 10f;
                float level = (float)Math.Sqrt(Math.Max(0, 1 - y * y));
                float expected = AmbientGradient.At(0.25f, 0.38f, 0.49f, y);
                for (int a = 0; a < 12; a++)
                {
                    double angle = a * Math.PI / 6;
                    float x = level * (float)Math.Cos(angle);
                    float z = level * (float)Math.Sin(angle);
                    Assert.AreEqual(expected, AmbientGradient.Evaluate(Probe, x, y, z), 1e-5f, $"y {y}, turned {a * 30} degrees");
                }
            }

            // Between up and the side the light moves smoothly from one colour to the other
            Assert.That(AmbientGradient.At(0.25f, 0.38f, 0.49f, 0.7f), Is.InRange(0.25f, 0.38f));
        }

        [Test]
        public void EverySky_LeavesNoFaceDarkerThanItsColours()
        {
            // All the way down the mountain, by day and by night: no face, whichever way it is
            // turned, gets less than nine tenths of the least of the three colours (in linear
            // light, as the probe holds them), and none gets less than nothing
            for (int k = 0; k <= 1400; k++)
            {
                float km = k / 100f;
                SkyState sky = SkyModel.Evaluate(km, true);
                for (int channel = 0; channel < 3; channel++)
                {
                    float up = SkyModel.ToLinear(Pick(sky.Ambient, channel));
                    float side = SkyModel.ToLinear(Pick(sky.Equator, channel));
                    float down = SkyModel.ToLinear(Pick(sky.Ground, channel));
                    float least = AmbientGradient.Least(up, side, down);
                    Assert.GreaterOrEqual(least, 0f, $"channel {channel} at {km:F2} km");
                    Assert.GreaterOrEqual(least, 0.9f * Math.Min(up, Math.Min(side, down)), $"channel {channel} at {km:F2} km");

                    // ...and Least is the curve's lowest point
                    float sampled = float.MaxValue;
                    for (int h = -100; h <= 100; h++) sampled = Math.Min(sampled, AmbientGradient.At(up, side, down, h / 100f));
                    Assert.AreEqual(sampled, least, 1e-4f, $"channel {channel} at {km:F2} km");
                }
            }
        }

        [Test]
        public void Channel_NeedsNineCoefficients()
        {
            Assert.Throws<ArgumentNullException>(() => AmbientGradient.Channel(1, 1, 1, null));
            Assert.Throws<ArgumentException>(() => AmbientGradient.Channel(1, 1, 1, new float[8]));
            Assert.Throws<ArgumentNullException>(() => AmbientGradient.Evaluate(null, 0, 1, 0));

            // Whatever was in the array before, only the gradient's own coefficients are left
            var c = new float[AmbientGradient.Coefficients];
            for (int i = 0; i < c.Length; i++) c[i] = 7f;
            AmbientGradient.Channel(0.5f, 0.5f, 0.5f, c);
            Assert.AreEqual(0.5f, AmbientGradient.Evaluate(c, 0.6f, 0.48f, 0.64f), 1e-6f, "one colour all round is that colour everywhere");
        }

        private static float Pick(SkyColor c, int channel)
        {
            return channel == 0 ? c.R : (channel == 1 ? c.G : c.B);
        }
    }
}
