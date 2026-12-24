using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Lake.Curling;
using Shredsquatch.Modes;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What the rest of the game puts into a kept run and takes out again as it is ridden on: the chase, the steps
    /// of ten kilometres, the visits, the rescue and the race. Each goes on as it was, and nothing pays twice.
    /// </summary>
    [TestFixture]
    public class KeptSystemsLogicTests
    {
        private const int Seed = 42;
        private static readonly ChaseTuning[] Tunings = { ChaseTuning.Easy, ChaseTuning.Normal, ChaseTuning.Hard };

        #region The chase

        private static ChaseCycle Again(ChaseCycle cycle, float gap, ChaseTuning tuning)
        {
            var run = new KeptRun();
            cycle.Keep(run, gap);
            var again = new ChaseCycle(Seed, tuning);
            again.Restore(run);
            return again;
        }

        [Test]
        public void TheChase_CutOffAnywhere_GoesOnTheSame()
        {
            foreach (ChaseTuning tuning in Tunings)
            {
                var random = new Random(7);
                var whole = new ChaseCycle(Seed, tuning);
                var cut = new ChaseCycle(Seed, tuning);
                whole.Begin();
                cut.Begin();
                int turns = 0;
                for (int i = 0; i < 40000; i++)
                {
                    float gap = random.Next(700) == 0 ? 1001f : 350f;
                    bool down = random.Next(10) == 0;
                    ChaseMoment moment = whole.Tick(0.5f, gap, down);
                    Assert.AreEqual(moment, cut.Tick(0.5f, gap, down), "tick " + i);
                    if (moment != ChaseMoment.None)
                    {
                        turns++;
                        Assert.AreEqual(whole.StartGap, cut.StartGap);
                        if (moment != ChaseMoment.Respawned) Assert.AreEqual(whole.LastPoints, cut.LastPoints);
                    }
                    if (random.Next(50) == 0) cut = Again(cut, gap, tuning);
                    Assert.AreEqual((whole.Phase, whole.Generation, whole.Escapes, whole.GiveUps), (cut.Phase, cut.Generation, cut.Escapes, cut.GiveUps));
                    Assert.AreEqual(whole.HuntSeconds, cut.HuntSeconds);
                    Assert.AreEqual(whole.GoneSeconds, cut.GoneSeconds);
                    Assert.AreEqual(whole.RespawnDelay, cut.Phase == ChasePhase.Gone ? cut.RespawnDelay : whole.RespawnDelay);
                }
                Assert.Greater(turns, 20, "both kinds of turn came");
            }
        }

        [Test]
        public void ARunNoSasquatchHasComeOutIn_StillWaitsForItsFirst()
        {
            ChaseCycle again = Again(new ChaseCycle(Seed, ChaseTuning.Hard), 0f, ChaseTuning.Hard);
            Assert.AreEqual(ChasePhase.Waiting, again.Phase);
            Assert.AreEqual(ChaseTuning.Hard.FirstGap, again.StartGap);
            Assert.IsTrue(again.Begin());
        }

        [Test]
        public void ItComesOnAgain_FromWhereItWas_ButNoNearerThanAfterTheLodge()
        {
            foreach (ChaseTuning tuning in Tunings)
            {
                Assert.AreEqual(tuning.LodgeMinGap, ChaseCycle.RideOnGap(4f, tuning), "on the rider's heels");
                Assert.AreEqual(tuning.LodgeMinGap, ChaseCycle.RideOnGap(-20f, tuning));
                Assert.AreEqual(tuning.LodgeMinGap, ChaseCycle.RideOnGap(float.NaN, tuning));
                Assert.AreEqual(777f, ChaseCycle.RideOnGap(777f, tuning), "no reward for closing the page, either");
                Assert.AreEqual(ChaseRules.EscapeGap, ChaseCycle.RideOnGap(5000f, tuning));
            }

            // At the very edge it is not escaped, and so not paid for, by being put back
            var run = new KeptRun { Hunted = true, HuntActive = true, HuntGap = 4000f };
            var cycle = new ChaseCycle(Seed);
            cycle.Restore(run);
            Assert.AreEqual(ChaseMoment.None, cycle.Tick(0.02f, cycle.StartGap, false));
        }

        [Test]
        public void AnEscapeAlreadyPaid_IsNotPaidAgain_AndTheNextPaysForTheOnesBefore()
        {
            var cycle = new ChaseCycle(Seed);
            cycle.Begin();
            Assert.AreEqual(ChaseMoment.Escaped, cycle.Tick(1f, 1001f, false));
            ChaseCycle again = Again(cycle, 1001f, ChaseTuning.Normal);
            Assert.AreEqual(ChasePhase.Gone, again.Phase);
            Assert.AreEqual(ChaseMoment.None, again.Tick(1f, 1001f, false), "however far it was");
            Assert.AreEqual(ChaseMoment.Respawned, again.Tick(ChaseRules.RespawnMaxSeconds, 0f, false));
            Assert.AreEqual(1, again.Generation);
            Assert.AreEqual(ChaseMoment.Escaped, again.Tick(1f, 1001f, false));
            Assert.AreEqual(ChaseRules.EscapeScore(1), again.LastPoints);
        }

        [Test]
        public void DamagedNumbers_StillMakeAChase()
        {
            var run = new KeptRun
            {
                Hunted = true, HuntGeneration = -3, HuntEscapes = 1, HuntGiveUps = -1,
                HuntSeconds = float.PositiveInfinity, GoneSeconds = float.NaN, RespawnDelay = float.PositiveInfinity
            };
            var cycle = new ChaseCycle(Seed);
            cycle.Restore(run);
            Assert.AreEqual((0, 1, 0), (cycle.Generation, cycle.Escapes, cycle.GiveUps));
            Assert.AreEqual(0f, cycle.GoneSeconds);
            Assert.That(cycle.RespawnDelay, Is.InRange(ChaseRules.RespawnMinSeconds, ChaseRules.RespawnMaxSeconds));
            Assert.AreEqual(ChaseMoment.Respawned, cycle.Tick(ChaseRules.RespawnMaxSeconds, 0f, false));

            run.HuntActive = true;
            cycle.Restore(run);
            Assert.AreEqual(0f, cycle.HuntSeconds);
        }

        #endregion

        #region The steps of ten kilometres

        // A run as it is written down: its payments and its metres
        private static KeptRun Ridden(double metres, int paid)
        {
            var run = new KeptRun { Metres = metres, Times = new int[(int)ScoreSource.Sweat + 1] };
            run.Times[(int)ScoreSource.Sweat] = paid;
            return run;
        }

        [Test]
        public void StepsPaidBefore_ArePaidNoSecondTime()
        {
            var steps = new SweatSteps();
            steps.Restore(Ridden(25300.0, 2));
            Assert.AreEqual(0, steps.Pass(25.28f));
            Assert.AreEqual(1, steps.Pass(30f), "the next one is");
        }

        [Test]
        public void AStepJustPassed_ThenPutDownBeforeTheMark_IsNotPaidOverAgain()
        {
            var steps = new SweatSteps();
            steps.Restore(Ridden(10004.0, 1));
            Assert.AreEqual(0, steps.Pass(9.98f));
            Assert.AreEqual(0, steps.Pass(10.01f));
        }

        [Test]
        public void AStepPassedButNotPaidYet_IsPaid()
        {
            // Written down in the very frame the mark was crossed; or put down a little past it
            var steps = new SweatSteps();
            steps.Restore(Ridden(20001.0, 1));
            Assert.AreEqual(1, steps.Pass(20.001f));
        }

        [Test]
        public void WithoutTheCounts_TheMetresTell()
        {
            var steps = new SweatSteps();
            steps.Restore(new KeptRun { Metres = 31000.0 });
            Assert.AreEqual(3, steps.Passed);
            steps.Restore(new KeptRun { Metres = 31000.0, Times = null });
            Assert.AreEqual(3, steps.Passed);
        }

        #endregion

        #region The visits

        private static double Bar(int cycle) => CourseMap.SectionStart(CourseSection.Lodge, cycle) + LodgePlan.MatV0;

        [Test]
        public void TheLodgeThatSoldTheLastCoffee_SellsNoSecond_AfterTheReload()
        {
            var visit = new CoffeeVisit();
            var stats = new RunStats { CoinsCollected = 500 };
            foreach (double x in new[] { 7.0, 512.0 - 7.0, -512.0 + 7.0 })
            {
                visit.Note(x, Bar(1), stats.BuyCoffee(), stats);
                var run = new KeptRun { Stats = stats };
                visit.Keep(run, stats);

                var again = new CoffeeVisit();
                again.Restore(run);
                Assert.IsFalse(again.MaySell(x, Bar(1), stats), "lane " + x);
                Assert.IsTrue(again.MaySell(x, Bar(2), stats), "the next lodge does");
                Assert.IsTrue(again.MaySell(x + 512.0, Bar(1), stats), "and the one beside it");
            }
        }

        [Test]
        public void ARunWithoutACoffee_KeepsNoneOfTheRunBefore()
        {
            var visit = new CoffeeVisit();
            var stats = new RunStats { CoinsCollected = 500 };
            visit.Note(7, Bar(0), stats.BuyCoffee(), stats);
            stats.Reset();
            var run = new KeptRun { Stats = stats };
            visit.Keep(run, stats);
            Assert.AreEqual(-1, run.CoffeeCycle);

            visit.Restore(run);
            Assert.IsTrue(visit.MaySell(7, Bar(0), stats));
        }

        [Test]
        public void ALakeAlreadyPlayedOn_StaysClosed()
        {
            var visit = new CurlingVisit();
            var run = new KeptRun();
            visit.Keep(run);
            Assert.AreEqual(-1, run.CurledCycle);
            var again = new CurlingVisit();
            again.Note(0, 0);
            again.Restore(run);
            Assert.IsTrue(again.MayPlay(0, 0), "nothing was played in that run");

            visit.Note(2, -1);
            visit.Keep(run);
            again.Restore(run);
            Assert.IsFalse(again.MayPlay(2, -1));
            Assert.IsTrue(again.MayPlay(2, 0));
            Assert.IsTrue(again.MayPlay(3, -1));
        }

        #endregion

        #region The rescue

        // Ridden in steps down to the next skier, onto the sled and on for some of the tow
        private static double Tow(RescueRun run, double from, double share)
        {
            double z = from;
            void To(double next)
            {
                run.Step(0.0, z, 0.0, next);
                z = next;
            }
            To(run.WantedZ - 300.0);
            Assert.AreEqual(RescueMoment.Placed, run.SiteAt(2.0, run.WantedZ));
            To(run.SiteZ);
            Assert.AreEqual(RescueState.Towing, run.State);
            To(z + (run.Leg.DropZ - z) * share);
            return z;
        }

        [Test]
        public void TheSkiersBroughtIn_AndTheTowSoFar_StandInTheScore()
        {
            var run = new RescueRun();
            double z = Tow(run, 0.0, 1.0);
            z = Tow(run, z, 0.6);
            Assert.AreEqual(1, run.Delivered);
            int score = run.Score;
            Assert.That(score, Is.InRange(1590, 1610));

            var again = new RescueRun();
            again.Restore(1, run.Leg.Index, score, 0.0, z);
            Assert.AreEqual(RescueState.Searching, again.State, "nobody is on the sled");
            Assert.AreEqual(1, again.Delivered);
            Assert.AreEqual(score, again.Score);
            Assert.AreEqual(0.0, again.MetresToGo);
            Assert.Greater(again.WantedZ, z + RescueRun.TooLateToPlace - 1.0, "the next is ahead");
            Assert.LessOrEqual(again.WantedZ, z + 2000.0, "and not far");

            // Brought in after all, that skier counts once
            z = Tow(again, z, 0.1);
            Assert.AreEqual(score, again.Score, "a shorter tow takes nothing away");
            again.Step(0.0, z, 0.0, again.Leg.DropZ);
            Assert.AreEqual(2, again.Delivered);
            Assert.AreEqual(2000, again.Score);
        }

        [Test]
        public void OnTheWayToASkier_TheSameOneWaits()
        {
            for (int leg = 0; leg < 12; leg++)
            {
                RescueLeg next = RescuePlan.Leg(leg);
                var run = new RescueRun();
                run.Restore(leg, leg, leg * 1000, 3.0, next.PickupZ - 200.0);
                Assert.AreEqual(leg, run.Leg.Index);
                Assert.AreEqual(next.PickupZ, run.WantedZ);
                Assert.AreEqual(leg * 1000, run.Score);
                Assert.AreEqual(200.0, run.MetresToSkier, 1e-6);
                Assert.IsTrue(run.WantsSpot);
            }
        }

        [Test]
        public void ARescueWithDamagedNumbers_IsStillOne()
        {
            var run = new RescueRun();
            run.Restore(-4, -1, -500, 0.0, 0.0);
            Assert.AreEqual((0, 0, 0), (run.Delivered, run.Leg.Index, run.Score));
            run.Restore(2, 0, 99999, 0.0, 60000.0);
            Assert.AreEqual(3000, run.Score);
            Assert.Greater(run.WantedZ, 60000.0, "however far behind the leg was");
            run.Reset();
            Assert.AreEqual(0, run.Score, "a new run");
        }

        #endregion

        #region The race

        [Test]
        public void ABeatenGhost_IsNotBeatenAgain()
        {
            GhostTape tape = GhostTapeTests.Ride(100.0, t => 20.0);
            foreach (double seconds in new[] { 80.0, 130.0 })
            {
                var standing = new GhostStanding();
                double metres = tape.Metres + tape.SameEnd + 50.0;
                standing.Restore(tape, seconds, metres);
                Assert.IsTrue(standing.IsBeaten);
                Assert.AreEqual(seconds >= tape.Seconds, standing.IsOver);
                Assert.AreEqual(standing.IsOver ? 0.0 : 1.0, standing.Presence);

                // Put down a little before the place, over the end again
                for (double t = 0.0; t < 40.0; t += 0.1)
                {
                    Assert.AreEqual(GhostNews.None, standing.Step(tape, seconds + t, metres - 60.0 + 20.0 * t, 0.1));
                }
            }
        }

        [Test]
        public void AGhostStillAhead_CanBeBeatenYet()
        {
            GhostTape tape = GhostTapeTests.Ride(100.0, t => 20.0);
            var standing = new GhostStanding();
            standing.Restore(tape, 90.0, tape.Metres - 100.0);
            Assert.IsFalse(standing.IsBeaten);
            Assert.AreEqual(GhostNews.Beaten, standing.Step(tape, 94.0, tape.Metres + 1.0, 0.1));
        }

        #endregion
    }
}
