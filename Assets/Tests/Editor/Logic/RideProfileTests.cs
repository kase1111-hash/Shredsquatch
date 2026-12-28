using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What is ridden changes how it rides: the board exactly as it always did, the snow bike steadier and
    /// stronger but slower to turn, to spin and to flip, away from a stand by itself, and never faster.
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
            Assert.AreEqual(0f, Board.StartPush, "nobody pushes it");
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

        // A frame of riding as SnowboardPhysics does it, on snow of this grade
        private static float Frame(RideProfile ride, ref bool pushing, float speed, float grade, bool tucked, bool braking, float dt)
        {
            float angle = BoardSpeed.SlopeAngle(grade);
            float after = BoardSpeed.Step(speed, angle, 15f, tucked, 1.5f, braking, 0.5f, false, 120f / 3.6f, 1f, dt, 1f);
            return ride.Started(ref pushing, speed, after, angle, braking, dt);
        }

        // Seconds from a stand to a speed (km/h), or infinity when it is not there within a minute
        private static float SecondsTo(RideProfile ride, float kmh, float grade, bool tucked = false, float dt = 1f / 60f)
        {
            float speed = 0f;
            bool pushing = false;
            for (int i = 0; i * dt < 60f; i++)
            {
                if (speed * 3.6f >= kmh - 0.001f) return i * dt;
                speed = Frame(ride, ref pushing, speed, grade, tucked, false, dt);
            }
            return float.PositiveInfinity;
        }

        [Test]
        public void OnFlatGround_TheBikeGetsAwayFromAStand_AndTheBoardAsItAlwaysDid()
        {
            Assert.IsTrue(float.IsInfinity(SecondsTo(Board, 1f, 0f)), "a board on level ground stands");
            Assert.That(SecondsTo(Bike, 30f, 0f), Is.InRange(1.6f, 2.1f), "0-30 on level ground");
            Assert.That(SecondsTo(Bike, 50f, 0f), Is.InRange(4f, 5f), "0-50 on level ground");
            foreach (float grade in new[] { 0.04f, 0.08f, 0.15f, 0.23f })
            {
                Assert.Less(SecondsTo(Bike, 30f, grade), 2.1f, "0-30 at " + grade);
                Assert.Less(SecondsTo(Bike, 50f, grade), 5f, "0-50 at " + grade);
                Assert.Less(SecondsTo(Bike, 50f, grade), SecondsTo(Board, 50f, grade), "and sooner than the board at " + grade);
            }
            Assert.Greater(SecondsTo(Board, 30f, 0.04f), 20f, "on the lake's flat it took the bike this long too");
            Assert.AreEqual(SecondsTo(Bike, 50f, 0f, false, 1f / 30f), SecondsTo(Bike, 50f, 0f, false, 1f / 120f), 0.1f, "at any frame rate");
        }

        [Test]
        public void ThePush_EndsAtCruisingSpeed_AndNeverHoldsTheBikeBack()
        {
            bool pushing = false;
            float speed = 0f, most = 0f;
            for (int i = 0; i < 60 * 60; i++)
            {
                speed = Frame(Bike, ref pushing, speed, 0f, true, false, 1f / 60f);
                most = Math.Max(most, speed);
            }
            Assert.AreEqual(RideProfile.StartPushKmh, most * 3.6f, 0.01f, "no faster on the flat than anybody cruises");
            Assert.IsFalse(pushing);

            // At speed it is the board, bit for bit; and where the slope pulls harder that is what counts
            for (float kmh = 50f; kmh <= 120f; kmh += 7f)
            {
                pushing = true;
                Assert.AreEqual(1.234f, Bike.Started(ref pushing, kmh / 3.6f, 1.234f, 5f, false, 1f / 60f));
            }
            pushing = true;
            Assert.AreEqual(9f, Bike.Started(ref pushing, 5f, 9f, 20f, false, 1f / 60f));
            foreach (float dt in new[] { 0f, -1f, float.NaN }) Assert.AreEqual(1f, Bike.Started(ref pushing, 1f, 1f, 0f, false, dt));
        }

        [Test]
        public void ThePush_IsNeverFeltByABrakingRider_NorByOneWhoRollsSlowlyOn_NorUpAClimb()
        {
            // Braking on the flat: exactly what the brake alone does, down to a halt
            bool pushing = true;
            float speed = 30f / 3.6f, alone = speed;
            for (int i = 0; i < 1200; i++)
            {
                speed = Frame(Bike, ref pushing, speed, 0f, false, true, 1f / 60f);
                alone = BoardSpeed.Step(alone, 0f, 15f, false, 1.5f, true, 0.5f, false, 120f / 3.6f, 1f, 1f / 60f, 1f);
                Assert.AreEqual(alone, speed);
                Assert.IsFalse(pushing);
            }

            // Slowed down to 20 and let go: rolling on, not pushed
            speed = 20f / 3.6f;
            for (int i = 0; i < 120; i++) speed = Frame(Bike, ref pushing, speed, 0f, false, false, 1f / 60f);
            Assert.AreEqual(20f / 3.6f, speed, 1e-4f);

            Assert.AreEqual(2f, Bike.Started(ref pushing, 2f, 2f, -10f, false, 1f / 60f), "not up a face");
            Assert.Greater(Bike.Started(ref pushing, 2f, 2f, -1f, false, 1f / 60f), 2f, "but over a wrinkle");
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
            Assert.AreEqual(RideKind.Snowboard, Gear.ResolveRide(RideKind.DogSled, true), "a dogsled is lent, never picked");
            foreach (RideKind ride in (RideKind[])Enum.GetValues(typeof(RideKind))) Assert.AreEqual(ride, RideProfile.Of(ride).Kind);
        }

        [Test]
        public void TheDogsled_HasRulesOfItsOwn_AndTheOthersHaveNone()
        {
            RideProfile sled = RideProfile.DogSled;
            Assert.IsTrue(sled.IsSled);
            Assert.IsFalse(Board.IsSled || Bike.IsSled);
            Assert.IsFalse(sled.HasSwitch);
            Assert.AreEqual(0f, sled.StartPush, "the dogs do that");
            Assert.Less(sled.BumpCostKmh, Board.BumpCostKmh);
            Assert.Greater(sled.SteerEase, Bike.SteerEase, "it eases into a bend");

            float steer = 0f;
            for (int i = 0; i < 30; i++) steer = sled.Steer(steer, 1f, 1f / 60f);
            Assert.That(steer, Is.InRange(0.8f, 0.95f), "most of the way in half a second");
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
