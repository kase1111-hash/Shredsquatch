using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A snow fox's mind: it sees the rider at the alert range, stares, lies down while its coat
    /// takes on the snow, and lies still while the rider goes by. Too close, a hit or a near
    /// miss and it breaks cover, its coat back in a fifth of a second. Each piece of news comes
    /// once, and it never hides twice.
    /// </summary>
    [TestFixture]
    public class FoxBrainTests
    {
        private const float Frame = 1f / 60f;

        private static FoxSenses Rider(float distance, float speed = 20f)
        {
            return new FoxSenses { RiderDistance = distance, RiderSpeed = speed, SasquatchDistance = float.MaxValue };
        }

        // A fox that has seen a rider standing off at 40 m and has gone into hiding
        private static FoxBrain HiddenFox(uint seed)
        {
            var brain = new FoxBrain();
            brain.Start(seed, false);
            for (int i = 0; i < 600 && brain.State != FoxState.Hidden; i++) brain.Step(Frame, Rider(40f));
            Assert.AreEqual(FoxState.Hidden, brain.State, "seed " + seed);
            return brain;
        }

        [Test]
        public void AStandingFox_SeesTheRiderAtTheAlertRange()
        {
            var brain = new FoxBrain();
            Assert.AreEqual(FoxState.Gone, brain.State, "nothing until it comes out");

            brain.Start(7u, false);
            Assert.AreEqual(FoxState.Standing, brain.State);
            Assert.AreEqual(0f, brain.Camouflage);

            Assert.AreEqual(FoxSignal.None, brain.Step(Frame, Rider(FoxRules.AlertRange + 0.5f)));
            Assert.AreEqual(FoxState.Standing, brain.State, "the rider is not near enough yet");

            Assert.AreEqual(FoxSignal.Alerted, brain.Step(Frame, Rider(FoxRules.AlertRange - 0.5f)));
            Assert.AreEqual(FoxState.Alert, brain.State);
            Assert.AreEqual(0f, brain.TargetSpeed, "it stops");
            Assert.AreEqual(1f, brain.Alertness, "ears up");
            Assert.AreEqual(0f, brain.Camouflage, "still its own colour");
        }

        [Test]
        public void TheFox_StaresThenLiesDownThenHides_InThatOrder()
        {
            for (uint seed = 1; seed <= 40; seed++)
            {
                var brain = new FoxBrain();
                brain.Start(seed, false);

                var states = new List<FoxState> { brain.State };
                int alerted = 0;
                int hidden = 0;
                float time = 0f;
                float hiddenAt = -1f;
                for (int i = 0; i < 600; i++)
                {
                    FoxSignal signal = brain.Step(Frame, Rider(40f));
                    time += Frame;
                    if ((signal & FoxSignal.Alerted) != 0) alerted++;
                    if ((signal & FoxSignal.Hidden) != 0)
                    {
                        hidden++;
                        hiddenAt = time;
                    }
                    Assert.AreEqual(0, (int)(signal & FoxSignal.Bolted), "the rider stays off: it never runs");
                    if (states[states.Count - 1] != brain.State) states.Add(brain.State);
                }

                CollectionAssert.AreEqual(
                    new[] { FoxState.Standing, FoxState.Alert, FoxState.Hiding, FoxState.Hidden }, states, "seed " + seed);
                Assert.AreEqual(1, alerted, "it says it saw the rider once");
                Assert.AreEqual(1, hidden, "it says it hid once");

                float soonest = FoxRules.AlertMinSeconds + FoxRules.HideMinSeconds;
                float latest = FoxRules.AlertMaxSeconds + FoxRules.HideMaxSeconds;
                Assert.That(hiddenAt, Is.InRange(soonest, latest + 3f * Frame), "seed " + seed + ": stare, then lie down");
                Assert.That(brain.HideSeconds, Is.InRange(FoxRules.HideMinSeconds, FoxRules.HideMaxSeconds));
            }
        }

        [Test]
        public void Camouflage_RampsToTheSnowOverAboutASecond_AsItLiesDown()
        {
            for (uint seed = 1; seed <= 20; seed++)
            {
                var brain = new FoxBrain();
                brain.Start(seed, false);

                float time = 0f;
                float rampStart = -1f;
                float rampEnd = -1f;
                float last = 0f;
                float lastLie = 0f;
                for (int i = 0; i < 600 && brain.State != FoxState.Hidden; i++)
                {
                    brain.Step(Frame, Rider(30f));
                    time += Frame;

                    if (brain.State == FoxState.Standing || brain.State == FoxState.Alert)
                    {
                        Assert.AreEqual(0f, brain.Camouflage, "its own coat until it lies down");
                        Assert.AreEqual(0f, brain.Lie);
                    }

                    Assert.GreaterOrEqual(brain.Camouflage, last, "the coat only goes toward the snow");
                    Assert.GreaterOrEqual(brain.Lie, lastLie, "it only goes down");
                    if (rampStart < 0f && brain.Camouflage > 0f) rampStart = time - Frame;
                    if (rampEnd < 0f && brain.Camouflage >= 1f) rampEnd = time;
                    last = brain.Camouflage;
                    lastLie = brain.Lie;
                }

                Assert.AreEqual(FoxState.Hidden, brain.State);
                Assert.AreEqual(1f, brain.Camouflage, "blended in");
                Assert.AreEqual(1f, brain.Lie, "curled up");
                Assert.AreEqual(FoxRules.SinkDepth, brain.Sink, 1e-6f, "settled into the snow");
                Assert.AreEqual(FoxRules.CamouflageInSeconds, rampEnd - rampStart, 2.5f * Frame,
                    "seed " + seed + ": the coat turns over about a second");
            }
        }

        [Test]
        public void HidingCamouflage_EndsAsTheFoxSettles()
        {
            foreach (float hide in new[] { FoxRules.HideMinSeconds, 1.25f, FoxRules.HideMaxSeconds })
            {
                float start = hide - FoxRules.CamouflageInSeconds;
                Assert.AreEqual(0f, FoxBrain.HidingCamouflage(0f, hide), 1e-6f);
                Assert.AreEqual(0f, FoxBrain.HidingCamouflage(start, hide), 1e-6f);
                Assert.AreEqual(0.5f, FoxBrain.HidingCamouflage(start + 0.5f * FoxRules.CamouflageInSeconds, hide), 1e-5f);
                Assert.AreEqual(1f, FoxBrain.HidingCamouflage(hide, hide), 1e-6f);
                Assert.AreEqual(1f, FoxBrain.HidingCamouflage(hide + 5f, hide), 1e-6f);
            }
        }

        [Test]
        public void AHiddenFox_LiesStillWhileTheRiderGoesBy()
        {
            FoxBrain brain = HiddenFox(3u);

            // The rider comes down, passes just outside the bolt range, and goes on
            float[] path = { 50f, 30f, 15f, 9f, FoxRules.BoltRange + 0.1f, 9f, 20f, 60f, 200f };
            foreach (float distance in path)
            {
                for (int i = 0; i < 10; i++)
                {
                    Assert.AreEqual(FoxSignal.None, brain.Step(Frame, Rider(distance)), "at " + distance + " m");
                }
                Assert.AreEqual(FoxState.Hidden, brain.State, "at " + distance + " m");
                Assert.AreEqual(0f, brain.TargetSpeed, "it lies still");
                Assert.AreEqual(1f, brain.Camouflage);
            }
        }

        [Test]
        public void TheRiderTooClose_MakesAHiddenFoxBreakCover()
        {
            FoxBrain brain = HiddenFox(5u);

            Assert.AreEqual(FoxSignal.Bolted, brain.Step(Frame, Rider(FoxRules.BoltRange - 0.1f)));
            Assert.AreEqual(FoxState.Bolting, brain.State);
            Assert.IsTrue(brain.WasHidden, "the rider found it");
            Assert.AreEqual(brain.RunSpeed, brain.TargetSpeed);
            Assert.That(brain.RunSpeed, Is.InRange(FoxRules.RunMinSpeed, FoxRules.RunMaxSpeed));
        }

        [Test]
        public void ARiderCreepingUp_GetsCloserBeforeItBolts()
        {
            Assert.AreEqual(FoxRules.CreepBoltRange, FoxRules.BoltRangeFor(FoxRules.CreepSpeed - 0.5f));
            Assert.AreEqual(FoxRules.BoltRange, FoxRules.BoltRangeFor(FoxRules.CreepSpeed + 0.5f));
            Assert.AreEqual(5f, FoxRules.CreepBoltRange);

            FoxBrain brain = HiddenFox(9u);
            Assert.AreEqual(FoxSignal.None, brain.Step(Frame, Rider(6f, 1f)), "creeping at 6 m: it keeps still");
            Assert.AreEqual(FoxState.Hidden, brain.State);
            Assert.AreEqual(FoxSignal.Bolted, brain.Step(Frame, Rider(4.9f, 1f)), "but not at 5 m");
            Assert.IsTrue(brain.WasHidden);

            FoxBrain other = HiddenFox(10u);
            Assert.AreEqual(FoxSignal.Bolted, other.Step(Frame, Rider(6f, 15f)), "riding past at 6 m it bolts");
        }

        [Test]
        public void AFoxThatRunsBeforeItHid_WasNotFound()
        {
            var brain = new FoxBrain();
            brain.Start(4u, false);

            Assert.AreEqual(FoxSignal.Bolted, brain.Bolt(), "a hit while it stands");
            Assert.AreEqual(FoxState.Bolting, brain.State);
            Assert.IsFalse(brain.WasHidden);
            Assert.AreEqual(FoxSignal.None, brain.Bolt(), "already running");

            for (int i = 0; i < 300; i++)
            {
                FoxSignal signal = brain.Step(Frame, Rider(3f));
                Assert.AreEqual(FoxSignal.None, signal, "it said so once");
            }
        }

        [Test]
        public void AFoxRunningBeforeTheRiderGetsClose_RanBeforeItHid()
        {
            // The rider comes straight into the bolt range from far off: it runs without staring first
            var brain = new FoxBrain();
            brain.Start(8u, false);
            FoxSignal signal = brain.Step(Frame, Rider(FoxRules.BoltRange - 1f));
            Assert.AreEqual(FoxSignal.Bolted, signal);
            Assert.IsFalse(brain.WasHidden);
        }

        [Test]
        public void ANearlyHiddenFox_ThatIsHit_WasFound()
        {
            var brain = new FoxBrain();
            brain.Start(12u, false);
            for (int i = 0; i < 600 && !(brain.State == FoxState.Hiding && brain.Camouflage >= 0.6f); i++)
            {
                brain.Step(Frame, Rider(40f));
            }
            Assert.AreEqual(FoxState.Hiding, brain.State);
            brain.Bolt();
            Assert.IsTrue(brain.WasHidden, "its coat was already mostly snow");

            var early = new FoxBrain();
            early.Start(12u, false);
            for (int i = 0; i < 600 && early.State != FoxState.Hiding; i++) early.Step(Frame, Rider(40f));
            early.Bolt();
            Assert.IsFalse(early.WasHidden, "it had only just begun to lie down");
        }

        [Test]
        public void ItBreaksCover_InAFifthOfASecond()
        {
            FoxBrain brain = HiddenFox(6u);
            brain.Bolt();

            brain.Step(0.1f, Rider(30f));
            Assert.AreEqual(0.5f, brain.Camouflage, 1e-4f, "half way back to its own coat");

            brain.Step(0.1f + 1e-4f, Rider(30f));
            Assert.AreEqual(0f, brain.Camouflage, "its own coat again");
            Assert.AreEqual(0f, brain.Lie, "up on its feet");
            Assert.AreEqual(0f, brain.Sink);
        }

        [Test]
        public void ItNeverHidesTwice()
        {
            FoxBrain brain = HiddenFox(2u);
            brain.Bolt();

            for (int i = 0; i < 600; i++)
            {
                FoxSignal signal = brain.Step(Frame, Rider(i < 300 ? 40f : 20f));
                Assert.AreEqual(FoxSignal.None, signal);
                Assert.AreEqual(FoxState.Bolting, brain.State);
            }
        }

        [Test]
        public void TheSasquatchStompingClose_MakesItBolt()
        {
            FoxBrain brain = HiddenFox(13u);
            var senses = new FoxSenses
            {
                RiderDistance = 120f,
                RiderSpeed = 20f,
                SasquatchDistance = FoxRules.SasquatchBoltRange + 1f
            };
            Assert.AreEqual(FoxSignal.None, brain.Step(Frame, senses));

            senses.SasquatchDistance = FoxRules.SasquatchBoltRange - 1f;
            Assert.AreEqual(FoxSignal.Bolted, brain.Step(Frame, senses));
            Assert.IsFalse(brain.WasHidden, "the rider never came near: nobody found it");
        }

        [Test]
        public void AHiddenFoxTheSasquatchFlushes_IsFoundOnlyIfTheRiderCameCloseEnoughToo()
        {
            // The rider gone by just out of the bolt range, the Sasquatch close behind: the rider
            // is the nearer of the two, but it was the Sasquatch that made the fox run
            FoxBrain passed = HiddenFox(15u);
            var senses = new FoxSenses { RiderDistance = 11f, RiderSpeed = 20f, SasquatchDistance = 11.9f };
            Assert.AreEqual(FoxSignal.Bolted, passed.Step(Frame, senses));
            Assert.IsFalse(passed.WasHidden, "the rider never found it");

            // The rider down beside it and creeping, the Sasquatch arriving
            FoxBrain creeping = HiddenFox(16u);
            senses = new FoxSenses { RiderDistance = 6f, RiderSpeed = 1f, SasquatchDistance = 4f };
            Assert.AreEqual(FoxSignal.Bolted, creeping.Step(Frame, senses));
            Assert.IsFalse(creeping.WasHidden, "creeping at 6 m the rider was not close enough to find it");

            // The rider riding past within the bolt range, the Sasquatch even closer: the rider found it
            FoxBrain found = HiddenFox(17u);
            senses = new FoxSenses { RiderDistance = 6f, RiderSpeed = 20f, SasquatchDistance = 4f };
            Assert.AreEqual(FoxSignal.Bolted, found.Step(Frame, senses));
            Assert.IsTrue(found.WasHidden, "the rider came within the bolt range");

            // A throw finds it whoever is about
            FoxBrain hit = HiddenFox(18u);
            Assert.AreEqual(FoxSignal.Bolted, hit.Bolt());
            Assert.IsTrue(hit.WasHidden, "hit while blended in");
        }

        [Test]
        public void AFoxThatLeft_IsGoneForGood()
        {
            FoxBrain brain = HiddenFox(14u);
            brain.Leave();

            Assert.AreEqual(FoxState.Gone, brain.State);
            Assert.AreEqual(0f, brain.Camouflage);
            Assert.AreEqual(FoxSignal.None, brain.Step(Frame, Rider(1f)));
            Assert.AreEqual(FoxSignal.None, brain.Bolt());
            Assert.AreEqual(FoxState.Gone, brain.State);
        }

        [Test]
        public void AWanderingFox_StandsAndTrotsByTurns_UntilItSeesTheRider()
        {
            var brain = new FoxBrain();
            brain.Start(11u, true);

            bool stood = false;
            bool trotted = false;
            int trots = 0;
            for (int i = 0; i < 60 * 60; i++)
            {
                FoxSignal signal = brain.Step(Frame, FoxSenses.Nothing);
                if ((signal & FoxSignal.Trotted) != 0)
                {
                    trots++;
                    float across = MathF.Abs(MathF.Sin(brain.WanderHeading));
                    Assert.GreaterOrEqual(across, MathF.Sin(0.5f * MathF.PI - 0.6f) - 1e-4f, "across the slope");
                }

                Assert.That(brain.State, Is.EqualTo(FoxState.Standing).Or.EqualTo(FoxState.Trotting));
                if (brain.State == FoxState.Standing)
                {
                    stood = true;
                    Assert.AreEqual(0f, brain.TargetSpeed);
                }
                else
                {
                    trotted = true;
                    Assert.AreEqual(FoxRules.TrotSpeed, brain.TargetSpeed);
                    Assert.Greater(brain.Sniff, 0f, "nose down");
                }
            }
            Assert.IsTrue(stood && trotted, "both, by turns");
            Assert.Greater(trots, 3);

            Assert.AreEqual(FoxSignal.Alerted, brain.Step(Frame, Rider(FoxRules.AlertRange - 1f)) & FoxSignal.Alerted);
            Assert.AreEqual(FoxState.Alert, brain.State);
        }

        [Test]
        public void AFoxPutDownByAScript_StandsWhereItWasPut()
        {
            var brain = new FoxBrain();
            brain.Start(5u, false);
            for (int i = 0; i < 60 * 60; i++)
            {
                Assert.AreEqual(FoxSignal.None, brain.Step(Frame, FoxSenses.Nothing));
                Assert.AreEqual(FoxState.Standing, brain.State);
            }
        }

        [Test]
        public void EveryFox_HasItsOwnPace_WithinTheRules_AndTheSameSeedTheSamePace()
        {
            var alerts = new HashSet<float>();
            for (uint seed = 1; seed <= 500; seed++)
            {
                var brain = new FoxBrain();
                brain.Start(seed, true);
                Assert.That(brain.AlertSeconds, Is.InRange(FoxRules.AlertMinSeconds, FoxRules.AlertMaxSeconds));
                Assert.That(brain.HideSeconds, Is.InRange(FoxRules.HideMinSeconds, FoxRules.HideMaxSeconds));
                Assert.That(brain.RunSpeed, Is.InRange(FoxRules.RunMinSpeed, FoxRules.RunMaxSpeed));
                alerts.Add(brain.AlertSeconds);

                var again = new FoxBrain();
                again.Start(seed, true);
                Assert.AreEqual(brain.AlertSeconds, again.AlertSeconds);
                Assert.AreEqual(brain.HideSeconds, again.HideSeconds);
                Assert.AreEqual(brain.RunSpeed, again.RunSpeed);
                Assert.AreEqual(brain.State, again.State);
                Assert.AreEqual(brain.WanderHeading, again.WanderHeading);
            }
            Assert.Greater(alerts.Count, 400, "foxes differ");

            for (int i = 0; i < 100; i++)
            {
                var brain = new FoxBrain();
                brain.Start((uint)i + 1u, false);
                float leg = brain.NextLegSeconds();
                Assert.That(leg, Is.InRange(FoxRules.ZigZagMinSeconds, FoxRules.ZigZagMaxSeconds));
            }
        }

        [Test]
        public void AZeroSeed_StillMakesAFox()
        {
            var brain = new FoxBrain();
            brain.Start(0u, true);
            Assert.That(brain.State, Is.EqualTo(FoxState.Standing).Or.EqualTo(FoxState.Trotting));
            Assert.That(brain.RunSpeed, Is.InRange(FoxRules.RunMinSpeed, FoxRules.RunMaxSpeed));
        }

        [Test]
        public void ThrowsLandingClose_AreNearMisses()
        {
            Assert.IsTrue(FoxRules.IsNearMiss(0f, 0f, 0f));
            Assert.IsTrue(FoxRules.IsNearMiss(3.9f, 0f, 0f));
            Assert.IsTrue(FoxRules.IsNearMiss(2f, 0.5f, -3f));
            Assert.IsFalse(FoxRules.IsNearMiss(4.1f, 0f, 0f));
            Assert.IsFalse(FoxRules.IsNearMiss(0f, 0f, -12f));
            Assert.AreEqual(4f, FoxRules.NearMissRange);
        }
    }
}
