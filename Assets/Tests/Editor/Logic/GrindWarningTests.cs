using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// No rider comes off a rail out of the blue (GrindTilt's warning): how long they teeter first,
    /// whatever the rail, the speed, the hands and the frame rate do; what steering back in time is
    /// worth; and the beat of what tells them (GrindWarning).
    /// </summary>
    [TestFixture]
    public class GrindWarningTests
    {
        private static readonly Difficulty[] Tilting = { Difficulty.Normal, Difficulty.Hard, Difficulty.Extreme };

        /// <summary>The least warning promised: 0.5 s on Extreme, 0.6 s everywhere else.</summary>
        private static float Promised(Difficulty difficulty) => difficulty == Difficulty.Extreme ? 0.5f : 0.6f;

        // Rides until the fall: seconds between passing HelpFrom for the last time and coming off. -1: still on
        private static float Warned(GrindTilt.Feel feel, int seed, float kmh, float fps, bool dips, int hands, bool bike)
        {
            var random = new Random(seed);
            float Roll() => (float)random.NextDouble();
            var tilt = new GrindTilt();
            tilt.Start(feel, 1f, (Roll() * 2f - 1f) * feel.MostStart, Roll(), Roll(), Roll());
            float dt = 1f / fps, t = 0f, gone = 0f, knot = 8f, since = -1f, wind = Roll() < 0.3f ? 1f : 0f;
            while (t < 30f)
            {
                // Hands off; pushing whichever way comes up, a moment at a time; or fighting it, late and half the time
                float steer = hands == 0 ? 0f : hands == 1 ? Math.Sign(Math.Sin(t * 5f + seed)) : Math.Sin(t * 9f + seed) > 0f ? Math.Sign(tilt.Value) : 0f;
                gone += kmh / 3.6f * dt;
                for (; dips && gone >= knot; knot += 8f) tilt.Kink((Roll() * 2f - 1f) * 8f, (Roll() * 2f - 1f) * 12f);
                bool fell = tilt.Step(steer, kmh, dt, seed % 5 == 0, bike, wind);
                t += dt;
                if (!tilt.Teetering) since = -1f;
                else if (since < 0f) since = t - dt;
                if (fell) return t - since;
            }
            return -1f;
        }

        [Test]
        public void NobodyFalls_WithoutTheWholeWarning()
        {
            foreach (Difficulty difficulty in Tilting)
            {
                GrindTilt.Feel feel = GrindTilt.FeelOf(difficulty);
                Assert.GreaterOrEqual(feel.Warn, Promised(difficulty), difficulty + ": promised");
                int falls = 0;
                foreach (float kmh in new[] { 25f, 55f, 80f, 100f, 120f })
                foreach (float fps in new[] { 20f, 30f, 60f, 144f })
                for (int seed = 0; seed < 72; seed++)
                {
                    float warned = Warned(feel, seed, kmh, fps, seed % 4 != 0, seed % 3, seed % 7 == 0);
                    if (warned < 0f) continue;
                    falls++;
                    Assert.GreaterOrEqual(warned, Promised(difficulty) - 0.001f, $"{difficulty}, {kmh} km/h at {fps} a second, seed {seed}");
                }
                Assert.Greater(falls, 700, difficulty + ": enough falls to go by");
            }
        }

        [Test]
        public void NoFrame_HoweverLong_AndNoBend_HoweverSharp_ThrowsAnUnwarnedRider()
        {
            foreach (Difficulty difficulty in Tilting)
            {
                for (int seed = 0; seed < 50; seed++)
                {
                    var random = new Random(seed);
                    var tilt = new GrindTilt();
                    tilt.Start(GrindTilt.FeelOf(difficulty), 1f, 0.5f, (float)random.NextDouble(), (float)random.NextDouble(), (float)random.NextDouble());
                    tilt.Kink(12f, 12f);
                    tilt.Kink(12f, 12f);
                    int hangs = 0;
                    while (hangs < 40 && !tilt.Step(0f, 120f, 3f, false, false, -1f)) hangs++;
                    // Each frame that hangs is 0.25 s of ride, and no more than 0.1 s of warning
                    Assert.GreaterOrEqual(hangs, (int)(Promised(difficulty) / GrindTilt.WarnAFrame) - 1, difficulty + ", seed " + seed);
                }
            }
        }

        [Test]
        public void SteeringHeldFromTheApproach_DoesNotThrowTheRiderAsTheyLand()
        {
            foreach (Difficulty difficulty in Tilting)
            {
                for (int seed = 0; seed < 64; seed++)
                {
                    var random = new Random(seed);
                    var tilt = new GrindTilt();
                    tilt.Start(GrindTilt.FeelOf(difficulty), 1f, 0f, (float)random.NextDouble(), (float)random.NextDouble(), (float)random.NextDouble());
                    for (int i = 0; i < 36; i++) Assert.IsFalse(tilt.Step(i < 30 ? 1f : 0f, 80f, 1f / 60f, false, false, 0f), difficulty + ", seed " + seed);
                }
            }
        }

        [Test]
        public void AnsweredAtOnce_TheWarningIsNearlyAlwaysEnough_AndMostlyOnExtreme()
        {
            // Hands off till they teeter, a quarter of a second to see it, then the right key until they are back
            foreach (Difficulty difficulty in Tilting)
            {
                int saved = 0;
                const int Rides = 200;
                for (int seed = 0; seed < Rides; seed++)
                {
                    var random = new Random(seed);
                    var tilt = new GrindTilt();
                    tilt.Start(GrindTilt.FeelOf(difficulty), 1f, 0.1f, (float)random.NextDouble(), (float)random.NextDouble(), (float)random.NextDouble());
                    bool fell = false;
                    while (!fell && !tilt.Teetering) fell = tilt.Step(0f, 80f, 1f / 60f, false, false, 0f);
                    for (int i = 0; i < 15 && !fell; i++) fell = tilt.Step(0f, 80f, 1f / 60f, false, false, 0f);
                    for (int i = 0; i < 240 && !fell && tilt.Teetering; i++) fell = tilt.Step(Math.Sign(tilt.Value), 80f, 1f / 60f, false, false, 0f);
                    if (!fell && !tilt.Teetering) saved++;
                }
                Assert.Greater(saved, Rides * (difficulty == Difficulty.Normal ? 0.95f : difficulty == Difficulty.Hard ? 0.85f : 0.65f), difficulty.ToString());
            }
        }

        [Test]
        public void WhatIsLeftOfIt_RunsFromOneToNothing_AndStartsAgainOnceTheyAreBack()
        {
            var tilt = new GrindTilt();
            tilt.Start(GrindTilt.Hard, 1f, 0.5f, 0.1f, 0.1f, 0.1f);
            Assert.IsFalse(tilt.Teetering);
            Assert.AreEqual(1f, tilt.WarnLeft);
            for (int i = 0; i < 200 && !tilt.Teetering; i++) tilt.Step(-1f, 60f, 1f / 60f, false, false, 0f);
            Assert.IsTrue(tilt.Teetering);
            float last = tilt.WarnLeft;
            Assert.Greater(last, 0.9f);
            for (int i = 0; i < 20; i++)
            {
                Assert.IsFalse(tilt.Step(-1f, 60f, 1f / 60f, false, false, 0f));
                Assert.Less(tilt.WarnLeft, last);
                Assert.LessOrEqual(Math.Abs(tilt.Value), GrindTilt.Hard.Edge + 1e-6f, "held short of the fall");
                last = tilt.WarnLeft;
            }
            for (int i = 0; i < 200 && tilt.Teetering; i++) Assert.IsFalse(tilt.Step(1f, 60f, 1f / 60f, false, false, 0f));
            Assert.AreEqual(1f, tilt.WarnLeft, "the next one is a whole one");
        }

        [Test]
        public void EveryDifficulty_HasAFeelOfItsOwn()
        {
            Assert.AreEqual(GrindTilt.Hard.Fresh, GrindTilt.FeelOf(Difficulty.Hard).Fresh);
            Assert.AreEqual(GrindTilt.Extreme.Fresh, GrindTilt.FeelOf(Difficulty.Extreme).Fresh);
            Assert.Greater(GrindTilt.Hard.Wobble, GrindTilt.Normal.Wobble);
            Assert.Greater(GrindTilt.Extreme.Wobble, GrindTilt.Hard.Wobble);
        }

        [Test]
        public void TheKnocks_StartAtOnce_AndComeFaster()
        {
            var warning = new GrindWarning();
            Assert.IsFalse(warning.Step(false, 1f, 0.1f));
            Assert.IsTrue(warning.Step(true, 1f, 0.016f), "at once");
            Assert.IsFalse(warning.Step(true, 1f, 0.016f));
            int knocks = 1;
            for (int i = 1; i <= 60; i++)
            {
                if (warning.Step(true, 1f - i / 60f, 0.01f)) knocks++;
            }
            Assert.That(knocks, Is.InRange(4, 6), "in the 0.6 s of a warning");
            Assert.AreEqual(1f / GrindWarning.SlowKnocks, GrindWarning.KnockGap(1f), 1e-5f);
            Assert.AreEqual(1f / GrindWarning.FastKnocks, GrindWarning.KnockGap(0f), 1e-5f);

            // One that flickers is not a drum roll
            warning.Reset();
            knocks = 0;
            for (int i = 0; i < 60; i++) if (warning.Step(i % 2 == 0, 1f, 1f / 60f)) knocks++;
            Assert.LessOrEqual(knocks, 6);
        }

        [Test]
        public void TheMeter_IsLitFirst_AndFlashesSlowlyEnoughToSee()
        {
            Assert.IsTrue(GrindWarning.Lit(0f));
            int changes = 0;
            for (int i = 1; i < 600; i++) if (GrindWarning.Lit(i / 600f) != GrindWarning.Lit((i - 1) / 600f)) changes++;
            Assert.AreEqual((int)(GrindWarning.Flashes * 2f), changes, 1);
            Assert.LessOrEqual(GrindWarning.Flashes, 3f, "no more than three times a second");
            Assert.AreEqual(100f / 3.6f * GrindWarning.BendNotice, GrindWarning.NoticeMetres(100f), 1e-3f);
        }
    }
}
