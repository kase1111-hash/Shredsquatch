using System;
using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Film;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>What the friend feels is laid over how it rides, and never takes it apart.</summary>
    [TestFixture]
    public class SasquatchFilmBuddyPoseTests
    {
        private const float Dt = 1f / 60f;

        private readonly RiderPoseSolver _solver = new RiderPoseSolver();
        private readonly SasquatchFilmBuddyPose _feelings = new SasquatchFilmBuddyPose();

        [SetUp]
        public void SetUp()
        {
            _solver.Reset(true);
            _feelings.Reset();
        }

        private static readonly RiderPoseInput Riding = new RiderPoseInput { Grounded = true, SpeedKmh = 48f, Switch = true };

        private RiderPose Run(RiderPoseInput ride, SasquatchFilmBuddyInput feels, float seconds, float dt = Dt)
        {
            RiderPose pose = default;
            for (float t = 0f; t < seconds; t += dt)
            {
                pose = _solver.Step(ride, dt);
                feels.ActTime += dt;
                _feelings.Apply(ref pose, feels, dt);
                CheckArms(pose);
            }
            return pose;
        }

        private static void CheckArms(in RiderPose p)
        {
            foreach (Vector3 v in new[] { p.HandLeft, p.HandRight, p.ElbowLeft, p.ElbowRight, p.Head, p.Pelvis, p.BoardPosition, p.HeadRotation * Vector3.forward })
            {
                Assert.IsFalse(float.IsNaN(v.x + v.y + v.z) || float.IsInfinity(v.x + v.y + v.z));
            }
            Assert.LessOrEqual((p.HandLeft - p.ShoulderLeft).magnitude, RiderPoseSolver.UpperArmLength + RiderPoseSolver.ForearmLength + 0.01f);
            Assert.LessOrEqual((p.HandRight - p.ShoulderRight).magnitude, RiderPoseSolver.UpperArmLength + RiderPoseSolver.ForearmLength + 0.01f);
        }

        [Test]
        public void FeelingNothing_ItRidesAsItRides()
        {
            RiderPose felt = Run(Riding, default, 1f);
            RiderPose ridden = _solver.Pose;
            Assert.AreEqual(ridden.HandLeft, felt.HandLeft);
            Assert.AreEqual(ridden.ElbowRight, felt.ElbowRight);
            Assert.AreEqual(ridden.BoardPosition, felt.BoardPosition);
            Assert.AreEqual(ridden.Pelvis, felt.Pelvis);
        }

        [Test]
        public void ItsHand_StaysOnATallHat_WhereverItLooks_UntilTheArmIsWanted()
        {
            RiderPoseInput fast = Riding;
            fast.SpeedKmh = 95f;
            fast.HoldsHat = true;
            RiderPose pose = Run(fast, new SasquatchFilmBuddyInput { Look = new Vector3(-0.4f, 0.1f, 1f) }, 2f);
            Assert.AreEqual(1f, pose.HatWeight, 1e-4f);
            Vector3 fromHead = pose.HandLeft - pose.Head;
            Assert.That(fromHead.magnitude, Is.InRange(0.15f, 0.27f), "on the brim");

            pose = Run(fast, new SasquatchFilmBuddyInput { Act = SasquatchFilmAct.Howl }, 1f);
            Assert.Greater((pose.HandLeft - pose.Head).magnitude, 0.3f, "both arms up to howl");
            Assert.IsFalse(pose.RightHandFree);
        }

        [Test]
        public void EveryThingItDoes_KeepsItsArmsOnIt_AtAnyFrameRate()
        {
            foreach (float dt in new[] { 1f / 240f, 1f / 60f, 1f / 15f })
            {
                foreach (SasquatchFilmAct act in Enum.GetValues(typeof(SasquatchFilmAct)))
                {
                    Run(Riding, new SasquatchFilmBuddyInput { Act = act, Look = new Vector3(-1f, 0.3f, -0.8f) }, 1.2f, dt);
                }
            }
        }

        [Test]
        public void AFist_GoesUpOverItsHead()
        {
            RiderPose pose = default;
            float highest = 0f;
            for (float t = 0f; t < 1.5f; t += Dt)
            {
                pose = _solver.Step(Riding, Dt);
                _feelings.Apply(ref pose, new SasquatchFilmBuddyInput { Act = SasquatchFilmAct.FistPump, ActTime = t }, Dt);
                highest = Mathf.Max(highest, pose.HandRight.y - pose.Head.y);
            }
            Assert.Greater(highest, 0.1f);
        }

        [Test]
        public void TheHandThatLeads_IsTheOneThatIsClapped()
        {
            // Riding with the right foot in front it faces its friend, who is on its left as they go
            var clap = new Vector3(-0.36f, 1.84f, 0.2f);
            var feels = new SasquatchFilmBuddyInput { Look = Vector3.left, Reach = clap - Run(Riding, default, 1f).RigPosition, ReachWeight = 1f };
            RiderPose pose = Run(Riding, feels, 1f);
            Assert.Greater(pose.AnkleRight.z, pose.AnkleLeft.z);
            Assert.Less((pose.HandRight - feels.Reach).magnitude, 0.25f);
            Assert.Greater((pose.HeadRotation * Vector3.forward).z, -0.2f, "without wringing its neck");
            Assert.Less((pose.HeadRotation * Vector3.forward).x, -0.5f);
        }

        [Test]
        public void InTheSnow_ItSits_ItsBoardOnItsEdgeInFront_AndGetsUpAgain()
        {
            var down = new RiderPoseInput { Crashed = true, Grounded = true, Wipeout = WipeoutPhase.Settle, WipeoutProgress = 1f, Switch = true };
            RiderPose pose = Run(down, new SasquatchFilmBuddyInput { Sitting = true }, 2f);
            Assert.Greater(_feelings.Sat, 0.99f);
            Assert.That(pose.Pelvis.y, Is.InRange(0.1f, 0.3f));
            Assert.Greater(pose.Head.y, 0.5f);
            Assert.Greater(pose.BoardPosition.z, pose.Pelvis.z + 0.3f);
            Assert.AreEqual(0f, pose.RigPosition.magnitude, 0.02f);
            Assert.Greater(Mathf.Min(pose.HandLeft.y, pose.HandRight.y), -0.05f);

            Run(Riding, default, 2.5f);
            Assert.Less(_feelings.Sat, 0.01f);
        }
    }
}
