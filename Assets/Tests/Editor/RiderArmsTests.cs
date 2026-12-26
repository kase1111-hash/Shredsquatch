using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Player;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What the rider does with his arms: low and quiet in a jump with a small lift as he leaves the ground, the
    /// free one wide in a grab, and in a throw drawn back behind the ear, whipped past the release and down
    /// across the body.
    /// </summary>
    [TestFixture]
    public class RiderArmsTests
    {
        private const float Dt = 1f / 60f;

        private static readonly RiderPoseInput Riding = new RiderPoseInput { Grounded = true, SpeedKmh = 50f };
        private static readonly RiderPoseInput Airborne = new RiderPoseInput { Grounded = false, SpeedKmh = 60f };

        private static RiderPoseSolver NewRider(bool ridingSwitch)
        {
            var solver = new RiderPoseSolver(1.6f, 0.05f);
            solver.Reset(ridingSwitch);
            Run(solver, In(Riding, ridingSwitch), 0.5f);
            return solver;
        }

        private static RiderPoseInput In(RiderPoseInput input, bool ridingSwitch)
        {
            input.Switch = ridingSwitch;
            return input;
        }

        private static RiderPose Run(RiderPoseSolver solver, RiderPoseInput input, float seconds)
        {
            RiderPose pose = solver.Pose;
            for (float t = 0f; t < seconds - Dt * 0.5f; t += Dt) pose = solver.Step(input, Dt);
            return pose;
        }

        // A hand's height up the spine, of the shoulders'
        private static float Height(RiderPose pose, Vector3 hand)
        {
            return (Quaternion.Inverse(pose.UpperBody) * (hand - pose.Pelvis)).y / RiderPoseSolver.ShoulderHeight;
        }

        private static float Bend(Vector3 shoulder, Vector3 elbow, Vector3 hand) => Vector3.Angle(shoulder - elbow, hand - elbow);

        [TestCase(false)]
        [TestCase(true)]
        public void InTheAir_TheHandsAreLow_AndTheElbowsBentAndHanging(bool ridingSwitch)
        {
            RiderPoseSolver solver = NewRider(ridingSwitch);
            solver.Jump();
            RiderPose pose = Run(solver, In(Airborne, ridingSwitch), 1f);

            foreach (float height in new[] { Height(pose, pose.HandLeft), Height(pose, pose.HandRight) })
            {
                Assert.That(height, Is.InRange(-0.1f, 0.4f), "between the hips and the ribs, not held up at the shoulders");
            }
            Assert.That(Bend(pose.ShoulderLeft, pose.ElbowLeft, pose.HandLeft), Is.InRange(90f, 150f), "the left elbow");
            Assert.That(Bend(pose.ShoulderRight, pose.ElbowRight, pose.HandRight), Is.InRange(90f, 150f), "the right elbow");
            Assert.Less(pose.ElbowLeft.y, pose.ShoulderLeft.y - 0.1f, "an elbow hangs from its shoulder");
            Assert.Less(pose.ElbowRight.y, pose.ShoulderRight.y - 0.1f, "an elbow hangs from its shoulder");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void APop_LiftsTheHandsALittle_AndTheySettle(bool ridingSwitch)
        {
            RiderPoseSolver solver = NewRider(ridingSwitch);
            solver.Jump();
            RiderPose up = Run(solver, In(Airborne, ridingSwitch), 0.2f);
            RiderPose later = Run(solver, In(Airborne, ridingSwitch), 0.6f);

            float lifted = Height(up, up.HandLeft) + Height(up, up.HandRight);
            float settled = Height(later, later.HandLeft) + Height(later, later.HandRight);
            Assert.Greater(lifted, settled + 0.15f, "up with the pop");
            Assert.Less(lifted * 0.5f, 0.6f, "and not over his head");
        }

        [Test]
        public void AGrab_LeavesTheOtherArmOutWide()
        {
            foreach (GrabType grab in new[] { GrabType.Indy, GrabType.Melon, GrabType.Nose, GrabType.Stalefish })
            {
                RiderPoseSolver solver = NewRider(false);
                solver.Jump();
                RiderPoseInput input = Airborne;
                input.Grab = grab;
                RiderPose pose = Run(solver, input, 0.8f);
                Assert.IsTrue(pose.IsGrabbing, grab.ToString());

                bool left = Vector3.Distance(pose.HandLeft, pose.GrabPoint) > Vector3.Distance(pose.HandRight, pose.GrabPoint);
                Vector3 free = Quaternion.Inverse(pose.UpperBody) * ((left ? pose.HandLeft : pose.HandRight) - pose.Pelvis);
                Assert.Greater(Mathf.Abs(free.x), 0.45f, grab + ": out for balance");
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void InFirstPerson_TheLeadGlove_IsInSightInTheAir(bool ridingSwitch)
        {
            RiderPoseSolver solver = NewRider(ridingSwitch);
            RiderPoseInput input = In(Airborne, ridingSwitch);
            input.LookFromView = true;
            solver.Jump();
            RiderPose pose = Run(solver, input, 0.5f);

            Vector3 hand = ridingSwitch ? pose.HandRight : pose.HandLeft;
            Vector3 seen = Quaternion.Inverse(pose.CameraRotation) * (hand - pose.CameraPosition);
            Assert.Greater(seen.z, 0.14f, "in front of the camera");
            Assert.Less(Mathf.Abs(seen.y) / seen.z, Mathf.Tan(42f * Mathf.Deg2Rad), "above the bottom of the picture");
        }

        // Where the throwing hand is from the head, turned to the look: + z ahead, + y up
        private static Vector3 FromHead(RiderPose pose) => pose.HandRight - pose.Head;

        [TestCase(false)]
        [TestCase(true)]
        public void AThrow_IsDrawnBackBehindTheEar_WithTheOtherHandPointing(bool ridingSwitch)
        {
            RiderPoseSolver solver = NewRider(ridingSwitch);
            RiderPose riding = solver.Pose;
            RiderPoseInput input = In(Riding, ridingSwitch);
            input.Aiming = true;
            input.AimDirection = Vector3.forward;
            RiderPose pose = Run(solver, input, 0.8f);

            Vector3 hand = FromHead(pose);
            Assert.Less(hand.z, 0.02f, "not ahead of the head");
            Assert.That(hand.y, Is.InRange(-0.2f, 0.3f), "at the height of the ear");
            Assert.Greater(new Vector2(hand.x, hand.z).magnitude, Art.RiderProportions.HeadRadius + 0.08f, "clear of it, ball and all");
            Assert.Greater(pose.HandLeft.z, pose.Neck.z + 0.25f, "the other points the way");
            Assert.Greater(pose.HandLeft.y, riding.HandLeft.y + 0.1f, "and is up to do it");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AThrow_WhipsPastTheRelease_AndEndsLowAcrossTheBody(bool ridingSwitch)
        {
            RiderPoseSolver solver = NewRider(ridingSwitch);
            RiderPoseInput input = In(Riding, ridingSwitch);
            input.Aiming = true;
            input.AimDirection = Vector3.forward;
            RiderPose drawn = Run(solver, input, 0.8f);

            solver.Throw();
            input.Aiming = false;
            RiderPose whipped = Run(solver, input, 0.07f);
            Assert.Greater(whipped.HandRight.z, drawn.HandRight.z + 0.35f, "gone with the ball");
            Assert.Greater(whipped.HandRight.z, whipped.Head.z + 0.2f, "ahead of him");

            float lowest = whipped.HandRight.y, across = whipped.HandRight.x;
            RiderPose pose = whipped;
            for (float t = 0.07f; t < 0.3f; t += Dt)
            {
                pose = solver.Step(input, Dt);
                lowest = Mathf.Min(lowest, pose.HandRight.y);
                across = Mathf.Min(across, pose.HandRight.x);
            }
            Assert.Less(lowest, whipped.HandRight.y - 0.3f, "down after it");
            Assert.Less(across, whipped.HandRight.x - 0.1f, "and over to the other side");
        }

        [Test]
        public void TheSwing_IsOverBeforeTheNextBall_AndTheBallLeavesAtItsStart()
        {
            Assert.Less(ThrowSwing.Duration, Throwing.ThrowTuning.SnowballInterval);
            Assert.Less(ThrowSwing.Duration * ThrowSwing.ReleaseShare, 0.05f, "the hand is there in two or three frames");
        }

        [Test]
        public void TheReleasePoint_IsTheSame_HoweverTheTorsoLeansIntoTheThrow()
        {
            RiderPoseSolver aiming = NewRider(false), thrown = NewRider(false);
            RiderPoseInput input = Riding;
            input.AimDirection = Vector3.forward;
            Vector3 before = Run(aiming, input, 0.5f).ReleasePoint;
            input.Aiming = true;
            RiderPose pose = Run(thrown, input, 0.5f);
            Assert.Less(Vector3.Distance(before, pose.ReleasePoint), 0.12f, "with the arm drawn");

            thrown.Throw();
            input.Aiming = false;
            float nearest = float.MaxValue;
            for (int frame = 0; frame < 5; frame++)
            {
                pose = thrown.Step(input, Dt);
                nearest = Mathf.Min(nearest, Vector3.Distance(pose.HandRight, before));
            }
            Assert.Less(nearest, 0.15f, "and the hand comes by it");
        }

        [Test]
        public void OnTheBike_AThrowIsTheSame_AndTheOtherHandKeepsTheBars()
        {
            var bike = new BikePoseSolver(1.6f, new RiderPoseSolver(1.6f, 0.05f));
            RiderPoseInput input = Riding;
            RiderPose pose = bike.Pose;
            for (float t = 0f; t < 0.8f; t += Dt) pose = bike.Step(input, Dt);
            Vector3 left = pose.HandLeft;

            input.Aiming = true;
            input.AimDirection = Vector3.forward;
            for (float t = 0f; t < 0.8f; t += Dt) pose = bike.Step(input, Dt);
            Assert.Less(FromHead(pose).z, 0.05f, "drawn back");
            Vector3 drawn = pose.HandRight;

            bike.Throw();
            input.Aiming = false;
            float furthest = drawn.z;
            for (float t = 0f; t < ThrowSwing.Duration; t += Dt)
            {
                pose = bike.Step(input, Dt);
                furthest = Mathf.Max(furthest, pose.HandRight.z);
                Assert.Less(Vector3.Distance(left, pose.HandLeft), 0.05f, "one hand on the bars");
            }
            Assert.Greater(furthest, drawn.z + 0.35f, "whipped ahead");
        }
    }
}
