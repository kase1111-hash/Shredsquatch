using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The rider on the snow bike (BikePoseSolver): the hands stay on the grips however the bars turn, the
    /// legs and arms are never pulled out of their joints, the feet are on the snow or on the pegs, and a
    /// grab lets go of only what it says.
    /// </summary>
    [TestFixture]
    public class BikePoseTests
    {
        private const float Dt = 1f / 60f;
        private const float EyeHeight = 1.6f, BoardHeight = 0.05f;

        private static BikePoseSolver Solver() => new BikePoseSolver(EyeHeight, new RiderPoseSolver(EyeHeight, BoardHeight));

        private static RiderPoseInput Riding(float lean = 0f, float steer = 0f)
        {
            return new RiderPoseInput { Grounded = true, SpeedKmh = 60f, Lean = lean, Steer = steer };
        }

        // The pose once it has settled into what the rider keeps doing
        private static RiderPose Hold(BikePoseSolver solver, RiderPoseInput input, float seconds = 1.5f)
        {
            RiderPose pose = solver.Pose;
            for (float t = 0f; t < seconds; t += Dt) pose = solver.Step(input, Dt);
            return pose;
        }

        private static Vector3 Grip(BikePlace bike, float side)
        {
            Vector3 head = bike.Position + bike.Rotation * new Vector3(0f, SnowBikeArt.HeadY, SnowBikeArt.HeadZ);
            Vector3 axis = Quaternion.Euler(-SnowBikeArt.SteerRake, 0f, 0f) * Vector3.up;
            return head + bike.Rotation * (Quaternion.AngleAxis(bike.Steer, axis)
                * new Vector3(side * SnowBikeArt.GripX, SnowBikeArt.GripY - SnowBikeArt.HeadY, SnowBikeArt.GripZ - SnowBikeArt.HeadZ));
        }

        private static void AssertWhole(RiderPose pose, string what)
        {
            Assert.AreEqual(RiderPoseSolver.ThighLength, Vector3.Distance(pose.HipLeft, pose.KneeLeft), 0.002f, what + ": left thigh");
            Assert.AreEqual(RiderPoseSolver.ThighLength, Vector3.Distance(pose.HipRight, pose.KneeRight), 0.002f, what + ": right thigh");
            Assert.AreEqual(RiderPoseSolver.ShinLength, Vector3.Distance(pose.KneeLeft, pose.AnkleLeft), 0.002f, what + ": left shin");
            Assert.AreEqual(RiderPoseSolver.ShinLength, Vector3.Distance(pose.KneeRight, pose.AnkleRight), 0.002f, what + ": right shin");
        }

        [Test]
        public void BothHands_StayOnTheGrips_WhateverTheRiderDoesOnTheSnow()
        {
            foreach (float lean in new[] { -56f, -40f, -20f, 0f, 20f, 40f, 56f })
            foreach (int doing in new[] { 0, 1, 2, 3 })
            {
                RiderPoseInput input = Riding(lean, Mathf.Clamp(lean / 40f, -1f, 1f));
                input.Tucking = doing == 1;
                input.Braking = doing == 2;
                input.Charging = doing == 3;
                input.Charge = doing == 3 ? 1f : 0f;
                BikePoseSolver solver = Solver();
                RiderPose pose = Hold(solver, input);
                string what = "lean " + lean + " doing " + doing;
                Assert.Less(Vector3.Distance(pose.HandLeft, Grip(solver.Bike, -1f)), 0.03f, what + ": left hand");
                Assert.Less(Vector3.Distance(pose.HandRight, Grip(solver.Bike, 1f)), 0.03f, what + ": right hand");
                AssertWhole(pose, what);
            }
        }

        [Test]
        public void TheFeet_AreOnTheSnow_AndInTheAirOnThePegs()
        {
            BikePoseSolver solver = Solver();
            RiderPose pose = Hold(solver, Riding());
            foreach (Vector3 ankle in new[] { pose.AnkleLeft, pose.AnkleRight })
            {
                Assert.AreEqual(SnowBikeArt.FootSkiAnkle, (pose.RigPosition + pose.RigRotation * ankle).y, 0.02f, "a boot's height over its ski");
            }

            RiderPoseInput air = Riding();
            air.Grounded = false;
            pose = Hold(solver, air);
            Vector3 peg = solver.Bike.Position + solver.Bike.Rotation * new Vector3(-SnowBikeArt.PegX, SnowBikeArt.PegAnkleY, SnowBikeArt.PegAnkleZ);
            Assert.Less(Vector3.Distance(pose.AnkleLeft, peg), 0.05f);
            AssertWhole(pose, "air");
        }

        [Test]
        public void TheBike_LeansIntoTheTurn_AndTheBarsPointTheWay()
        {
            foreach (float side in new[] { -1f, 1f })
            {
                BikePoseSolver solver = Solver();
                Hold(solver, Riding(40f * side, side));
                Assert.Greater(solver.Bike.Steer * side, 5f);
                Assert.Greater((solver.Pose.RigRotation * (solver.Bike.Rotation * Vector3.up)).x * side, 0.2f, "over to the inside");
            }
        }

        [TestCase(GrabType.Nose, true, false)]
        [TestCase(GrabType.Indy, false, true)]
        [TestCase(GrabType.Melon, true, true)]
        [TestCase(GrabType.Stalefish, false, false)]
        public void AGrab_LetsGoOfWhatItSays(GrabType grab, bool leftOff, bool rightOff)
        {
            BikePoseSolver solver = Solver();
            RiderPoseInput air = Riding();
            air.Grounded = false;
            air.Grab = grab;
            RiderPose pose = Hold(solver, air);
            Assert.AreEqual(leftOff, Vector3.Distance(pose.HandLeft, Grip(solver.Bike, -1f)) > 0.2f, "left hand");
            Assert.AreEqual(rightOff, Vector3.Distance(pose.HandRight, Grip(solver.Bike, 1f)) > 0.2f, "right hand");
            AssertWhole(pose, grab.ToString());

            // And it has a name of its own: there is no board to hold
            string name = TrickDatabase.GetGrabName(grab, RideKind.SnowBike);
            Assert.IsNotEmpty(name);
            Assert.AreNotEqual(TrickDatabase.GetGrabName(grab), name);
            Assert.AreEqual(TrickDatabase.GetGrabName(grab), TrickDatabase.GetGrabName(grab, RideKind.Snowboard));
        }

        [Test]
        public void AWipeout_ThrowsTheBike_AndEndsBackOnIt()
        {
            BikePoseSolver solver = Solver();
            Hold(solver, Riding());
            var tumble = new TumblePlan { Side = 1, Seconds = 1f };
            var input = new RiderPoseInput { Grounded = true, Crashed = true, Wipeout = WipeoutPhase.Tumble, Tumble = tumble };
            for (float u = 0f; u < 1f; u += 0.02f)
            {
                input.WipeoutProgress = u;
                AssertFinite(solver.Step(input, 0.02f), "tumbling " + u);
            }
            Vector3 lying = solver.Pose.RigPosition + solver.Pose.RigRotation * solver.Bike.Position;
            Assert.Greater(new Vector2(lying.x, lying.z).magnitude, 1f, "clear of the rider");
            Assert.Less(Mathf.Abs((solver.Pose.RigRotation * (solver.Bike.Rotation * Vector3.up)).y), 0.4f, "on its side");

            input.Crashed = false;
            input.Recovering = true;
            input.Wipeout = WipeoutPhase.GetUp;
            for (float u = 0f; u <= 1f; u += 0.05f)
            {
                input.WipeoutProgress = u;
                AssertFinite(solver.Step(input, 0.035f), "getting up " + u);
            }
            RiderPose pose = Hold(solver, Riding());
            Assert.Less(Vector3.Distance(pose.HandLeft, Grip(solver.Bike, -1f)), 0.02f, "and on the bike again");
        }

        [Test]
        public void AFrameOfNoTime_OrALongOne_IsHarmless()
        {
            foreach (float dt in new[] { 0f, 0.1f, 1f })
            {
                BikePoseSolver solver = Solver();
                for (int i = 0; i < 20; i++) AssertFinite(solver.Step(Riding(i % 2 == 0 ? 56f : -56f, 1f), dt), "dt " + dt);
            }
        }

        private static void AssertFinite(RiderPose pose, string what)
        {
            foreach (Vector3 p in new[] { pose.RigPosition, pose.CameraPosition, pose.HandLeft, pose.HandRight, pose.AnkleLeft, pose.AnkleRight, pose.KneeLeft, pose.Head, pose.BoardPosition })
            {
                Assert.IsFalse(float.IsNaN(p.x + p.y + p.z) || float.IsInfinity(p.x + p.y + p.z), what);
            }
        }

        [Test]
        public void TheBikeTips_TheWayTheBoardDoes_OnARailAndAfterASketchyLanding()
        {
            foreach (float side in new[] { -1f, 1f })
            {
                // Balance + is tilting left, as the meter's marker shows it
                var grind = new RiderPoseInput { Grounded = true, Grinding = true, SpeedKmh = 60f, Balance = 0.8f * side };
                BikePoseSolver bike = Solver();
                Hold(bike, grind);
                Assert.Less((bike.Bike.Rotation * Vector3.up).x * side, -0.05f, "the bike");
                var board = new RiderPoseSolver(EyeHeight, BoardHeight);
                RiderPose pose = board.Pose;
                for (int i = 0; i < 90; i++) pose = board.Step(grind, Dt);
                Assert.Less((pose.RigRotation * pose.BoardRotation * Vector3.up).x * side, -0.05f, "the board");

                // SwayRoll + is to the right
                RiderPoseInput sway = Riding();
                sway.SwayRoll = 8f * side;
                bike = Solver();
                pose = Hold(bike, sway);
                Assert.Greater((bike.Bike.Rotation * Vector3.up).x * side, 0.05f, "the bike sways");
                Assert.Greater((pose.UpperBody * Vector3.up).x * side, 0.05f, "and so does the body");
            }
        }
    }
}
