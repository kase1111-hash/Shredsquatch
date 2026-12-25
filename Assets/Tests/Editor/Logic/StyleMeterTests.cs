using System;
using NUnit.Framework;
using Shredsquatch.Player;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The SMOOTH bonus (StyleMeter): turning for most of a jump, in one go. The players here spin by key, stick
    /// and mouse at four frame rates, and flip with the game's own flips.
    /// </summary>
    [TestFixture]
    public class StyleMeterTests
    {
        private static readonly float[] FrameRates = { 30f, 60f, 144f, 240f };

        private struct Air
        {
            public StyleMeter Meter;
            public float Seconds, Yaw, RodeoYaw;
            public int Flips;

            public bool Smooth => Meter.Smooth(Seconds, Flips, SpinRules.PaidTier(Yaw - RodeoYaw, Seconds), LandingGrade.Stomp);
            public override string ToString() => $"{Seconds} s: share {Meter.ShareOf(Seconds):F2}, breaks {Meter.Breaks}, yaw {Yaw:F0}, flips {Flips}";
        }

        /// <summary>An air: stick, push and rodeo say what is held at a time (s) and a yaw (degrees). help: Easy takes over for the last moments.</summary>
        private static Air Fly(float seconds, float fps, Func<float, float, float> stick, Func<float, int> push = null, Func<float, int> rodeo = null,
            bool help = false, float spinRate = SpinRules.SpinRate, float flipRate = FlipRules.FlipRate)
        {
            var air = new Air { Seconds = seconds };
            var flip = new FlipState();
            float dt = 1f / fps;
            for (int i = 0; i * dt < seconds - 1e-4f; i++)
            {
                float t = i * dt;
                if (help && seconds - t <= LandingSettle.Seconds)
                {
                    air.Meter.Rest(dt);
                    continue;
                }
                float pitch = flip.Pitch;
                float yaw = FlipRules.Step(ref flip, push != null ? push(t) : 0, rodeo != null ? rodeo(t) : 0, air.Yaw, dt, flipRate);
                float held = stick(t, air.Yaw);
                if (!(flip.IsRodeo && flip.Turning) && Math.Abs(held) > SpinRules.DeadZone) yaw += held * spinRate * dt;
                air.Yaw += yaw;
                air.Meter.Feed(dt, yaw, flip.Pitch - pitch, spinRate, flipRate);
            }
            air.RodeoYaw = flip.RodeoYaw;
            air.Flips = FlipRules.Flips(flip.Pitch);
            return air;
        }

        private static float Nothing(float t, float yaw) => 0f;

        // A key held from 0.1 s until so many degrees are done
        private static Func<float, float, float> Key(float degrees) => (t, yaw) => t >= 0.099f && yaw < degrees - 2f ? 1f : 0f;

        [Test]
        public void AKeyHeldForTheBiggestSpinThatFits_IsSmooth()
        {
            foreach (float fps in FrameRates)
            {
                foreach (float seconds in new[] { 0.85f, 1f, 1.2f, 1.3f, 1.5f, 1.7f, 2f, 2.2f, 2.5f, 3f, 3.5f })
                {
                    int halves = (int)Math.Floor((seconds - 0.1f) * SpinRules.SpinRate / 180f);
                    Air air = Fly(seconds, fps, Key(halves * 180f));
                    Assert.IsTrue(air.Smooth, fps + " fps, " + air);
                }
            }
        }

        [Test]
        public void ASpinDoneEarlyInABigJump_IsNot()
        {
            foreach (float fps in FrameRates)
            {
                foreach ((float seconds, float degrees) in new[] { (1.6f, 180f), (2.6f, 360f), (2.6f, 180f), (3.6f, 540f) })
                {
                    Air air = Fly(seconds, fps, Key(degrees));
                    Assert.IsFalse(air.Smooth, fps + " fps, " + air);
                    Assert.AreEqual(0, air.Meter.Breaks, "it only stopped too soon");
                }
            }
        }

        [Test]
        public void ARestInTheMiddle_AndTurningBack_AreBreaks()
        {
            foreach (float fps in FrameRates)
            {
                foreach (float seconds in new[] { 1.6f, 2f, 2.5f, 3.2f })
                {
                    Air rest = Fly(seconds, fps, (t, yaw) => (t >= 0.1f && t < 0.767f) || t >= 1.067f ? 1f : 0f);
                    Assert.IsFalse(rest.Smooth, "stop and go at " + fps + " fps, " + rest);
                    Assert.GreaterOrEqual(rest.Meter.Breaks, 1);
                    Air wiggle = Fly(seconds, fps, (t, yaw) => Math.Sign(Math.Sin(t * 6f)));
                    Assert.IsFalse(wiggle.Meter.Flows(seconds), "left and right at " + fps + " fps, " + wiggle);
                    Assert.Greater(wiggle.Meter.ShareOf(seconds), StyleMeter.LeastShare, "the share alone would not tell");
                }
            }
        }

        [Test]
        public void EveryHand_CanBeSmooth()
        {
            foreach (float fps in FrameRates)
            {
                foreach (float seconds in new[] { 1f, 1.6f, 2.5f })
                {
                    // A stick eased to fill the air, and not quite steady
                    float goal = (float)Math.Floor((seconds - 0.1f) * SpinRules.SpinRate / 180f) * 180f;
                    float rate = Math.Min(1f, goal / (seconds - 0.15f) / SpinRules.SpinRate);
                    Assert.IsTrue(Fly(seconds, fps, (t, yaw) => t < 0.1f ? 0f : rate * (1f + 0.1f * (float)Math.Sin(t * 17f))).Smooth, "stick " + seconds);

                    // A mouse moved steadily: it comes in lumps of 8 ms with a shaky hand
                    float moved = 0f, carried = 0f;
                    var hand = new Random(5);
                    Air mouse = Fly(seconds, fps, (t, yaw) =>
                    {
                        float pixels = 0f;
                        for (; moved <= t; moved += 0.008f) pixels += 900f * 0.008f * (1f + 0.6f * ((float)hand.NextDouble() - 0.5f));
                        return MouseSpin.Take(ref carried, pixels, 1f / fps);
                    });
                    Assert.IsTrue(mouse.Smooth, "mouse at " + fps + " fps, " + mouse);

                    // Quick taps are the keyboard's way to turn slowly
                    Air taps = Fly(seconds, fps, (t, yaw) => ((int)(t / 0.1f + 0.01f) & 1) == 1 ? 1f : 0f);
                    Assert.IsTrue(taps.Meter.Flows(seconds), "taps at " + fps + " fps, " + taps);
                }
            }
        }

        [Test]
        public void SquaringUpAtTheEnd_IsNoBreak()
        {
            foreach (float fps in FrameRates)
            {
                // A 360 spun past, brought back over the last quarter of a second; and the same with half a second to go
                Air end = Fly(1.75f, fps, (t, yaw) => t < 1.5f ? 1f : -0.6f);
                Assert.IsTrue(end.Meter.Flows(1.75f), fps + " fps, " + end);
                Air early = Fly(1.75f, fps, (t, yaw) => t < 1.2f ? 1f : -0.6f);
                Assert.IsFalse(early.Meter.Flows(1.75f), fps + " fps, " + early);
            }
        }

        [Test]
        public void AFlipAlone_EarnsNothingExtra_TwoOrASpinBesideItDo()
        {
            Func<float, int> tap = t => t >= 0.1f && t < 0.2f ? 1 : 0;
            foreach (float fps in FrameRates)
            {
                Air one = Fly(1.45f, fps, Nothing, tap);
                Assert.AreEqual(1, one.Flips);
                Assert.IsTrue(one.Meter.Flows(one.Seconds), "a tap is smooth by itself, " + one);
                Assert.IsFalse(one.Smooth, "so it earns nothing");

                Air rodeo = Fly(1.7f, fps, Nothing, null, tap);
                Assert.AreEqual(1, rodeo.Flips);
                Assert.AreEqual(360f, Math.Abs(rodeo.Yaw), 1f);
                Assert.IsFalse(rodeo.Smooth, "nor does a rodeo's own turn");

                Air two = Fly(2.6f, fps, Nothing, t => t >= 0.1f && t < 1.4f ? 1 : 0);
                Assert.AreEqual(2, two.Flips);
                Assert.IsTrue(two.Smooth, "two in one air, " + two);

                Air both = Fly(1.45f, fps, Key(180f), tap);
                Assert.AreEqual(1, both.Flips);
                Assert.IsTrue(both.Smooth, "with a 180, " + both);

                Air spunOn = Fly(2.4f, fps, (t, yaw) => t >= 1.5f && Math.Abs(yaw) < 535f ? 1f : 0f, null, tap);
                Assert.AreEqual(180f, spunOn.Yaw - spunOn.RodeoYaw, 15f);
                Assert.IsTrue(spunOn.Smooth, "a rodeo spun on from, " + spunOn);

                Air late = Fly(2.6f, fps, Nothing, t => (t >= 0.1f && t < 0.2f) || (t >= 1.7f && t < 1.8f) ? 1 : 0);
                Assert.IsFalse(late.Meter.Flows(late.Seconds), "a rest between two flips, " + late);
            }
            Assert.IsFalse(StyleMeter.Counts(0, 0), "a grab alone, or nothing");
            Assert.IsTrue(StyleMeter.Counts(0, 1));
            Assert.IsFalse(StyleMeter.Counts(1, 0));
        }

        [Test]
        public void TheLandingAndTheAir_HaveTheirSay()
        {
            Air air = Fly(1.5f, 60f, Key(360f));
            Assert.IsTrue(air.Meter.Smooth(1.5f, 0, 2, LandingGrade.Clean));
            Assert.IsTrue(air.Meter.Smooth(1.5f, 0, 2, LandingGrade.Stomp));
            Assert.IsFalse(air.Meter.Smooth(1.5f, 0, 2, LandingGrade.Sketchy));
            Assert.IsFalse(air.Meter.Smooth(1.5f, 0, 2, LandingGrade.Crash));
            Air hop = Fly(StyleMeter.LeastAir - 0.05f, 60f, (t, yaw) => 1f);
            Assert.IsFalse(hop.Meter.Flows(hop.Seconds), "a hop");
            Assert.IsFalse(default(StyleMeter).Flows(3f), "nothing fed");
            Assert.IsFalse(air.Meter.Flows(float.NaN));
        }

        [Test]
        public void OnEasy_TheHelpAtTheEnd_CostsNothing()
        {
            foreach (float fps in FrameRates)
            {
                foreach (float seconds in new[] { 1f, 1.2f, 1.6f, 2.1f, 2.6f })
                {
                    // Held into the moment the rider is brought round
                    Air air = Fly(seconds, fps, (t, yaw) => t >= 0.1f ? 1f : 0f, help: true);
                    Assert.IsTrue(air.Meter.Flows(seconds), fps + " fps, " + air);
                    Assert.AreEqual(0, air.Meter.Breaks);
                }
                Assert.IsFalse(Fly(2.6f, fps, Key(180f), help: true).Meter.Flows(2.6f), "and buys nothing");
            }
        }

        /// <summary>A lone rodeo on Easy, brought round to the next half turn by the help: that turn is not one of the rider's own.</summary>
        [Test]
        public void TheHelpsYaw_IsNoSpinOfTheRidersOwn()
        {
            const float dt = 1f / 60f;
            for (float air = 1f; air <= 2.5f; air += 0.01f)
            {
                foreach (float from in new[] { 0.1f, 0.25f })
                {
                    foreach (bool held in new[] { false, true })
                    {
                        var flip = new FlipState();
                        var settle = new LandingSettle();
                        float yaw = 0f;
                        for (float t = 0f; t < air; t += dt)
                        {
                            float left = air - t;
                            if (left <= LandingSettle.Seconds)
                            {
                                if (!settle.On) settle.Begin(flip, yaw, 0f, FlipRules.FlipRate, true, left);
                                break;
                            }
                            bool push = t >= from && (held || t < from + 0.05f);
                            yaw += FlipRules.Step(ref flip, 0, push ? 1 : 0, yaw, dt, FlipRules.FlipRate, left);
                        }
                        Assert.AreEqual(0, SpinRules.TierFor(settle.OwnYaw), $"{air:F2} s, from {from}, held {held}: {settle.YawTarget} of which {settle.OwnYaw}");
                    }
                }
            }

            // And a spin that was the rider's own is
            var spun = new LandingSettle();
            spun.Begin(new FlipState { RodeoSide = 1, RodeoYaw = 360f, Pitch = -360f }, 500f, 270f, FlipRules.FlipRate, true, 0.2f);
            Assert.AreEqual(1, SpinRules.TierFor(spun.OwnYaw));
        }

        [Test]
        public void TheSnowBike_IsMeasuredByItsOwnSpeed()
        {
            // A slow turn is one when it is over a fifth of what the ride can do, not of what a board can
            float spin = SpinRules.SpinRate * RideProfile.SnowBike.SpinShare, flip = FlipRules.FlipRate * RideProfile.SnowBike.FlipShare;
            Air air = Fly(1.6f, 60f, (t, yaw) => t >= 0.1f ? 0.22f : 0f, spinRate: spin, flipRate: flip);
            Assert.IsTrue(air.Meter.Flows(1.6f), "over a fifth of its full speed counts, " + air);
            Assert.IsTrue(Fly(1.6f, 60f, Key(180f), spinRate: spin, flipRate: flip).Meter.Turning > 0.8f);
        }

        [Test]
        public void ItPaysAQuarterMore_BeforeTheGrade()
        {
            Assert.AreEqual(0, StyleMeter.Pay(0));
            Assert.AreEqual(1875, StyleMeter.Pay(1500));
            Assert.AreEqual(3, StyleMeter.Pay(2), "2.5 goes up");
            Assert.AreEqual(2375, LandingJudge.Pay(StyleMeter.Pay(1500), LandingGrade.Clean, 500));
            Assert.AreEqual(3094, LandingJudge.Pay(StyleMeter.Pay(1500), LandingGrade.Stomp, 500));
        }

        [Test]
        public void ALastTrick_IsATrickWhenItPaid()
        {
            Assert.IsTrue(new LastTrick { Kind = LastTrickKind.Air, Points = 500 }.IsTrick);
            Assert.IsTrue(new LastTrick { Kind = LastTrickKind.Grind, Points = 40 }.IsTrick);
            Assert.IsFalse(new LastTrick { Kind = LastTrickKind.PlainAir, Points = 100 }.IsTrick, "a hop leaves the one before it standing");
            Assert.IsFalse(new LastTrick { Kind = LastTrickKind.Bail }.IsTrick);
            Assert.IsTrue(new LastTrick { SmoothPoints = 1 }.Smooth);
            Assert.IsFalse(new LastTrick { Points = 500 }.Smooth);
        }
    }
}
