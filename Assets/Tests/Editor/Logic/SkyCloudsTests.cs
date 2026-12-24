using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The clouds (SkyClouds): a few, on the sky and facing the rider, over the foothills and inside the picture wherever
    /// they drift; more of them while the sun is low; coloured by the hour, dim at night, gone in a storm.
    /// </summary>
    [TestFixture]
    public class SkyCloudsTests
    {
        private static readonly float[] SampleKm = { 0f, 1f, 2.5f, 4.5f, 6.5f, 8f, 9.2f, 9.9f, 10.2f, 11.5f, DayCycle.DayKm - 0.4f, DayCycle.DayKm + 0.2f, DayCycle.DayKm + 5f };

        private static float Above(Vec3 d)
        {
            float elevation = MathF.Asin(Math.Clamp(d.Y, -1f, 1f)) * 180f / MathF.PI;
            return elevation - SkyDome.HorizonTilt(MathF.Atan2(d.X, d.Z) * 180f / MathF.PI);
        }

        private static float Wrap(float degrees)
        {
            degrees %= 360f;
            return degrees > 180f ? degrees - 360f : degrees < -180f ? degrees + 360f : degrees;
        }

        private static float Light(SkyColor c) => 0.2126f * c.R + 0.7152f * c.G + 0.0722f * c.B;

        private static void Color(SkyMesh mesh, SkyState sky, float clear, float turn, out SkyColor[] colors, out float[] alphas)
        {
            colors = new SkyColor[mesh.Vertices.Length];
            alphas = new float[mesh.Vertices.Length];
            SkyClouds.ColorClouds(mesh, sky, clear, turn, 4.4f, colors, alphas);
        }

        [Test]
        public void Clouds_StandOnTheSky_FaceIn_AndAreCheap()
        {
            SkyMesh mesh = SkyClouds.Build();
            Assert.That(SkyClouds.Count, Is.InRange(5, 12));
            Assert.AreEqual(SkyClouds.Puffs * SkyClouds.PuffVertices, mesh.Vertices.Length);
            Assert.AreEqual(mesh.Vertices.Length, mesh.Alpha.Length);
            Assert.LessOrEqual(mesh.Vertices.Length, 1600);
            Assert.LessOrEqual(mesh.Triangles.Length / 3, 2300);

            foreach (Vec3 v in mesh.Vertices) Assert.AreEqual(1f, v.Length, 1e-4f);
            for (int t = 0; t < mesh.Triangles.Length; t += 3)
            {
                Vec3 a = mesh.Vertices[mesh.Triangles[t]], b = mesh.Vertices[mesh.Triangles[t + 1]], c = mesh.Vertices[mesh.Triangles[t + 2]];
                Assert.Less(Vec3.Dot(Vec3.Cross(b - a, c - a), a), 0f, $"triangle {t / 3} faces away");
            }
        }

        [Test]
        public void Clouds_StayOverTheHills_AndInThePicture_HoweverFarTheyDrift()
        {
            SkyMesh mesh = SkyClouds.Build();
            for (float turn = 0f; turn < 360f; turn += 15f)
            {
                foreach (Vec3 v in mesh.Vertices)
                {
                    Assert.That(Above(SkyClouds.Turned(v, turn)), Is.InRange(SkyClouds.Lowest, SkyClouds.Highest), $"turned {turn}");
                }
            }
            for (int a = 0; a < 360; a++) Assert.Less(SkyFoothills.Crest(a), SkyClouds.Lowest);
        }

        [Test]
        public void HalfOfThem_AreAhead_AndNoneIsOverTheSunAtTheStart()
        {
            float sun = SkyModel.Evaluate(0f, false).LightAzimuth + 180f;
            int ahead = 0;
            for (int i = 0; i < SkyClouds.Count; i++)
            {
                if (Math.Abs(Wrap(SkyClouds.Azimuth(i))) < 80f) ahead++;
                Assert.Greater(Math.Abs(Wrap(SkyClouds.Azimuth(i) - sun)), SkyClouds.Width(i) * 0.6f + 6f, $"cloud {i}");
            }
            Assert.GreaterOrEqual(ahead, 5);
        }

        [Test]
        public void MoreAreOut_WhileTheSunIsLow()
        {
            float Count(float km)
            {
                SkyState sky = SkyModel.Evaluate(km, true);
                float sum = 0f;
                for (int i = 0; i < SkyClouds.Count; i++) sum += SkyClouds.Out(i, sky);
                return sum;
            }
            Assert.Greater(Count(0f), 8f, "dawn");
            Assert.Greater(Count(8.5f), 8f, "dusk");
            Assert.That(Count(4.5f), Is.InRange(2.5f, 5f), "midday");
            Assert.That(Count(11.5f), Is.InRange(2.5f, 6f), "night");
        }

        [Test]
        public void Colours_AreColours_AtEveryHour_WithBrighterCrowns()
        {
            SkyMesh mesh = SkyClouds.Build();
            foreach (float km in SampleKm)
            {
                SkyState sky = SkyModel.Evaluate(km, true);
                Color(mesh, sky, 1f, 40f, out SkyColor[] colors, out float[] alphas);
                for (int i = 0; i < colors.Length; i++)
                {
                    Assert.That(colors[i].R, Is.InRange(0f, 1f), $"{km} km");
                    Assert.That(colors[i].G, Is.InRange(0f, 1f), $"{km} km");
                    Assert.That(colors[i].B, Is.InRange(0f, 1f), $"{km} km");
                    Assert.That(alphas[i], Is.InRange(0f, 1f), $"{km} km");
                    if (mesh.Alpha[i] == 0f) Assert.AreEqual(0f, alphas[i], "the rim is soft");
                }
                Assert.Greater(Light(SkyClouds.Crown(sky)), Light(SkyClouds.Underside(sky)) - 0.02f, $"{km} km");
            }

            SkyColor noon = SkyClouds.Crown(SkyModel.Evaluate(4.5f, true)), dusk = SkyClouds.Crown(SkyModel.Evaluate(9f, true)), night = SkyClouds.Crown(SkyModel.Evaluate(11.5f, true));
            Assert.Greater(Math.Min(noon.R, Math.Min(noon.G, noon.B)), 0.85f, "white at midday");
            Assert.Greater(dusk.R, dusk.G + 0.15f, "warm at dusk");
            Assert.Less(Light(night), 0.45f, "dark at night");
        }

        [Test]
        public void AStorm_HasNone_AndANight_HasThemDim()
        {
            SkyMesh mesh = SkyClouds.Build();
            SkyState day = SkyModel.Evaluate(4.5f, true), night = SkyModel.Evaluate(11.5f, true);
            Assert.AreEqual(0f, SkyClouds.Strength(day, 0f));
            Assert.AreEqual(1f, SkyClouds.Strength(day, 1f));
            Assert.AreEqual(SkyClouds.NightStrength, SkyClouds.Strength(night, 1f), 0.01f);

            Color(mesh, day, 0f, 0f, out _, out float[] alphas);
            foreach (float alpha in alphas) Assert.AreEqual(0f, alpha);
        }

        // A cloud that is only just there is the colour of the sky behind it
        [Test]
        public void AFaintCloud_IsNearlyTheSky()
        {
            SkyMesh mesh = SkyClouds.Build();
            SkyState sky = SkyModel.Evaluate(4.5f, true);
            Color(mesh, sky, 0.02f, 0f, out SkyColor[] colors, out float[] alphas);
            for (int i = 0; i < colors.Length; i++)
            {
                if (alphas[i] <= 0f) continue;
                SkyColor behind = SkyDome.Gradient(sky, Above(mesh.Vertices[i]));
                Assert.AreEqual(behind.R, colors[i].R, 0.09f);
                Assert.AreEqual(behind.B, colors[i].B, 0.09f);
            }
        }

        [Test]
        public void TheyDrift_FasterInAGale_AndItsWay_AndStandStillInAPause()
        {
            Assert.AreEqual(5f, SkyClouds.Turn(5f, 0f, 20f));
            Assert.AreEqual(5f + 10f * SkyClouds.Drift, SkyClouds.Turn(5f, 10f, 0f), 1e-4f);
            Assert.AreEqual(5f + 10f * SkyClouds.GaleDrift, SkyClouds.Turn(5f, 10f, 20f), 1e-4f);
            Assert.AreEqual(5f - 10f * SkyClouds.GaleDrift, SkyClouds.Turn(5f, 10f, -20f), 1e-4f);
            Assert.AreEqual(1f, SkyClouds.Turn(359f, 20f, 0f) - 1f, 0.01f);
        }
    }
}
