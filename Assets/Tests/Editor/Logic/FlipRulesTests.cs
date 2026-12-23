using NUnit.Framework;
using Shredsquatch.Player;
using Shredsquatch.Tricks;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Flips and rodeos anywhere in the air (FlipRules, batch 8): a held push turns at the flip rate after
    /// a short ease-in, a release finishes to the next upright and stops, every whole turn counts, and a
    /// rodeo is a back flip with 540 of yaw to each flip that also finishes on a whole half turn.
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
        public void ARodeoTap_IsABacksideRodeo540()
        {
            var s = new FlipState();
            float yaw = Run(ref s, 0, 1, 1, 76);
            Assert.That(s.Phase, Is.EqualTo(FlipPhase.Upright));
            Assert.That(s.Pitch, Is.EqualTo(-360f), "a back flip");
            Assert.That(yaw, Is.EqualTo(540f).Within(1e-3f), "with 540 of yaw");
            int flips = FlipRules.Flips(s.Pitch), half = FlipRules.HalfTurns(yaw);
            Assert.That(FlipRules.RodeoName(flips, s.RodeoSide, half), Is.EqualTo("Backside Rodeo 540"));
            Assert.That(FlipRules.RodeoPoints(flips, half), Is.EqualTo(3500));
        }

        [Test]
        public void ARodeoHeldPastAFlip_IsADouble1080_OnTheLeftFrontside()
        {
            var s = new FlipState();
            float yaw = Run(ref s, 0, -1, 78, 170);
            Assert.That(s.Pitch, Is.EqualTo(-720f));
            Assert.That(yaw, Is.EqualTo(-1080f).Within(1e-3f));
            Assert.That(FlipRules.RodeoName(2, s.RodeoSide, FlipRules.HalfTurns(yaw)), Is.EqualTo("Double Frontside Rodeo 1080"));
            Assert.That(FlipRules.RodeoPoints(2, 6), Is.EqualTo(8000));
        }

        [Test]
        public void TheStickAddsToARodeo_AndItStillFinishesOnAHalfTurn()
        {
            foreach (float stick in new[] { 6f, -6f, 3f })
            foreach (int hold in new[] { 15, 30, 42 })
            {
                var s = new FlipState();
                float yaw = Run(ref s, 0, -1, hold, 120, stick);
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
