using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The lights of the night: the stars (SkyStars), the Milky Way (SkyMilkyWay) and the villages far off (SkyVillageLights).
    /// The same every night, well in the picture of a rider going down, gone by day and in a storm, and nothing of it flashes.
    /// </summary>
    [TestFixture]
    public class SkyNightLightsTests
    {
        private static float Elevation(Vec3 d) => MathF.Asin(Math.Max(-1f, Math.Min(1f, d.Y))) * 180f / MathF.PI;

        private static float Azimuth(Vec3 d) => MathF.Atan2(d.X, d.Z) * 180f / MathF.PI;

        private static float Between(Vec3 a, Vec3 b) => MathF.Acos(Math.Max(-1f, Math.Min(1f, Vec3.Dot(a.Normalized(), b.Normalized())))) * 180f / MathF.PI;

        // In the picture of the view behind the rider on the main slope: it looks down the slope, 75 degrees from top to bottom
        private static bool InThePicture(Vec3 d) => Elevation(d) < 24f && Math.Abs(Azimuth(d)) < 45f && SkyStars.Above(d) > 0f;

        private static void AssertSound(SkyMesh mesh, string name)
        {
            Assert.Greater(mesh.Vertices.Length, 0, name);
            Assert.Less(mesh.Vertices.Length, 65000, name);
            Assert.AreEqual(mesh.Vertices.Length, mesh.Alpha.Length, name);
            Assert.AreEqual(mesh.Vertices.Length, mesh.Colors.Length, name);
            Assert.AreEqual(0, mesh.Triangles.Length % 3, name);
            foreach (int i in mesh.Triangles) Assert.That(i, Is.InRange(0, mesh.Vertices.Length - 1), name);
            for (int v = 0; v < mesh.Vertices.Length; v++)
            {
                Assert.AreEqual(1f, mesh.Vertices[v].Length, 0.02f, name);
                Assert.That(mesh.Alpha[v], Is.InRange(0f, 1f), name);
                Assert.That(mesh.Colors[v].R, Is.InRange(0f, 1f), name);
                Assert.That(mesh.Colors[v].G, Is.InRange(0f, 1f), name);
                Assert.That(mesh.Colors[v].B, Is.InRange(0f, 1f), name);
            }
        }

        private static void AssertSame(SkyMesh a, SkyMesh b)
        {
            Assert.AreEqual(a.Vertices.Length, b.Vertices.Length);
            for (int v = 0; v < a.Vertices.Length; v += 7)
            {
                Assert.AreEqual(a.Vertices[v].X, b.Vertices[v].X);
                Assert.AreEqual(a.Alpha[v], b.Alpha[v]);
            }
        }

        #region Stars

        [Test]
        public void Stars_AreTheSameEveryNight_AllOverTheSky_AndWellInThePicture()
        {
            int all = 0, shown = 0, ahead = 0, shining = 0, bright = 0;
            for (int g = 0; g < SkyStars.Groups; g++)
            {
                SkyMesh stars = SkyStars.Build(g, false);
                AssertSound(stars, $"group {g}");
                AssertSame(stars, SkyStars.Build(g, false));

                // A star's points share no triangle with another's: count them by their first
                for (int t = 0; t < stars.Triangles.Length;)
                {
                    int v = stars.Triangles[t];
                    bool shine = t + 7 * 3 < stars.Triangles.Length && stars.Triangles[t + 7 * 3] == v;
                    t += shine ? 24 : 6;
                    Vec3 at = shine ? stars.Vertices[v] : (stars.Vertices[v] + stars.Vertices[v + 2]) * 0.5f;
                    Assert.Greater(SkyStars.Above(at.Normalized()), SkyStars.Lowest - 0.5f, "over the hills");

                    // A speck, not a blob
                    float across = shine ? 2f * Between(stars.Vertices[v], stars.Vertices[v + 1]) : Between(stars.Vertices[v], stars.Vertices[v + 2]);
                    Assert.That(across, Is.InRange(0.1f, shine ? 1.3f : 0.7f), "only the few that shine out have rays");
                    if (stars.Alpha[v] > 0.6f) bright++;
                    all++;
                    if (shine) shining++;
                    if (at.Z > 0f) ahead++;
                    if (InThePicture(at) && stars.Alpha[v] > 0.3f) shown++;
                }
            }

            Assert.AreEqual(SkyStars.Count, all);
            Assert.That(shining, Is.InRange(SkyStars.Count / 40, SkyStars.Count / 10), "a few shine out");
            Assert.Greater(bright, 20, "some stars are bright");
            Assert.Less(bright, all / 2, "most are faint");
            Assert.That(ahead, Is.InRange(all / 3, 2 * all / 3), "spread around the sky");
            Assert.Greater(shown, 70, "a rider who looks where they go sees a sky full of them");
        }

        [Test]
        public void APhone_HasAboutHalfOfTheLights()
        {
            int full = 0, light = 0;
            for (int g = 0; g < SkyStars.Groups; g++)
            {
                full += SkyStars.Build(g, false).Triangles.Length;
                light += SkyStars.Build(g, true).Triangles.Length;
            }
            Assert.LessOrEqual(light, 0.55f * full);
            Assert.LessOrEqual(SkyMilkyWay.Build(true).Triangles.Length, 0.4f * SkyMilkyWay.Build(false).Triangles.Length);
            Assert.Less(SkyMilkyWay.Build(false).Triangles.Length / 3, 17500);
        }

        [Test]
        public void TheGroups_GlimmerSlowly_AndNeverFlash()
        {
            const double Step = 1.0 / 30.0;
            for (int g = 0; g < SkyStars.Groups; g++)
            {
                float was = SkyStars.Twinkle(g, 0.0), lowest = 1f, highest = 0f;
                for (int i = 1; i < 30 * 120; i++)
                {
                    float now = SkyStars.Twinkle(g, i * Step);
                    Assert.That(now, Is.InRange(1f - SkyStars.Glimmer - 1e-4f, 1f + 1e-4f));
                    Assert.Less(Math.Abs(now - was) / Step, 0.25f, "less than a quarter of the light in a second");
                    lowest = Math.Min(lowest, now);
                    highest = Math.Max(highest, now);
                    was = now;
                }
                Assert.Greater(highest - lowest, 0.18f, $"group {g} does glimmer");
            }
            Assert.AreNotEqual(SkyStars.Twinkle(0, 3.0), SkyStars.Twinkle(1, 3.0), "each in its own time");
            Assert.DoesNotThrow(() => SkyStars.Twinkle(-1, 1e7));
        }

        #endregion

        #region The Milky Way

        [Test]
        public void TheMilkyWay_ClimbsOutOfTheMountainsAhead_AndGoesOverTheRider()
        {
            // Along its middle: it comes over the horizon ahead, to the right of the way down, stands in the picture there...
            int inPicture = 0;
            float highest = -90f;
            for (float along = 0f; along <= 200f; along += 1f)
            {
                Vec3 at = SkyMilkyWay.Direction(along, 0f);
                Assert.AreEqual(1f, at.Length, 1e-4f);
                if (InThePicture(at)) inPicture++;
                highest = Math.Max(highest, Elevation(at));
            }
            Assert.Greater(inPicture, 25, "a good piece of it is ahead of a rider who just rides");
            Assert.That(highest, Is.InRange(50f, 80f), "it leans over the sky");
            Assert.Less(SkyMilkyWay.Direction(180f, 0f).Z, 0f, "and comes down behind");

            // ...and clear of the moon, wherever that is while it is up
            for (float km = 10.8f; km <= DayCycle.DayKm - 1.1f; km += 0.2f)
            {
                Vec3 moon = SkyDome.TowardDisc(SkyModel.Evaluate(km, true));
                for (float along = 0f; along < 200f; along += 2f)
                {
                    Assert.Greater(Between(moon, SkyMilkyWay.Direction(along, 0f)), 20f, $"at {km} km, {along} along");
                }
            }
        }

        [Test]
        public void TheMilkyWay_IsBrightInTheMiddle_WithDustInIt_AndGoneAtItsEdges()
        {
            float brightest = 0f, sum = 0f, outside = 0f;
            int dusty = 0, n = 0;
            for (float along = 20f; along <= 90f; along += 1f)
            {
                float best = 0f;
                for (float across = -6f; across <= 6f; across += 0.5f) best = Math.Max(best, SkyMilkyWay.Light(along, across, out _));
                for (float across = -3f; across <= 3f; across += 0.5f)
                {
                    float light = SkyMilkyWay.Light(along, across, out _);
                    sum += light;
                    n++;
                    if (light < 0.5f * best) dusty++;
                }
                brightest = Math.Max(brightest, best);
                outside = Math.Max(outside, Math.Max(SkyMilkyWay.Light(along, SkyMilkyWay.HalfWidth, out _), SkyMilkyWay.Light(along, -SkyMilkyWay.HalfWidth, out _)));
            }
            Assert.Greater(brightest, 0.75f);
            Assert.Greater(sum / n, 0.25f, "it is a bright band");
            Assert.That(dusty / (float)n, Is.InRange(0.10f, 0.65f), "with dark dust in it");
            Assert.AreEqual(0f, outside, 1e-5f);

            SkyMesh mesh = SkyMilkyWay.Build(false);
            AssertSound(mesh, "the band");
            AssertSame(mesh, SkyMilkyWay.Build(false));
            float strongest = 0f;
            for (int v = 0; v < mesh.Vertices.Length; v++)
            {
                if (SkyStars.Above(mesh.Vertices[v].Normalized()) < 1f) Assert.Less(mesh.Alpha[v], 0.03f, "nothing of it under the horizon");
                if (InThePicture(mesh.Vertices[v])) strongest = Math.Max(strongest, mesh.Alpha[v]);
            }
            Assert.Greater(strongest, 0.4f, "bright where the rider looks");
        }

        [Test]
        public void TheNightsLights_AreOutByDay_AndInAStorm()
        {
            var fog = new SkyColor(0.6f, 0.6f, 0.62f);
            SkyState night = SkyModel.Evaluate(11f, true), noon = SkyModel.Evaluate(4.5f, true);
            Assert.AreEqual(1f, SkyMilkyWay.Strength(night, 1f), 1e-5f);
            Assert.AreEqual(1f, SkyVillageLights.Strength(night, 1f), 1e-5f);
            foreach (SkyState sky in new[] { noon, SkyModel.Evaluate(0f, true), SkyModel.Evaluate(8f, true) })
            {
                Assert.AreEqual(0f, SkyMilkyWay.Strength(sky, 1f), 1e-5f);
                Assert.AreEqual(0f, SkyVillageLights.Strength(sky, 1f), 1e-5f);
            }
            Assert.AreEqual(0f, SkyMilkyWay.Strength(SkyDome.Overcast(night, fog, 1f), 0f));
            Assert.AreEqual(0f, SkyVillageLights.Strength(SkyDome.Overcast(night, fog, 1f), 0f));

            float was = 0f, lamps = 0f;
            for (float km = 9f; km <= 11f; km += 0.01f)
            {
                SkyState sky = SkyModel.Evaluate(km, true);
                float way = SkyMilkyWay.Strength(sky, 1f), lit = SkyVillageLights.Strength(sky, 1f);
                Assert.LessOrEqual(way, SkyDome.StarAlpha(sky, 1f) + 1e-5f, "the stars come first");
                Assert.Less(Math.Abs(way - was), 0.06f, $"at {km} km");
                Assert.Less(Math.Abs(lit - lamps), 0.06f, $"at {km} km");
                was = way;
                lamps = lit;
            }
        }

        #endregion

        #region Villages

        [Test]
        public void TheVillages_LieInTheNearForestsHills()
        {
            SkyMesh lamps = SkyVillageLights.Build();
            AssertSound(lamps, "lamps");
            AssertSame(lamps, SkyVillageLights.Build());
            Assert.That(SkyVillageLights.Count, Is.InRange(30, 90));

            int ahead = 0;
            foreach (Vec3 v in lamps.Vertices)
            {
                float azimuth = Azimuth(v), above = Elevation(v) - SkyDome.HorizonTilt(azimuth);
                Assert.That(above, Is.InRange(0f, SkyFoothills.HighestTree), "on the hills, clear of the haze line");
                Assert.Less(above, SkyFoothills.Hill(1, azimuth) + 0.55f, "and not in the sky");
                if (Math.Abs(azimuth) < 45f) ahead++;
            }
            Assert.Greater(ahead, lamps.Vertices.Length / 3, "some where the rider looks");
        }

        #endregion
    }
}
