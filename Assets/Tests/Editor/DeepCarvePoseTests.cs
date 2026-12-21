using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The rider's pose in the deepest carves (a lean of 56 degrees, past the old 40): the feet stay
    /// in their bindings, the board bites into the snow by no more than RiderPoseSolver.EdgeBite and
    /// then the body rides up on it, and the inside edge goes lower than in a gentler carve.
    /// </summary>
    [TestFixture]
    public class DeepCarvePoseTests
    {
        private const float Dt = 1f / 60f;
        private const float BoardHeight = 0.05f;

        private static RiderPose Carve(bool ridingSwitch, float lean, float steer)
        {
            var solver = new RiderPoseSolver(1.6f, BoardHeight);
            solver.Reset(ridingSwitch);
            var input = new RiderPoseInput { Grounded = true, SpeedKmh = 70f, Lean = lean, Steer = steer, Switch = ridingSwitch };
            RiderPose pose = solver.Pose;
            for (float t = 0f; t < 1.5f; t += Dt) pose = solver.Step(input, Dt);
            return pose;
        }

        private static Vector3 ToRoot(RiderPose pose, Vector3 rigPoint) => pose.RigPosition + pose.RigRotation * rigPoint;

        // Height of the board's lowest corner above the player root (the snow)
        private static float LowestCorner(RiderPose pose)
        {
            float lowest = float.MaxValue;
            foreach (var corner in new[] { new Vector3(-0.15f, 0f, -0.75f), new Vector3(0.15f, 0f, -0.75f),
                                           new Vector3(-0.15f, 0f, 0.75f), new Vector3(0.15f, 0f, 0.75f) })
            {
                lowest = Mathf.Min(lowest, ToRoot(pose, pose.BoardPosition + pose.BoardRotation * corner).y);
            }
            return lowest;
        }

        // How far the board's lower edge is below its middle line: how far it is tipped onto that edge
        private static float EdgeDrop(RiderPose pose)
        {
            float centre = ToRoot(pose, pose.BoardPosition).y;
            float right = ToRoot(pose, pose.BoardPosition + pose.BoardRotation * new Vector3(0.15f, 0f, 0f)).y;
            float left = ToRoot(pose, pose.BoardPosition + pose.BoardRotation * new Vector3(-0.15f, 0f, 0f)).y;
            return centre - Mathf.Min(left, right);
        }

        [Test]
        public void DeepCarve_KeepsTheFeetInTheBindings([Values(false, true)] bool ridingSwitch, [Values(0f, 1f)] float steer)
        {
            RiderPose pose = Carve(ridingSwitch, 56f, steer);
            Vector3 leftBinding = pose.BoardPosition + pose.BoardRotation
                * new Vector3(-RiderPoseSolver.BindingHeelward, RiderPoseSolver.AnkleHeight, RiderPoseSolver.StanceHalfLength);
            Vector3 rightBinding = pose.BoardPosition + pose.BoardRotation
                * new Vector3(-RiderPoseSolver.BindingHeelward, RiderPoseSolver.AnkleHeight, -RiderPoseSolver.StanceHalfLength);
            Assert.Less(Vector3.Distance(pose.AnkleLeft, leftBinding), 0.01f, "left foot came off the board");
            Assert.Less(Vector3.Distance(pose.AnkleRight, rightBinding), 0.01f, "right foot came off the board");
            Assert.AreEqual(RiderPoseSolver.ThighLength, Vector3.Distance(pose.HipLeft, pose.KneeLeft), 0.001f);
            Assert.AreEqual(RiderPoseSolver.ShinLength, Vector3.Distance(pose.KneeRight, pose.AnkleRight), 0.001f);
        }

        [Test]
        public void DeepCarve_BitesNoDeeperThanTheEdge([Values(false, true)] bool ridingSwitch, [Values(0f, 1f)] float steer)
        {
            float lowest = LowestCorner(Carve(ridingSwitch, 56f, steer));
            Assert.GreaterOrEqual(lowest, -RiderPoseSolver.EdgeBite - 0.005f, "the board's corner is buried in the snow");
            Assert.Less(lowest, 0.02f, "the edge still meets the snow");
        }

        [Test]
        public void DeepCarve_TheInsideEdgeGoesLowerThanAt40([Values(false, true)] bool ridingSwitch)
        {
            RiderPose deep = Carve(ridingSwitch, 56f, 1f);
            RiderPose gentle = Carve(ridingSwitch, 40f, 1f);
            Assert.Greater(EdgeDrop(deep), EdgeDrop(gentle) + 0.01f, "the board tips further onto the inside edge");
            Vector3 across = deep.RigRotation * (deep.BoardRotation * Vector3.right);
            float rightSideDrop = ridingSwitch ? across.y : -across.y;   // switch, the board's +x points left
            Assert.Greater(rightSideDrop, 0f, "a right turn's inside edge is the right-hand one");
        }
    }
}
