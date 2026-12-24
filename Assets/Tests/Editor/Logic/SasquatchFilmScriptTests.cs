using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Film;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The closing film's timetable, and the two of them riding to it.</summary>
    [TestFixture]
    public class SasquatchFilmScriptTests
    {
        private const double Frame = 1.0 / 60;

        [Test]
        public void Script_NeverTheSameTwiceRunning_AndEverythingInEveryDeck()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var script = new SasquatchFilmScript(seed);
                SasquatchFilmBeat last = SasquatchFilmBeat.Cruise;
                for (int deck = 0; deck < 40; deck++)
                {
                    var seen = new HashSet<SasquatchFilmBeat>();
                    int falls = 0;
                    for (int i = 0; i < SasquatchFilmScript.Deck; i++)
                    {
                        SasquatchFilmTurn turn = script.Next();
                        Assert.AreNotEqual(last, turn.Beat);
                        Assert.AreNotEqual(SasquatchFilmBeat.Cruise, turn.Beat);
                        Assert.That(turn.Rest, Is.InRange(SasquatchFilmScript.ShortestRest, SasquatchFilmScript.LongestRest));
                        if (deck == 0 && i == 0) Assert.AreEqual(SasquatchFilmBeat.HighFive, turn.Beat);
                        if (turn.Beat == SasquatchFilmBeat.Tumble) falls++;
                        seen.Add(turn.Beat);
                        last = turn.Beat;
                    }
                    Assert.AreEqual(2, falls);
                    Assert.AreEqual(Enum.GetValues(typeof(SasquatchFilmBeat)).Length - 1, seen.Count);
                }
            }
        }

        [Test]
        public void Script_TakesLongToRepeat()
        {
            // No deck of the first two hundred (some seven hours of film) is dealt in the order of another
            var script = new SasquatchFilmScript(42);
            var orders = new HashSet<string>();
            for (int deck = 0; deck < 200; deck++)
            {
                string order = "";
                for (int i = 0; i < SasquatchFilmScript.Deck; i++) order += (char)('a' + (int)script.Next().Beat);
                Assert.IsTrue(orders.Add(order), "deck " + deck);
            }
        }

        [Test]
        public void Riders_KeepToTheirLine_AndOffEachOther_AnHourLong()
        {
            var riders = new SasquatchFilmRiders(42);
            riders.Place(0, 900);
            double sinceFall = 0, longest = 0, reel = 0;
            int claps = 0, cuts = 0;
            for (int i = 0; i < 60 * 3600; i++)
            {
                riders.Step(Frame);
                reel += Frame;
                SasquatchFilmRider a = riders.Rider(SasquatchFilmRiders.Sasquatch), b = riders.Rider(SasquatchFilmRiders.Friend);
                double apart = Math.Sqrt((a.Z - b.Z) * (a.Z - b.Z) + (a.U - b.U) * (a.U - b.U));
                Assert.GreaterOrEqual(apart, riders.Beat == SasquatchFilmBeat.HighFive || riders.Beat == SasquatchFilmBeat.Cruise ? 1.7 : 3.3, riders.Beat + " at " + riders.BeatTime);

                // Arms and boards reach about a metre and a half further than the middle of them
                Assert.LessOrEqual(Math.Max(Math.Abs(a.U), Math.Abs(b.U)) + 1.5, SasquatchFilmGround.HalfWidth);
                Assert.GreaterOrEqual(Math.Min(a.Speed, b.Speed), 0);
                Assert.LessOrEqual(Math.Max(Math.Abs(a.Heading), Math.Abs(b.Heading)), 50);

                sinceFall = riders.Beat == SasquatchFilmBeat.Tumble ? 0 : sinceFall + Frame;
                longest = Math.Max(longest, sinceFall);
                if (riders.Clapped)
                {
                    claps++;
                    Assert.AreEqual(SasquatchFilmRiders.HighFiveGap, b.U - a.U, 0.12, "the friend is on its right, an arm's length off");
                    Assert.AreEqual(0, b.Z - a.Z, 0.3);
                    Assert.Greater(a.Reach, 0.99);
                    Assert.Greater(b.Reach, 0.99);
                }

                // They stop asking for room before the snow runs out
                Assert.GreaterOrEqual(riders.Remaining, 0);
                if (!riders.WantsCut) continue;
                cuts++;
                Assert.Greater(reel, 15, "a reel is worth cutting to");
                reel = 0;
                riders.Place(0, SasquatchFilmScout.Shortest + (cuts % 5) * 130);
            }
            Assert.Less(longest, 105, "somebody falls over every minute and a half or so");
            Assert.GreaterOrEqual(claps, 20);
        }

        [Test]
        public void Riders_NoBeatIsLongerThanItsRoom()
        {
            var riders = new SasquatchFilmRiders(7);
            riders.Place(0, 1e9);
            var last = SasquatchFilmBeat.Cruise;
            double from = 0;
            for (int i = 0; i < 60 * 1800; i++)
            {
                riders.Step(Frame);
                double front = Math.Max(riders.Rider(0).Z, riders.Rider(1).Z);
                if (riders.Beat != last)
                {
                    if (last != SasquatchFilmBeat.Cruise) Assert.LessOrEqual(front - from, SasquatchFilmRiders.MetresOf(last), last.ToString());
                    last = riders.Beat;
                    from = front;
                }
            }
        }

        [Test]
        public void Riders_AreTheSameAtAnyFrameRate()
        {
            SasquatchFilmRider[] Ride(double frame)
            {
                var riders = new SasquatchFilmRiders(42);
                riders.Place(0, 900);
                int n = (int)Math.Round(40 / frame);
                for (int i = 0; i < n; i++) riders.Step(frame);
                return new[] { riders.Rider(0), riders.Rider(1) };
            }

            SasquatchFilmRider[] sixty = Ride(1.0 / 60);
            foreach (double frame in new[] { 1.0 / 15, 1.0 / 30, 1.0 / 120, 1.0 / 240 })
            {
                SasquatchFilmRider[] other = Ride(frame);
                for (int who = 0; who < 2; who++)
                {
                    Assert.AreEqual(sixty[who].Z, other[who].Z, 0.25, "1/" + 1 / frame);
                    Assert.AreEqual(sixty[who].U, other[who].U, 0.08);
                    Assert.AreEqual(sixty[who].Lean, other[who].Lean, 2);
                }
            }
        }

        [Test]
        public void Riders_MoveSmoothly()
        {
            var riders = new SasquatchFilmRiders(42);
            riders.Place(0, 1e9);
            riders.Step(Frame);
            var was = new[] { riders.Rider(0), riders.Rider(1) };
            for (int i = 0; i < 60 * 900; i++)
            {
                riders.Step(Frame);
                for (int who = 0; who < 2; who++)
                {
                    SasquatchFilmRider now = riders.Rider(who);
                    Assert.LessOrEqual(Math.Abs(now.U - was[who].U) / Frame, 11, "aside in " + riders.Beat);
                    Assert.LessOrEqual(Math.Abs(now.Speed - was[who].Speed) / Frame, 13);
                    Assert.GreaterOrEqual(now.Z, was[who].Z - 1e-6, "never back up the hill");
                    was[who] = now;
                }
            }
        }

        [Test]
        public void Tumble_OneFalls_TheOtherWaitsBelow_AndLaughs()
        {
            var riders = new SasquatchFilmRiders(42);
            riders.Place(0, 1e9);
            int falls = 0, friends = 0;
            bool laughed = false, sat = false;
            for (int i = 0; i < 60 * 3600; i++)
            {
                bool before = riders.Beat == SasquatchFilmBeat.Tumble;
                riders.Step(Frame);
                bool now = riders.Beat == SasquatchFilmBeat.Tumble;
                if (now)
                {
                    SasquatchFilmRider down = riders.Rider(riders.Whose), up = riders.Rider(1 - riders.Whose);
                    Assert.AreEqual(SasquatchFilmFall.None, up.Fall);
                    if (down.Fall == SasquatchFilmFall.Sit && down.FallProgress > 0.6)
                    {
                        sat = true;
                        Assert.AreEqual(0, down.Speed, 1e-6);
                        Assert.That(up.Z - down.Z, Is.InRange(6, 16));
                        laughed |= up.Act == SasquatchFilmAct.Laugh;
                    }
                }
                if (!before || now) continue;
                falls++;
                if (riders.Whose == SasquatchFilmRiders.Friend) friends++;
                Assert.IsTrue(sat && laughed);
                sat = laughed = false;
            }
            Assert.Greater(falls, 30);
        }

        [Test]
        public void Snowball_IsThrownAndBursts_AndTheOtherOneFeelsIt()
        {
            var riders = new SasquatchFilmRiders(42);
            riders.Place(0, 1e9);
            int thrown = 0, burst = 0;
            for (int i = 0; i < 60 * 1800; i++)
            {
                riders.Step(Frame);
                if (riders.BallThrown)
                {
                    thrown++;
                    Assert.AreEqual(SasquatchFilmAct.Throw, riders.Rider(riders.Whose).Act);
                    Assert.AreEqual(SasquatchFilmLook.Ahead, riders.Rider(1 - riders.Whose).Look);

                    // Whoever throws has the other one in front of it
                    Assert.Greater(riders.Rider(1 - riders.Whose).Z - riders.Rider(riders.Whose).Z, 1);
                }
                if (riders.BallBurst) burst++;
                if (riders.Ball >= 0) Assert.Less(riders.Ball, 1);
            }
            Assert.Greater(thrown, 8);
            Assert.AreEqual(thrown, burst);
        }

        [Test]
        public void Tricks_AreRoundBeforeTheyComeDown()
        {
            // On an even slope, 1 in 3, each in its own flight
            var riders = new SasquatchFilmRiders(42);
            riders.Place(0, 1e9);
            var flights = new[] { new SasquatchFilmFlight(), new SasquatchFilmFlight() };
            int landed = 0, turned = 0;
            double highest = 0;
            for (int i = 0; i < 60 * 1800; i++)
            {
                riders.Step(Frame);
                for (int who = 0; who < 2; who++)
                {
                    SasquatchFilmRider rider = riders.Rider(who);
                    double floor = -rider.Z / 3;
                    flights[who].Step(floor, riders.TakePush(who), Frame);
                    highest = Math.Max(highest, flights[who].Height - floor);
                    if (rider.Spin != 0 || rider.Flip != 0) turned++;
                    if (rider.Grab != SasquatchFilmGrab.None) Assert.IsFalse(flights[who].Grounded);
                    if (!flights[who].Landed) continue;
                    landed++;
                    Assert.AreEqual(0, rider.Spin);
                    Assert.AreEqual(0, rider.Flip);
                }
            }
            Assert.Greater(landed, 50);
            Assert.Greater(turned, 200);
            Assert.That(highest, Is.InRange(3, 6));
        }

        [Test]
        public void Flight_StaysOnGentleSnow_FliesOffAnEdge_AndMovesWithTheWorld()
        {
            foreach (double frame in new[] { 1.0 / 30, 1.0 / 60, 1.0 / 144 })
            {
                var flight = new SasquatchFilmFlight();
                double z = 0;
                for (int i = 0; i < 20 / frame; i++)
                {
                    z += 14 * frame;
                    double floor = -0.3 * z + 0.35 * Math.Sin(z / 9);
                    flight.Step(floor, 0, frame);
                    Assert.IsTrue(flight.Grounded);
                    Assert.AreEqual(floor, flight.Height, 1e-9);
                }

                double before = flight.Height;
                flight.Shift(100);
                flight.Step(before + 100, 0, frame);
                Assert.IsTrue(flight.Grounded);
                Assert.AreEqual(before + 100, flight.Height, 1e-9);

                int frames = 0;
                double edge = flight.Height - 4;
                do
                {
                    flight.Step(edge, 0, frame);
                    frames++;
                }
                while (!flight.Grounded && frames < 1000);
                Assert.AreEqual(Math.Sqrt(2 * 4 / SasquatchFilmFlight.Gravity), frames * frame, 0.35);
            }
        }
    }
}
