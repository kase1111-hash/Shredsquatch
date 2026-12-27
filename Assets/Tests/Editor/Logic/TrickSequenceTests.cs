using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What whole sequences of tricks and grinds pay, played out by the rules TrickController and
    /// RailGrindController pay by: one hop over and over is worth less than a line through the park, and a
    /// good varied run still gets to a million points.
    /// </summary>
    [TestFixture]
    public class TrickSequenceTests
    {
        // Every trick here is stomped, off a jump of 1.4 s, half a second after what came before
        private const float Air = 1.4f, Between = 0.5f;

        /// <summary>A run's combo, memory and score.</summary>
        private sealed class Ride
        {
            private readonly MoveMemory _recent = new MoveMemory();
            private ComboState _combo;
            private float _now;

            public int Score, Last;
            public float LastRepeat;
            public int Combo => _combo.Count;

            public void Wait(float seconds) => _now += seconds;

            public int Trick(int tier, int flips, int grabPoints, bool rodeo = false)
            {
                float start = _now + Between, land = start + Air;
                int move = TrickMove.Air(tier, flips, rodeo, grabPoints > 0);
                LastRepeat = ComboRules.RepeatFactor(_recent.Count(move), !ComboRules.Chains(_combo, start));
                int total = TrickPay.Total(tier, flips, rodeo, 2 * flips, grabPoints, LastRepeat);
                int landed = LandingJudge.Pay(total, LandingGrade.Stomp, Constants.Score.CleanLandBonus, LastRepeat);
                ComboRules.Land(ref _combo, true, move, start, land);
                _recent.Add(move);
                _now = land;
                return Pay((int)MathF.Round(landed * ComboRules.Multiplier(_combo.Count)));
            }

            /// <summary>A grind from end to end at a speed (m/s), as RailGrindController adds it up: near and far, a cap (0: none) and the bonuses.</summary>
            public int Grind(RailType type, float perSecond, float metres, float speed, int cap, int bonuses, int whole = 0, bool transfer = false)
            {
                if (_combo.Count > 0 && ComboRules.Lapsed(_combo, _now + Between)) _combo = default;
                Metres(perSecond, metres, speed, cap, out int near, out int far);
                _now += Between + metres / speed;
                ComboRules.Hold(ref _combo, _now);
                int move = TrickMove.Grind(type);
                LastRepeat = ComboRules.RepeatFactor(_recent.Count(move), !ComboRules.Chains(_combo, _now));
                bool link = metres >= GrindPay.LinkMetres;
                if (link) ComboRules.Land(ref _combo, true, move, _now, _now);
                _recent.Add(move);
                return Pay(GrindPay.Points(near + bonuses, far + whole, link ? ComboRules.Multiplier(_combo.Count) : 1f,
                    LastRepeat * (transfer ? Constants.Score.RailTransferMultiplier : 1)));
            }

            private int Pay(int points)
            {
                Last = points;
                Score += points;
                return points;
            }
        }

        // The metres' points, a frame at a time
        private static void Metres(float perSecond, float metres, float speed, int cap, out int near, out int far)
        {
            const float dt = 1f / 60f;
            near = far = 0;
            float carried = 0f, time = 0f, gone = 0f;
            while (gone < metres)
            {
                time += dt;
                gone += speed * dt;
                carried += perSecond * GrindLineRules.DurationScale(time) * dt;
                int whole = (int)MathF.Floor(carried);
                carried -= whole;
                if (cap > 0) whole = Math.Min(whole, cap - near - far);
                if (gone > GrindPay.ComboMetres) far += whole;
                else near += whole;
            }
        }

        private static int Rail(Ride ride, RailType type, float metres, float speed, int cap, int whole, bool transfer = false)
        {
            return ride.Grind(type, GrindLineRules.PointsPerMetre(type) * speed, metres, speed, cap, Constants.Box.ClearBonus + Constants.Score.RailOllieBonus, whole, transfer);
        }

        // A park box ridden and ollied off
        private static int Box(Ride ride, bool transfer = false)
        {
            return ride.Grind(RailType.FlatBox, Constants.Box.FlatBoxPointsPerSecond, 14f, 20f, 0, Constants.Box.ClearBonus + Constants.Score.RailOllieBonus, 0, transfer);
        }

        private const int Indy = 550;       // taken after 0.6 s and held for one

        /// <summary>The nth of five different moves: a 180 flip, a 360 flip, a rodeo, a 360 and a flip, each with a grab.</summary>
        private static int Varied(Ride ride, int n)
        {
            switch (n % 5)
            {
                case 0: return ride.Trick(1, 1, Indy);
                case 1: return ride.Trick(2, 1, Indy);
                case 2: return ride.Trick(0, 1, Indy, true);
                case 3: return ride.Trick(2, 0, Indy);
                default: return ride.Trick(0, 1, Indy);
            }
        }

        private static int TenHops(bool lapsing)
        {
            var ride = new Ride();
            for (int i = 0; i < 10; i++)
            {
                if (lapsing) ride.Wait(1f);
                ride.Trick(1, 1, Indy);
            }
            return ride.Score;
        }

        // Twice down the park: a box, a rail, a box and a rail, with a flip off each and no flip like the one before it
        private static int ParkLine(bool flips = true)
        {
            var ride = new Ride();
            for (int i = 0; i < 4; i++)
            {
                Box(ride);
                if (flips) ride.Trick(i % 2, 1, 0);
                Rail(ride, i % 2 == 0 ? RailType.PipeRail : RailType.FenceRail, 100f, 25f, 4000, GrindLineRules.WholeLongBonus);
                if (flips) ride.Trick(0, 1, i % 2 == 0 ? Indy : 0, i % 2 == 0);
            }
            return ride.Score;
        }

        [Test]
        public void TheSameHop_InOneCombo_IsWorthLessEachTime()
        {
            var ride = new Ride();
            var paid = new int[10];
            for (int i = 0; i < 10; i++) paid[i] = ride.Trick(1, 1, i % 2 == 0 ? Indy : 500);     // another grab each time
            Assert.AreEqual(1, ride.Combo, "the same move is no new link, whatever the grab");
            Assert.AreEqual(12188, paid[0]);
            Assert.AreEqual(12000, paid[1], "in full once more");
            Assert.AreEqual(6094, paid[2]);
            for (int i = 4; i < 10; i++) Assert.Less(paid[i], 2000, "hop " + (i + 1));
            Assert.AreEqual(40832, TenHops(false));
        }

        [Test]
        public void TheSameHop_WithTheComboLapsing_KeepsAHalf()
        {
            var ride = new Ride();
            for (int i = 0; i < 10; i++)
            {
                ride.Wait(1f);
                ride.Trick(1, 1, Indy);
                Assert.AreEqual(1, ride.Combo);
                Assert.AreEqual(i < 2 ? 12188 : 6094, ride.Last, "hop " + (i + 1));
            }
            Assert.AreEqual(73128, TenHops(true));

            // A beginner's back flip and nothing else
            ride = new Ride();
            for (int i = 0; i < 10; i++)
            {
                ride.Wait(1f);
                ride.Trick(0, 1, 0);
            }
            Assert.AreEqual(1625, ride.Last, "of 3,250");
        }

        [Test]
        public void AGrabHop_OverAndOver_KeepsNoLandingBonusEither()
        {
            // Five moves for x3, then nothing but a tap of the jump and a grab
            var ride = new Ride();
            for (int i = 0; i < 5; i++) Varied(ride, i);
            int first = ride.Trick(0, 0, 200);
            Assert.AreEqual(3000, first);
            for (int i = 0; i < 6; i++) ride.Trick(0, 0, 200);
            Assert.AreEqual(6, ride.Combo, "the combo goes on");
            Assert.AreEqual(300, ride.Last, "at a tenth, bonus and all");
        }

        [Test]
        public void ARailCutShort_IsMarkedDownLikeAWholeOne()
        {
            // 7 m of a fence with a trick on and an ollie off, over and over, is worth less than riding it out
            var cut = new Ride();
            var whole = new Ride();
            for (int i = 0; i < 6; i++)
            {
                cut.Wait(2f);
                whole.Wait(2f);
                int shortly = cut.Grind(RailType.FenceRail, GrindLineRules.PointsPerMetre(RailType.FenceRail) * 20f, 7f, 20f, 0, 1000);
                int out12 = whole.Grind(RailType.FenceRail, GrindLineRules.PointsPerMetre(RailType.FenceRail) * 20f, 12f, 20f, 0, 1000);
                Assert.Less(shortly, out12, "grind " + (i + 1));
                Assert.AreEqual(whole.LastRepeat, cut.LastRepeat);
            }
            Assert.AreEqual(0.5f, cut.LastRepeat);
            Assert.AreEqual(0, cut.Combo, "still no link");
        }

        [Test]
        public void FiveMovesInTurn_PayInFull_AndReachAMillion()
        {
            var ride = new Ride();
            int at100K = 0, at500K = 0, at1M = 0, tricks = 0;
            while (at1M == 0 && tricks < 200)
            {
                Varied(ride, tricks++);
                Assert.AreEqual(1f, ride.LastRepeat, "trick " + tricks);
                if (at100K == 0 && ride.Score >= 100000) at100K = tricks;
                if (at500K == 0 && ride.Score >= 500000) at500K = tricks;
                if (ride.Score >= 1000000) at1M = tricks;
                if (tricks == 10) Assert.AreEqual(249058, ride.Score);
            }
            Assert.AreEqual(6, at100K);
            Assert.AreEqual(18, at500K);
            Assert.AreEqual(33, at1M, "tricks, without coins or a Golden Board");
        }

        [Test]
        public void VariedRiding_WithTheComboLostEveryFourthTrick_ReachesAMillionToo()
        {
            var ride = new Ride();
            int tricks = 0;
            while (ride.Score < 1000000 && tricks < 500)
            {
                if (tricks % 4 == 0) ride.Wait(3f);
                Varied(ride, tricks++);
            }
            Assert.That(tricks, Is.InRange(40, 80));
        }

        [Test]
        public void AParkLine_IsWorthMoreThanAHopOverAndOver()
        {
            Assert.Greater(ParkLine(), 2 * TenHops(false), "sixteen of each");
            Assert.Greater(ParkLine(false), TenHops(false) / 2, "eight grinds and nothing else");
            Assert.That(ParkLine(), Is.InRange(150000, 220000));
        }

        [Test]
        public void ARail_KeepsTheComboGoing_AndIsALink()
        {
            var ride = new Ride();
            ride.Trick(2, 0, 0);
            Rail(ride, RailType.PipeRail, 100f, 25f, 4000, 0);      // four seconds on it
            Assert.AreEqual(2, ride.Combo);
            ride.Trick(2, 0, 0);
            Assert.AreEqual(3, ride.Combo, "and a trick off its end links on");
        }

        [Test]
        public void ALongRail_DoesNotRunAwayWithTheCombo()
        {
            // 250 m at 25 m/s: ten seconds on it, the cap on its metres 8,333
            int cap = 8333;
            var alone = new Ride();
            int once = Rail(alone, RailType.PipeRail, 250f, 25f, cap, GrindLineRules.WholeSuperBonus);
            Assert.AreEqual(cap + 500 + GrindLineRules.WholeSuperBonus, once, "at x1 as it always has");

            var combo = new Ride();
            for (int i = 0; i < 4; i++) Varied(combo, i);
            int atThree = Rail(combo, RailType.PipeRail, 250f, 25f, cap, GrindLineRules.WholeSuperBonus);
            Assert.AreEqual(5, combo.Combo);
            Assert.Less(atThree, 1.75f * once, "only the first 60 m and the small bonuses are tripled");
            Assert.Greater(atThree, 1.5f * once);

            // A lift's cable, 400 m of it
            var cable = new Ride();
            int cableOnce = Rail(cable, RailType.Cable, 400f, 25f, GrindLineRules.CableCap, 0);
            Assert.AreEqual(4500, cableOnce);
            var cableCombo = new Ride();
            for (int i = 0; i < 4; i++) Varied(cableCombo, i);
            Assert.Less(Rail(cableCombo, RailType.Cable, 400f, 25f, GrindLineRules.CableCap, 0), 2.1f * cableOnce);
        }

        [Test]
        public void ATransfer_PaysTwice_ForAnotherRailOnly()
        {
            float window = Constants.Combo.ChainWindow;
            Assert.IsTrue(GrindPay.IsTransfer(true, false, 0.6f, false), "straight from rail to rail");
            Assert.IsTrue(GrindPay.IsTransfer(true, false, window + 0.4f, false), "however long the flight");
            Assert.IsTrue(GrindPay.IsTransfer(true, false, window, true), "or with a touch of the snow, in time");
            Assert.IsFalse(GrindPay.IsTransfer(true, false, window + 0.01f, true));
            Assert.IsFalse(GrindPay.IsTransfer(true, true, 0.5f, false), "off and on the same rail");
            Assert.IsFalse(GrindPay.IsTransfer(false, false, 0.2f, false), "ridden or fallen off the last one");

            Assert.AreEqual(2 * Box(new Ride()), Box(new Ride(), true));
            Assert.AreEqual(2, Constants.Score.RailTransferMultiplier);
        }

        [Test]
        public void WhatAGrindPays()
        {
            Assert.AreEqual(1000, GrindPay.Points(800, 200, 1f, 1f));
            Assert.AreEqual(2600, GrindPay.Points(800, 200, 3f, 1f), "the far metres stay as they are");
            Assert.AreEqual(10400, GrindPay.Points(800, 200, 3f, 4f), "a Golden Board and the coins double them all");
            Assert.AreEqual(1300, GrindPay.Points(800, 200, 3f, 0.5f));
        }

        [Test]
        public void WhatATrickPays_BeforeItsLanding()
        {
            Assert.AreEqual(1500, TrickPay.Total(2, 0, false, 0, 0));
            Assert.AreEqual(9150, TrickPay.Total(1, 1, false, 0, 550), "(500 + 2000 + 550) x 3");
            Assert.AreEqual(4575, TrickPay.Total(1, 1, false, 0, 550, 0.5f), "marked down as a whole");
            Assert.AreEqual(7000, TrickPay.Total(0, 1, true, 2, 0), "a rodeo is a flip with a spin");
            Assert.AreEqual(3075, TrickPay.Total(2, 0, false, 0, 550));
            Assert.AreEqual(0, TrickPay.Total(0, 0, false, 0, 0));

            Assert.AreEqual(150, TrickPay.GrabPoints(0.1f, 0f));
            Assert.AreEqual(300, TrickPay.GrabPoints(0.3f, 0.4f));
            Assert.AreEqual(550, TrickPay.GrabPoints(0.6f, 1.1f));
            Assert.AreEqual(800, TrickPay.GrabPoints(1f, 9f));
        }
    }
}
