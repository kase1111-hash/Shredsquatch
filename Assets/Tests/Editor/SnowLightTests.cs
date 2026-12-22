using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The light on loose snow at every hour: never over white, brighter in the sun than out of it, dark at night.</summary>
    [TestFixture]
    public class SnowLightTests
    {
        private static Color Of(SkyColor c) => new Color(c.R, c.G, c.B);

        private static SnowLight At(float km)
        {
            SkyState sky = SkyModel.Evaluate(km, false);
            float facing = SkyModel.SlopeFacing(sky.LightElevation, sky.LightAzimuth);
            return SnowLight.From(Of(sky.Ambient), Of(sky.Equator), Of(sky.LightColor), sky.LightIntensity, facing);
        }

        [Test]
        public void Light_StaysBetweenBlackAndWhite_WithAShadyAndASunnySide()
        {
            for (float km = 0f; km <= 12f; km += 0.5f)
            {
                SnowLight light = At(km);
                for (int c = 0; c < 3; c++)
                {
                    Assert.That(light.Lit[c], Is.InRange(0f, 1f), km + " km");
                    Assert.That(light.Shade[c], Is.InRange(0f, 1f), km + " km");
                }
                Assert.GreaterOrEqual(light.Lit.grayscale, light.Shade.grayscale * 0.98f, km + " km");
                Assert.AreEqual(1f, light.Lit.a);
            }
        }

        [Test]
        public void Midday_IsBrighterThanNight()
        {
            Assert.Greater(At(4.5f).Lit.grayscale, At(10.7f).Lit.grayscale * 2f);
        }

        [Test]
        public void TheSums_AreDoneInLinearLight()
        {
            SnowLight light = SnowLight.From(new Color(0.5f, 0.5f, 0.5f), Color.black, Color.black, 0f, 0f);
            float half = new Color(0.5f, 0f, 0f).linear.r;
            Assert.AreEqual(0.95f * 0.7f * half, light.Lit.r, 1e-4f);
            Assert.AreEqual(0.95f * 0.6f * half, light.Shade.r, 1e-4f);
        }
    }
}
