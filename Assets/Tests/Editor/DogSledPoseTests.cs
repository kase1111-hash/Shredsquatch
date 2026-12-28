using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Sleighs;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The rider behind a dog team (DogSledPoseSolver): both hands on the handlebar and both boots on the footboards wherever the sled goes, a foot
    /// down on the snow to kick along, one on the brake, and the limbs never longer than they are.
    /// </summary>
    [TestFixture]
    public class DogSledPoseTests
    {
        private const float Dt = 1f / 60f;
        private const float EyeHeight = 1.6f, BoardHeight = 0.05f;

        private static DogSledPoseSolver Solver() => new DogSledPoseSolver(EyeHeight, new RiderPoseSolver(EyeHeight, BoardHeight));

        // The sled over a slope (degrees down ahead), turned out of the rider's way and leant over
        private static SledPlace Sled(float slope, float yaw = 0f, float roll = 0f, float kick = 0f)
        {
            Quaternion turned = Quaternion.Euler(slope, yaw, roll);
            return new SledPlace { Position = turned * new Vector3(0f, 0f, -DogTeamRig.BoardZ), Rotation = turned, Kick = kick };
        }

        private static RiderPoseInput Riding(float lean = 0f) => new RiderPoseInput { Grounded = true, SpeedKmh = 60f, Lean = lean };

        private static RiderPose Hold(DogSledPoseSolver solver, RiderPoseInput input, SledPlace sled, float seconds = 1.5f)
        {
            RiderPose pose = solver.Pose;
            for (float t = 0f; t < seconds; t += Dt) pose = solver.Step(input, sled, Dt);
            return pose;
        }

        private static Vector3 InSled(in SledPlace sled, in RiderPose pose, Vector3 point)
            => Quaternion.Inverse(sled.Rotation) * (pose.RigPosition + pose.RigRotation * point - sled.Position);

        private static void AssertOnTheBar(in SledPlace sled, in RiderPose pose, Vector3 hand, float side, string what)
        {
            Vector3 at = InSled(sled, pose, hand);
            Assert.AreEqual(DogTeamRig.GripY, at.y, 0.09f, what + ": height");
            Assert.AreEqual(DogTeamRig.GripZ, at.z, 0.09f, what + ": along");
            Assert.AreEqual(side * DogTeamRig.GripX, at.x, 0.12f, what + ": across");
        }

        private static void AssertWhole(in RiderPose pose, string what)
        {
            Assert.AreEqual(RiderPoseSolver.ThighLength, Vector3.Distance(pose.HipLeft, pose.KneeLeft), 0.002f, what + ": left thigh");
            Assert.AreEqual(RiderPoseSolver.ThighLength, Vector3.Distance(pose.HipRight, pose.KneeRight), 0.002f, what + ": right thigh");
            Assert.AreEqual(RiderPoseSolver.ShinLength, Vector3.Distance(pose.KneeLeft, pose.AnkleLeft), 0.002f, what + ": left shin");
            Assert.AreEqual(RiderPoseSolver.ShinLength, Vector3.Distance(pose.KneeRight, pose.AnkleRight), 0.002f, what + ": right shin");
            Assert.AreEqual(RiderPoseSolver.UpperArmLength, Vector3.Distance(pose.ShoulderLeft, pose.ElbowLeft), 0.002f, what + ": left arm");
            Assert.AreEqual(RiderPoseSolver.ForearmLength, Vector3.Distance(pose.ElbowRight, pose.HandRight), 0.002f, what + ": right forearm");
        }

        [Test]
        public void HandsAndBoots_StayOnTheSled_OnEveryHillAndInEveryBend()
        {
            foreach (float slope in new[] { -20f, -8f, 0f, 13f, 24f, 34f })
            foreach (float lean in new[] { -24f, -10f, 0f, 10f, 24f })
            foreach (int doing in new[] { 0, 1, 2 })
            {
                RiderPoseInput input = Riding(lean);
                input.Tucking = doing == 1;
                input.Braking = doing == 2;
                SledPlace sled = Sled(slope, 0.4f * lean, -0.16f * lean);
                RiderPose pose = Hold(Solver(), input, sled);
                string what = $"slope {slope}, lean {lean}, doing {doing}";
                AssertWhole(pose, what);
                AssertOnTheBar(sled, pose, pose.HandLeft, -1f, what + ", left hand");
                AssertOnTheBar(sled, pose, pose.HandRight, 1f, what + ", right hand");

                Vector3 left = InSled(sled, pose, pose.AnkleLeft), right = InSled(sled, pose, pose.AnkleRight);
                Assert.AreEqual(-DogTeamRig.RunnerHalf, left.x, 0.06f, what + ", left boot");
                Assert.AreEqual(DogTeamRig.BoardY + RiderBodyArt.SoleDepth, left.y, 0.06f, what + ", left boot's height");
                if (doing == 2) Assert.Less(Mathf.Abs(right.x), 0.1f, what + ": the right boot is on the brake");
                else Assert.AreEqual(DogTeamRig.RunnerHalf, right.x, 0.06f, what + ", right boot");
            }
        }

        [Test]
        public void KickingAlong_OneBootComesDownBesideTheRunner_AndTheOtherStaysOn()
        {
            DogSledPoseSolver solver = Solver();
            SledPlace sled = Sled(0f, 0f, 0f, 1f);
            RiderPoseInput input = Riding();
            input.SpeedKmh = 8f;
            float lowest = 1f, back = 0f;
            for (int i = 0; i < 180; i++)
            {
                RiderPose pose = solver.Step(input, sled, Dt);
                AssertWhole(pose, "kick " + i);
                AssertOnTheBar(sled, pose, pose.HandLeft, -1f, "kick " + i);
                Vector3 left = InSled(sled, pose, pose.AnkleLeft), right = InSled(sled, pose, pose.AnkleRight);
                Vector3 off = Mathf.Abs(left.x) > Mathf.Abs(right.x) ? left : right, on = Mathf.Abs(left.x) > Mathf.Abs(right.x) ? right : left;
                Assert.AreEqual(DogTeamRig.RunnerHalf, Mathf.Abs(on.x), 0.06f, "the other one stands");
                lowest = Mathf.Min(lowest, off.y);
                back = Mathf.Min(back, off.z);
            }
            Assert.Less(lowest, DogTeamRig.BoardY + RiderBodyArt.SoleDepth - 0.03f, "down off the board");
            Assert.Greater(lowest, 0f, "and not into the snow");
            Assert.Less(back, DogTeamRig.BoardZ - 0.25f, "and back along it");
        }

        [Test]
        public void Throwing_OnlyTheRightHandLetsGo()
        {
            DogSledPoseSolver solver = Solver();
            SledPlace sled = Sled(10f);
            RiderPoseInput input = Riding();
            Hold(solver, input, sled);
            solver.Throw();
            float farthest = 0f;
            for (int i = 0; i < 60; i++)
            {
                RiderPose pose = solver.Step(input, sled, Dt);
                AssertOnTheBar(sled, pose, pose.HandLeft, -1f, "frame " + i);
                farthest = Mathf.Max(farthest, Vector3.Distance(InSled(sled, pose, pose.HandRight), new Vector3(DogTeamRig.GripX, DogTeamRig.GripY, DogTeamRig.GripZ)));
            }
            Assert.Greater(farthest, 0.3f, "it does throw");
            RiderPose after = Hold(solver, input, sled);
            AssertOnTheBar(sled, after, after.HandRight, 1f, "back on the bar");
        }

        [Test]
        public void AFall_LeavesTheSled_AndGettingUpEndsOnIt()
        {
            DogSledPoseSolver solver = Solver();
            SledPlace sled = Sled(8f);
            RiderPoseInput input = Riding();
            Hold(solver, input, sled);
            input.Tumble = WipeoutRules.PlanKnockdown(60f, 1f, 0.2f);
            foreach (WipeoutPhase phase in new[] { WipeoutPhase.Tumble, WipeoutPhase.Settle, WipeoutPhase.GetUp })
            {
                input.Wipeout = phase;
                input.Crashed = phase != WipeoutPhase.GetUp;
                input.Recovering = phase == WipeoutPhase.GetUp;
                for (int i = 0; i <= 40; i++)
                {
                    input.WipeoutProgress = i / 40f;
                    RiderPose pose = solver.Step(input, sled, Dt);
                    Vector3 head = pose.RigPosition + pose.RigRotation * pose.Head;
                    Assert.IsFalse(float.IsNaN(head.x + head.y + head.z), phase + " " + i);
                    if (phase == WipeoutPhase.Settle && i == 20) Assert.Less(head.y, 1f, "lying down");
                }
            }
            input = Riding();
            RiderPose up = Hold(solver, input, sled);
            AssertOnTheBar(sled, up, up.HandLeft, -1f, "on again");
            AssertOnTheBar(sled, up, up.HandRight, 1f, "on again");
        }
    }
}
