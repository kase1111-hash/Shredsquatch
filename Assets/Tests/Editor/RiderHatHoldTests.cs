using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Player;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A rider whose hat would blow off holds it by the brim at speed, on the board and on the bike, and
    /// lets go of it for whatever else he needs the hand for.
    /// </summary>
    [TestFixture]
    public class RiderHatHoldTests
    {
        private const float Dt = 1f / 60f;

        private static RiderPoseInput Fast() => new RiderPoseInput { Grounded = true, SpeedKmh = 95f, HoldsHat = true };

        private static RiderPose Ride(RiderPoseInput input, float seconds, RiderPoseSolver solver = null)
        {
            if (solver == null)
            {
                solver = new RiderPoseSolver();
                solver.Reset(input.Switch);
            }
            RiderPose pose = solver.Pose;
            for (float t = 0f; t < seconds; t += Dt) pose = solver.Step(input, Dt);
            return pose;
        }

        // From the hand to the nearest place on the brim, however the head is turned
        private static float FromBrim(in RiderPose pose)
        {
            Vector3 local = Quaternion.Inverse(pose.HeadRotation) * (pose.HandLeft - pose.Head);
            float across = Mathf.Sqrt(local.x * local.x + local.z * local.z);
            return new Vector2(across - 0.21f, local.y - 0.06f).magnitude;
        }

        [Test]
        public void AtSpeed_TheLeftHandIsOnTheBrim_InEveryWayOfRiding()
        {
            foreach (bool ridingSwitch in new[] { false, true })
            foreach (int doing in new[] { 0, 1, 2, 3, 4 })
            {
                RiderPoseInput input = Fast();
                input.Switch = ridingSwitch;
                input.Tucking = doing == 1;
                input.Lean = doing == 2 ? 35f : doing == 3 ? -35f : 0f;
                input.Grounded = doing != 4;
                RiderPose pose = Ride(input, 2f);
                string what = "switch " + ridingSwitch + " doing " + doing;
                Assert.AreEqual(1f, pose.HatWeight, 1e-4f, what);
                Assert.Less(FromBrim(pose), 0.07f, what);
                Assert.IsFalse(float.IsNaN(pose.ElbowLeft.x), what);
            }
        }

        [Test]
        public void WithoutSuchAHat_OrSlowly_NothingChanges()
        {
            RiderPoseInput input = Fast();
            RiderPose holding = Ride(input, 2f);
            input.HoldsHat = false;
            RiderPose plain = Ride(input, 2f);
            Assert.AreEqual(0f, plain.HatWeight);
            Assert.AreEqual(plain.HandRight, holding.HandRight, "only the one arm");
            Assert.Greater((plain.HandLeft - holding.HandLeft).magnitude, 0.3f);

            input.HoldsHat = true;
            input.SpeedKmh = 50f;
            Assert.AreEqual(0f, Ride(input, 2f).HatWeight);
        }

        [Test]
        public void HeLetsGo_ForWhatNeedsTheHand()
        {
            for (int what = 0; what < 6; what++)
            {
                var solver = new RiderPoseSolver();
                solver.Reset(false);
                Ride(Fast(), 1f, solver);
                RiderPoseInput input = Fast();
                switch (what)
                {
                    case 0: input.Grounded = false; input.Grab = GrabType.Melon; break;
                    case 1: input.Grounded = false; input.Flipping = true; input.FlipAngle = 90f; break;
                    case 2: input.Grinding = true; break;
                    case 3: input.LookFromView = true; break;
                    case 4: input.Falling = true; break;
                    case 5: input.Crashed = true; break;
                }
                Assert.AreEqual(0f, Ride(input, 1f, solver).HatWeight, "case " + what);
            }

            // The other hand's grab leaves this one where it is
            RiderPoseInput indy = Fast();
            indy.Grounded = false;
            indy.Grab = GrabType.Indy;
            Assert.AreEqual(1f, Ride(indy, 1f).HatWeight, 1e-4f);
        }

        [Test]
        public void AWipeout_TakesTheHandFromTheHat_WithoutAJump()
        {
            var solver = new RiderPoseSolver();
            solver.Reset(false);
            RiderPose before = Ride(Fast(), 1f, solver);
            RiderPoseInput input = Fast();
            input.Crashed = true;
            RiderPose after = solver.Step(input, Dt);
            Vector3 was = Quaternion.Inverse(before.UpperBody) * (before.HandLeft - before.Pelvis);
            Vector3 now = Quaternion.Inverse(after.UpperBody) * (after.HandLeft - after.Pelvis);
            Assert.Less((now - was).magnitude, 0.12f);
        }

        [Test]
        public void TheRightHand_IsFree_WhileItHasNothingToDo()
        {
            Assert.IsTrue(Ride(Fast(), 1f).RightHandFree);
            for (int what = 0; what < 6; what++)
            {
                RiderPoseInput input = Fast();
                switch (what)
                {
                    case 0: input.Aiming = true; break;
                    case 1: input.Tucking = true; break;
                    case 2: input.Grounded = false; input.Grab = GrabType.Indy; break;
                    case 3: input.Grinding = true; break;
                    case 4: input.Charging = true; input.Charge = 1f; break;
                    case 5: input.Crashed = true; break;
                }
                Assert.IsFalse(Ride(input, 1f).RightHandFree, "case " + what);
            }
        }

        [Test]
        public void OnTheBike_OneHandStaysOnTheBars()
        {
            var solver = new BikePoseSolver(1.6f, new RiderPoseSolver());
            RiderPose pose = solver.Pose, plain = solver.Pose;
            for (int i = 0; i < 120; i++) pose = solver.Step(Fast(), Dt);
            Assert.AreEqual(1f, pose.HatWeight, 1e-4f);
            Assert.Less(FromBrim(pose), 0.07f);
            Assert.IsFalse(pose.RightHandFree, "it steers");

            solver = new BikePoseSolver(1.6f, new RiderPoseSolver());
            RiderPoseInput bare = Fast();
            bare.HoldsHat = false;
            for (int i = 0; i < 120; i++) plain = solver.Step(bare, Dt);
            Assert.Less((plain.HandRight - pose.HandRight).magnitude, 1e-4f, "on its grip");

            // To throw he needs that one, and holds on with this
            RiderPoseInput aim = Fast();
            aim.Aiming = true;
            for (int i = 0; i < 120; i++) pose = solver.Step(aim, Dt);
            Assert.AreEqual(0f, pose.HatWeight);
        }
    }
}
