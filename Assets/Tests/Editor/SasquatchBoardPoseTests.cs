using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Film;
using Shredsquatch.Sasquatch;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The Sasquatch on its board: whatever it does up there, it stays in one piece and strapped in.</summary>
    [TestFixture]
    public class SasquatchBoardPoseTests
    {
        private const float Dt = 1f / 60f;

        private static readonly SasquatchBoardInput Riding = new SasquatchBoardInput { Grounded = true, SpeedMs = 13f };

        private static SasquatchPose Run(SasquatchBoardPose board, SasquatchBoardInput input, float seconds, float dt = Dt)
        {
            for (float t = 0f; t < seconds; t += dt)
            {
                input.ActTime += dt;
                board.Step(input, dt);
                Check(board, input);
            }
            return board.Pose;
        }

        // The bones that a figure's bodies are built to, the straps, and nothing under the snow that should not be
        private static void Check(SasquatchBoardPose board, in SasquatchBoardInput input)
        {
            SasquatchPose p = board.Pose;
            foreach (Vector3 v in new[] { p.Pelvis, p.Chest, p.Head, p.KneeLeft, p.KneeRight, p.FootLeft, p.FootRight, p.ElbowLeft, p.ElbowRight, p.HandLeft, p.HandRight, board.BoardPosition })
            {
                Assert.IsFalse(float.IsNaN(v.x + v.y + v.z) || float.IsInfinity(v.x + v.y + v.z));
            }

            Assert.AreEqual(SasquatchGait.ThighLength, (p.KneeLeft - p.HipLeft).magnitude, 0.01f);
            Assert.AreEqual(SasquatchGait.ThighLength, (p.KneeRight - p.HipRight).magnitude, 0.01f);
            Assert.AreEqual(SasquatchGait.ShinLength, (p.FootLeft - p.KneeLeft).magnitude, 0.02f);
            Assert.AreEqual(SasquatchGait.ShinLength, (p.FootRight - p.KneeRight).magnitude, 0.02f);
            Assert.AreEqual(SasquatchGait.UpperArmLength, (p.ElbowLeft - p.ShoulderLeft).magnitude, 0.01f);
            Assert.AreEqual(SasquatchGait.UpperArmLength, (p.ElbowRight - p.ShoulderRight).magnitude, 0.01f);

            // Strapped in: both ankles the same height over the deck, a stance apart, whatever the board does
            Quaternion off = Quaternion.Inverse(board.BoardRotation);
            Vector3 left = off * (p.FootLeft - board.BoardPosition), right = off * (p.FootRight - board.BoardPosition);
            Assert.AreEqual(SasquatchBoardPose.StanceHalfLength, left.z, 0.03f);
            Assert.AreEqual(-SasquatchBoardPose.StanceHalfLength, right.z, 0.03f);
            Assert.AreEqual(left.y, right.y, 0.02f);

            if (input.Grounded && input.Fall != SasquatchBoardFall.Tumble)
            {
                Assert.Greater(p.HandLeft.y, 0.05f);
                Assert.Greater(p.HandRight.y, 0.05f);
                Assert.Greater(p.Pelvis.y, 0.1f);
                Assert.Greater(p.Head.y, p.Pelvis.y);
            }
        }

        [Test]
        public void Riding_IsSideOn_LeftFootForward_LookingDownTheHill()
        {
            var board = new SasquatchBoardPose();
            SasquatchPose pose = Run(board, Riding, 2f);
            Assert.Greater(pose.FootLeft.z, pose.FootRight.z + 0.9f);
            Assert.Greater((pose.BodyRotation * Vector3.forward).x, 0.4f, "its chest is turned towards its toes");
            Assert.Greater((pose.HeadRotation * Vector3.forward).z, 0.8f, "and it looks where it goes");
            Assert.IsTrue(pose.Turned);
        }

        [Test]
        public void EveryThingItDoes_KeepsItInOnePiece()
        {
            var board = new SasquatchBoardPose();
            foreach (float dt in new[] { 1f / 240f, 1f / 60f, 1f / 15f })
            {
                for (int lean = -44; lean <= 44; lean += 22) Run(board, With(i => i.Lean = lean), 0.8f, dt);
                foreach (SasquatchBoardAct act in System.Enum.GetValues(typeof(SasquatchBoardAct))) Run(board, With(i => i.Act = act), 1.5f, dt);
                foreach (SasquatchBoardGrab grab in System.Enum.GetValues(typeof(SasquatchBoardGrab)))
                {
                    var air = new SasquatchBoardInput { Grounded = false, SpeedMs = 13f, Grab = grab };
                    Run(board, air, 1.2f, dt);
                    board.Land(1.2f);
                    Run(board, Riding, 0.6f, dt);
                }
                Run(board, With(i => i.Tucking = true), 0.8f, dt);
                Run(board, With(i => i.Braking = true), 0.8f, dt);
                Run(board, With(i => i.Crouch = 1f), 0.8f, dt);
                Run(board, With(i => i.Wobble = 1f), 1.5f, dt);
                Fall(board, dt);
            }
        }

        private static SasquatchBoardInput With(System.Action<InputBox> change)
        {
            var box = new InputBox();
            change(box);
            return new SasquatchBoardInput
            {
                Grounded = true, SpeedMs = 13f, Lean = box.Lean, Act = box.Act, Tucking = box.Tucking, Braking = box.Braking,
                Crouch = box.Crouch, Wobble = box.Wobble
            };
        }

        private sealed class InputBox
        {
            public float Lean, Crouch, Wobble;
            public SasquatchBoardAct Act;
            public bool Tucking, Braking;
        }

        private static void Fall(SasquatchBoardPose board, float dt)
        {
            foreach (SasquatchBoardFall fall in new[] { SasquatchBoardFall.Tumble, SasquatchBoardFall.Sit, SasquatchBoardFall.GetUp })
            {
                var input = new SasquatchBoardInput { Grounded = true, Fall = fall };
                for (float t = 0f; t < 1f; t += dt)
                {
                    input.FallProgress = t;
                    board.Step(input, dt);
                    Check(board, input);
                }
            }
        }

        [Test]
        public void Turns_LeanItIn_WithAHandToTheSnow()
        {
            var board = new SasquatchBoardPose();
            SasquatchPose right = Run(board, With(i => i.Lean = 40f), 2f);
            Assert.Greater(right.Head.x, right.FootLeft.x + 0.4f);
            Assert.Less(right.HandRight.y, 0.5f);

            board.Reset();
            SasquatchPose left = Run(board, With(i => i.Lean = -40f), 2f);
            Assert.Less(left.Head.x, left.FootLeft.x - 0.4f);
            Assert.Less(left.HandLeft.y, 0.5f);
        }

        [Test]
        public void Reach_PutsAHandOnThePoint_IfItCan()
        {
            var board = new SasquatchBoardPose();
            var point = new Vector3(1.25f, 1.84f, 0.2f);
            var input = Riding;
            input.Reach = point;
            input.ReachWeight = 1f;
            input.ReachRight = true;
            for (int i = 0; i < 60; i++) board.Step(input, Dt);
            Assert.Less((board.Pose.HandRight - point).magnitude, 0.12f);
        }

        [Test]
        public void FromBehindItsEyes_BothItsHandsShow()
        {
            var board = new SasquatchBoardPose();
            var input = Riding;
            input.BehindEyes = 1f;
            SasquatchPose pose = Run(board, input, 2f);
            foreach (Vector3 hand in new[] { pose.HandLeft, pose.HandRight })
            {
                Vector3 from = hand - board.Eyes;
                Assert.Greater(from.z, 0.35f);
                Assert.Less(Mathf.Abs(from.x) / from.z, 1.35f, "inside a wide picture");
                Assert.Less(-from.y / from.z, 1.4f);
            }
        }

        [Test]
        public void Eyes_AreInFrontOfItsFace()
        {
            var board = new SasquatchBoardPose();
            SasquatchPose pose = Run(board, Riding, 1f);
            Vector3 eye = Quaternion.Inverse(pose.HeadRotation) * (board.Eyes - pose.Head);
            Assert.Greater(eye.z, 0.3f);
            Assert.AreEqual(0f, eye.x, 0.01f);
        }

        [Test]
        public void ItsThings_AreMadeToThePose_AndItsMovesNamedAsTheFilmNamesThem()
        {
            Assert.AreEqual(SasquatchBoardPose.BoardHalfLength, SasquatchFilmArt.HalfLength);
            Assert.AreEqual(SasquatchBoardPose.BoardHalfWidth, SasquatchFilmArt.HalfWidth);
            Assert.AreEqual(SasquatchBoardPose.BoardHalfThickness, SasquatchFilmArt.HalfThickness);
            Assert.AreEqual(System.Enum.GetNames(typeof(SasquatchBoardAct)), System.Enum.GetNames(typeof(SasquatchFilmAct)));
            Assert.AreEqual(System.Enum.GetNames(typeof(SasquatchBoardGrab)), System.Enum.GetNames(typeof(SasquatchFilmGrab)));
            Assert.AreEqual(System.Enum.GetNames(typeof(SasquatchBoardFall)), System.Enum.GetNames(typeof(SasquatchFilmFall)));
        }
    }
}
