using NUnit.Framework;
using Shredsquatch.Player;
using Shredsquatch.Tricks;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Flips and rodeos anywhere in the air (FlipRules, batch 8): a held push turns at the flip rate after
    /// a short ease-in, a release finishes to the next upright and stops, every whole turn counts, and a
    /// rodeo is a slower back flip with 360 of yaw to each flip that also finishes on a whole half turn, and
    /// is hurried just enough near the snow.
    /// </summary>
    [TestFixture]
    public class FlipRulesTests
    {
        private const float Dt = 1f / 60f;

        // Steps a fresh air: push and rodeo held for holdFrames, then let go, for totalFrames; returns the yaw it turned
        private static float Run(ref FlipState s, int push, int rodeo, int holdFrames, int totalFrames, float stickYawPerFrame = 0f)
        {
            float yaw = 0f;
            for (int i = 0; i < totalFrames; i++)
            {
                bool held = i < holdFrames;
                bool finishingRodeo = s.IsRodeo && s.Phase == FlipPhase.Finishing;
                if (held && !finishingRodeo) yaw += stickYawPerFrame;
                yaw += FlipRules.Step(ref s, held ? push : 0, held ? rodeo : 0, yaw, Dt);
            }
            return yaw;
        }

        [Test]
        public void AHeldPush_EasesIn_ThenTurnsAtTheFlipRate()
        {
            var s = new FlipState();
            Run(ref s, 1, 0, 6, 6);
            Assert.That(s.Pitch, Is.EqualTo(17.5f).Within(0.01f), "six frames of the ease-in: 5 x (1 + 2 + ... + 6) / 6");
            float before = s.Pitch;
            for (int i = 0; i < 60; i++) FlipRules.Step(ref s, 1, 0, 0f, Dt);
            Assert.That(s.Pitch - before, Is.EqualTo(FlipRules.FlipRate).Within(0.05f), "then 300 degrees a second");
            Assert.That(s.Phase, Is.EqualTo(FlipPhase.Driving));
        }

        [Test]
        public void ATap_FinishesOneWholeTurn_AndStops()
        {
            var s = new FlipState();
            Run(ref s, -1, 0, 1, 76);
            Assert.That(s.Pitch, Is.EqualTo(-360f), "exactly upright");
            Assert.That(s.Phase, Is.EqualTo(FlipPhase.Upright), "1.25 s: the ease-in costs half its length");
            Run(ref s, 0, 0, 0, 30);
            Assert.That(s.Pitch, Is.EqualTo(-360f), "and stays there");
            Assert.That(FlipRules.Flips(s.Pitch), Is.EqualTo(1));
        }

        [Test]
        public void HeldPastAWholeTurn_FinishesTheNext()
        {
            var s = new FlipState();
            Run(ref s, 1, 0, 78, 200);   // 1.3 s held: past the first turn at 1.25 s
            Assert.That(s.Pitch, Is.EqualTo(720f));
            Assert.That(FlipRules.FlipName(FlipRules.Flips(s.Pitch), s.Direction), Is.EqualTo("Double Front Flip"));
        }

        [Test]
        public void ANewPush_CarriesOnIntoAnotherTurn()
        {
            var s = new FlipState();
            Run(ref s, 1, 0, 1, 80);
            Assert.That(s.Phase, Is.EqualTo(FlipPhase.Upright));
            Run(ref s, 1, 0, 1, 80);
            Assert.That(s.Pitch, Is.EqualTo(720f), "pushed again from upright: another whole turn");

            // A push while finishing carries on at the full rate, with no second ease-in
            var f = new FlipState();
            Run(ref f, 1, 0, 1, 30);
            Assert.That(f.Phase, Is.EqualTo(FlipPhase.Finishing));
            float p = f.Pitch;
            FlipRules.Step(ref f, 1, 0, 0f, Dt);
            Assert.That(f.Pitch - p, Is.EqualTo(FlipRules.FlipRate * Dt).Within(1e-3f));
        }

        [Test]
        public void TheAirsFirstPush_PicksTheWay()
        {
            var s = new FlipState();
            Run(ref s, 1, 0, 10, 10);
            float p = s.Pitch;
            FlipRules.Step(ref s, -1, 0, 0f, Dt);
            Assert.That(s.Direction, Is.EqualTo(1));
            Assert.That(s.Pitch, Is.GreaterThan(p), "a push back in a front flip only lets it finish");
            Assert.That(FlipRules.Step(ref s, 0, 1, 0f, Dt), Is.EqualTo(0f), "and a rodeo is a back flip: nothing in a front flip air");
            Assert.That(s.RodeoSide, Is.EqualTo(0));
        }

        [Test]
        public void Flips_CountEveryWholeTurn()
        {
            Assert.That(FlipRules.Flips(0f), Is.EqualTo(0));
            Assert.That(FlipRules.Flips(314.9f), Is.EqualTo(0));
            Assert.That(FlipRules.Flips(315f), Is.EqualTo(1));
            Assert.That(FlipRules.Flips(674.9f), Is.EqualTo(1));
            Assert.That(FlipRules.Flips(-675f), Is.EqualTo(2));
            Assert.That(FlipRules.Flips(1035f), Is.EqualTo(3));
            Assert.That(FlipRules.Flips(1440f), Is.EqualTo(4), "no cap at a double");
            Assert.That(FlipRules.Flips(float.NaN), Is.EqualTo(0));
            Assert.That(FlipRules.CountSlack, Is.EqualTo(SpinRules.TierSlack));
        }

        [Test]
        public void FlipNames_AndPoints()
        {
            Assert.That(FlipRules.FlipName(1, 1), Is.EqualTo("Front Flip"));
            Assert.That(FlipRules.FlipName(1, -1), Is.EqualTo("Back Flip"));
            Assert.That(FlipRules.FlipName(2, -1), Is.EqualTo("Double Back Flip"));
            Assert.That(FlipRules.FlipName(3, 1), Is.EqualTo("Triple Front Flip"));
            Assert.That(FlipRules.FlipName(4, -1), Is.EqualTo("Quad Back Flip"));
            Assert.That(FlipRules.FlipName(0, 1), Is.EqualTo(""));
            Assert.That(new[] { FlipRules.FlipPoints(1), FlipRules.FlipPoints(2), FlipRules.FlipPoints(3), FlipRules.FlipPoints(4) },
                Is.EqualTo(new[] { 2000, 5000, 9000, 14000 }));
            Assert.That(FlipRules.FlipPoints(0), Is.EqualTo(0));
            Assert.That(FlipRules.SecondsFor(1), Is.EqualTo(1.25f).Within(1e-4f));
            Assert.That(FlipRules.SecondsFor(2), Is.EqualTo(2.45f).Within(1e-4f));
        }

        [Test]
        public void AFullJumpAtSpeed_FitsAFlip_AndATapDoesNot()
        {
            // A full jump leaves level over the main slope: air = 2 (vy + grade v) / g, g 20
            const float g = 20f;
            float vy = (float)System.Math.Sqrt(2f * g * JumpRules.FullHeight);
            float air = 2f * (vy + 0.23f * 80f / 3.6f) / g;
            Assert.That(air, Is.EqualTo(1.606f).Within(0.01f));
            Assert.That(FlipRules.SecondsFor(1) + 0.3f, Is.LessThan(air), "a push three tenths of a second after the take-off still lands");
            Assert.That(FlipRules.SecondsFor(1), Is.GreaterThan(JumpRules.HopSeconds(g)), "a tap's hop is too short for one");
        }

        [Test]
        public void ARodeoTap_IsABacksideRodeo360()
        {
            var s = new FlipState();
            float yaw = Run(ref s, 0, 1, 1, 94);      // 1.55 s
            Assert.That(s.Phase, Is.EqualTo(FlipPhase.Upright));
            Assert.That(s.Pitch, Is.EqualTo(-360f), "a back flip");
            Assert.That(yaw, Is.EqualTo(360f).Within(1e-3f), "with a whole turn of yaw");
            int flips = FlipRules.Flips(s.Pitch), half = FlipRules.HalfTurns(yaw);
            Assert.That(FlipRules.RodeoName(flips, s.RodeoSide, half), Is.EqualTo("Backside Rodeo 360"));
            Assert.That(FlipRules.RodeoPoints(flips, half), Is.EqualTo(3500));
        }

        [Test]
        public void ARodeoHeldPastAFlip_IsADouble720_OnTheLeftFrontside()
        {
            var s = new FlipState();
            float yaw = Run(ref s, 0, -1, 98, 190);
            Assert.That(s.Pitch, Is.EqualTo(-720f));
            Assert.That(yaw, Is.EqualTo(-720f).Within(1e-3f));
            Assert.That(FlipRules.RodeoName(2, s.RodeoSide, FlipRules.HalfTurns(yaw)), Is.EqualTo("Double Frontside Rodeo 720"));
            Assert.That(FlipRules.RodeoPoints(2, 4), Is.EqualTo(8000));
        }

        [Test]
        public void ARodeo_TurnsAThirdSlowerThanItDid_AndNoFasterThanAFlipAboutEitherAxis()
        {
            foreach (float rate in new[] { FlipRules.FlipRate, FlipRules.FlipRate * RideProfile.SnowBike.FlipShare })
            foreach (int hold in new[] { 1, 6, 20, 60, 78 })
            {
                var s = new FlipState();
                float yaw = 0f, pitch = 0f;
                for (int i = 0; i < 94; i++)
                {
                    float turned = FlipRules.Step(ref s, 0, i < hold ? 1 : 0, yaw, Dt, rate);
                    yaw += turned;
                    Assert.That(System.Math.Abs(turned) / Dt, Is.LessThanOrEqualTo(FlipRules.RodeoRate + 0.5f), "yaw at frame " + i);
                    Assert.That(System.Math.Abs(s.Pitch - pitch) / Dt, Is.LessThanOrEqualTo(FlipRules.RodeoRate + 0.5f), "pitch at frame " + i);
                    pitch = s.Pitch;
                }
                Assert.That(s.Phase, Is.EqualTo(FlipPhase.Upright), $"held {hold} frames: 1.55 s all the same");
                Assert.That(yaw, Is.EqualTo(360f).Within(1e-3f));
            }

            // Both axes together: 541 before
            double both = System.Math.Sqrt(1 + FlipRules.RodeoYawShare * FlipRules.RodeoYawShare) * FlipRules.RodeoRate;
            Assert.That(both, Is.InRange(330, 345));

            var flip = new FlipState { Direction = -1, Phase = FlipPhase.Driving };
            Assert.That(FlipRules.RateOf(flip, 260f), Is.EqualTo(260f), "a flip turns as it is told");
            Assert.That(FlipRules.RateOf(flip, 300f, 0.3f), Is.EqualTo(300f), "whatever is under it");
        }

        // An air of so many seconds with a rodeo begun after start seconds, a bumper held for hold frames:
        // how it comes down. The rider is told the time to the snow as TrickController is, or never
        private static LandingGrade Land(float air, float start, int hold, float flipRate, bool helped, out float fastest)
        {
            var s = new FlipState();
            float yaw = 0f, before = 0f;
            fastest = 0f;
            int first = (int)System.Math.Round(start / Dt);
            for (int i = first; i * Dt < air; i++)
            {
                float left = air - i * Dt;
                yaw += FlipRules.Step(ref s, 0, i - first < hold ? 1 : 0, yaw, Dt, flipRate, helped && left <= FlipRules.HurryWithin ? left : float.PositiveInfinity);
                fastest = System.Math.Max(fastest, System.Math.Abs(s.Pitch - before) / Dt);
                before = s.Pitch;
            }
            return LandingJudge.Grade(LandingJudge.YawError(yaw), LandingJudge.TiltError(s.Pitch), true);
        }

        // Seconds of a full jump over a slope at a speed (jumps leave level): 2 (vy + grade v) / g
        private static float FullJump(float grade, float kmh, float share = 1f)
        {
            const float g = 20f;
            return 2f * ((float)System.Math.Sqrt(2f * g * JumpRules.FullHeight * share) + grade * kmh / 3.6f) / g;
        }

        [Test]
        public void ARodeoBegunEarlyInAFullJump_ComesRoundInTime()
        {
            foreach (int hold in new[] { 1, 20, 200 })
            {
                foreach (float start in new[] { 0.05f, 0.1f, 0.15f, 0.2f })
                {
                    LandingGrade grade = Land(FullJump(0.23f, 60f), start, hold, FlipRules.FlipRate, true, out float fastest);
                    Assert.That(grade, Is.LessThanOrEqualTo(LandingGrade.Stomp), $"main slope at 60 km/h, begun at {start}, held {hold}");
                    Assert.That(fastest, Is.LessThanOrEqualTo(FlipRules.FlipRate + 0.5f), "and never faster than a flip");
                }
                Assert.That(Land(FullJump(0.23f, 80f), 0.3f, hold, FlipRules.FlipRate, true, out _), Is.LessThanOrEqualTo(LandingGrade.Stomp), "with 80 there is more time");
                Assert.That(Land(FullJump(0.15f, 60f), 0.1f, hold, FlipRules.FlipRate, true, out _), Is.LessThanOrEqualTo(LandingGrade.Stomp), "on the bunny slope only at once");
                Assert.That(Land(FullJump(0.23f, 60f, RideProfile.SnowBike.JumpShare), 0.1f, hold, 260f, true, out _), Is.LessThanOrEqualTo(LandingGrade.Stomp), "on the bike");
            }

            Assert.That(Land(FullJump(0.23f, 60f), 0.15f, 1, FlipRules.FlipRate, false, out _), Is.GreaterThan(LandingGrade.Stomp), "what the help is for");
            Assert.That(Land(FullJump(0.23f, 60f), 0.6f, 1, FlipRules.FlipRate, true, out _), Is.EqualTo(LandingGrade.Crash), "far too late is still too late");
        }

        [Test]
        public void WithTimeToSpare_ARodeoIsNotHurried()
        {
            Land(1.9f, 0.1f, 1, FlipRules.FlipRate, true, out float fastest);
            Assert.That(fastest, Is.LessThanOrEqualTo(FlipRules.RodeoRate + 0.5f));

            // Just past upright with the snow close: no racing into a second turn that cannot be made
            var held = new FlipState { Phase = FlipPhase.Driving, Direction = -1, RodeoSide = 1, Pitch = -362f };
            Assert.That(FlipRules.RateOf(held, FlipRules.FlipRate, 0.3f), Is.EqualTo(FlipRules.RodeoRate));
            held.Pitch = -500f;
            Assert.That(FlipRules.RateOf(held, FlipRules.FlipRate, 0.75f), Is.EqualTo(FlipRules.FlipRate), "one that can be made");
            held.Pitch = -360f;
            Assert.That(FlipRules.RateOf(held, FlipRules.FlipRate, 0.75f), Is.EqualTo(FlipRules.RodeoRate));
        }

        [Test]
        public void ARodeo_FinishesOnAHalfTurn_WhateverSpinCameWithIt()
        {
            foreach (float stick in new[] { 6f, -6f, 3f })
            foreach (int hold in new[] { 15, 30, 42, 60 })
            {
                var s = new FlipState();
                float yaw = Run(ref s, 0, -1, hold, 150, stick);
                Assert.That(s.Phase, Is.EqualTo(FlipPhase.Upright), $"stick {stick} hold {hold}");
                Assert.That(LandingJudge.YawError(yaw), Is.LessThan(1e-3f), $"stick {stick} hold {hold}: on a whole half turn");
                Assert.That(FlipRules.Flips(s.Pitch), Is.EqualTo(1));
            }
        }

        [Test]
        public void TheTakeOffGuard_WaitsForALetGo()
        {
            var g = new FlipGuard();
            g.Arm(1f, false, true);
            Assert.That(g.Push(1f), Is.EqualTo(0), "W held from the snow (tucking) does not flip");
            Assert.That(g.Push(0.3f), Is.EqualTo(0));
            Assert.That(g.Push(0.2f), Is.EqualTo(0), "back inside the release line");
            Assert.That(g.Push(0.6f), Is.EqualTo(1), "and pushed again: a front flip");
            Assert.That(g.Rodeo(false, true), Is.EqualTo(0), "a bumper held from a carve does not rodeo");
            Assert.That(g.Rodeo(false, false), Is.EqualTo(0));
            Assert.That(g.Rodeo(false, true), Is.EqualTo(1), "pressed again it does");
            Assert.That(g.Rodeo(true, true), Is.EqualTo(0), "both bumpers: neither");

            var h = new FlipGuard();
            h.Arm(0.2f, false, false);
            Assert.That(h.Push(-0.6f), Is.EqualTo(-1), "a stick resting near the middle is not held");
        }

        [Test]
        public void TheGuardsLines_AreTheTouchPads()
        {
            Assert.That(FlipRules.Push, Is.EqualTo(TouchPad.FlipPush), "a push in the air is the touch stick's flip push");
            Assert.That(FlipRules.Release, Is.EqualTo(TouchPad.TakeOffRelease), "and a held direction is let go where the touch pad's is");
        }
    }
}
