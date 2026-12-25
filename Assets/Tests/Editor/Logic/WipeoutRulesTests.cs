using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Decision F's wipeout rules (WipeoutRules, WipeoutTimeline): how long the tumble, the settle and
    /// the get-up last, how the clock steps through them (long frames, pauses, waiting in the air), the
    /// slide's start speed by cause (never uphill), which way the body tumbles, the get-up's stages and
    /// the invincibility flash.
    /// </summary>
    [TestFixture]
    public class WipeoutRulesTests
    {
        private const float Dt = 1f / 60f;

        [Test]
        public void TumbleSeconds_RisesFrom09To14_Between50And120()
        {
            Assert.That(WipeoutRules.TumbleSeconds(0f), Is.EqualTo(0.9f).Within(1e-5f));
            Assert.That(WipeoutRules.TumbleSeconds(50f), Is.EqualTo(0.9f).Within(1e-5f));
            Assert.That(WipeoutRules.TumbleSeconds(85f), Is.EqualTo(1.15f).Within(1e-5f));
            Assert.That(WipeoutRules.TumbleSeconds(120f), Is.EqualTo(1.4f).Within(1e-5f));
            Assert.That(WipeoutRules.TumbleSeconds(200f), Is.EqualTo(1.4f).Within(1e-5f));
            Assert.That(WipeoutRules.TumbleSeconds(float.NaN), Is.EqualTo(0.9f).Within(1e-5f), "NaN reads as slow");
            Assert.That(WipeoutRules.TumbleSeconds(-30f), Is.EqualTo(0.9f).Within(1e-5f));
        }

        [Test]
        public void LockedSeconds_Is18To23()
        {
            Assert.That(WipeoutRules.DownSeconds(50f), Is.EqualTo(1.1f).Within(1e-5f));
            Assert.That(WipeoutRules.LockedSeconds(50f), Is.EqualTo(1.8f).Within(1e-5f));
            Assert.That(WipeoutRules.LockedSeconds(120f), Is.EqualTo(2.3f).Within(1e-5f));
            Assert.That(WipeoutRules.LockedSeconds(60f), Is.EqualTo(1.8714f).Within(1e-3f));
            Assert.That(WipeoutRules.RestartKmh, Is.EqualTo(Constants.Speed.CrashRestart));
            Assert.That(WipeoutRules.RestartKmh, Is.EqualTo(35f));
        }

        [Test]
        public void AShield_LastsAsLongAsAfterAWipeout_AndTouchesNobodyWhoIsDown()
        {
            var timeline = new WipeoutTimeline();
            Assert.IsFalse(timeline.Invincible);
            timeline.Shield();
            Assert.IsTrue(timeline.Invincible);
            float t = 0f;
            for (; t < 10f && timeline.Invincible; t += Dt) timeline.Step(Dt, true);
            Assert.AreEqual(WipeoutRules.InvincibleSeconds, t, 0.05f);

            timeline.Begin(WipeoutRules.PlanTumble(60f, 0, 1));
            WipeoutPhase phase = timeline.Phase;
            timeline.Shield();
            Assert.AreEqual(phase, timeline.Phase);
        }

        // Steps a timeline at dt from a 60 km/h wipeout and records when each event happened
        private static float[] EventTimes(float dt, bool grounded = true)
        {
            var timeline = new WipeoutTimeline();
            timeline.Begin(WipeoutRules.PlanTumble(60f, 0, 1));
            var times = new[] { -1f, -1f, -1f, -1f };
            float t = 0f;
            for (int i = 0; i < 100000 && times[3] < 0f; i++)
            {
                var step = timeline.Step(dt, grounded);
                t += dt;
                if ((step & WipeoutStep.SlideStopped) != 0) times[0] = t;
                if ((step & WipeoutStep.GetUpStarted) != 0) times[1] = t;
                if ((step & WipeoutStep.ControlsBack) != 0) times[2] = t;
                if ((step & WipeoutStep.InvincibleOver) != 0) times[3] = t;
            }
            return times;
        }

        [Test]
        public void Timeline_RunsTumbleSettleGetUpThenInvincible()
        {
            float tumble = WipeoutRules.TumbleSeconds(60f);
            float[] times = EventTimes(Dt);
            Assert.That(times[0], Is.InRange(tumble, tumble + Dt + 1e-4f), "slide stops");
            Assert.That(times[1], Is.InRange(tumble + 0.2f, tumble + 0.2f + Dt + 1e-4f), "get-up starts");
            Assert.That(times[2], Is.InRange(tumble + 0.9f, tumble + 0.9f + Dt + 1e-4f), "controls back");
            Assert.That(times[3], Is.InRange(tumble + 2.4f, tumble + 2.4f + Dt + 1e-4f), "invincibility over");

            // The phases, the flags they show and the progress through each
            var timeline = new WipeoutTimeline();
            Assert.That(timeline.Phase, Is.EqualTo(WipeoutPhase.None));
            Assert.That(timeline.Invincible, Is.False);
            timeline.Begin(WipeoutRules.PlanTumble(60f, 0, 1));
            Assert.That(timeline.Phase, Is.EqualTo(WipeoutPhase.Tumble));
            Assert.That(timeline.Down, Is.True);
            timeline.Step(tumble * 0.5f, true);
            Assert.That(timeline.Progress, Is.EqualTo(0.5f).Within(1e-4f));
            timeline.Step(tumble * 0.5f + 0.1f, true);
            Assert.That(timeline.Phase, Is.EqualTo(WipeoutPhase.Settle));
            Assert.That(timeline.Down, Is.True);
            Assert.That(timeline.Progress, Is.EqualTo(0.5f).Within(1e-3f));
            timeline.Step(0.1f + 0.35f, true);
            Assert.That(timeline.Phase, Is.EqualTo(WipeoutPhase.GetUp));
            Assert.That(timeline.Down, Is.False);
            Assert.That(timeline.GettingUp, Is.True);
            Assert.That(timeline.Progress, Is.EqualTo(0.5f).Within(1e-3f));
            timeline.Step(0.36f, true);
            Assert.That(timeline.Phase, Is.EqualTo(WipeoutPhase.None));
            Assert.That(timeline.Invincible, Is.True);
            Assert.That(timeline.Progress, Is.EqualTo(0f));
        }

        [Test]
        public void Timeline_ALongStep_CarriesTheRestAcrossPhases()
        {
            var timeline = new WipeoutTimeline();
            timeline.Begin(WipeoutRules.PlanTumble(50f, 0, 1));   // 0.9 s tumble
            var step = timeline.Step(1.2f, true);
            Assert.That(step, Is.EqualTo(WipeoutStep.SlideStopped | WipeoutStep.GetUpStarted));
            Assert.That(timeline.Phase, Is.EqualTo(WipeoutPhase.GetUp));
            Assert.That(timeline.PhaseTime, Is.EqualTo(0.1f).Within(1e-4f));

            step = timeline.Step(1.0f, true);
            Assert.That(step, Is.EqualTo(WipeoutStep.ControlsBack));
            Assert.That(timeline.SinceControlsBack, Is.EqualTo(0.4f).Within(1e-4f), "the rest of the step counts");

            // A hitch of the whole wipeout at once
            timeline.Begin(WipeoutRules.PlanTumble(50f, 0, 1));
            step = timeline.Step(2.0f, true);
            Assert.That(step, Is.EqualTo(WipeoutStep.SlideStopped | WipeoutStep.GetUpStarted | WipeoutStep.ControlsBack));
            Assert.That(timeline.SinceControlsBack, Is.EqualTo(0.2f).Within(1e-4f));

            // Each event within one frame of exact at 30 fps and 20 fps too
            float tumble = WipeoutRules.TumbleSeconds(60f);
            foreach (float dt in new[] { 1f / 30f, 0.05f })
            {
                float[] times = EventTimes(dt);
                Assert.That(times[0], Is.InRange(tumble, tumble + dt + 1e-4f), "slide stops at dt " + dt);
                Assert.That(times[2], Is.InRange(tumble + 0.9f, tumble + 0.9f + dt + 1e-4f), "controls back at dt " + dt);
            }
        }

        [Test]
        public void Timeline_ZeroStep_ChangesNothing()
        {
            var timeline = new WipeoutTimeline();
            timeline.Begin(WipeoutRules.PlanTumble(80f, 1, 1));
            timeline.Step(0.3f, true);
            float time = timeline.PhaseTime;
            Assert.That(timeline.Step(0f, true), Is.EqualTo(WipeoutStep.None));
            Assert.That(timeline.Step(-1f, true), Is.EqualTo(WipeoutStep.None));
            Assert.That(timeline.Step(float.NaN, false), Is.EqualTo(WipeoutStep.None));
            Assert.That(timeline.PhaseTime, Is.EqualTo(time));
            Assert.That(timeline.Phase, Is.EqualTo(WipeoutPhase.Tumble));
        }

        [Test]
        public void Timeline_HoldsInTheAir_AtMost3Seconds()
        {
            float tumble = WipeoutRules.TumbleSeconds(60f);
            var timeline = new WipeoutTimeline();
            timeline.Begin(WipeoutRules.PlanTumble(60f, 0, 1));
            float t = 0f, stopped = -1f;
            for (int i = 0; i < 600 && stopped < 0f; i++)
            {
                var step = timeline.Step(Dt, false);
                t += Dt;
                if ((step & WipeoutStep.SlideStopped) != 0) stopped = t;
                else if (t > tumble && t < tumble * 0.9f + 3f - Dt) Assert.That(timeline.Progress, Is.EqualTo(0.9f).Within(1e-4f), "held at 90 % in the air");
            }
            Assert.That(stopped, Is.EqualTo(tumble + 3f).Within(Dt + 1e-3f), "the hold gives up after 3 s");

            // A touchdown during the hold lets the tumble finish at once from there
            timeline.Begin(WipeoutRules.PlanTumble(60f, 0, 1));
            for (int i = 0; i < 90; i++) timeline.Step(Dt, false);
            Assert.That(timeline.Phase, Is.EqualTo(WipeoutPhase.Tumble));
            t = 0f;
            stopped = -1f;
            for (int i = 0; i < 60 && stopped < 0f; i++)
            {
                if ((timeline.Step(Dt, true) & WipeoutStep.SlideStopped) != 0) stopped = t + Dt;
                t += Dt;
            }
            Assert.That(stopped, Is.EqualTo(tumble * 0.1f).Within(Dt + 1e-3f), "the last 10 % after the touchdown");
        }

        [Test]
        public void Timeline_Clear_EndsInvincibility()
        {
            var timeline = new WipeoutTimeline();
            timeline.Begin(WipeoutRules.PlanTumble(50f, 0, 1));
            timeline.Step(2f, true);
            Assert.That(timeline.Invincible, Is.True);
            timeline.Clear();
            Assert.That(timeline.Invincible, Is.False);
            Assert.That(timeline.SinceControlsBack, Is.EqualTo(-1f));
            Assert.That(timeline.Phase, Is.EqualTo(WipeoutPhase.None));

            timeline.Begin(WipeoutRules.PlanTumble(50f, 0, 1));
            timeline.Clear();
            Assert.That(timeline.Phase, Is.EqualTo(WipeoutPhase.None), "a teleport mid-tumble: riding at once");
            Assert.That(timeline.Step(5f, true), Is.EqualTo(WipeoutStep.None));
        }

        [Test]
        public void Timeline_Begin_WhileInvincible_StartsOver()
        {
            var timeline = new WipeoutTimeline();
            timeline.Begin(WipeoutRules.PlanTumble(50f, 0, 1));
            timeline.Step(2f, true);
            Assert.That(timeline.Invincible, Is.True);
            timeline.Begin(WipeoutRules.PlanTumble(100f, -1, 1));
            Assert.That(timeline.Invincible, Is.False);
            Assert.That(timeline.Phase, Is.EqualTo(WipeoutPhase.Tumble));
            Assert.That(timeline.PhaseTime, Is.EqualTo(0f));
            Assert.That(timeline.Tumble.Side, Is.EqualTo(-1));

            timeline.Begin(new TumblePlan { Seconds = 0f });
            Assert.That(timeline.Tumble.Seconds, Is.EqualTo(WipeoutRules.TumbleMinSeconds), "a plan with no length gets the shortest");
        }

        [Test]
        public void SlideShare_And_Covered_StartAt1And0_EndAt0And1_Monotonic()
        {
            Assert.That(WipeoutRules.SlideShare(0f), Is.EqualTo(1f));
            Assert.That(WipeoutRules.SlideShare(1f), Is.EqualTo(0f));
            Assert.That(WipeoutRules.SlideCovered(0f), Is.EqualTo(0f));
            Assert.That(WipeoutRules.SlideCovered(1f), Is.EqualTo(1f));
            Assert.That(WipeoutRules.SlideShare(float.NaN), Is.EqualTo(1f));
            float share = 2f, covered = -1f;
            for (int i = 0; i <= 100; i++)
            {
                float u = i / 100f;
                Assert.That(WipeoutRules.SlideShare(u), Is.LessThanOrEqualTo(share));
                Assert.That(WipeoutRules.SlideCovered(u), Is.GreaterThanOrEqualTo(covered));
                share = WipeoutRules.SlideShare(u);
                covered = WipeoutRules.SlideCovered(u);
            }

            // The covered share is the speed's integral: a 10 m/s start over 1 s covers 4 m
            Assert.That(WipeoutRules.SlideLength(10f, 1f), Is.EqualTo(4f).Within(1e-4f));
            float sum = 0f;
            for (int i = 0; i < 1000; i++) sum += 10f * WipeoutRules.SlideShare((i + 0.5f) / 1000f) / 1000f;
            Assert.That(sum, Is.EqualTo(4f).Within(0.01f));
        }

        [Test]
        public void ADunk_DropsStraightIn_BobsWithTheHeadOut_AndShakesOff()
        {
            TumblePlan plan = WipeoutRules.PlanDunk();
            Assert.That(plan.Sink, Is.EqualTo(WipeoutRules.DunkDepth));
            Assert.That(plan.Seconds, Is.EqualTo(WipeoutRules.DunkSeconds));

            Assert.That(WipeoutRules.Sink(0f, plan.Sink), Is.EqualTo(0f).Within(1e-4f), "from the ice");
            float deepest = 0f, before = 0f;
            int turns = 0;
            bool down = true;
            for (int i = 1; i <= 200; i++)
            {
                float sink = WipeoutRules.Sink(i / 200f, plan.Sink);
                Assert.That(sink, Is.InRange(0f, 1.3f), "the chin stays dry");
                Assert.That(Math.Abs(sink - before), Is.LessThan(0.08f), "no jump");
                if (sink > before != down)
                {
                    down = !down;
                    turns++;
                }
                deepest = Math.Max(deepest, sink);
                before = sink;
            }
            Assert.That(deepest, Is.GreaterThan(1f));
            Assert.That(turns, Is.InRange(3, 6), "a bob or two");
            Assert.That(WipeoutRules.ShakeOff(0f), Is.EqualTo(0f).Within(1e-3f));
            Assert.That(WipeoutRules.ShakeOff(1f), Is.EqualTo(0f).Within(1e-3f), "still again before they ride on");

            // Its hole is where they are: over the whole of it they drift less than the hole is wide
            Assert.That(WipeoutRules.SlideLength(WipeoutRules.DunkMaxSpeed, plan.Seconds), Is.LessThan(Shredsquatch.Art.LakeWaterArt.HoleRadius));
        }

        [Test]
        public void ASlip_IsTheShortestWipeout_AndGoesRoundInWholeTurns()
        {
            for (float kmh = WipeoutRules.SlipMinKmh; kmh <= 200f; kmh += 5f)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    TumblePlan plan = WipeoutRules.PlanSlip(kmh, side);
                    Assert.Less(plan.LockedFor, WipeoutRules.LockedSeconds(kmh), "shorter than any tumble");
                    Assert.Less(plan.LockedFor, WipeoutRules.PlanDunk().LockedFor);
                    Assert.AreEqual(0f, plan.Turn, "never head over heels");
                    float turns = plan.Spin * side / 360f;
                    Assert.AreEqual(kmh >= WipeoutRules.SecondRollKmh ? 3f : 2f, turns, 1e-4f);
                }
            }
            Assert.IsFalse(WipeoutRules.Slips(WipeoutRules.SlipMinKmh), "at a crawl the board only wobbles");
            Assert.IsTrue(WipeoutRules.Slips(WipeoutRules.SlipMinKmh + 1f));
            Assert.IsTrue(WipeoutRules.Slips(200f));
            Assert.IsFalse(WipeoutRules.Slips(float.NaN));

            Assert.AreEqual(0f, WipeoutRules.SpinShare(0f), 1e-5f);
            Assert.AreEqual(1f, WipeoutRules.SpinShare(1f), 1e-5f);
            Assert.AreEqual(0f, WipeoutRules.Sat(0f), 1e-5f);
            Assert.AreEqual(1f, WipeoutRules.Sat(0.3f), 1e-5f);
            float before = 0f;
            for (float u = 0f; u <= 1f; u += 0.01f)
            {
                Assert.GreaterOrEqual(WipeoutRules.SpinShare(u), before);
                before = WipeoutRules.SpinShare(u);
                Assert.That(WipeoutRules.SlipBounce(u), Is.InRange(-1e-5f, 0.2f));
            }
            Assert.AreEqual(0f, WipeoutRules.SlipBounce(1f), 1e-5f);
        }

        [Test]
        public void ASlip_SlidesOnTheWayTheRiderWent_WithinItsCap()
        {
            WipeoutRules.SlideStart(WipeoutCause.Slip, 0f, 1f, 36f, 0f, 0f, 36f, out float vx, out float vz);
            Assert.AreEqual(0f, vx, 1e-4f);
            Assert.AreEqual(10f * WipeoutRules.SlipCarry, vz, 0.01f);
            WipeoutRules.SlideStart(WipeoutCause.Slip, 0.6f, 0.8f, 200f, 0f, 0f, 200f, out vx, out vz);
            Assert.AreEqual(WipeoutRules.SlipMaxSpeed, Math.Sqrt(vx * vx + vz * vz), 0.01);
        }

        [Test]
        public void Hastened_EveryWipeoutIsOverInHalfTheTime_PartByPart()
        {
            foreach (TumblePlan plan in new[]
            {
                WipeoutRules.PlanTumble(40f, 0, 1), WipeoutRules.PlanTumble(120f, 1, 1), WipeoutRules.PlanDunk(), WipeoutRules.PlanSlip(60f, 1)
            })
            {
                TumblePlan half = WipeoutRules.Hasten(plan, WipeoutRules.HastenedShare);
                Assert.AreEqual(plan.Seconds / 2f, half.Seconds, 1e-5f);
                Assert.AreEqual(plan.SettleFor / 2f, half.SettleFor, 1e-5f);
                Assert.AreEqual(plan.GetUpFor / 2f, half.GetUpFor, 1e-5f);
                Assert.AreEqual(plan.LockedFor / 2f, half.LockedFor, 1e-5f);
                Assert.AreEqual(plan.Turn, half.Turn, "as many turns as ever");
                Assert.AreEqual(plan.Spin, half.Spin);
                Assert.AreEqual(plan.Sink, half.Sink);

                Assert.AreEqual(plan.LockedFor, SecondsDown(plan), 2f * Dt, "and the clock keeps to it");
                Assert.AreEqual(half.LockedFor, SecondsDown(half), 2f * Dt);
            }
            TumblePlan usual = WipeoutRules.PlanTumble(60f, 0, 1);
            Assert.AreEqual(WipeoutRules.LockedSeconds(60f), usual.LockedFor, 1e-5f, "nothing changes by itself");
            Assert.AreEqual(usual.LockedFor, WipeoutRules.Hasten(usual, 1f).LockedFor, 1e-5f);
            Assert.AreEqual(usual.LockedFor, WipeoutRules.Hasten(usual, float.NaN).LockedFor, 1e-5f);
        }

        private static float SecondsDown(TumblePlan plan)
        {
            var timeline = new WipeoutTimeline();
            timeline.Begin(plan);
            float t = 0f;
            while (timeline.Phase != WipeoutPhase.None && t < 10f)
            {
                timeline.Step(Dt, true);
                t += Dt;
            }
            return t;
        }

        [Test]
        public void SlideStart_IsNeverUphill()
        {
            foreach (WipeoutCause cause in Enum.GetValues(typeof(WipeoutCause)))
            {
                for (int a = 0; a < 360; a += 15)
                for (int b = 0; b < 360; b += 30)
                {
                    float ta = a * MathF.PI / 180f, pb = b * MathF.PI / 180f;
                    WipeoutRules.SlideStart(cause, MathF.Sin(ta), MathF.Cos(ta), 90f, MathF.Sin(pb), MathF.Cos(pb), 70f,
                        out float vx, out float vz);
                    Assert.That(vz, Is.GreaterThanOrEqualTo(0f), cause + " travel " + a + " push " + b);
                    Assert.That(float.IsNaN(vx), Is.False);
                }
            }
            WipeoutRules.SlideStart(WipeoutCause.Landing, float.NaN, float.NaN, float.NaN, 0f, 0f, float.NaN, out float nx, out float nz);
            Assert.That(nx, Is.EqualTo(0f));
            Assert.That(nz, Is.EqualTo(0f));
        }

        [Test]
        public void SlideStart_IsCappedByCause()
        {
            float Speed(WipeoutCause cause, float travelZ, float pushZ)
            {
                WipeoutRules.SlideStart(cause, 0f, travelZ, 300f, 0f, pushZ, 300f, out float vx, out float vz);
                return MathF.Sqrt(vx * vx + vz * vz);
            }
            Assert.That(Speed(WipeoutCause.Landing, 1f, 0f), Is.EqualTo(18f).Within(1e-3f));
            Assert.That(Speed(WipeoutCause.Obstacle, 1f, -1f), Is.EqualTo(6f).Within(1e-3f));
            Assert.That(Speed(WipeoutCause.Knockdown, 1f, 1f), Is.EqualTo(14f).Within(1e-3f));
            Assert.That(Speed(WipeoutCause.EdgeCatch, 1f, 0f), Is.EqualTo(12f).Within(1e-3f));
            Assert.That(Speed(WipeoutCause.Dunk, 1f, 0f), Is.EqualTo(WipeoutRules.DunkMaxSpeed).Within(1e-3f));

            // Under the caps, the carried shares
            WipeoutRules.SlideStart(WipeoutCause.Landing, 0f, 1f, 50f, 0f, 0f, 0f, out float _, out float landing);
            Assert.That(landing, Is.EqualTo(50f / 3.6f * 0.6f).Within(1e-3f));
            WipeoutRules.SlideStart(WipeoutCause.EdgeCatch, 0f, 1f, 50f, 0f, 0f, 0f, out float _, out float edge);
            Assert.That(edge, Is.EqualTo(50f / 3.6f * 0.5f).Within(1e-3f));
        }

        [Test]
        public void Obstacle_BouncesAway_NeverOnIntoWhatWasHit()
        {
            // A trunk dead ahead on the fall line at 70 km/h: thrown aside (to the right), at the bounce's speed
            WipeoutRules.SlideStart(WipeoutCause.Obstacle, 0f, 1f, 70f, 0f, -1f, 70f, out float vx, out float vz);
            Assert.That(vz, Is.LessThanOrEqualTo(0f), "head on: not on along the travel, into the trunk");
            Assert.That(vx, Is.GreaterThan(0f), "straight on: to the right");
            Assert.That(MathF.Sqrt(vx * vx + vz * vz), Is.EqualTo(70f / 3.6f * WipeoutRules.ObstacleCarry).Within(1e-3f));

            // Hit 30 degrees off the nose, riding straight across to 60 degrees down either way: away from the contact
            for (int a = -60; a <= 60; a += 30)
            {
                float ta = a * MathF.PI / 180f;
                float tx = MathF.Cos(ta), tz = MathF.Sin(ta) * 0.5f + 0.5f;   // across the slope, a little down
                float l = MathF.Sqrt(tx * tx + tz * tz);
                tx /= l;
                tz /= l;
                // The contact 30 degrees to the right of the nose: the push points back and to the left
                float c = MathF.Cos(MathF.PI * 150f / 180f), s = MathF.Sin(MathF.PI * 150f / 180f);
                float px = tx * c + tz * s, pz = -tx * s + tz * c;
                WipeoutRules.SlideStart(WipeoutCause.Obstacle, tx, tz, 70f, px, pz, 70f, out vx, out vz);
                Assert.That(vx * px + vz * pz, Is.GreaterThan(0f), "travel " + a + ": away from what was hit");
            }
        }

        [Test]
        public void Knockdown_HeadOn_IsThrownAsideAtLeast5()
        {
            // Standing still, hit by something coming straight up the slope
            WipeoutRules.SlideStart(WipeoutCause.Knockdown, 0f, 0f, 0f, 0f, -1f, 40f, out float vx, out float vz);
            Assert.That(MathF.Sqrt(vx * vx + vz * vz), Is.EqualTo(5f).Within(1e-3f));
            Assert.That(vz, Is.EqualTo(0f));
            Assert.That(vx, Is.GreaterThan(0f), "straight on: to the right");

            // Pushed a little left: thrown left
            WipeoutRules.SlideStart(WipeoutCause.Knockdown, 0f, 0f, 0f, -0.2f, -1f, 40f, out vx, out vz);
            Assert.That(vx, Is.LessThan(0f));
            Assert.That(MathF.Sqrt(vx * vx + vz * vz), Is.EqualTo(5f).Within(1e-3f));

            // From behind at 60 km/h on a rider standing: 0.45 of the impact on down the slope
            WipeoutRules.SlideStart(WipeoutCause.Knockdown, 0f, 0f, 0f, 0f, 1f, 60f, out vx, out vz);
            Assert.That(vz, Is.EqualTo(60f / 3.6f * 0.45f).Within(1e-3f));
        }

        [Test]
        public void PlanTumble_PitchEndsProne_SideEndsOnTheSide()
        {
            foreach (float kmh in new[] { 30f, 60f, 94f, 95f, 130f })
            {
                foreach (int pitch in new[] { 1, -1 })
                {
                    var plan = WipeoutRules.PlanTumble(kmh, 0, pitch);
                    Assert.That(plan.Side, Is.EqualTo(0));
                    Assert.That(((plan.Turn % 360f) + 360f) % 360f, Is.EqualTo(80f).Within(1e-3f), kmh + " km/h, pitch " + pitch);
                    Assert.That(Math.Sign(plan.Turn), Is.EqualTo(pitch));
                    Assert.That(plan.Seconds, Is.EqualTo(WipeoutRules.TumbleSeconds(kmh)));
                }
                foreach (int side in new[] { 1, -1 })
                {
                    var plan = WipeoutRules.PlanTumble(kmh, side, 1);
                    Assert.That(plan.Side, Is.EqualTo(side));
                    Assert.That(Math.Abs(plan.Turn) % 360f, Is.EqualTo(90f).Within(1e-3f));
                    Assert.That(Math.Sign(plan.Turn), Is.EqualTo(side));
                }
            }
            Assert.That(WipeoutRules.PlanTumble(94f, 0, 1).Turn, Is.EqualTo(440f));
            Assert.That(WipeoutRules.PlanTumble(95f, 0, 1).Turn, Is.EqualTo(800f));
            Assert.That(WipeoutRules.PlanTumble(94f, 0, -1).Turn, Is.EqualTo(-280f));
            Assert.That(WipeoutRules.PlanTumble(95f, 0, -1).Turn, Is.EqualTo(-640f));
            Assert.That(WipeoutRules.PlanTumble(59f, 1, 1).Turn, Is.EqualTo(90f));
            Assert.That(WipeoutRules.PlanTumble(60f, -1, 1).Turn, Is.EqualTo(-450f));
            Assert.That(WipeoutRules.PlanTumble(95f, 0, 1).Bounces, Is.EqualTo(2));
            Assert.That(WipeoutRules.PlanTumble(50f, 1, 1).Bounces, Is.EqualTo(1), "at least one bounce");
        }

        [Test]
        public void PlanLanding_TheLargerErrorPicks()
        {
            var back = WipeoutRules.PlanLanding(100f, 20f, -110f);
            Assert.That(back.Side, Is.EqualTo(0));
            Assert.That(back.Turn, Is.EqualTo(-640f));
            var forward = WipeoutRules.PlanLanding(60f, 0f, 60f);
            Assert.That(forward.Turn, Is.EqualTo(440f));
            var left = WipeoutRules.PlanLanding(100f, -70f, 30f);
            Assert.That(left.Side, Is.EqualTo(-1));
            Assert.That(left.Turn, Is.EqualTo(-450f));
            var right = WipeoutRules.PlanLanding(50f, 80f, -10f);
            Assert.That(right.Side, Is.EqualTo(1));
            Assert.That(WipeoutRules.PlanLanding(50f, float.NaN, float.NaN).Side, Is.EqualTo(0));
        }

        [Test]
        public void PlanKnockdown_FromBehindGoesForward_FromTheSideRolls()
        {
            var behind = WipeoutRules.PlanKnockdown(60f, 0.1f, 1f);
            Assert.That(behind.Side, Is.EqualTo(0));
            Assert.That(behind.Turn, Is.GreaterThan(0f));
            var ahead = WipeoutRules.PlanKnockdown(60f, 0.1f, -1f);
            Assert.That(ahead.Side, Is.EqualTo(0));
            Assert.That(ahead.Turn, Is.LessThan(0f));
            var fromLeft = WipeoutRules.PlanKnockdown(60f, 1f, 0.3f);
            Assert.That(fromLeft.Side, Is.EqualTo(1), "pushed to the right: rolls onto the right");
            var fromRight = WipeoutRules.PlanKnockdown(60f, -1f, -0.3f);
            Assert.That(fromRight.Side, Is.EqualTo(-1));
        }

        [Test]
        public void GetUpStages_RiseInOrder_AndEndAt1()
        {
            Assert.That(WipeoutRules.Knees(0f), Is.EqualTo(0f));
            Assert.That(WipeoutRules.Knees(WipeoutRules.KneesEnd), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(WipeoutRules.Push(WipeoutRules.KneesEnd), Is.EqualTo(0f).Within(1e-5f), "push starts once on the knees");
            Assert.That(WipeoutRules.Push(WipeoutRules.PushEnd), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(WipeoutRules.Stand(WipeoutRules.PushEnd), Is.EqualTo(0f).Within(1e-5f));
            Assert.That(WipeoutRules.Stand(WipeoutRules.StandEnd), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(WipeoutRules.Strap(0f), Is.EqualTo(0f));
            Assert.That(WipeoutRules.Strap(WipeoutRules.StandEnd), Is.EqualTo(0f).Within(1e-5f));
            Assert.That(WipeoutRules.Strap(1f), Is.EqualTo(0f).Within(1e-5f));
            Assert.That(WipeoutRules.Strap((WipeoutRules.StandEnd + 1f) / 2f), Is.EqualTo(1f).Within(1e-4f));

            float knees = 0f, push = 0f, stand = 0f;
            for (int i = 0; i <= 100; i++)
            {
                float u = i / 100f;
                Assert.That(WipeoutRules.Knees(u), Is.GreaterThanOrEqualTo(knees));
                Assert.That(WipeoutRules.Push(u), Is.GreaterThanOrEqualTo(push));
                Assert.That(WipeoutRules.Stand(u), Is.GreaterThanOrEqualTo(stand));
                Assert.That(WipeoutRules.Push(u), Is.LessThanOrEqualTo(WipeoutRules.Knees(u)));
                Assert.That(WipeoutRules.Stand(u), Is.LessThanOrEqualTo(WipeoutRules.Push(u)));
                knees = WipeoutRules.Knees(u);
                push = WipeoutRules.Push(u);
                stand = WipeoutRules.Stand(u);
            }
            Assert.That(knees * push * stand, Is.EqualTo(1f).Within(1e-5f));
        }

        [Test]
        public void TumbleShape_TurnsFastFirst_AndBouncesFade()
        {
            Assert.That(WipeoutRules.TurnShare(0f), Is.EqualTo(0f));
            Assert.That(WipeoutRules.TurnShare(1f), Is.EqualTo(1f));
            Assert.That(WipeoutRules.TurnShare(0.5f), Is.EqualTo(0.75f).Within(1e-5f));
            Assert.That(WipeoutRules.Bounce(0f, 2), Is.EqualTo(0f));
            Assert.That(WipeoutRules.Bounce(1f, 2), Is.EqualTo(0f));
            for (int i = 0; i <= 100; i++)
            {
                float b = WipeoutRules.Bounce(i / 100f, 2);
                Assert.That(b, Is.InRange(0f, WipeoutRules.BounceHeight));
            }
            Assert.That(WipeoutRules.Bounce(0.25f, 2), Is.GreaterThan(WipeoutRules.Bounce(0.75f, 2)), "the second bounce is lower");
        }

        [Test]
        public void FlashHidden_40PercentOfEachPeriod_AndOffAfter15()
        {
            Assert.That(WipeoutRules.FlashHidden(-1f), Is.False);
            Assert.That(WipeoutRules.FlashHidden(float.NaN), Is.False);
            Assert.That(WipeoutRules.FlashHidden(1.5f), Is.False);
            Assert.That(WipeoutRules.FlashHidden(3f), Is.False);

            int hidden = 0, frames = 0;
            for (float t = 0f; t < 1.5f - 1e-4f; t += 0.125f / 40f)
            {
                frames++;
                if (WipeoutRules.FlashHidden(t)) hidden++;
            }
            Assert.That(hidden / (float)frames, Is.EqualTo(0.4f).Within(0.03f));

            // 60 fps: five frames shown, then hidden to the end of the period
            string pattern = "";
            for (int f = 0; f < 8; f++) pattern += WipeoutRules.FlashHidden(f * Dt + 1e-5f) ? "_" : "#";
            Assert.That(pattern, Is.EqualTo("#####___"));
        }
    }
}
