using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What is ridden changes how it rides: the board exactly as it always did, the snow bike steadier and
    /// stronger but slower to turn, to spin and to flip, and never faster.
    /// </summary>
    [TestFixture]
    public class RideProfileTests
    {
        private static readonly RideProfile Board = RideProfile.Board, Bike = RideProfile.SnowBike;

        [Test]
        public void TheBoard_IsExactlyWhatItWas()
        {
            foreach (float share in new[] { Board.TurnShare, Board.LeanShare, Board.JumpShare, Board.SpinShare, Board.FlipShare, Board.SlipShare })
            {
                Assert.AreEqual(1f, share);
            }
            Assert.AreEqual(0f, Board.SteerEase);
            Assert.AreEqual(0f, Board.TrimLess);
            Assert.AreEqual(LandingJudge.CleanLimit, Board.CleanLimit);
            Assert.AreEqual(LandingJudge.SketchyLimit, Board.SketchyLimit);
            Assert.AreEqual(TreeBump.CostKmh, Board.BumpCostKmh);
            Assert.AreEqual(WallRules.CrashKmh, Board.WallCrashKmh);
            Assert.IsTrue(Board.HasSwitch);
            for (float x = -1f; x <= 1f; x += 0.1f)
            {
                Assert.AreEqual(x, Board.Steer(0.3f, x, 0.016f), "the stick at once");
                Assert.AreEqual(x, Board.Grip(x));
            }
        }

        [Test]
        public void TheBike_IsSteadyAndStrong_ButSlowToTurnAndSpin()
        {
            Assert.Greater(Bike.CleanLimit, Board.CleanLimit);
            Assert.Greater(Bike.SketchyLimit, Board.SketchyLimit);
            Assert.Less(Bike.BumpCostKmh, Board.BumpCostKmh);
            Assert.Greater(Bike.WallCrashKmh, Board.WallCrashKmh);
            Assert.Greater(Bike.Grip(0.4f), 0.4f, "two edges in line hold better on ice");
            Assert.AreEqual(1f, Bike.Grip(1f), 1e-6f);

            Assert.Less(Bike.TurnShare, 1f);
            Assert.Less(Bike.SpinShare, 1f);
            Assert.Less(Bike.FlipShare, 1f);
            Assert.Less(Bike.JumpShare, 1f);
            Assert.IsFalse(Bike.HasSwitch);
        }

        [Test]
        public void ATapsHop_IsAsHighOnTheBike_AndAFullJumpLower()
        {
            Assert.AreEqual(JumpRules.PlainHeight(0f, 0f), JumpRules.PlainHeight(0f, 0f, Bike.JumpShare), 1e-5f, "it has the same fences to clear");
            Assert.AreEqual(JumpRules.PlainHeight(1f, 0f) * Bike.JumpShare, JumpRules.PlainHeight(1f, 0f, Bike.JumpShare), 0.01f);
            for (float share = 0f; share <= 1f; share += 0.1f)
            {
                Assert.AreEqual(JumpRules.PlainHeight(share, 1f), JumpRules.PlainHeight(share, 1f, 1f));
            }
        }

        [Test]
        public void TheBikesSteering_FollowsTheStick_TheSameAtAnyFrameRate()
        {
            float slow = 0f, fast = 0f;
            for (int i = 0; i < 6; i++) slow = Bike.Steer(slow, 1f, 1f / 30f);
            for (int i = 0; i < 24; i++) fast = Bike.Steer(fast, 1f, 1f / 120f);
            Assert.AreEqual(slow, fast, 1e-3f);
            Assert.That(slow, Is.InRange(0.8f, 0.95f), "most of the way in a fifth of a second");

            for (int i = 0; i < 200; i++) slow = Bike.Steer(slow, 0f, 1f / 60f);
            Assert.AreEqual(0f, slow, "and nothing is left of it once let go");
            Assert.AreEqual(0.5f, Bike.Steer(float.NaN, 0.5f, 0.016f));
            Assert.AreEqual(0.2f, Bike.Steer(0.2f, 1f, 0f), "no time, no change");
        }

        [Test]
        public void ALanding35DegreesOff_IsSketchyOnTheBike_AndNoWorseThanOnTheBoard()
        {
            for (float off = 0f; off < 90f; off += 1f)
            {
                LandingGrade board = LandingJudge.Grade(off, 0f, true);
                LandingGrade bike = LandingJudge.Grade(off, 0f, true, Bike.CleanLimit, Bike.SketchyLimit);
                Assert.IsTrue(Rank(bike) <= Rank(board), "at " + off);
            }
            Assert.AreEqual(LandingGrade.Crash, LandingJudge.Grade(80f, 0f, true, Bike.CleanLimit, Bike.SketchyLimit), "but it can be knocked over");
        }

        private static int Rank(LandingGrade grade) => grade == LandingGrade.Crash ? 2 : grade == LandingGrade.Sketchy ? 1 : 0;

        [Test]
        public void OfASettings_OnlyTheBikeOwned_IsRidden()
        {
            Assert.AreEqual(RideKind.Snowboard, Gear.ResolveRide(RideKind.SnowBike, false));
            Assert.AreEqual(RideKind.SnowBike, Gear.ResolveRide(RideKind.SnowBike, true));
            Assert.AreEqual(RideKind.Snowboard, Gear.ResolveRide(RideKind.Snowboard, true));
            Assert.AreEqual(RideKind.Snowboard, Gear.ResolveRide((RideKind)77, true), "a ride from some later version");
            foreach (RideKind ride in (RideKind[])Enum.GetValues(typeof(RideKind))) Assert.AreEqual(ride, RideProfile.Of(ride).Kind);
        }

        [Test]
        public void ABumpAndAWall_AskTheRidesOwnNumbers()
        {
            Assert.AreEqual(TreeBump.SpeedAfter(80f), TreeBump.SpeedAfter(80f, Board.BumpCostKmh));
            Assert.Greater(TreeBump.SpeedAfter(80f, Bike.BumpCostKmh), TreeBump.SpeedAfter(80f));
            float between = (WallRules.CrashKmh + Bike.WallCrashKmh) * 0.5f;
            Assert.IsTrue(WallRules.Crashes(between));
            Assert.IsFalse(WallRules.Crashes(between, Bike.WallCrashKmh));
        }
    }
}
