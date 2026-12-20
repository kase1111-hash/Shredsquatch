using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The bear chase: its speed bands (the mirror of the Sasquatch's rubber band), how a throw
    /// trips it, the tag, and every way the chase can end, in the order they are checked.
    /// </summary>
    [TestFixture]
    public class BearChaseRulesTests
    {
        private const float Dt = 1f / 60f;

        // ---- Speed ----

        [Test]
        public void TargetSpeed_GivesEachBandAtItsEdges()
        {
            float top = BearChase.RiderTop;
            Assert.AreEqual(BearChase.DawdleShare * top, BearChase.TargetSpeed(120.01f, false), 1e-4f, "far behind: it dawdles");
            Assert.AreEqual(BearChase.RunShare * top, BearChase.TargetSpeed(120f, false), 1e-4f, "at the far edge it still runs");
            Assert.AreEqual(BearChase.RunShare * top, BearChase.TargetSpeed(119.99f, false), 1e-4f);
            Assert.AreEqual(BearChase.RunShare * top, BearChase.TargetSpeed(30.01f, false), 1e-4f);
            Assert.AreEqual(BearChase.RunShare * top, BearChase.TargetSpeed(30f, false), 1e-4f);
            Assert.AreEqual(BearChase.SprintShare * top, BearChase.TargetSpeed(29.99f, false), 1e-4f, "close: it sprints");
            Assert.AreEqual(BearChase.SprintShare * top, BearChase.TargetSpeed(-5f, false), 1e-4f, "just past it: it sprints");

            foreach (float gap in new[] { -5f, 10f, 60f, 150f })
            {
                Assert.AreEqual(BearChase.DownShare * top, BearChase.TargetSpeed(gap, true), 1e-4f,
                    "the rider down at " + gap + " m: it simply runs on");
            }
        }

        [Test]
        public void EveryBand_IsBelowAFlawlessTuck_AndTheRunBandAboveAFastRun()
        {
            Assert.AreEqual(120f / 3.6f, BearChase.RiderTop, 1e-3f, "the rider's top speed in a tuck");
            foreach (float share in new[] { BearChase.DawdleShare, BearChase.RunShare, BearChase.SprintShare, BearChase.DownShare })
            {
                Assert.Less(share * BearChase.RiderTop, BearChase.RiderTop, "a flawless tuck always gains on it");
            }

            Assert.Greater(BearChase.RunShare * BearChase.RiderTop, Constants.Score.FastRunAverageKmh / 3.6f,
                "a merely fast rider needs a throw to catch it");
            Assert.Less(BearChase.DawdleShare, BearChase.RunShare);
            Assert.Less(BearChase.RunShare, BearChase.SprintShare);
        }

        [Test]
        public void Speed_FollowsItsBandAtTheRate()
        {
            BearChase chase = Running(60f);
            float target = BearChase.TargetSpeed(60f, false);
            Assert.AreEqual(target, chase.Speed, 0.05f, "settled in its band");

            float before = chase.Speed;
            chase.Step(0.1f, BearView.At(10f, 10f));
            float expected = before + (BearChase.TargetSpeed(10f, false) - before) * (1f - MathF.Exp(-BearChase.SpeedRate * 0.1f));
            Assert.AreEqual(expected, chase.Speed, 1e-3f, "it changes speed at SpeedRate a second");
        }

        // ---- Whole chases (one dimension, the rider straight down at a steady speed) ----

        [Test]
        public void FlawlessTuck_TagsItUnaided()
        {
            BearEnd end = Ride(BearChase.RiderTop, false, 200f, out float seconds, out int stumbles);
            Assert.AreEqual(BearEnd.Tagged, end, "a perfect line closes the gap without a throw");
            Assert.AreEqual(0, stumbles);
            Assert.Less(seconds, BearChase.MaxSeconds);
            Assert.Greater(seconds, 15f, "but it takes a long while");
        }

        [Test]
        public void FastRunAverage_NeverCatchesItUnaided()
        {
            BearEnd end = Ride(Constants.Score.FastRunAverageKmh / 3.6f, false, 160f, out _, out _);
            Assert.AreEqual(BearEnd.TimedOut, end, "an average line never closes the gap");
        }

        [Test]
        public void UntuckedRider_LosesIt()
        {
            BearEnd end = Ride(16.4f, false, 160f, out float seconds, out _);
            Assert.AreEqual(BearEnd.Outran, end);
            Assert.Less(seconds, 20f, "it is gone within seconds");
        }

        [Test]
        public void GoodRider_TagsItWithAFewStumbles()
        {
            BearEnd end = Ride(110f / 3.6f, true, 160f, out float seconds, out int stumbles);
            Assert.AreEqual(BearEnd.Tagged, end, "throwing whenever a throw can trip it");
            Assert.That(stumbles, Is.InRange(1, 4), "a few stumbles, not one and not a dozen");
            Assert.Less(seconds, BearChase.MaxSeconds);
        }

        [Test]
        public void FastRider_NeedsStumblesToTagIt()
        {
            float fast = Constants.Score.FastRunAverageKmh / 3.6f;
            Assert.AreNotEqual(BearEnd.Tagged, Ride(fast, false, 160f, out _, out _));
            Assert.AreEqual(BearEnd.Tagged, Ride(fast, true, 160f, out _, out int stumbles), "throws make the difference");
            Assert.That(stumbles, Is.InRange(2, 8));
        }

        // ---- The startle ----

        [Test]
        public void WaitingBear_StartlesWhenTheRiderComesClose()
        {
            var chase = new BearChase();
            chase.Step(Dt, BearView.At(BearChase.StartleGap + 0.1f, BearChase.StartleGap + 0.1f));
            Assert.AreEqual(BearState.Waiting, chase.State);
            Assert.IsFalse(chase.Active);

            chase.Step(Dt, BearView.At(60f, BearChase.StartleGap + 5f));
            Assert.AreEqual(BearState.Waiting, chase.State, "60 m up the slope but well off to the side: not close yet");

            chase.Step(Dt, BearView.At(BearChase.StartleGap - 5f, BearChase.StartleGap));
            Assert.AreEqual(BearState.Startled, chase.State);
            Assert.IsTrue(chase.Active, "the chase is on from the startle");
        }

        [Test]
        public void WaitingBear_RiderGoingByFarOff_LeavesItWaiting()
        {
            var chase = new BearChase();
            for (float gap = 150f; gap > -150f; gap -= 2f)
            {
                chase.Step(Dt, BearView.At(gap, (float)Math.Sqrt(gap * gap + 120f * 120f)));
            }
            Assert.AreEqual(BearState.Waiting, chase.State, "120 m off to the side, out of sight");
            Assert.AreEqual(BearEnd.None, chase.End);
        }

        [Test]
        public void WaitingBear_StartlesAfterBeingInViewAWhile()
        {
            var chase = new BearChase();
            BearView view = BearView.At(150f, 150f);
            view.EscapeGap = 160f;
            view.Seen = true;

            Step(chase, view, BearChase.SeenSeconds - 0.1f);
            Assert.AreEqual(BearState.Waiting, chase.State, "not yet");
            Step(chase, view, 0.2f);
            Assert.AreEqual(BearState.Startled, chase.State, "seen for SeenSeconds");

            var far = new BearChase();
            BearView beyond = BearView.At(170f, 170f);
            beyond.EscapeGap = 160f;
            beyond.Seen = true;
            Step(far, beyond, 10f);
            Assert.AreEqual(BearState.Waiting, far.State, "never startled where it would get away at once");

            var unseen = new BearChase();
            Step(unseen, BearView.At(150f, 150f), 10f);
            Assert.AreEqual(BearState.Waiting, unseen.State, "out of sight it waits");
        }

        [Test]
        public void Startle_RearsInPlace_ThenRuns()
        {
            var chase = new BearChase();
            Assert.IsTrue(chase.Startle());
            Assert.IsFalse(chase.Startle(), "only a waiting bear startles");

            Step(chase, BearView.At(60f, 60f), BearChase.StartleSeconds - 0.05f);
            Assert.AreEqual(BearState.Startled, chase.State);
            Assert.AreEqual(0f, chase.Speed, "up on its hind legs");

            Step(chase, BearView.At(60f, 60f), 0.1f);
            Assert.AreEqual(BearState.Running, chase.State);
            Step(chase, BearView.At(60f, 60f), 0.5f);
            Assert.Greater(chase.Speed, 10f, "off down the slope");
        }

        // ---- The stumble ----

        [Test]
        public void Stumble_OnlyWhileRunning_AfterItsFirstSeconds_ThenNotDuringItsImmunity()
        {
            var chase = new BearChase();
            Assert.IsFalse(chase.TryStumble(), "waiting");

            chase.Startle();
            Assert.IsFalse(chase.TryStumble(), "rearing");

            Step(chase, BearView.At(60f, 60f), BearChase.StartleSeconds + BearChase.FirstStumbleAfter - 0.1f);
            Assert.AreEqual(BearState.Running, chase.State);
            Assert.IsFalse(chase.CanStumble);
            Assert.IsFalse(chase.TryStumble(), "too early in its run");

            Step(chase, BearView.At(60f, 60f), 0.2f);
            Assert.IsTrue(chase.CanStumble);
            Assert.IsTrue(chase.TryStumble(), "running for long enough");
            Assert.AreEqual(BearState.Stumbling, chase.State);
            Assert.IsTrue(chase.IsStumbling);
            Assert.IsFalse(chase.TryStumble(), "already stumbling");

            Step(chase, BearView.At(60f, 60f), BearChase.StumbleSeconds * 0.5f);
            Assert.AreEqual(BearState.Stumbling, chase.State, "down");
            Assert.Greater(chase.Daze, 0.5f, "and dazed");

            Step(chase, BearView.At(60f, 60f), BearChase.StumbleSeconds * 0.5f - 0.1f);
            Assert.AreEqual(BearState.Stumbling, chase.State, "still down");

            Step(chase, BearView.At(60f, 60f), 0.2f);
            Assert.AreEqual(BearState.Running, chase.State, "up again after StumbleSeconds");
            Assert.AreEqual(0f, chase.Daze);
            Assert.IsFalse(chase.TryStumble(), "shaking it off");

            Step(chase, BearView.At(60f, 60f), BearChase.StumbleImmunity - 0.3f);
            Assert.IsFalse(chase.TryStumble(), "still shaking it off");

            Step(chase, BearView.At(60f, 60f), 0.4f);
            Assert.IsTrue(chase.TryStumble(), "tripped again once the immunity is over");
        }

        [Test]
        public void Stumble_KeepsHalfItsSpeedAtOnce_ThenSlowsFurther()
        {
            BearChase chase = Running(20f);
            float before = chase.Speed;
            Assert.IsTrue(chase.TryStumble());
            Assert.LessOrEqual(chase.Speed, before * BearChase.StumbleSpeedKept + 1e-4f);

            float halved = chase.Speed;
            chase.Step(0.1f, BearView.At(20f, 20f));
            Assert.Less(chase.Speed, halved, "slowing while it stumbles");
        }

        [Test]
        public void OneStumble_AtSprintSpeed_GivesAFlawlessRiderTwentyToThirtyMetres()
        {
            BearChase tripped = Running(10f);
            BearChase clean = Running(10f);
            Assert.AreEqual(BearChase.SprintShare * BearChase.RiderTop, clean.Speed, 0.1f, "sprinting");

            Assert.IsTrue(tripped.TryStumble());
            float lost = 0f;
            for (float t = 0f; t < 6f; t += Dt)
            {
                // The rider stays close behind (sprint band) and never in reach of a tag
                BearView view = BearView.At(10f, 100f);
                tripped.Step(Dt, view);
                clean.Step(Dt, view);
                lost += (clean.Speed - tripped.Speed) * Dt;
            }

            Assert.That(lost, Is.InRange(20f, 30f), "about half what a Sasquatch daze is worth");
        }

        // ---- The tag ----

        [Test]
        public void Tag_WithinReachAndHeight_Once()
        {
            Assert.IsTrue(BearChase.InTagRange(BearChase.TagRadius, BearChase.TagHeight));
            Assert.IsTrue(BearChase.InTagRange(1f, -BearChase.TagHeight));
            Assert.IsFalse(BearChase.InTagRange(BearChase.TagRadius + 0.01f, 0f));
            Assert.IsFalse(BearChase.InTagRange(1f, 3f), "flying over it");

            BearChase chase = Running(20f);
            Assert.AreEqual(BearEnd.None, chase.Step(Dt, BearView.At(4f, 3.6f)), "just out of reach");
            Assert.AreEqual(BearEnd.Tagged, chase.Step(Dt, BearView.At(2f, 3.4f)));
            Assert.AreEqual(BearState.Tagged, chase.State);
            Assert.AreEqual(BearEnd.Tagged, chase.End);
            Assert.IsFalse(chase.Active);

            for (int i = 0; i < 300; i++)
            {
                Assert.AreEqual(BearEnd.None, chase.Step(Dt, BearView.At(0f, 0.5f)), "tagged once only");
            }
        }

        [Test]
        public void Tag_NeverWhileTheRiderIsDown_NorFromAbove()
        {
            BearChase chase = Running(20f);
            BearView down = BearView.At(1f, 1f);
            down.RiderDown = true;
            Assert.AreEqual(BearEnd.None, chase.Step(Dt, down), "a tumbling rider cannot tag it");
            Assert.AreEqual(BearEnd.None, chase.Step(Dt, BearView.At(1f, 1f, 3f)), "3 m above it");
            Assert.AreEqual(BearEnd.Tagged, chase.Step(Dt, BearView.At(1f, 1f, 2f)));
        }

        [Test]
        public void Tag_WhileItStumbles_AndWhileItRears()
        {
            BearChase stumbling = Running(20f);
            Assert.IsTrue(stumbling.TryStumble());
            Assert.AreEqual(BearEnd.Tagged, stumbling.Step(Dt, BearView.At(2f, 2f)), "a stumbling bear can be tagged");

            var rearing = new BearChase();
            rearing.Startle();
            Assert.AreEqual(BearEnd.Tagged, rearing.Step(Dt, BearView.At(2f, 2f)), "so can a rearing one");
        }

        [Test]
        public void AfterATag_ItTumblesSitsThenLumbersOff()
        {
            BearChase chase = Running(20f);
            chase.Step(Dt, BearView.At(1f, 1f));
            Assert.AreEqual(BearState.Tagged, chase.State);
            Assert.IsFalse(chase.TryStumble(), "nothing to trip");

            Step(chase, BearView.At(1f, 1f), BearChase.TumbleSeconds + BearChase.SitSeconds - 0.1f);
            Assert.AreEqual(BearState.Tagged, chase.State, "still sitting");
            Assert.Less(chase.Speed, 5f, "come to rest");

            Step(chase, BearView.At(1f, 1f), 0.2f);
            Assert.AreEqual(BearState.Leaving, chase.State);
            Step(chase, BearView.At(1f, 1f), 6f);
            Assert.AreEqual(BearChase.LumberSpeed, chase.Speed, 0.5f, "lumbering off");
            Assert.AreEqual(BearEnd.Tagged, chase.End);
        }

        // ---- The endings ----

        [Test]
        public void Outran_BeyondTheEscapeGap()
        {
            BearChase chase = Running(60f);
            BearView view = BearView.At(160f, 160f);
            view.EscapeGap = 160f;
            Assert.AreEqual(BearEnd.None, chase.Step(Dt, view), "at the escape gap: not yet");
            view.Gap = 160.1f;
            Assert.AreEqual(BearEnd.Outran, chase.Step(Dt, view));
            Assert.AreEqual(BearState.Leaving, chase.State);
        }

        [Test]
        public void TimedOut_AfterMaxSecondsOfRunning()
        {
            BearChase chase = Running(60f);
            float ran = chase.RunTime;
            BearEnd end = BearEnd.None;
            while (end == BearEnd.None && ran < 100f)
            {
                end = chase.Step(0.1f, BearView.At(60f, 60f));
                ran += 0.1f;
            }
            Assert.AreEqual(BearEnd.TimedOut, end);
            Assert.AreEqual(BearChase.MaxSeconds, chase.RunTime, 0.11f);
        }

        [Test]
        public void Passed_WhenTheRiderGoesByWithoutATag()
        {
            BearChase chase = Running(20f);
            Assert.AreEqual(BearEnd.None, chase.Step(Dt, BearView.At(-9.9f, 12f)));
            Assert.AreEqual(BearEnd.Passed, chase.Step(Dt, BearView.At(-10.1f, 12f)));
        }

        [Test]
        public void Sasquatch_NearTheBear_SendsItOff()
        {
            BearChase chase = Running(60f);
            BearView view = BearView.At(60f, 60f);
            view.SasquatchOut = true;
            view.SasquatchDistance = BearChase.SasquatchFlee + 1f;
            Assert.AreEqual(BearEnd.None, chase.Step(Dt, view));

            view.SasquatchOut = false;
            view.SasquatchDistance = 1f;
            Assert.AreEqual(BearEnd.None, chase.Step(Dt, view), "not out: not there");

            view.SasquatchOut = true;
            view.SasquatchDistance = BearChase.SasquatchFlee - 1f;
            Assert.AreEqual(BearEnd.Sasquatch, chase.Step(Dt, view));
        }

        [Test]
        public void EndOfSnow_AboveTheGlacier()
        {
            Assert.AreEqual(WildlifeRules.LimitZ - 100f, BearChase.EndOfSnowZ);

            BearChase chase = Running(60f);
            BearView view = BearView.At(60f, 60f);
            view.Z = BearChase.EndOfSnowZ - 1f;
            Assert.AreEqual(BearEnd.None, chase.Step(Dt, view));
            view.Z = BearChase.EndOfSnowZ;
            Assert.AreEqual(BearEnd.EndOfSnow, chase.Step(Dt, view));
        }

        [Test]
        public void Endings_AreCheckedInOrder()
        {
            // The tag first
            BearChase chase = Running(20f);
            BearView all = BearView.At(1f, 1f);
            all.SasquatchOut = true;
            all.SasquatchDistance = 10f;
            all.Z = BearChase.EndOfSnowZ + 10f;
            Assert.AreEqual(BearEnd.Tagged, chase.Step(Dt, all));

            // Then the Sasquatch, before the end of the snow
            chase = Running(20f);
            all = BearView.At(-20f, 25f);
            all.SasquatchOut = true;
            all.SasquatchDistance = 10f;
            all.Z = BearChase.EndOfSnowZ + 10f;
            Assert.AreEqual(BearEnd.Sasquatch, chase.Step(Dt, all));

            // The end of the snow before the rider going past
            chase = Running(20f);
            all.SasquatchOut = false;
            Assert.AreEqual(BearEnd.EndOfSnow, chase.Step(Dt, all));

            // The rider past it before anything later
            chase = Running(20f);
            all.Z = 0f;
            Assert.AreEqual(BearEnd.Passed, chase.Step(Dt, all));

            // Out of sight behind it before the time running out
            chase = Running(60f);
            while (chase.RunTime < BearChase.MaxSeconds - 0.05f) chase.Step(0.02f, BearView.At(60f, 60f));
            Assert.AreEqual(BearEnd.Outran, chase.Step(0.1f, BearView.At(300f, 300f)));
        }

        [Test]
        public void Stop_EndsOnlyAChaseThatIsOn()
        {
            var waiting = new BearChase();
            Assert.IsFalse(waiting.Stop(BearEnd.RunOver), "no chase to end");
            Assert.AreEqual(BearState.Waiting, waiting.State);

            BearChase chase = Running(60f);
            Assert.IsFalse(chase.Stop(BearEnd.None));
            Assert.IsTrue(chase.Stop(BearEnd.RunOver));
            Assert.AreEqual(BearEnd.RunOver, chase.End);
            Assert.AreEqual(BearState.Leaving, chase.State);
            Assert.IsFalse(chase.Stop(BearEnd.Outran), "already over");

            Step(chase, BearView.At(60f, 60f), 8f);
            Assert.AreEqual(BearChase.LopeSpeed, chase.Speed, 0.5f, "loping off");
        }

        [Test]
        public void EscapeGap_FollowsTheFogWithinItsLimits()
        {
            Assert.AreEqual(BearChase.MinEscapeGap, BearChase.EscapeGapFor(60f));
            Assert.AreEqual(170f, BearChase.EscapeGapFor(170f));
            Assert.AreEqual(BearChase.MaxEscapeGap, BearChase.EscapeGapFor(float.MaxValue), "no fog");
            Assert.AreEqual(BearChase.MaxEscapeGap, BearChase.EscapeGapFor(float.NaN));
        }

        [Test]
        public void Reset_ClearsEverything()
        {
            BearChase chase = Running(20f);
            chase.TryStumble();
            chase.Step(Dt, BearView.At(1f, 1f));
            chase.Vanish();
            Assert.AreEqual(BearState.Gone, chase.State);

            chase.Reset();
            Assert.AreEqual(BearState.Waiting, chase.State);
            Assert.AreEqual(BearEnd.None, chase.End);
            Assert.AreEqual(0f, chase.Speed);
            Assert.AreEqual(0f, chase.Elapsed);
            Assert.AreEqual(0f, chase.RunTime);
            Assert.AreEqual(0f, chase.SinceEnd);
            Assert.IsFalse(chase.IsStumbling);

            chase.Startle();
            Step(chase, BearView.At(60f, 60f), BearChase.StartleSeconds + BearChase.FirstStumbleAfter + 0.1f);
            Assert.IsTrue(chase.TryStumble(), "no immunity left over from before");
        }

        // ---- Helpers ----

        // A bear that startled and has run for three seconds with the rider gap metres behind it
        private static BearChase Running(float gap)
        {
            var chase = new BearChase();
            chase.Startle();
            Step(chase, BearView.At(gap, Math.Max(gap, 10f)), BearChase.StartleSeconds + 3f);
            Assert.AreEqual(BearState.Running, chase.State, "running");
            return chase;
        }

        private static void Step(BearChase chase, BearView view, float seconds)
        {
            for (float t = 0f; t < seconds - 1e-4f; t += Dt) chase.Step(Dt, view);
        }

        // The rider rides straight down at riderSpeed toward a bear waiting 100 m ahead; with
        // throw, it trips the bear whenever a throw would (within snowball range). How it ends.
        private static BearEnd Ride(float riderSpeed, bool throwing, float escapeGap, out float seconds, out int stumbles)
        {
            var chase = new BearChase();
            float rider = 0f;
            float bear = 100f;
            stumbles = 0;

            for (seconds = 0f; seconds < 120f; seconds += Dt)
            {
                float gap = bear - rider;
                if (throwing && chase.CanStumble && gap <= 120f && chase.TryStumble()) stumbles++;

                BearView view = BearView.At(gap, Math.Abs(gap));
                view.EscapeGap = escapeGap;
                BearEnd end = chase.Step(Dt, view);
                if (end != BearEnd.None) return end;

                rider += riderSpeed * Dt;
                if (chase.Active) bear += chase.Speed * Dt;
            }
            return BearEnd.None;
        }
    }
}
