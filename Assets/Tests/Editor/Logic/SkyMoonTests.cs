using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The moon's face (SkyMoon): full on the first night, never less than half, with plains and craters and a halo that fades out.</summary>
    [TestFixture]
    public class SkyMoonTests
    {
        private static float Light(SkyColor c) => 0.2126f * c.R + 0.7152f * c.G + 0.0722f * c.B;

        // The share of the face that is lit, by area, on a night
        private static float LitShare(int night, out float leftLight, out float rightLight)
        {
            SkyMesh moon = SkyMoon.Build();
            var colors = new SkyColor[moon.Vertices.Length];
            var alphas = new float[moon.Vertices.Length];
            SkyMoon.Paint(night, moon, colors, alphas);
            float lit = 0f, all = 0f;
            leftLight = rightLight = 0f;
            for (int t = 0; t < moon.Triangles.Length; t += 3)
            {
                int a = moon.Triangles[t], b = moon.Triangles[t + 1], c = moon.Triangles[t + 2];
                Vec3 middle = (moon.Vertices[a] + moon.Vertices[b] + moon.Vertices[c]) * (1f / 3f);
                if (middle.X * middle.X + middle.Y * middle.Y > 1f) continue;
                float area = Vec3.Cross(moon.Vertices[b] - moon.Vertices[a], moon.Vertices[c] - moon.Vertices[a]).Length;
                float light = (Light(colors[a]) + Light(colors[b]) + Light(colors[c])) / 3f;
                all += area;
                if (light > 0.4f) lit += area;
                if (middle.X < 0f) leftLight += area * light;
                else rightLight += area * light;
            }
            return lit / all;
        }

        [Test]
        public void TheFirstNight_HasAFullMoon_AndNoNightLessThanHalfOfOne()
        {
            Assert.AreEqual(1f, SkyMoon.Lit(1));
            Assert.AreEqual(1f, SkyMoon.Lit(1 + SkyMoon.Nights), "full again");
            Assert.Greater(LitShare(1, out _, out _), 0.97f, "to its very edge");

            float least = 1f;
            for (int night = 1; night <= 3 * SkyMoon.Nights; night++)
            {
                float lit = SkyMoon.Lit(night);
                Assert.That(lit, Is.InRange(0.5f, 1f), $"night {night}");
                Assert.AreEqual(lit, LitShare(night, out float left, out float right), 0.09f, $"night {night}: as much as it says");
                if (lit < 0.95f) Assert.AreEqual(SkyMoon.Grows(night), right > left, $"night {night}: the lit side");
                least = Math.Min(least, lit);
                if (night > 1) Assert.LessOrEqual(Math.Abs(lit - SkyMoon.Lit(night - 1)), 0.21f, $"night {night}: a little a night");
            }
            Assert.AreEqual(0.5f, least);
            Assert.DoesNotThrow(() => SkyMoon.Lit(-5));
        }

        [Test]
        public void TheMesh_IsAFaceAndAHalo()
        {
            SkyMesh moon = SkyMoon.Build();
            Assert.AreEqual(SkyMoon.VertexCount, moon.Vertices.Length);
            Assert.Less(moon.Triangles.Length / 3, 2000);
            foreach (int i in moon.Triangles) Assert.That(i, Is.InRange(0, moon.Vertices.Length - 1));

            for (int night = 1; night <= SkyMoon.Nights; night++)
            {
                SkyMoon.Paint(night, moon, moon.Colors, moon.Alpha);
                for (int v = 0; v < moon.Vertices.Length; v++)
                {
                    Vec3 at = moon.Vertices[v];
                    float radius = MathF.Sqrt(at.X * at.X + at.Y * at.Y);
                    Assert.AreEqual(1f, at.Z, 1e-6f);
                    Assert.That(moon.Alpha[v], Is.InRange(0f, 1f));
                    if (radius <= 1.0001f) Assert.AreEqual(1f, moon.Alpha[v], "no star shines through the moon, not through its dark part either");
                    else Assert.Less(moon.Alpha[v], 0.45f);
                    if (radius > SkyMoon.HaloRadius - 1e-3f) Assert.AreEqual(0f, moon.Alpha[v]);
                }
            }
        }

        [Test]
        public void TheFace_HasDarkPlainsAndBrightCraters()
        {
            float dark = 0f, bright = 0f, all = 0f;
            for (float x = -0.95f; x < 1f; x += 0.05f)
            {
                for (float y = -0.95f; y < 1f; y += 0.05f)
                {
                    if (x * x + y * y > 0.95f) continue;
                    float light = Light(SkyMoon.Ground(x, y));
                    Assert.That(light, Is.InRange(0.5f, 1f));
                    all++;
                    if (light < 0.78f) dark++;
                    else if (light > 0.95f) bright++;
                }
            }
            Assert.That(dark / all, Is.InRange(0.15f, 0.45f), "the plains");
            Assert.Greater(bright / all, 0.35f, "the highlands");
        }

        [Test]
        public void ItComesUpGolden_AndPales()
        {
            SkyColor low = SkyMoon.Tint(-8f), high = SkyMoon.Tint(20f);
            Assert.Greater(low.R, low.B + 0.4f);
            Assert.GreaterOrEqual(high.B, high.R);
            SkyColor was = SkyMoon.Tint(-20f);
            for (float e = -20f; e <= 25f; e += 0.5f)
            {
                SkyColor now = SkyMoon.Tint(e);
                Assert.Less(Math.Abs(now.B - was.B), 0.05f, $"{e} degrees");
                Assert.GreaterOrEqual(now.B, was.B - 1e-5f, $"{e} degrees");
                was = now;
            }
            Assert.Less(SkyMoon.Radius, 2.6f, "a little smaller than the sun");
        }
    }
}
