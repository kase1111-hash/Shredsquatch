using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>What counts as clearing a jump gap (JumpGapWatch, JumpGapRules): one flight from the take-off past the far edge that is landed.</summary>
    [TestFixture]
    public class JumpGapWatchTests
    {
        private const float Frame = 1f / 60f;

        private static JumpGap Gap(double length = 20) => new JumpGap
        {
            Section = CourseSection.Town, Name = "ROOFTOP GAP", X = 10, Z = 10000, DirZ = 1, HalfWidth = 4, Zone = 8, Length = length
        };

        private sealed class Ride
        {
            public readonly JumpGapWatch Watch = new JumpGapWatch();
            public JumpGapPlace[] Places = { new JumpGapPlace { Gap = Gap(), Top = 50f } };
            public Difficulty Difficulty = Difficulty.Normal;
            public double X = 10, Z = 9980, Speed = 25;
            public float Y = 50f;
            public int Paid;
            public JumpGap Last;
            public bool LandedOn;

            public void Step(bool ground, bool rail = false, bool launched = false, bool blocked = false)
            {
                Z += Speed * Frame;
                var step = new JumpGapStep { X = X, Z = Z, Y = Y, OnGround = ground, OnRail = rail, Launched = launched, Blocked = blocked, Delta = Frame };
                if (!Watch.Step(in step, Places, Places.Length, Difficulty, out JumpGap gap, out bool landedOn)) return;
                Paid++;
                LandedOn = landedOn;
                Last = gap;
            }

            public void Glide(double to, bool rail = false) { while (Z + Speed * Frame <= to) Step(!rail, rail); }
            public void Fly(double to, bool launched = true) { while (Z + Speed * Frame < to) Step(false, false, launched); }
            public void Stand(float seconds) { for (float t = 0; t < seconds; t += Frame) Step(true); }

            /// <summary>Up to the take-off, off at from, down at to, and on.</summary>
            public void Jump(double from, double to, bool launched = true)
            {
                Glide(from);
                Fly(to, launched);
                Stand(0.6f);
            }
        }

        [Test]
        public void AFlightFromTheTakeOff_PastTheFarEdge_IsPaidOnce()
        {
            var ride = new Ride();
            ride.Jump(9999, 10022);
            Assert.AreEqual(1, ride.Paid);
            Assert.AreEqual("ROOFTOP GAP", ride.Last.Name);
            Assert.AreEqual(1, ride.Watch.Count);

            ride.Z = 9980;
            ride.Watch.Cancel();
            ride.Jump(9999, 10022);
            Assert.AreEqual(1, ride.Paid, "once a run");

            ride.Watch.Reset();
            ride.Z = 9980;
            ride.Jump(9999, 10022);
            Assert.AreEqual(2, ride.Paid, "another run");
        }

        [Test]
        public void TooShort_TooEarly_OrBesideIt_SaysNothing()
        {
            foreach ((double from, double to, double x) in new[] { (9999.0, 10015.0, 10.0), (9988, 10022, 10), (10004, 10026, 10), (9999, 10022, 16) })
            {
                var ride = new Ride { X = x };
                ride.Jump(from, to);
                Assert.AreEqual(0, ride.Paid, $"from {from} to {to} at {x}");
            }
        }

        // Down in the middle and up again past the edge: two flights are not one
        [Test]
        public void TheFirstTouch_IsTheOneThatCounts()
        {
            var ride = new Ride();
            ride.Glide(9999);
            ride.Fly(10012);
            ride.Step(true);
            ride.Fly(10025);
            ride.Stand(0.6f);
            Assert.AreEqual(0, ride.Paid);
        }

        [Test]
        public void ALandingThatDoesNotHold_PaysNothing()
        {
            var ride = new Ride();
            ride.Glide(9999);
            ride.Fly(10022);
            ride.Step(true);
            ride.Step(true);
            ride.Watch.Cancel();        // the rider falls (OnRagdollStart), or is put elsewhere
            ride.Stand(1f);
            Assert.AreEqual(0, ride.Paid);

            ride = new Ride();
            ride.Glide(9999);
            ride.Fly(10022);
            ride.Step(true, blocked: true);
            ride.Stand(1f);
            Assert.AreEqual(0, ride.Paid, "locked");
        }

        [Test]
        public void MovedInTheAir_IsNoFlight()
        {
            var ride = new Ride();
            ride.Glide(9999);
            ride.Fly(10008);
            ride.Watch.Cancel();
            ride.Fly(10022);
            ride.Stand(0.6f);
            Assert.AreEqual(0, ride.Paid);
        }

        [Test]
        public void TheStreetUnderARoof_IsNotItsTakeOff()
        {
            var ride = new Ride { Y = 42f };
            ride.Jump(9999, 10022);
            Assert.AreEqual(0, ride.Paid);

            // Nobody knows how high it is: then the place alone counts
            ride = new Ride { Y = 42f };
            ride.Places[0].Top = float.NaN;
            ride.Jump(9999, 10022);
            Assert.AreEqual(1, ride.Paid);

            // The world was moved between the leap and the landing
            ride = new Ride();
            ride.Glide(9999);
            ride.Fly(10010);
            ride.Y -= 300f;
            ride.Places[0].Top -= 300f;
            ride.Watch.Shift(-300f);
            ride.Fly(10022);
            ride.Stand(0.6f);
            Assert.AreEqual(1, ride.Paid);
        }

        [Test]
        public void WhereAJumpIsAskedFor_RollingOverIsNotEnough()
        {
            foreach (bool launched in new[] { false, true })
            {
                var ride = new Ride();
                ride.Places[0].Gap.NeedsJump = true;
                ride.Jump(9999, 10022, launched);
                Assert.AreEqual(launched ? 1 : 0, ride.Paid);
            }
            // Off a rail it always is one
            var grind = new Ride();
            grind.Places[0].Gap.NeedsJump = true;
            grind.Places[0].Gap.FromRail = true;
            grind.Glide(9999, rail: true);
            grind.Fly(10022, launched: false);
            grind.Stand(0.6f);
            Assert.AreEqual(1, grind.Paid);
        }

        // A rail past the far edge is as good a landing as the snow
        [Test]
        public void OntoARail_Counts()
        {
            var ride = new Ride();
            ride.Glide(9999);
            ride.Fly(10022);
            for (int i = 0; i < 40; i++) ride.Step(false, rail: true);
            Assert.AreEqual(1, ride.Paid);
        }

        [Test]
        public void OfTwoFromOnePlace_TheLongerCounts()
        {
            var ride = new Ride();
            JumpGap longer = Gap(34);
            longer.X = 11;
            longer.Name = "SKYLINE GAP";
            ride.Places = new[] { ride.Places[0], new JumpGapPlace { Gap = longer, Top = 50f } };
            ride.Jump(9999, 10036);
            Assert.AreEqual(1, ride.Paid);
            Assert.AreEqual("SKYLINE GAP", ride.Last.Name);
        }

        [Test]
        public void TheFarEdge_ForgivesLess_TheHarderTheMountain()
        {
            foreach (Difficulty difficulty in Enum.GetValues(typeof(Difficulty)))
            {
                double forgiven = JumpGapRules.MetresForgiven(difficulty);
                JumpGap gap = Gap();
                Assert.IsTrue(JumpGapRules.LandedPast(in gap, 10, 10020 - forgiven + 0.05, difficulty), difficulty.ToString());
                Assert.IsFalse(JumpGapRules.LandedPast(in gap, 10, 10020 - forgiven - 0.05, difficulty), difficulty.ToString());
            }
            for (int i = 1; i < Difficulties.Order.Length; i++)
                Assert.Less(JumpGapRules.MetresForgiven(Difficulties.Order[i]), JumpGapRules.MetresForgiven(Difficulties.Order[i - 1]));
            Assert.AreEqual(0, JumpGapRules.MetresForgiven(Difficulties.Order[Difficulties.Order.Length - 1]));
        }

        // ------------------------------------------------------------------ what there is to land on

        // From 20 m past the lip for 18 m: a block's top ends after 8 of them and a rail goes on
        private static JumpGap With(JumpGapLandingKind kind)
        {
            JumpGap gap = Gap();
            bool rail = kind == JumpGapLandingKind.Rail;
            gap.Landing = new JumpGapLanding
            {
                Kind = kind, Near = 20, Far = 38, Half = rail ? 0.4 : 1.8, Bank = rail ? 0 : 4, NearTop = 1.2, FarTop = 0.5, TopEnd = kind == JumpGapLandingKind.Block ? 28 : 38, WaySide = 1
            };
            return gap;
        }

        private static Ride Onto(JumpGapLandingKind kind, Difficulty difficulty = Difficulty.Normal)
        {
            var ride = new Ride { Difficulty = difficulty };
            ride.Places[0].Gap = With(kind);
            ride.Glide(9999);
            return ride;
        }

        private static readonly JumpGapLandingKind[] Kinds = { JumpGapLandingKind.Rail, JumpGapLandingKind.House, JumpGapLandingKind.Deck, JumpGapLandingKind.Block };

        [Test]
        public void DownOnWhatStandsThere_AndOnAlongIt_IsOnePaymentThatTellsOfBoth()
        {
            foreach (JumpGapLandingKind kind in Kinds)
            {
                Ride ride = Onto(kind);
                ride.Fly(10022);
                ride.Glide(10034, kind == JumpGapLandingKind.Rail);
                ride.Stand(1f);
                Assert.AreEqual(1, ride.Paid, kind.ToString());
                Assert.IsTrue(ride.LandedOn, kind.ToString());
                Assert.AreEqual(200, ride.Last.LandingBonus, "half as much again");
            }
            Assert.AreEqual(0, Gap().LandingBonus);
        }

        [Test]
        public void OverIt_BesideIt_OrTheSnowUnderItsRail_IsOnlyTheGap()
        {
            foreach (JumpGapLandingKind kind in Kinds)
            {
                Ride ride = Onto(kind);
                ride.Fly(10042);
                ride.Stand(1f);
                Assert.IsTrue(ride.Paid == 1 && !ride.LandedOn, kind + ": flown over");

                ride = Onto(kind);
                ride.Fly(10022);
                ride.X += 2.6;
                ride.Stand(1f);
                Assert.IsTrue(ride.Paid == 1 && !ride.LandedOn, kind + ": beside it");
            }
            Ride under = Onto(JumpGapLandingKind.Rail);
            under.Fly(10022);
            under.Stand(1f);
            Assert.IsTrue(under.Paid == 1 && !under.LandedOn, "on the snow, not on the rail");

            // Off a block's end onto the snow in the line of its rail
            Ride off = Onto(JumpGapLandingKind.Block);
            off.Fly(10027.5);
            off.Stand(1f);
            Assert.IsTrue(off.Paid == 1 && !off.LandedOn);
        }

        // A rider's board may feel the rail for a frame before the grind begins
        [Test]
        public void ARailThatCatchesAFrameLater_Counts()
        {
            Ride ride = Onto(JumpGapLandingKind.Rail);
            ride.Fly(10022);
            ride.Step(true);
            ride.Step(true);
            ride.Glide(10032, rail: true);
            ride.Stand(0.5f);
            Assert.IsTrue(ride.Paid == 1 && ride.LandedOn);
        }

        [Test]
        public void EasyAsksForATouch_NormalForThreeMetres_HardForEight()
        {
            foreach ((Difficulty difficulty, double metres) in new[] { (Difficulty.Easy, 0.0), (Difficulty.Normal, 3.0), (Difficulty.Hard, 8.0), (Difficulty.Extreme, 10.0) })
            {
                Assert.AreEqual(metres, JumpGapRules.LandingRide(difficulty));
                foreach (bool enough in new[] { true, false })
                {
                    if (!enough && metres == 0) continue;
                    Ride ride = Onto(JumpGapLandingKind.House, difficulty);
                    ride.Fly(10021);
                    double down = ride.Z + ride.Speed * Frame;
                    ride.Glide(down + metres + (enough ? 0.5 : -0.5));
                    ride.Fly(ride.Z + 10);      // off its side
                    ride.Stand(0.6f);
                    Assert.AreEqual(1, ride.Paid, difficulty + ": the gap pays either way");
                    Assert.AreEqual(enough, ride.LandedOn, difficulty.ToString());
                }
            }
        }

        // The bank before it is 4 m long
        [Test]
        public void OnEasy_TheBankCounts_AndNowhereElse()
        {
            foreach (Difficulty difficulty in Enum.GetValues(typeof(Difficulty)))
            {
                bool easy = difficulty == Difficulty.Easy;
                Ride ride = Onto(JumpGapLandingKind.House, difficulty);
                ride.Fly(10017);
                ride.Glide(10036);
                ride.Stand(0.6f);
                Assert.AreEqual(easy ? 1 : 0, ride.Paid, difficulty.ToString());
                Assert.AreEqual(easy, ride.LandedOn, difficulty.ToString());

                ride = Onto(JumpGapLandingKind.House, difficulty);
                ride.Fly(10014.5);
                ride.Stand(1f);
                Assert.AreEqual(0, ride.Paid, "short of the bank too");
            }
        }

        [Test]
        public void TheHopFromABlockToItsRail_DoesNotEndIt_ALongOneDoes()
        {
            foreach (float seconds in new[] { 0.2f, 0.5f })
            {
                Ride ride = Onto(JumpGapLandingKind.Block, Difficulty.Hard);
                ride.Speed = 14;
                ride.Fly(10026);
                ride.Glide(10028);
                ride.Fly(ride.Z + ride.Speed * seconds);
                ride.Glide(10037.5, rail: true);
                ride.Stand(1f);
                Assert.AreEqual(1, ride.Paid);
                Assert.AreEqual(seconds < JumpGapRules.OffFor, ride.LandedOn, seconds + " s off it");
            }
        }

        // The gap's own pay is safe once the landing has held, as it was before there was anything to land on
        [Test]
        public void AFallOnTheLanding_TakesOnlyTheExtra()
        {
            foreach (bool locked in new[] { false, true })
            {
                foreach (float after in new[] { 0.1f, 0.6f })
                {
                    Ride ride = Onto(JumpGapLandingKind.Deck, Difficulty.Hard);
                    ride.Speed = 25;
                    ride.Fly(10021);
                    ride.Speed = 8;
                    ride.Stand(after);
                    if (!locked) ride.Watch.Cancel();
                    for (int i = 0; i < 30; i++) ride.Step(true, blocked: locked);
                    ride.Stand(1f);
                    Assert.AreEqual(after > JumpGapRules.Hold ? 1 : 0, ride.Paid, after + " s after coming down");
                    Assert.IsFalse(ride.LandedOn);
                }
            }

            // A new run owes nothing
            Ride old = Onto(JumpGapLandingKind.Deck, Difficulty.Hard);
            old.Fly(10021);
            old.Speed = 8;
            old.Stand(0.6f);
            old.Watch.Reset();
            old.Stand(1f);
            Assert.AreEqual(0, old.Paid);
        }

        [Test]
        public void WhoStandsStillOnIt_IsPaidWhenTheyRideOn()
        {
            Ride ride = Onto(JumpGapLandingKind.House);
            ride.Fly(10022);
            ride.Speed = 0;
            ride.Stand(3f);
            Assert.AreEqual(0, ride.Paid);
            ride.Speed = 10;
            ride.Glide(10030);
            Assert.IsTrue(ride.Paid == 1 && ride.LandedOn);
        }

        [Test]
        public void LongerGaps_PayMore()
        {
            Assert.AreEqual(250, JumpGapRules.PointsFor(13));
            Assert.AreEqual(400, JumpGapRules.PointsFor(16));
            Assert.AreEqual(400, JumpGapRules.PointsFor(30));
            Assert.AreEqual(600, JumpGapRules.PointsFor(44));
            Assert.AreNotEqual(0, Gap().Key);
        }

        [Test]
        public void Watching_AllocatesNothing()
        {
            var ride = new Ride();
            ride.Jump(9999, 10015);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 600; i++) ride.Step(i % 60 < 30);
            long made = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0, made);

            // Nor while a landing is waited for
            Ride on = Onto(JumpGapLandingKind.Deck);
            on.Fly(10022);
            on.Speed = 0;
            on.Step(true);
            before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 300; i++) on.Step(true);
            made = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0, made);
        }
    }
}
