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

            public void Step(bool ground, bool rail = false, bool launched = false, bool blocked = false)
            {
                Z += Speed * Frame;
                var step = new JumpGapStep { X = X, Z = Z, Y = Y, OnGround = ground, OnRail = rail, Launched = launched, Blocked = blocked, Delta = Frame };
                if (!Watch.Step(in step, Places, Places.Length, Difficulty, out JumpGap gap)) return;
                Paid++;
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
        }
    }
}
