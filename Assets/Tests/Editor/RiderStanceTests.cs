using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Player;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The rider's side-on stance: regular (left foot forward, chest towards the toe edge, head
    /// turned down the line of travel), riding switch as its mirror image, grabs with the hands
    /// that fit the stance, the half turn into switch, the first-person look and the throw's
    /// release point.
    /// </summary>
    [TestFixture]
    public class RiderStanceTests
    {
        private const float Dt = 1f / 60f;
        private const float BoardHeight = 0.05f;

        private static readonly RiderPoseInput Riding = new RiderPoseInput { Grounded = true, SpeedKmh = 50f };
        private static readonly RiderPoseInput Airborne = new RiderPoseInput { Grounded = false, SpeedKmh = 60f };

        private static RiderPoseSolver NewRider(bool ridingSwitch)
        {
            var solver = new RiderPoseSolver(1.6f, BoardHeight);
            solver.Reset(ridingSwitch);
            return solver;
        }

        private static RiderPose Run(RiderPoseSolver solver, RiderPoseInput input, float seconds)
        {
            RiderPose pose = solver.Pose;
            for (float t = 0f; t < seconds; t += Dt)
            {
                pose = solver.Step(input, Dt);
            }
            return pose;
        }

        private static RiderPoseInput InStance(RiderPoseInput input, bool ridingSwitch)
        {
            input.Switch = ridingSwitch;
            return input;
        }

        // Degrees a rig-space rotation's forward is turned round from the line of travel
        private static float Yaw(Quaternion rotation)
        {
            Vector3 forward = rotation * Vector3.forward;
            return Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
        }

        private static Vector3 Mirror(Vector3 v) => new Vector3(-v.x, v.y, v.z);

        // The regular stance's input seen in a mirror: every left-right quantity changes sign
        private static RiderPoseInput Mirrored(RiderPoseInput input)
        {
            input.Lean = -input.Lean;
            input.Steer = -input.Steer;
            input.Spin = -input.Spin;
            input.Balance = -input.Balance;
            input.AimDirection = Mirror(input.AimDirection);
            input.Switch = !input.Switch;
            return input;
        }

        [Test]
        public void Regular_StandsSideOnWithTheLeftFootForward()
        {
            RiderPose pose = Run(NewRider(false), Riding, 1f);

            Assert.Greater(pose.AnkleLeft.z, pose.AnkleRight.z + 0.35f, "left foot should be forward");
            Assert.AreEqual(0f, Yaw(pose.BoardRotation), 1f, "nose should point down the line of travel");
            Assert.Greater((pose.BoardRotation * Vector3.right).x, 0.95f, "toe edge should be on the right");
            Assert.AreEqual(60f, Yaw(pose.UpperBody), 3f, "chest should face round towards the toe edge");
            Assert.AreEqual(80f, Yaw(pose.Hips), 3f, "hips should face nearly across the board");
            Assert.AreEqual(0f, Yaw(pose.HeadRotation), 10f, "head should look down the line of travel");
            Assert.Less(Quaternion.Angle(Quaternion.identity, pose.CameraRotation), 1f, "view should look along the line of travel");
        }

        [Test]
        public void Switch_StandsSideOnWithTheRightFootForward()
        {
            RiderPose pose = Run(NewRider(true), InStance(Riding, true), 1f);

            Assert.Greater(pose.AnkleRight.z, pose.AnkleLeft.z + 0.35f, "right foot should be forward");
            Assert.AreEqual(180f, Mathf.Abs(Yaw(pose.BoardRotation)), 1f, "board should ride tail first");
            Assert.Less((pose.BoardRotation * Vector3.right).x, -0.95f, "toe edge should be on the left");
            Assert.AreEqual(-60f, Yaw(pose.UpperBody), 3f, "chest should face round towards the toe edge");
            Assert.AreEqual(-80f, Yaw(pose.Hips), 3f);
            Assert.AreEqual(0f, Yaw(pose.HeadRotation), 10f, "head should look down the line of travel");
            Assert.Less(Quaternion.Angle(Quaternion.identity, pose.CameraRotation), 1f, "view should look along the line of travel");
        }

        [Test]
        public void Switch_IsTheMirrorImageOfRegular()
        {
            var carve = Riding;
            carve.Lean = 30f;
            carve.Steer = 0.6f;
            carve.AimDirection = new Vector3(0.3f, -0.2f, 1f);
            var tuck = Riding;
            tuck.Tucking = true;
            var brake = Riding;
            brake.Braking = true;
            var charge = Riding;
            charge.Charging = true;
            charge.Charge = 0.7f;
            var spin = Airborne;
            spin.Spin = 0.8f;
            var grind = Riding;
            grind.Grinding = true;
            grind.Balance = 0.5f;
            var flip = Airborne;
            flip.Flipping = true;
            flip.FlipAngle = 90f;

            var states = new[] { Riding, carve, tuck, brake, charge, Airborne, spin, grind, flip,
                                 Grab(GrabType.Nose), Grab(GrabType.Indy), Grab(GrabType.Melon), Grab(GrabType.Stalefish) };
            for (int i = 0; i < states.Length; i++)
            {
                // No speed, so no edge chatter (a little noise that is not mirrored)
                RiderPoseInput state = states[i];
                state.SpeedKmh = 0f;
                RiderPose regular = Run(NewRider(false), state, 1f);
                RiderPose ridingSwitch = Run(NewRider(true), Mirrored(state), 1f);

                AssertMirrored(regular.AnkleLeft, ridingSwitch.AnkleRight, i, "ankle");
                AssertMirrored(regular.AnkleRight, ridingSwitch.AnkleLeft, i, "ankle");
                AssertMirrored(regular.KneeLeft, ridingSwitch.KneeRight, i, "knee");
                AssertMirrored(regular.KneeRight, ridingSwitch.KneeLeft, i, "knee");
                AssertMirrored(regular.HandLeft, ridingSwitch.HandRight, i, "hand");
                AssertMirrored(regular.HandRight, ridingSwitch.HandLeft, i, "hand");
                AssertMirrored(regular.ElbowLeft, ridingSwitch.ElbowRight, i, "elbow");
                AssertMirrored(regular.Neck, ridingSwitch.Neck, i, "neck");
                AssertMirrored(regular.CameraPosition, ridingSwitch.CameraPosition, i, "eyes");
                AssertMirrored(regular.BoardPosition + regular.BoardRotation * new Vector3(0f, 0f, 0.75f),
                    ridingSwitch.BoardPosition + ridingSwitch.BoardRotation * new Vector3(0f, 0f, -0.75f), i, "leading end");
                AssertMirrored(regular.BoardPosition + regular.BoardRotation * new Vector3(0.15f, 0f, 0f),
                    ridingSwitch.BoardPosition + ridingSwitch.BoardRotation * new Vector3(0.15f, 0f, 0f), i, "toe edge");
                AssertMirrored(regular.HeadRotation * Vector3.forward, ridingSwitch.HeadRotation * Vector3.forward, i, "look");
                Assert.AreEqual(regular.RigPosition.y, ridingSwitch.RigPosition.y, 0.001f, $"state {i}: hip height");
            }
        }

        private static RiderPoseInput Grab(GrabType grab)
        {
            var grabbing = Airborne;
            grabbing.Grab = grab;
            return grabbing;
        }

        private static void AssertMirrored(Vector3 regular, Vector3 ridingSwitch, int state, string what)
        {
            Assert.Less(Vector3.Distance(Mirror(regular), ridingSwitch), 0.002f, $"state {state}: {what} {regular} vs {ridingSwitch}");
        }

        [TestCase(GrabType.Nose, false)]
        [TestCase(GrabType.Indy, true)]
        [TestCase(GrabType.Melon, false)]
        [TestCase(GrabType.Stalefish, true)]
        public void Grabs_UseTheHandsThatFitTheStance(GrabType grab, bool rightHandRegular)
        {
            foreach (bool ridingSwitch in new[] { false, true })
            {
                RiderPose pose = Run(NewRider(ridingSwitch), InStance(Grab(grab), ridingSwitch), 1f);
                bool rightHand = rightHandRegular != ridingSwitch;

                Assert.IsTrue(pose.IsGrabbing);
                Vector3 hand = rightHand ? pose.HandRight : pose.HandLeft;
                Vector3 free = rightHand ? pose.HandLeft : pose.HandRight;
                Assert.Less(Vector3.Distance(hand, pose.GrabPoint), 0.03f, $"{grab}, switch {ridingSwitch}: the grabbing hand");
                Assert.Greater(Vector3.Distance(free, pose.GrabPoint), 0.4f, $"{grab}, switch {ridingSwitch}: the free hand stays out");

                // A nose grab holds the leading end, Indy the toe edge (the board's +X in both
                // stances), Melon and Stalefish the heel edge
                Vector3 onBoard = Quaternion.Inverse(pose.BoardRotation) * (pose.GrabPoint - pose.BoardPosition);
                if (grab == GrabType.Nose) Assert.Greater((pose.GrabPoint - pose.BoardPosition).z, 0.5f, "nose grab should be on the leading end");
                else if (grab == GrabType.Indy) Assert.Greater(onBoard.x, 0.1f, "Indy should be on the toe edge");
                else Assert.Less(onBoard.x, -0.1f, $"{grab} should be on the heel edge");
            }
        }

        [Test]
        public void HalfTurn_MovesTheLimbsRoundWithoutJumps()
        {
            var rider = NewRider(false);
            RiderPose last = Run(rider, Riding, 1f);
            rider.CorrectHeading(180f);
            // After a snap of d degrees, what was at p in the rig is at Ry(-d) * p
            Quaternion turn = Quaternion.Euler(0f, -180f, 0f);

            var ridingSwitch = InStance(Riding, true);
            for (int frame = 0; frame < 60; frame++)
            {
                RiderPose pose = rider.Step(ridingSwitch, Dt);
                Quaternion before = frame == 0 ? turn : Quaternion.identity;
                Assert.Less(Quaternion.Angle(before * last.BoardRotation, pose.BoardRotation), 2f, $"frame {frame}: board jumped");
                Assert.Less(Vector3.Distance(before * last.KneeLeft, pose.KneeLeft), 0.05f, $"frame {frame}: left knee jumped");
                Assert.Less(Vector3.Distance(before * last.KneeRight, pose.KneeRight), 0.05f, $"frame {frame}: right knee jumped");
                Assert.Less(Vector3.Distance(before * last.HandLeft, pose.HandLeft), 0.07f, $"frame {frame}: left hand jumped");
                Assert.Less(Vector3.Distance(before * last.HandRight, pose.HandRight), 0.07f, $"frame {frame}: right hand jumped");
                Assert.Less(Vector3.Distance(before * last.ElbowLeft, pose.ElbowLeft), 0.15f, $"frame {frame}: left elbow jumped");
                Assert.Less(Vector3.Distance(before * last.ElbowRight, pose.ElbowRight), 0.15f, $"frame {frame}: right elbow jumped");
                last = pose;
            }
            Assert.Greater(last.AnkleRight.z, last.AnkleLeft.z + 0.35f, "right foot should now be forward");
            Assert.AreEqual(-60f, Yaw(last.UpperBody), 3f, "chest should have unwound into the switch stance");
        }

        [Test]
        public void FirstPersonLook_FollowsTheViewRoundAHalfTurn()
        {
            var rider = NewRider(false);
            var looking = Riding;
            looking.LookFromView = true;
            looking.AimDirection = Vector3.forward;
            RiderPose last = Run(rider, looking, 1f);

            rider.CorrectHeading(-180f);
            looking.Switch = true;
            Quaternion turn = Quaternion.Euler(0f, 180f, 0f);
            for (int frame = 0; frame < 60; frame++)
            {
                RiderPose pose = rider.Step(looking, Dt);
                if (frame == 0) Assert.Greater(Mathf.Abs(pose.ViewYaw), 150f, "view should start where it was looking");
                // The view glides round across the rider's front (the toe edge, on the left riding
                // switch), never behind the back, so the head can follow it
                Assert.LessOrEqual(pose.ViewYaw, 0.5f, $"frame {frame}: view should sweep across the toe-edge side");

                Vector3 head = pose.HeadRotation * Vector3.forward;
                Assert.Less(Vector3.Angle(pose.CameraRotation * Vector3.forward, head), 15f, $"frame {frame}: head fell behind the view");
                Quaternion before = frame == 0 ? turn : Quaternion.identity;
                Assert.Less(Vector3.Angle(before * (last.HeadRotation * Vector3.forward), head), 25f, $"frame {frame}: head whipped round");
                last = pose;
            }
            Assert.AreEqual(0f, last.ViewYaw, 0.5f);
            Assert.AreEqual(0f, Yaw(last.HeadRotation), 10f, "head should look down the new line of travel");
        }

        [Test]
        public void ChaseLook_StaysWorldSteadyThroughAHalfTurn()
        {
            var rider = NewRider(false);
            var looking = Riding;
            looking.AimDirection = new Vector3(0.2f, 0f, 1f);
            RiderPose before = Run(rider, looking, 1f);

            // The chase camera has not swung round yet: in the turned rig it still looks the old way
            rider.CorrectHeading(-180f);
            looking.Switch = true;
            looking.AimDirection = Quaternion.Euler(0f, 180f, 0f) * looking.AimDirection;
            RiderPose after = rider.Step(looking, Dt);

            Quaternion turn = Quaternion.Euler(0f, -180f, 0f);
            Assert.Less(Vector3.Angle(before.HeadRotation * Vector3.forward, turn * (after.HeadRotation * Vector3.forward)), 6f);
        }

        [Test]
        public void ChangingTheView_DoesNotJerkTheHead()
        {
            var rider = NewRider(false);
            var firstPerson = Riding;
            firstPerson.LookFromView = true;
            firstPerson.AimDirection = new Vector3(-0.3f, 0f, 1f);
            Run(rider, firstPerson, 1f);
            rider.CorrectHeading(-180f);
            firstPerson.Switch = true;
            RiderPose gliding = Run(rider, firstPerson, 0.1f);

            // The same look, now given in rig space as the chase view does
            var chase = firstPerson;
            chase.LookFromView = false;
            chase.AimDirection = Quaternion.Euler(0f, gliding.ViewYaw, 0f) * firstPerson.AimDirection;
            RiderPose changed = rider.Step(chase, Dt);

            Assert.Less(Quaternion.Angle(gliding.HeadRotation, changed.HeadRotation), 4f);
        }

        [Test]
        public void Feet_SitInTheirBindingsAcrossTheBoard()
        {
            foreach (bool ridingSwitch in new[] { false, true })
            {
                RiderPose pose = Run(NewRider(ridingSwitch), InStance(Riding, ridingSwitch), 1f);
                Quaternion board = Quaternion.Inverse(pose.BoardRotation);
                Vector3 leftToes = board * (pose.FootLeft * Vector3.forward);
                Vector3 rightToes = board * (pose.FootRight * Vector3.forward);

                // Toes to the toe edge, each foot turned towards its own end of the board
                Assert.Greater(leftToes.x, 0.95f);
                Assert.Greater(rightToes.x, 0.95f);
                Assert.AreEqual(Mathf.Sin(RiderPoseSolver.BindingAngle * Mathf.Deg2Rad), leftToes.z, 0.01f, "left foot towards the nose");
                Assert.AreEqual(-Mathf.Sin(RiderPoseSolver.BindingAngle * Mathf.Deg2Rad), rightToes.z, 0.01f, "right foot towards the tail");
                Assert.Greater((pose.FootLeft * Vector3.up).y, 0.95f, "soles flat on the board");

                // Each ankle over its binding, a little to the heel side of the middle line
                Vector3 ankle = board * (pose.AnkleLeft - pose.BoardPosition);
                Assert.AreEqual(-RiderPoseSolver.BindingHeelward, ankle.x, 0.01f);
            }
        }

        [Test]
        public void ReleasePoint_IsInReachAndInView()
        {
            foreach (bool ridingSwitch in new[] { false, true })
            {
                var aiming = InStance(Riding, ridingSwitch);
                aiming.Aiming = true;
                aiming.LookFromView = true;
                aiming.AimDirection = Vector3.forward;
                RiderPose pose = Run(NewRider(ridingSwitch), aiming, 1f);

                float reach = RiderPoseSolver.UpperArmLength + RiderPoseSolver.ForearmLength;
                Assert.Less(Vector3.Distance(pose.ShoulderRight, pose.ReleasePoint), reach, "the hand should reach the release");

                Vector3 seen = Quaternion.Inverse(pose.CameraRotation) * (pose.ReleasePoint - pose.CameraPosition);
                Assert.Greater(seen.z, 0.25f, "release should be in front of the eyes");
                Assert.Less(Vector3.Angle(Vector3.forward, seen), 35f, "release should be in view");
            }
        }

        [Test]
        public void Reset_StandsInTheGivenStance()
        {
            var rider = new RiderPoseSolver(1.6f, BoardHeight);
            Assert.IsFalse(rider.RidingSwitch, "a run starts regular");

            rider.Reset(true);
            Assert.IsTrue(rider.RidingSwitch);
            Assert.AreEqual(180f, Mathf.Abs(Yaw(rider.Pose.BoardRotation)), 0.5f);
            Assert.Greater(rider.Pose.AnkleRight.z, rider.Pose.AnkleLeft.z + 0.35f);
            Assert.AreEqual(-60f, Yaw(rider.Pose.UpperBody), 1f);

            rider.Reset();
            Assert.IsFalse(rider.RidingSwitch);
            Assert.AreEqual(0f, Yaw(rider.Pose.BoardRotation), 0.5f);
            Assert.AreEqual(60f, Yaw(rider.Pose.UpperBody), 1f);
        }

        [Test]
        public void ForwardTumble_SquaresTheBodyUp()
        {
            var rider = NewRider(true);
            Run(rider, InStance(Riding, true), 1f);
            var crashed = InStance(Riding, true);
            crashed.Crashed = true;
            RiderPose pose = Run(rider, crashed, 1f);

            Assert.AreEqual(0f, Yaw(pose.Hips), 5f, "hips should square up so the tumble goes head over heels");
            Assert.AreEqual(0f, Yaw(pose.UpperBody), 5f, "chest should square up too");
        }

        [Test]
        public void GetUp_EndsInTheStanceRidden()
        {
            foreach (bool ridingSwitch in new[] { false, true })
            {
                foreach (var plan in new[] { WipeoutRules.PlanTumble(70f, 0, 1), WipeoutRules.PlanTumble(70f, -1, 1) })
                {
                    var rider = NewRider(ridingSwitch);
                    Run(rider, InStance(Riding, ridingSwitch), 1f);

                    // A wipeout on CrashHandler's clock, then a second of riding
                    var timeline = new WipeoutTimeline();
                    timeline.Begin(plan);
                    var input = InStance(Riding, ridingSwitch);
                    RiderPose pose = rider.Pose;
                    float riding = 0f;
                    for (int frame = 0; frame < 600 && riding < 1f; frame++)
                    {
                        timeline.Step(Dt, true);
                        input.Wipeout = timeline.Phase;
                        input.WipeoutProgress = timeline.Progress;
                        input.Tumble = timeline.Tumble;
                        input.Crashed = timeline.Down;
                        input.Recovering = timeline.GettingUp;
                        pose = rider.Step(input, Dt);
                        if (timeline.Phase == WipeoutPhase.None) riding += Dt;
                    }

                    string what = (ridingSwitch ? "switch" : "regular") + ", turn " + plan.Turn;
                    float side = ridingSwitch ? -1f : 1f;
                    if (ridingSwitch) Assert.Greater(pose.AnkleRight.z, pose.AnkleLeft.z + 0.35f, what + ": right foot forward");
                    else Assert.Greater(pose.AnkleLeft.z, pose.AnkleRight.z + 0.35f, what + ": left foot forward");
                    Assert.AreEqual(60f * side, Yaw(pose.UpperBody), 3f, what + ": chest towards the toe edge");
                    Assert.AreEqual(80f * side, Yaw(pose.Hips), 3f, what);
                    Assert.Less(Quaternion.Angle(Quaternion.identity, pose.RigRotation), 1f, what + ": upright");
                }
            }
        }

        [Test]
        public void Brake_SkidsOnTheHeelEdgeWithTheToesDownTheHill()
        {
            foreach (bool ridingSwitch in new[] { false, true })
            {
                var brake = InStance(Riding, ridingSwitch);
                brake.Braking = true;
                RiderPose pose = Run(NewRider(ridingSwitch), brake, 1f);
                float side = ridingSwitch ? -1f : 1f;

                Vector3 toes = pose.BoardRotation * Vector3.right;
                Assert.Greater(toes.y, 0.15f, "toe edge up, so the heel edge digs in");
                Assert.Greater(toes.z, 0.4f, "toes turned down the hill");
                Assert.AreEqual(36f * side, Yaw(pose.UpperBody), 3f, "chest should follow part of the skid");
            }
        }

        [Test]
        public void Carving_DigsTheInsideEdgeInBothStances()
        {
            foreach (bool ridingSwitch in new[] { false, true })
            {
                var carveRight = InStance(Riding, ridingSwitch);
                carveRight.Lean = 40f;
                RiderPose pose = Run(NewRider(ridingSwitch), carveRight, 1f);

                Vector3 rightEdge = pose.BoardPosition + pose.BoardRotation * new Vector3(ridingSwitch ? -0.15f : 0.15f, 0f, 0f);
                Assert.Less(rightEdge.y, pose.BoardPosition.y - 0.06f, $"switch {ridingSwitch}: the right edge should dig in on a right turn");
            }
        }

        [Test]
        public void Jump_LiftsTheLeadingEndInBothStances()
        {
            foreach (bool ridingSwitch in new[] { false, true })
            {
                var rider = NewRider(ridingSwitch);
                Run(rider, InStance(Riding, ridingSwitch), 1f);
                rider.Jump();
                RiderPose pose = Run(rider, InStance(Airborne, ridingSwitch), 0.05f);

                Vector3 leading = pose.BoardRotation * (ridingSwitch ? Vector3.back : Vector3.forward);
                Assert.Greater(leading.z, 0.9f, "leading end should point down the line of travel");
                Assert.Greater(leading.y, 0.2f, "leading end should come up");
            }
        }
    }
}
