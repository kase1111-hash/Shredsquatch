using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The rules of what a rider meets in the resort: the drag and the steam of the hot springs, and the little folding signs.</summary>
    [TestFixture]
    public class ResortPlayTests
    {
        // A board straight through a spring's 12 m, the slope's pull left out: km/h in, km/h out
        private static float Through(float kmh, float dt)
        {
            float speed = kmh / 3.6f, went = 0f;
            for (int i = 0; i < 100000 && went < HotSpringLayout.Length; i++)
            {
                speed = HotSpringRules.Speed(speed, dt);
                went += speed * dt;
            }
            return speed * 3.6f;
        }

        [TestCase(120f, 80f, 112f)]
        [TestCase(80f, 45f, 72f)]
        [TestCase(50f, 28f, 45f)]
        public void ASpring_TakesSpeedFromABoard(float kmh, float least, float most)
        {
            float after = Through(kmh, 1f / 60f);
            Assert.That(after, Is.InRange(least, most), kmh + " km/h in, " + after + " out");
        }

        [Test]
        public void TheWater_NeverSlowsBelowItsFloor_AndTheFrameRateIsNoMatter()
        {
            for (float kmh = 0f; kmh <= 180f; kmh += 5f)
            {
                float speed = kmh / 3.6f;
                for (int i = 0; i < 600; i++) speed = HotSpringRules.Speed(speed, 1f / 30f);
                Assert.GreaterOrEqual(speed * 3.6f, Math.Min(kmh, HotSpringRules.FloorKmh) - 0.01f, "from " + kmh);
                Assert.LessOrEqual(speed * 3.6f, kmh + 0.01f);
                Assert.AreEqual(HotSpringRules.Speed(kmh / 3.6f, 0.1f),
                    HotSpringRules.Speed(HotSpringRules.Speed(kmh / 3.6f, 0.05f), 0.05f), 1e-3f);
            }
            Assert.AreEqual(20f, HotSpringRules.Speed(20f, 0f), "no time, no drag");
            Assert.AreEqual(20f, HotSpringRules.Speed(20f, float.NaN));
            Assert.GreaterOrEqual(HotSpringRules.TopScale, BoardSpeed.ClampSource(0f), "a scale the board takes as it is");
        }

        [Test]
        public void TheSplash_GrowsWithTheSpeed()
        {
            float last = 0f;
            for (float kmh = 0f; kmh <= 200f; kmh += 10f)
            {
                float splash = HotSpringRules.Splash(kmh);
                Assert.That(splash, Is.InRange(0.25f, 1f));
                Assert.GreaterOrEqual(splash, last);
                last = splash;
            }
        }

        [Test]
        public void TheSteam_StaysOverItsSpring_AndFitsWithTheSmoke()
        {
            var mesh = new SoftMesh(Math.Max(ChimneySmokeRules.Vertices, HotSpringSteam.Vertices), Math.Max(ChimneySmokeRules.Indices, HotSpringSteam.Indices));
            var eye = new SoftEye { Position = new Vec3(0f, 4f, -30f), Right = new Vec3(1f, 0f, 0f), Up = Vec3.Up, Forward = new Vec3(0f, 0f, 1f), TanHalfFov = 0.6f, Aspect = 1.7f };
            for (int i = 0; i < ChimneySmokeRules.Most; i++) HotSpringSteam.Draw(mesh, eye, Vec3.Zero, 5000.3f, 7 + i, 0f, 0.4f, 1f);
            Assert.That(mesh.VertexCount, Is.InRange(ChimneySmokeRules.Most * 20, HotSpringSteam.Vertices), "some puffs may be too thin to draw");
            for (int i = 0; i < mesh.VertexCount; i++)
            {
                SoftVertex v = mesh.Vertices[i];
                Assert.That(Math.Abs(v.X) < 8f && Math.Abs(v.Z) < 9f && v.Y > -2.5f && v.Y < 8.5f, "a puff at " + v.X + ", " + v.Y + ", " + v.Z);
                Assert.LessOrEqual(v.A, HotSpringSteam.Strength);
            }

            mesh.Clear();
            HotSpringSteam.Draw(mesh, eye, Vec3.Zero, 3f, 1, 0f, 1f, 0f);
            Assert.AreEqual(0, mesh.VertexCount, "too far off for any");
        }

        [Test]
        public void ASign_IsRunInto_FromAnyWay_AndNotPassedThroughAtSpeed()
        {
            Assert.IsTrue(FoldingSignRules.Hits(0f, -0.9f, 0f, 0.9f), "straight at it, over it within a frame");
            Assert.IsTrue(FoldingSignRules.Hits(0f, 0f, 0f, 0f), "standing in it");
            Assert.IsTrue(FoldingSignRules.Hits(-3f, 0f, 3f, 0f), "from the side");
            Assert.IsFalse(FoldingSignRules.Hits(0f, -3f, 0f, -0.7f), "not there yet");
            Assert.IsFalse(FoldingSignRules.Hits(1f, -3f, 1f, 3f), "past it");
            Assert.IsFalse(FoldingSignRules.Hits(-1.5f, -1.2f, -0.2f, 3f), "slantwise past its corner");
        }

        [Test]
        public void TheRoomBesideASign_IsFourMetres_ForARiderToo()
        {
            const double half = ResortLayout.SignHalf + FoldingSignRules.RiderHalf;
            double beside = Math.Max(ResortLayout.HouseD - ResortLayout.SignNearTo, ResortLayout.SignFarFrom - ResortLayout.KerbD) - half;
            Assert.GreaterOrEqual(beside, 4.0, "a rider's middle has this much to choose from");
        }

        [Test]
        public void ASign_FoldsFlat_AndStaysSo()
        {
            FoldingSignRules.Fall(0f, out float over, out float fold, out float hop);
            Assert.AreEqual(0f, over, 1e-5f);
            Assert.AreEqual(1f, fold, 1e-5f);
            Assert.AreEqual(0f, hop, 1e-5f);
            for (float t = 0f; t < 1f; t += 0.01f)
            {
                FoldingSignRules.Fall(t, out over, out fold, out hop);
                Assert.That(over, Is.InRange(0f, 1f));
                Assert.That(fold, Is.InRange(FoldingSignRules.Folded - 1e-4f, 1f));
                Assert.That(hop, Is.InRange(-1e-4f, 1.0001f));
            }
            Assert.AreEqual(1f, over, 1e-4f, "flat");
            Assert.AreEqual(0f, hop, 1e-4f, "on the snow");
            Assert.AreEqual(FoldingSignRules.Folded, fold, 1e-4f);
            Assert.Greater(FoldingSignRules.Flies(120f), FoldingSignRules.Flies(20f));
            Assert.Less(FoldingSignRules.Flies(500f), 4f, "it does not leave the street");
        }

        [Test]
        public void TheSignsNearARider_AreSoFewThatTheNearestTwoSecondsAlwaysStand()
        {
            foreach (int seed in new[] { 1, 42, 777 })
            {
                var near = new List<ResortSign>();
                for (double v = 80; v < 700; v += 7)
                {
                    foreach (double x in new[] { -60.0, 0.0, 11.0, 30.0 })
                    {
                        near.Clear();
                        double z = ResortLayout.Start(0) + v;
                        // Within 70 m whichever way: what LightMost bodies have to do for
                        ResortLayout.SignsInRect(seed, x - FoldingSignRules.Beside, z - FoldingSignRules.Behind, x + FoldingSignRules.Beside, z + 70, near);
                        near.RemoveAll(s => (s.X - x) * (s.X - x) + (s.Z - z) * (s.Z - z) > 70 * 70);
                        Assert.LessOrEqual(near.Count, FoldingSignRules.LightMost + 4, "seed " + seed + " at " + v);
                        near.RemoveAll(s => Math.Abs(s.X - x) > 25);
                        Assert.LessOrEqual(near.Count, FoldingSignRules.LightMost);
                    }
                }
            }
            Assert.Greater(FoldingSignRules.WreckKmh, FoldingSignRules.BumpKeepKmh);
            Assert.AreEqual(Constants.Speed.CrashThreshold, FoldingSignRules.WreckKmh);
        }
    }
}
