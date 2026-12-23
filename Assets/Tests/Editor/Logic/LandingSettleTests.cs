using NUnit.Framework;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Easy's landings (LandingSettle): over the last moments of an air the rider is brought round to the
    /// nearest upright and the nearest half turn, whatever they were doing, and that is what counts.
    /// </summary>
    [TestFixture]
    public class LandingSettleTests
    {
        private const float Dt = 1f / 60f;

        [Test]
        public void TheNearestTurn_IsWhatItSettlesOn()
        {
            Assert.That(LandingSettle.SettledPitch(170f), Is.EqualTo(0f));
            Assert.That(LandingSettle.SettledPitch(181f), Is.EqualTo(360f), "past half way is a flip");
            Assert.That(LandingSettle.SettledPitch(-500f), Is.EqualTo(-360f));
            Assert.That(LandingSettle.SettledPitch(-700f), Is.EqualTo(-720f));
            Assert.That(LandingSettle.SettledYaw(80f), Is.EqualTo(0f));
            Assert.That(LandingSettle.SettledYaw(-100f), Is.EqualTo(-180f), "past a quarter turn is a 180");
            Assert.That(LandingSettle.SettledYaw(1000f), Is.EqualTo(1080f));
            Assert.That(LandingSettle.SettledYaw(float.NaN), Is.EqualTo(0f));
        }

        [Test]
        public void EveryAir_IsUprightAndSquare_BeforeTheSnow()
        {
            for (int start = 0; start <= 90; start += 3)      // frames into a held flip when the help begins
            foreach (float stick in new[] { -1f, 0f, 0.6f, 1f })
            foreach (int rodeo in new[] { 0, 1 })
            foreach (float dt in new[] { Dt, 1f / 25f })
            {
                var flip = new FlipState();
                float yaw = 0f;
                for (int i = 0; i < start; i++)
                {
                    yaw += stick * SpinRules.SpinRate * Dt;
                    yaw += FlipRules.Step(ref flip, rodeo == 0 ? 1 : 0, rodeo, yaw, Dt);
                }

                var settle = new LandingSettle();
                float left = LandingSettle.Seconds;
                settle.Begin(flip, yaw, stick * SpinRules.SpinRate, FlipRules.FlipRate, true, left);
                float pitch = flip.Pitch;
                for (; left > LandingSettle.Early - 1e-4f; left -= dt)
                {
                    pitch = LandingSettle.Step(pitch, settle.PitchTarget, left, dt);
                    yaw = LandingSettle.Step(yaw, settle.YawTarget, left, dt);
                }
                string at = $"{start} frames, stick {stick}, rodeo {rodeo}, step {dt}";
                Assert.That(LandingJudge.TiltError(pitch), Is.LessThan(1f), at + ": upright");
                Assert.That(LandingJudge.YawError(yaw), Is.LessThan(1f), at + ": square");
            }
        }

        [Test]
        public void AFlipNearlyHome_CarriesOnToIt_AndIsAStomp()
        {
            // Let go and finishing, 60 degrees from upright with a third of a second to go
            var flip = new FlipState { Phase = FlipPhase.Finishing, Direction = 1, Pitch = 300f, PitchTarget = 360f };
            var settle = new LandingSettle();
            settle.Begin(flip, 0f, 0f, FlipRules.FlipRate, true, LandingSettle.Seconds);
            Assert.That(settle.PitchTarget, Is.EqualTo(360f));
            Assert.That(settle.PitchAlone, Is.EqualTo(360f), "it would have made it alone");
            LandingResult r = LandingJudge.Judge(settle.YawAlone, settle.PitchAlone, true, false, true, true);
            Assert.That(r.Grade, Is.EqualTo(LandingGrade.Stomp));
        }

        [Test]
        public void AFlipThatWouldNotMakeIt_CountsWhereItWasHeading()
        {
            // Held, 120 degrees round with a third of a second to go: heading for 225, so past half way
            var flip = new FlipState { Phase = FlipPhase.Driving, Direction = -1, Pitch = -120f };
            var settle = new LandingSettle();
            settle.Begin(flip, 0f, 0f, FlipRules.FlipRate, true, LandingSettle.Seconds);
            Assert.That(settle.PitchAlone, Is.EqualTo(-225f).Within(0.01f));
            Assert.That(settle.PitchTarget, Is.EqualTo(-360f));
            Assert.That(FlipRules.Flips(settle.PitchTarget), Is.EqualTo(1), "a back flip");
            Assert.That(LandingJudge.Judge(0f, settle.PitchAlone, true, false, true).Grade, Is.EqualTo(LandingGrade.Crash), "a wreck without the help");
            Assert.That(LandingJudge.Judge(0f, settle.PitchAlone, true, false, true, true).Grade, Is.EqualTo(LandingGrade.Clean), "and a clean landing with it");
        }

        [Test]
        public void AHopsSteering_IsLeftAlone()
        {
            var settle = new LandingSettle();
            settle.Begin(new FlipState(), 17f, 90f, FlipRules.FlipRate, false, 0.2f);
            Assert.That(settle.YawTarget, Is.EqualTo(17f));
            Assert.That(settle.PitchTarget, Is.EqualTo(0f));
        }

        [Test]
        public void TheTurn_IsNeverAJump()
        {
            Assert.That(LandingSettle.Step(0f, 180f, 0.3f, Dt), Is.LessThan(LandingSettle.MaxRate * Dt + 1e-3f));
            Assert.That(LandingSettle.Step(0f, 180f, 0f, Dt), Is.EqualTo(LandingSettle.MaxRate * Dt).Within(1e-3f), "late: as fast as it may");
            Assert.That(LandingSettle.Step(0f, 5f, 0f, Dt), Is.EqualTo(5f));
            Assert.That(LandingSettle.Step(7f, 180f, 0.3f, 0f), Is.EqualTo(7f));
        }

        [Test]
        public void TimeToSnow_IsAFallsTime()
        {
            Assert.That(LandingSettle.TimeToSnow(10f, 0f, 20f), Is.EqualTo(1f).Within(1e-4f), "dropped from 10 m");
            Assert.That(LandingSettle.TimeToSnow(10f, 10f, 20f), Is.EqualTo(0.618f).Within(1e-3f), "thrown down");
            Assert.That(LandingSettle.TimeToSnow(0f, -10f, 20f), Is.EqualTo(1f).Within(1e-4f), "just taken off: up and back down");
            Assert.That(LandingSettle.TimeToSnow(-0.3f, -10f, 20f), Is.GreaterThan(0.9f), "the board still in the snow's reach as it leaves");
            Assert.That(LandingSettle.TimeToSnow(0f, 3f, 20f), Is.EqualTo(0f), "there");
            Assert.That(LandingSettle.TimeToSnow(6f, 3f, 0f), Is.EqualTo(2f).Within(1e-4f), "a glide");
            Assert.That(float.IsPositiveInfinity(LandingSettle.TimeToSnow(6f, -3f, 0f)), Is.True);
        }
    }
}
