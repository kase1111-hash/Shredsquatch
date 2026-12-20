using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The run's ambient probe in Unity itself (EnvironmentController.GradientProbe): Unity's
    /// SphericalHarmonicsL2.Evaluate, which is what the shaders sample for the shade, gives each
    /// direction exactly its colour, and reads a probe exactly as AmbientGradient does, so the
    /// basis AmbientGradient was written for is the one this Unity uses.
    /// </summary>
    [TestFixture]
    public class EnvironmentAmbientTests
    {
        private static readonly Vector3[] Directions =
        {
            Vector3.up, Vector3.down, Vector3.right, Vector3.left, Vector3.forward, Vector3.back,
            new Vector3(0.48f, 0.6f, 0.64f), new Vector3(-0.36f, -0.48f, 0.8f), new Vector3(0.6f, -0.8f, 0f),
            new Vector3(0f, 0.8f, -0.6f), new Vector3(0.5773503f, 0.5773503f, -0.5773503f)
        };

        [Test]
        public void TheProbe_GivesEachDirectionItsColour()
        {
            // Dawn's three colours (SkyModel's first key): blue from above, a dull mauve from the
            // side and the warm bounce off the snow from below
            var sky = new Color(0.43f, 0.49f, 0.69f);
            var equator = new Color(0.66f, 0.60f, 0.64f);
            var ground = new Color(0.74f, 0.62f, 0.58f);
            SphericalHarmonicsL2 probe = EnvironmentController.GradientProbe(sky, equator, ground);

            var got = new Color[6];
            probe.Evaluate(new[] { Vector3.up, Vector3.down, Vector3.right, Vector3.left, Vector3.forward, Vector3.back }, got);
            AssertNear(AsProbeHolds(sky), got[0], "from above");
            AssertNear(AsProbeHolds(ground), got[1], "from below");
            for (int i = 2; i < 6; i++) AssertNear(AsProbeHolds(equator), got[i], "from the side, " + i);
        }

        [Test]
        public void UnitysEvaluate_ReadsTheProbeAsAmbientGradientDoes()
        {
            var coefficients = new float[AmbientGradient.Coefficients];
            var got = new Color[Directions.Length];
            for (int k = 0; k < AmbientGradient.Coefficients; k++)
            {
                var probe = new SphericalHarmonicsL2();
                probe[0, k] = 1f;
                probe.Evaluate(Directions, got);

                System.Array.Clear(coefficients, 0, coefficients.Length);
                coefficients[k] = 1f;
                for (int d = 0; d < Directions.Length; d++)
                {
                    Vector3 n = Directions[d].normalized;
                    Assert.AreEqual(AmbientGradient.Evaluate(coefficients, n.x, n.y, n.z), got[d].r, 1e-4f, $"coefficient {k}, direction {n}");
                }
            }
        }

        [Test]
        public void TheFlatProbe_IsOneColourFromEverySide()
        {
            var fill = new Color(0.58f, 0.59f, 0.61f);
            SphericalHarmonicsL2 probe = EnvironmentController.FlatProbe(fill);
            var got = new Color[Directions.Length];
            probe.Evaluate(Directions, got);
            for (int d = 0; d < Directions.Length; d++) AssertNear(AsProbeHolds(fill), got[d], "direction " + d);
        }

        // As the probe holds light: linear in a linear-space project
        private static Color AsProbeHolds(Color display)
        {
            return QualitySettings.activeColorSpace == ColorSpace.Linear ? display.linear : display;
        }

        private static void AssertNear(Color expected, Color actual, string what)
        {
            Assert.AreEqual(expected.r, actual.r, 1e-4f, what + " (red)");
            Assert.AreEqual(expected.g, actual.g, 1e-4f, what + " (green)");
            Assert.AreEqual(expected.b, actual.b, 1e-4f, what + " (blue)");
        }
    }
}
