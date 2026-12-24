using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Player;
using Shredsquatch.Audio;
using Shredsquatch.Procedural;
using Shredsquatch.Sasquatch;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The procedural animation math: limb IK, the rider's poses for movement and tricks,
    /// and the Sasquatch's gait.
    /// </summary>
    [TestFixture]
    public class ProceduralAnimationTests
    {
        private const float Dt = 1f / 60f;
        private const float BoardHeight = 0.05f;

        private static readonly RiderPoseInput Riding = new RiderPoseInput { Grounded = true, SpeedKmh = 50f };
        private static readonly RiderPoseInput Airborne = new RiderPoseInput { Grounded = false, SpeedKmh = 60f };

        private RiderPoseSolver _rider;

        [SetUp]
        public void SetUp()
        {
            _rider = new RiderPoseSolver(1.6f, BoardHeight);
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

        // Rig-space point relative to the player root (the feet)
        private static Vector3 ToRoot(RiderPose pose, Vector3 rigPoint)
        {
            return pose.RigPosition + pose.RigRotation * rigPoint;
        }

        // Height of the board's lowest corner (the default 1.5 m x 0.3 m board) above the player root
        private static float LowestBoardEdge(RiderPose pose)
        {
            float lowest = float.MaxValue;
            foreach (var corner in new[] { new Vector3(-0.15f, 0f, -0.75f), new Vector3(0.15f, 0f, -0.75f),
                                           new Vector3(-0.15f, 0f, 0.75f), new Vector3(0.15f, 0f, 0.75f) })
            {
                lowest = Mathf.Min(lowest, ToRoot(pose, pose.BoardPosition + pose.BoardRotation * corner).y);
            }
            return lowest;
        }

        private static void AssertLegsOnBoard(RiderPose pose)
        {
            Assert.AreEqual(RiderPoseSolver.ThighLength, Vector3.Distance(pose.HipLeft, pose.KneeLeft), 0.001f);
            Assert.AreEqual(RiderPoseSolver.ShinLength, Vector3.Distance(pose.KneeRight, pose.AnkleRight), 0.001f);

            // The left binding is at the board's nose end: in front regular, behind riding switch
            Vector3 leftBinding = pose.BoardPosition + pose.BoardRotation
                * new Vector3(-RiderPoseSolver.BindingHeelward, RiderPoseSolver.AnkleHeight, RiderPoseSolver.StanceHalfLength);
            Vector3 rightBinding = pose.BoardPosition + pose.BoardRotation
                * new Vector3(-RiderPoseSolver.BindingHeelward, RiderPoseSolver.AnkleHeight, -RiderPoseSolver.StanceHalfLength);
            Assert.Less(Vector3.Distance(pose.AnkleLeft, leftBinding), 0.01f, "left foot came off the board");
            Assert.Less(Vector3.Distance(pose.AnkleRight, rightBinding), 0.01f, "right foot came off the board");
        }

        [Test]
        public void TwoBoneIK_KeepsSegmentLengthsAndReachesTarget()
        {
            Vector3 root = new Vector3(0.1f, 1f, 0f);
            Vector3 target = new Vector3(0.3f, 0.4f, 0.4f);

            Vector3 joint = ProceduralAnimation.SolveTwoBone(root, target, 0.42f, 0.42f, Vector3.forward, out Vector3 end);

            Assert.AreEqual(0.42f, Vector3.Distance(root, joint), 0.0001f);
            Assert.AreEqual(0.42f, Vector3.Distance(joint, end), 0.0001f);
            Assert.Less(Vector3.Distance(end, target), 0.0001f);
        }

        [Test]
        public void TwoBoneIK_PointsStraightAtUnreachableTarget()
        {
            Vector3 joint = ProceduralAnimation.SolveTwoBone(Vector3.zero, new Vector3(0f, 0f, 5f), 1f, 1f,
                Vector3.up, out Vector3 end);

            Assert.AreEqual(2f, end.z, 0.01f);
            Assert.AreEqual(1f, joint.z, 0.05f);
            Assert.AreEqual(0f, end.y, 0.0001f);
        }

        [Test]
        public void TwoBoneIK_BendsTowardHint()
        {
            Vector3 joint = ProceduralAnimation.SolveTwoBone(Vector3.zero, new Vector3(0f, -1f, 0f), 0.7f, 0.7f,
                Vector3.forward, out _);

            Assert.Greater(joint.z, 0.3f, "knee should point the way of the hint");
        }

        [Test]
        public void Riding_KeepsFeetOnBoardAndBoardOnSnow()
        {
            var carve = Riding;
            carve.Lean = 40f;
            carve.Steer = 1f;
            var tuck = Riding;
            tuck.Tucking = true;
            var brake = Riding;
            brake.Braking = true;
            var charge = Riding;
            charge.Charging = true;
            charge.Charge = 1f;

            foreach (var state in new[] { Riding, carve, tuck, brake, charge })
            {
                RiderPose pose = Run(_rider, state, 1f);
                AssertLegsOnBoard(pose);
                Assert.AreEqual(BoardHeight, ToRoot(pose, pose.BoardPosition).y, 0.002f);
            }
        }

        [Test]
        public void TuckAndJumpCharge_LowerTheView()
        {
            float standing = ToRoot(Run(_rider, Riding, 1f), _rider.Pose.CameraPosition).y;

            var tuck = Riding;
            tuck.Tucking = true;
            RiderPose tucked = Run(_rider, tuck, 1f);
            Assert.Less(ToRoot(tucked, tucked.CameraPosition).y, standing - 0.1f);

            var charge = Riding;
            charge.Charging = true;
            charge.Charge = 1f;
            RiderPose charged = Run(_rider, charge, 1f);
            Assert.Less(ToRoot(charged, charged.CameraPosition).y, ToRoot(tucked, tucked.CameraPosition).y);
        }

        [Test]
        public void Carving_PutsTheBoardOnEdgeIntoTheTurn()
        {
            var carveRight = Riding;
            carveRight.Lean = 40f;
            RiderPose pose = Run(_rider, carveRight, 1f);

            Vector3 boardRight = pose.BoardRotation * Vector3.right;
            Assert.Less(boardRight.y, -0.3f, "right edge should dig in on a right turn");
        }

        [Test]
        public void Jump_LiftsTheNose()
        {
            Run(_rider, Riding, 1f);
            _rider.Jump();
            RiderPose pose = Run(_rider, Airborne, 0.05f);

            Vector3 nose = pose.BoardRotation * Vector3.forward;
            Assert.Greater(nose.y, 0.2f);
        }

        [Test]
        public void Landing_CompressesKneesThenRecovers()
        {
            float riding = Run(_rider, Riding, 1f).RigPosition.y;

            _rider.Land(1.5f);
            float lowest = riding;
            for (int frame = 0; frame < 30; frame++)
            {
                lowest = Mathf.Min(lowest, _rider.Step(Riding, Dt).RigPosition.y);
            }

            Assert.Less(lowest, riding - 0.1f, "a big landing should sink the hips");
            RiderPose settled = Run(_rider, Riding, 1f);
            Assert.AreEqual(riding, settled.RigPosition.y, 0.02f);
            Assert.AreEqual(BoardHeight, ToRoot(settled, settled.BoardPosition).y, 0.002f);
        }

        [Test]
        public void Landing_IgnoresGroundContactFlicker()
        {
            float riding = Run(_rider, Riding, 1f).RigPosition.y;
            _rider.Land(0.05f);
            Assert.AreEqual(riding, Run(_rider, Riding, 0.1f).RigPosition.y, 0.005f);
        }

        [Test]
        public void Flip_RotatesBodyWithFlipAngle()
        {
            var flip = Airborne;
            flip.Flipping = true;
            flip.FlipAngle = 180f;

            RiderPose pose = _rider.Step(flip, Dt);

            Assert.Less((pose.RigRotation * Vector3.up).y, -0.95f, "rider should be upside down half way round");
        }

        [Test]
        public void Flip_SettlesUprightAfterBotchedLanding()
        {
            var flip = Airborne;
            flip.Flipping = true;
            for (float angle = 0f; angle <= 200f; angle += 6f)
            {
                flip.FlipAngle = angle;
                _rider.Step(flip, Dt);
            }

            _rider.Land(1.2f);
            float lowestEyes = float.MaxValue;
            for (int frame = 0; frame < 60; frame++)
            {
                RiderPose pose = _rider.Step(Riding, Dt);
                lowestEyes = Mathf.Min(lowestEyes, ToRoot(pose, pose.CameraPosition).y);
            }

            Assert.Less(Quaternion.Angle(Quaternion.identity, _rider.Pose.RigRotation), 1f);
            Assert.Greater(lowestEyes, 0.15f, "view should not dip under the snow while rolling upright");
        }

        [TestCase(GrabType.Nose, false)]
        [TestCase(GrabType.Indy, true)]
        [TestCase(GrabType.Melon, false)]
        [TestCase(GrabType.Stalefish, true)]
        public void Grab_PutsTheHandOnTheBoard(GrabType grab, bool rightHand)
        {
            var grabbing = Airborne;
            grabbing.Grab = grab;
            RiderPose pose = Run(_rider, grabbing, 1f);

            Assert.IsTrue(pose.IsGrabbing);
            Vector3 hand = rightHand ? pose.HandRight : pose.HandLeft;
            Assert.Less(Vector3.Distance(hand, pose.GrabPoint), 0.03f);
            Assert.Greater(pose.BoardPosition.y, Run(new RiderPoseSolver(1.6f, BoardHeight), Airborne, 1f).BoardPosition.y,
                "knees should pull the board up");
            AssertLegsOnBoard(pose);
        }

        [Test]
        public void Grab_ReleasesWhenLetGo()
        {
            var grabbing = Airborne;
            grabbing.Grab = GrabType.Indy;
            Run(_rider, grabbing, 0.5f);

            RiderPose pose = Run(_rider, Airborne, 0.5f);

            Assert.IsFalse(pose.IsGrabbing);
            Assert.Greater(Vector3.Distance(pose.HandRight, pose.BoardPosition), 0.4f);
        }

        [Test]
        public void HeadingSnap_KeepsTheBodyInPlaceAndGlidesTheViewRound()
        {
            // A landed 180: SnowboardPhysics turns the player root to the new line of travel and
            // the rider rides switch from then on
            RiderPose before = Run(_rider, Riding, 1f);
            var ridingSwitch = Riding;
            ridingSwitch.Switch = true;

            _rider.CorrectHeading(-180f);
            RiderPose after = _rider.Step(ridingSwitch, Dt);

            // The root turned by -180 degrees, so what was rig rotation R is now turn * R
            Quaternion turn = Quaternion.Euler(0f, -180f, 0f);
            Assert.Less(Quaternion.Angle(before.BoardRotation, turn * after.BoardRotation), 1.5f, "board should stay where it was");
            Assert.Less(Quaternion.Angle(before.UpperBody, turn * after.UpperBody), 12f, "chest should only start to unwind");
            Assert.Greater(Quaternion.Angle(Quaternion.identity, after.CameraRotation), 150f, "view should start where it was looking");
            Assert.Less(Quaternion.Angle(Quaternion.identity, after.RigRotation), 1f, "body should not swing round as a whole");

            RiderPose settled = Run(_rider, ridingSwitch, 1f);
            Assert.Less(Quaternion.Angle(Quaternion.identity, settled.CameraRotation), 1f, "view should have glided round to the line of travel");
            Assert.Less(Quaternion.Angle(Quaternion.Euler(0f, 180f, 0f), settled.BoardRotation), 1.5f, "board should ride tail first");
            AssertLegsOnBoard(settled);
        }

        [Test]
        public void HeadingSnap_IgnoresSmallSteeringClamps()
        {
            RiderPose before = Run(_rider, Riding, 1f);
            _rider.CorrectHeading(-3f);
            RiderPose after = _rider.Step(Riding, Dt);

            Assert.Less(Quaternion.Angle(Quaternion.identity, after.RigRotation), 0.01f);
            Assert.Less(Quaternion.Angle(before.CameraRotation, after.CameraRotation), 0.01f);
            Assert.Less(Quaternion.Angle(before.UpperBody, after.UpperBody), 0.01f);
        }

        // Every point of the body and the board that should stay out of the snow: (rig-space point, how far
        // above the snow it must be at least). The head's centre keeps most of its radius clear.
        private static (Vector3 point, float clear)[] BodyPoints(RiderPose pose)
        {
            var points = new System.Collections.Generic.List<(Vector3, float)>
            {
                (pose.Pelvis, 0.04f), (pose.Neck, 0.04f), (pose.Head, 0.1f),
                (pose.HipLeft, 0.04f), (pose.HipRight, 0.04f), (pose.KneeLeft, 0.04f), (pose.KneeRight, 0.04f),
                (pose.AnkleLeft, 0.04f), (pose.AnkleRight, 0.04f),
                (pose.ShoulderLeft, 0.04f), (pose.ShoulderRight, 0.04f),
            };
            foreach (var corner in new[] { new Vector3(-0.15f, 0f, -0.75f), new Vector3(0.15f, 0f, -0.75f),
                                           new Vector3(-0.15f, 0f, 0.75f), new Vector3(0.15f, 0f, 0.75f) })
            {
                points.Add((pose.BoardPosition + pose.BoardRotation * corner, 0.04f));
            }
            return points.ToArray();
        }

        // Height of a rig-space point over the snow, the slope falling groundPitch degrees ahead of the root
        private static float OverSlope(RiderPose pose, Vector3 rigPoint, float groundPitch)
        {
            Vector3 p = ToRoot(pose, rigPoint);
            float a = groundPitch * Mathf.Deg2Rad;
            return (p.y + p.z * Mathf.Tan(a)) * Mathf.Cos(a);
        }

        /// <summary>
        /// Runs a wipeout through the solver the way RiderAnimator feeds it from CrashHandler: the phase,
        /// its progress and the tumble from a WipeoutTimeline, until the rider has been riding again for
        /// ridingAfter seconds. each: called every frame with the pose, the phase and its progress.
        /// </summary>
        private static RiderPose Wipeout(RiderPoseSolver solver, TumblePlan plan, float groundPitch, float ridingAfter,
            System.Action<RiderPose, WipeoutPhase, float> each = null, bool ridingSwitch = false)
        {
            var timeline = new WipeoutTimeline();
            timeline.Begin(plan);
            var input = Riding;
            input.Switch = ridingSwitch;
            RiderPose pose = solver.Pose;
            float riding = 0f;
            for (int frame = 0; frame < 2000; frame++)
            {
                timeline.Step(Dt, true);
                input.Wipeout = timeline.Phase;
                input.WipeoutProgress = timeline.Progress;
                input.Tumble = timeline.Tumble;
                input.Crashed = timeline.Down;
                input.Recovering = timeline.GettingUp;
                input.GroundPitch = timeline.Phase == WipeoutPhase.None ? 0f : groundPitch;
                input.SlideSpeed = timeline.Phase == WipeoutPhase.Tumble ? 8f * WipeoutRules.SlideShare(timeline.Progress) : 0f;
                pose = solver.Step(input, Dt);
                each?.Invoke(pose, timeline.Phase, timeline.Progress);
                if (timeline.Phase != WipeoutPhase.None) continue;
                riding += Dt;
                if (riding >= ridingAfter) break;
            }
            return pose;
        }

        [Test]
        public void Wipeout_TumblesSettlesThenGetsUp()
        {
            Run(_rider, Riding, 1f);
            var plan = WipeoutRules.PlanTumble(60f, 0, 1);
            float mostTurned = 0f;
            bool checkedSettle = false, checkedKnees = false;
            float lowestEyes = float.MaxValue, highestEyes = float.MinValue;

            RiderPose pose = Wipeout(_rider, plan, 15f, 1f, (p, phase, u) =>
            {
                if (phase == WipeoutPhase.Tumble && u > 0.2f && u < 0.6f)
                {
                    // Head over heels: past upside down partway through
                    Vector3 up = p.RigRotation * Vector3.up;
                    if (up.y < -0.5f) mostTurned = Mathf.Max(mostTurned, 1f);
                }
                if (phase == WipeoutPhase.Settle || phase == WipeoutPhase.Tumble && u > 0.95f)
                {
                    float eyes = OverSlope(p, p.CameraPosition, 15f);
                    lowestEyes = Mathf.Min(lowestEyes, eyes);
                    highestEyes = Mathf.Max(highestEyes, eyes);
                }
                if (phase == WipeoutPhase.Settle && u > 0.5f && !checkedSettle)
                {
                    checkedSettle = true;
                    Assert.Less((p.RigRotation * Vector3.forward).y, -0.7f, "lying face down: the chest's forward points into the snow");
                    Assert.Greater(ToRoot(p, p.Head).z, ToRoot(p, p.Pelvis).z, "head downhill of the hips");
                }
                if (phase == WipeoutPhase.GetUp && u >= WipeoutRules.KneesEnd && !checkedKnees)
                {
                    checkedKnees = true;
                    Assert.Less(ToRoot(p, p.KneeLeft).y, ToRoot(p, p.Pelvis).y, "on the knees: knees below the hips");
                    Assert.Less(ToRoot(p, p.KneeRight).y, ToRoot(p, p.Pelvis).y);
                    Assert.Less(OverSlope(p, p.HandLeft, 15f), 0.1f, "left hand on the snow");
                    Assert.Less(OverSlope(p, p.HandRight, 15f), 0.1f, "right hand on the snow");
                }
            });

            Assert.AreEqual(1f, mostTurned, "the body should turn past upside down mid-tumble");
            Assert.IsTrue(checkedSettle && checkedKnees);
            Assert.Greater(lowestEyes, 0.13f, "the eyes stay out of the snow lying down");
            Assert.Less(highestEyes, 0.5f, "lying in the snow, not floating over it");
            Assert.Greater((pose.RigRotation * Vector3.up).y, 0.95f, "standing again");
            AssertLegsOnBoard(pose);
        }

        [Test]
        public void Wipeout_ASlip_SitsDown_GoesRoundFlat_AndStandsUp([Values(false, true)] bool hastened)
        {
            Run(_rider, Riding, 1f);
            TumblePlan plan = WipeoutRules.PlanSlip(60f, 1);
            if (hastened) plan = WipeoutRules.Hasten(plan, WipeoutRules.HastenedShare);

            float turned = 0f, facing = 0f, lowest = float.MaxValue;
            bool begun = false;
            Wipeout(_rider, plan, 15f, 0.5f, (p, phase, u) =>
            {
                if (phase != WipeoutPhase.Tumble) return;
                Vector3 across = p.RigRotation * Vector3.right;
                float yaw = Mathf.Atan2(across.x, across.z) * Mathf.Rad2Deg;
                if (begun) turned += Mathf.DeltaAngle(facing, yaw);
                facing = yaw;
                begun = true;

                if (u < 0.6f) return;
                float seat = OverSlope(p, p.Pelvis, 15f);
                lowest = Mathf.Min(lowest, seat);
                Assert.Less(seat, 0.45f, "on the seat");
                Assert.Greater(seat, 0f, "and not in the snow");
                Assert.Greater(OverSlope(p, p.Head, 15f), seat + 0.25f, "sitting up, not lying");
            });
            Assert.AreEqual(720f, Mathf.Abs(turned), 60f, "round twice");
            Assert.Less(lowest, 0.35f);
            Assert.Greater(ToRoot(_rider.Pose, _rider.Pose.Head).y, 1.2f, "standing on the board again");
        }

        [Test]
        public void Wipeout_LimbsMoveDuringTheTumble()
        {
            Run(_rider, Riding, 1f);
            var hands = new System.Collections.Generic.List<Vector3>();
            var feet = new System.Collections.Generic.List<Vector3>();
            var boards = new System.Collections.Generic.List<Quaternion>();
            int frame = 0;
            Wipeout(_rider, WipeoutRules.PlanTumble(80f, 0, 1), 15f, 0f, (p, phase, u) =>
            {
                frame++;
                if (frame == 10 || frame == 30)
                {
                    hands.Add(p.HandLeft - p.Pelvis);
                    feet.Add(p.AnkleLeft - p.Pelvis);
                    boards.Add(Quaternion.Inverse(p.Hips) * p.BoardRotation);
                }
            });

            Assert.AreEqual(2, hands.Count);
            Assert.Greater(Vector3.Distance(hands[0], hands[1]), 0.15f, "the hands flail");
            Assert.Greater(Vector3.Distance(feet[0], feet[1]), 0.05f, "the legs kick");
            Assert.Greater(Quaternion.Angle(boards[0], boards[1]), 3f, "the board swings against the hips");
        }

        [Test]
        public void Wipeout_RestsOnTheSlope_NotUnderIt()
        {
            foreach (float groundPitch in new[] { 0f, 20f, 35f })
            {
                foreach (var plan in new[] { WipeoutRules.PlanTumble(100f, 0, 1), WipeoutRules.PlanTumble(70f, 0, -1), WipeoutRules.PlanTumble(70f, 1, 1) })
                {
                    var rider = new RiderPoseSolver(1.6f, BoardHeight);
                    Run(rider, Riding, 1f);
                    float lowest = float.MaxValue;
                    string where = "";
                    Wipeout(rider, plan, groundPitch, 0f, (p, phase, u) =>
                    {
                        // Up to the push off the hands: after that the rider stands level on the board
                        if (phase == WipeoutPhase.None || phase == WipeoutPhase.GetUp && u > WipeoutRules.PushEnd) return;
                        foreach (var (point, clear) in BodyPoints(p))
                        {
                            float over = OverSlope(p, point, groundPitch) - clear;
                            if (over < lowest)
                            {
                                lowest = over;
                                where = phase + " " + u.ToString("0.00");
                            }
                        }
                    });
                    Assert.GreaterOrEqual(lowest, -0.002f, "pitch " + groundPitch + ", turn " + plan.Turn + ": under the snow at " + where);
                }
            }
        }

        [Test]
        public void Wipeout_SideTumble_LiesOnThatSide()
        {
            foreach (int side in new[] { 1, -1 })
            {
                var rider = new RiderPoseSolver(1.6f, BoardHeight);
                Run(rider, Riding, 1f);
                bool seen = false;
                Wipeout(rider, WipeoutRules.PlanTumble(70f, side, 1), 10f, 0f, (p, phase, u) =>
                {
                    if (phase != WipeoutPhase.Settle || seen) return;
                    seen = true;
                    Assert.Less((p.RigRotation * (side > 0 ? Vector3.right : Vector3.left)).y, -0.8f, "lying on side " + side);
                });
                Assert.IsTrue(seen);
            }
        }

        [Test]
        public void Wipeout_LegsNeverStretch()
        {
            Run(_rider, Riding, 1f);
            float longest = 0f;
            Wipeout(_rider, WipeoutRules.PlanTumble(110f, 0, 1), 25f, 1f, (p, phase, u) =>
            {
                longest = Mathf.Max(longest, Vector3.Distance(p.HipLeft, p.AnkleLeft));
                longest = Mathf.Max(longest, Vector3.Distance(p.HipRight, p.AnkleRight));
                Assert.AreEqual(RiderPoseSolver.ThighLength, Vector3.Distance(p.HipLeft, p.KneeLeft), 0.001f);
                Assert.AreEqual(RiderPoseSolver.ShinLength, Vector3.Distance(p.KneeRight, p.AnkleRight), 0.001f);
            });
            Assert.LessOrEqual(longest, RiderPoseSolver.ThighLength + RiderPoseSolver.ShinLength + 1e-3f);
        }

        [Test]
        public void SwayRoll_RollsTheBody_AndIsIgnoredWhileDown()
        {
            Run(_rider, Riding, 1f);
            var sway = Riding;
            sway.SwayRoll = 10f;
            RiderPose pose = _rider.Step(sway, Dt);
            Assert.AreEqual(-Mathf.Sin(10f * Mathf.Deg2Rad), (pose.RigRotation * Vector3.right).y, 0.02f,
                "+10 rolls the body 10 degrees toward its right");
            sway.SwayRoll = -10f;
            pose = _rider.Step(sway, Dt);
            Assert.AreEqual(Mathf.Sin(10f * Mathf.Deg2Rad), (pose.RigRotation * Vector3.right).y, 0.02f);
            pose = Run(_rider, Riding, 0.1f);
            Assert.Less(Quaternion.Angle(Quaternion.identity, pose.RigRotation), 0.5f, "gone with the sway");

            // Lying in the snow, a sway left over from the landing does not roll the body
            var a = new RiderPoseSolver(1.6f, BoardHeight);
            var b = new RiderPoseSolver(1.6f, BoardHeight);
            var down = Riding;
            down.Crashed = true;
            down.Wipeout = WipeoutPhase.Settle;
            down.WipeoutProgress = 0.5f;
            down.Tumble = WipeoutRules.PlanTumble(60f, 0, 1);
            var swaying = down;
            swaying.SwayRoll = 12f;
            RiderPose still = Run(a, down, 0.2f);
            RiderPose swayed = Run(b, swaying, 0.2f);
            Assert.Less(Quaternion.Angle(still.RigRotation, swayed.RigRotation), 0.01f);
        }

        [Test]
        public void EdgeCatch_SlamsOntoTheCarvingSide()
        {
            var carveRight = Riding;
            carveRight.Lean = 44f;
            Run(_rider, carveRight, 1f);

            _rider.EdgeCatch();
            var crashed = Riding;
            crashed.Crashed = true;
            RiderPose pose = Run(_rider, crashed, 1f);

            Assert.Less((pose.RigRotation * Vector3.right).y, -0.8f, "should be lying on the right side");
        }

        [Test]
        public void Grind_LiftsTheBoardOntoTheRailSideways()
        {
            var grinding = Riding;
            grinding.Grinding = true;
            grinding.Balance = 0.5f;
            RiderPose pose = Run(_rider, grinding, 1f);

            Assert.Greater(ToRoot(pose, pose.BoardPosition).y, 0.35f);
            Assert.Greater(Mathf.Abs((pose.BoardRotation * Vector3.forward).x), 0.9f, "board should be across the rail");
            Assert.Greater(Quaternion.Angle(Quaternion.identity, pose.RigRotation), 2f, "body should lean with the wobble");
            AssertLegsOnBoard(pose);
        }

        [Test]
        public void BoxSlide_KeepsTheBoardOnTheDeck()
        {
            // Park boxes are ridden on top, so the player root is already on the deck
            var sliding = Riding;
            sliding.Grinding = true;
            sliding.OnBox = true;
            sliding.Balance = 0.5f;
            RiderPose pose = Run(_rider, sliding, 1f);

            Assert.AreEqual(BoardHeight, LowestBoardEdge(pose), 0.01f, "board should rest on the deck, not float above it");
            Assert.Greater(Mathf.Abs((pose.BoardRotation * Vector3.forward).x), 0.9f, "board should still be across the box");
            AssertLegsOnBoard(pose);
        }

        [Test]
        public void BoxSlideGrab_RestsTheBoardOnTheDeckInsteadOfBuryingIt()
        {
            foreach (GrabType grab in new[] { GrabType.Nose, GrabType.Indy, GrabType.Melon, GrabType.Stalefish })
            {
                foreach (float balance in new[] { -0.9f, 0f, 0.9f })
                {
                    var solver = new RiderPoseSolver(1.6f, BoardHeight);
                    var sliding = Riding;
                    sliding.Grinding = true;
                    sliding.OnBox = true;
                    sliding.Balance = balance;
                    sliding.Grab = grab;
                    RiderPose pose = Run(solver, sliding, 1f);

                    Assert.AreEqual(BoardHeight, LowestBoardEdge(pose), 0.01f,
                        $"{grab} at balance {balance}: lowest board edge should rest on the deck");
                    AssertLegsOnBoard(pose);
                }
            }
        }

        [Test]
        public void BoxOllieCharge_SinksIntoTheKnees()
        {
            var sliding = Riding;
            sliding.Grinding = true;
            sliding.OnBox = true;
            RiderPose slide = Run(_rider, sliding, 1f);

            var charging = sliding;
            charging.Charging = true;
            charging.Charge = 1f;
            RiderPose charged = Run(_rider, charging, 1f);

            Assert.Less(ToRoot(charged, charged.CameraPosition).y, ToRoot(slide, slide.CameraPosition).y - 0.1f);
            Assert.AreEqual(BoardHeight, ToRoot(charged, charged.BoardPosition).y, 0.002f);
            AssertLegsOnBoard(charged);
        }

        [Test]
        public void SasquatchGait_KeepsAFootPlantedWhileRunning()
        {
            var gait = new SasquatchGait();
            for (int frame = 0; frame < 600; frame++)
            {
                SasquatchPose pose = gait.Step(25f, false, Dt);
                if (frame < 120) continue;

                float lowerFoot = Mathf.Min(pose.FootLeft.y, pose.FootRight.y);
                Assert.AreEqual(SasquatchGait.AnkleHeight, lowerFoot, 0.01f);
                Assert.AreEqual(SasquatchGait.ThighLength, Vector3.Distance(pose.HipLeft, pose.KneeLeft), 0.001f);
                Assert.AreEqual(SasquatchGait.ForearmLength, Vector3.Distance(pose.ElbowRight, pose.HandRight), 0.001f);
            }
        }

        [Test]
        public void SasquatchGait_StridesLengthenWithSpeed()
        {
            Assert.Less(MaxStride(4f), MaxStride(14f));
            Assert.AreEqual(0f, MaxStride(0f), 0.01f);
        }

        private static float MaxStride(float speed)
        {
            var gait = new SasquatchGait();
            float stride = 0f;
            for (int frame = 0; frame < 600; frame++)
            {
                SasquatchPose pose = gait.Step(speed, false, Dt);
                if (frame > 300) stride = Mathf.Max(stride, Mathf.Abs(pose.FootLeft.z));
            }
            return stride;
        }

        [Test]
        public void SasquatchGait_RoarsAndLunges()
        {
            var gait = new SasquatchGait();
            float runningHand = gait.Step(20f, false, Dt).HandLeft.y;

            gait.Roar();
            float roarHand = 0f;
            for (int frame = 0; frame < 60; frame++) roarHand = Mathf.Max(roarHand, gait.Step(20f, false, Dt).HandLeft.y);
            Assert.Greater(roarHand, runningHand + 1.5f, "arms should go up to roar");

            gait.Lunge();
            float reach = 0f;
            for (int frame = 0; frame < 45; frame++) reach = Mathf.Max(reach, gait.Step(0f, false, Dt).HandRight.z);
            Assert.Greater(reach, 1.2f, "arms should reach out for the rider");
        }

        [Test]
        public void SasquatchGait_EatsAfterACatch_InTimeWithTheSound_AndThenStandsStill()
        {
            var gait = new SasquatchGait();
            float standing = gait.Step(0f, false, Dt).Pelvis.y;
            gait.Munch();

            float reach = 0f, highest = 0f, time = 0f;
            SasquatchPose pose = gait.Pose;
            while (time < CatchMeal.StartsAt)
            {
                pose = gait.Step(0f, false, Dt);
                time += Dt;
                reach = Mathf.Max(reach, pose.HandRight.z);
                highest = Mathf.Max(highest, pose.HandRight.y);
            }
            Assert.Greater(reach, 1.2f, "it lunges first");

            // Down on its haunches, both feet on the snow and both hands at its mouth, for every bite
            for (int bite = 0; bite < CatchMeal.BiteCount; bite++)
            {
                float up = 0f, open = 0f;
                while (time < CatchMeal.StartsAt + CatchMeal.Bite(bite).At)
                {
                    pose = gait.Step(0f, false, Dt);
                    time += Dt;
                    up = Mathf.Max(up, pose.Head.y);
                    open = Mathf.Max(open, pose.Jaw);
                    highest = Mathf.Max(highest, pose.HandRight.y);
                }

                Vector3 mouth = pose.Head + pose.HeadRotation * new Vector3(0f, -0.15f, 0.38f);
                Assert.Less(Vector3.Distance(mouth, (pose.HandLeft + pose.HandRight) * 0.5f), 0.4f, "food to the mouth, bite " + bite);
                Assert.Less(pose.Pelvis.y, standing - 0.5f, "sitting to it");
                Assert.AreEqual(SasquatchGait.AnkleHeight, pose.FootLeft.y, 0.01f);
                Assert.AreEqual(SasquatchGait.AnkleHeight, pose.FootRight.y, 0.01f);
                Assert.Less(pose.Jaw, 0.4f, "shut on it");
                if (bite > 0) Assert.Greater(open, 0.6f, "the mouth opens for bite " + bite);
                if (bite > 0) Assert.Less(pose.Head.y, up - 0.02f, "the head goes down with bite " + bite);
            }

            while (time < CatchMeal.StingAt + 1f)
            {
                pose = gait.Step(0f, false, Dt);
                time += Dt;
                highest = Mathf.Max(highest, pose.HandRight.y);
            }
            Assert.AreEqual(standing, pose.Pelvis.y, 0.05f, "on its feet again");
            Assert.AreEqual(0f, pose.Jaw, 0.001f, "mouth shut");
            Assert.Less(highest, 1.8f, "it does not roar as well");
        }

        [Test]
        public void SasquatchGait_AMealKeepsTheSoundsTime_OnSlowFrames_AndAResetEndsIt()
        {
            var gait = new SasquatchGait();
            float standing = gait.Pose.Pelvis.y;

            // Six frames a second: slower than a step of the gait may be
            gait.Munch();
            for (int frame = 0; frame < 12; frame++) gait.Step(0f, false, 1f / 6f);
            Assert.Less(gait.Pose.Pelvis.y, standing - 0.5f, "two seconds in, it eats");
            for (int frame = 0; frame < 24; frame++) gait.Step(0f, false, 1f / 6f);
            Assert.AreEqual(standing, gait.Pose.Pelvis.y, 0.05f, "and six seconds in, it has eaten");

            gait.Munch();
            for (int frame = 0; frame < 120; frame++) gait.Step(0f, false, Dt);
            gait.Reset();
            Assert.AreEqual(standing, gait.Step(0f, false, Dt).Pelvis.y, 0.05f);
        }
    }
}
