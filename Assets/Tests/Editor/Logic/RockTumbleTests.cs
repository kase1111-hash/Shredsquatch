using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Modes;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// How a rolling rock turns (RockTumble): forward along its way, over its own corners, never through the
    /// snow and never far off it, at a spin the eye can follow.
    /// </summary>
    [TestFixture]
    public class RockTumbleTests
    {
        private const float Dt = 1f / 60f;

        // The snow of a slope that falls 0.42 a metre down +z
        private static readonly Vec3 Slope = new Vec3(0f, 1f, 0.42f).Normalized();

        // The lowest corner of the drawn rock over the slope through the snow under its middle (m, square to it)
        private static float Clear(in RockTumble t, ArtModel model, float radius, Vec3 normal)
        {
            float least = float.MaxValue;
            foreach (ArtPart part in model.Parts)
            {
                foreach (Vec3 p in part.Vertices)
                {
                    Vec3 at = t.Outside(p * radius) + new Vec3(0f, t.Height, 0f);
                    least = Math.Min(least, Vec3.Dot(at, normal));
                }
            }
            return least;
        }

        [Test]
        public void ARock_StandsOnItsCorners_AndNeverSinksIn()
        {
            foreach (Vec3 normal in new[] { Vec3.Up, Slope })
            {
                for (int variant = 0; variant < RollingRockArt.Variants; variant++)
                {
                    foreach (float radius in new[] { 0.4f, 1f, 2f })
                    {
                        bool small = radius < 0.8f;
                        ArtModel model = RollingRockArt.Build(variant, small, RockTone.Pale);
                        var t = new RockTumble();
                        t.Begin(variant * 7 + 3, 0f, 12f);
                        float most = 0f;
                        int down = 0;
                        for (int step = 0; step < 600; step++)
                        {
                            t.Step(Dt, variant, small, radius, 1f, 12f, normal, false);
                            float clear = Clear(t, model, radius, normal);
                            Assert.Greater(clear, -0.01f * radius, $"rock {variant} of {radius} m sinks in at step {step}");
                            most = Math.Max(most, clear);
                            if (clear < 0.01f * radius) down++;
                        }
                        Assert.Less(most, 0.31f * radius, $"rock {variant} of {radius} m flies");
                        Assert.Greater(down, 60, $"rock {variant} of {radius} m is on the snow a good part of the time");
                    }
                }
            }
        }

        [Test]
        public void ARock_RollsForward_AtItsOwnPaceUpToTheCap()
        {
            foreach ((float speed, float radius) in new[] { (6f, 1.5f), (12f, 2f), (12f, 0.4f), (50f, 1.4f) })
            {
                var t = new RockTumble();
                t.Begin(9, 0f, speed);
                float turned = 0f;
                for (int step = 0; step < 120; step++)
                {
                    // Its top goes forward: a corner straight up now is ahead of the middle a moment later
                    Vec3 top = t.Inside(Vec3.Up);
                    t.Step(Dt, 0, false, radius, 0f, speed, Vec3.Up, false);
                    Vec3 after = t.Outside(top);
                    Assert.Greater(after.Z, 0f);
                    turned += (float)Math.Acos(Math.Min(1f, after.Y));
                }
                float rolled = Math.Min(speed / radius, RockTumble.MaxSpin) * 120 * Dt;
                Assert.That(turned, Is.InRange(0.9f * rolled, 1.05f * rolled), $"{speed} m/s, {radius} m");
                Assert.AreEqual(1f, t.X * t.X + t.Y * t.Y + t.Z * t.Z + t.W * t.W, 1e-4f);
            }
        }

        [Test]
        public void ARockThatFalls_LandsWithABound()
        {
            var t = new RockTumble();
            t.Begin(4, 1f, 12f);
            for (int step = 0; step < 60; step++) t.Step(Dt, 2, false, 1.5f, 4f, 12f, Slope, true);
            Assert.AreEqual(1.5f, t.Height, 1e-4f, "its middle a radius over the height it falls from");

            t.Throw(2.5f);
            float most = 0f;
            for (int step = 0; step < 60; step++)
            {
                t.Step(Dt, 2, false, 1.5f, 0f, 12f, Slope, false);
                most = Math.Max(most, t.Height);
            }
            Assert.That(most, Is.InRange(1.7f, 2.4f), "a bound");
            t.Step(0f, 2, false, 1.5f, 0f, 12f, Slope, false);
            Assert.IsFalse(float.IsNaN(t.Height));
        }

        [Test]
        public void ItsLongAxis_LiesAcrossItsWay()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var t = new RockTumble();
                t.Begin(seed, 5f, 12f);
                Vec3 axis = t.Outside(new Vec3(1f, 0f, 0f));
                Vec3 way = new Vec3(5f, 0f, 12f).Normalized();
                Assert.Less(Math.Abs(Vec3.Dot(axis, way)), 0.26f, $"seed {seed}");
                Assert.Less(Math.Abs(axis.Y), 0.01f, $"seed {seed}");
            }
        }
    }
}
