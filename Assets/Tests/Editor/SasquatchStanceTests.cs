using NUnit.Framework;
using Shredsquatch.Sasquatch;
using UnityEngine;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where a pose puts the Sasquatch's pieces, that its mouth opens to roar, and that its anger shakes it
    /// without taking it apart.
    /// </summary>
    [TestFixture]
    public class SasquatchStanceTests
    {
        private const float Dt = 1f / 60f;

        private static void AssertReaches(SasquatchStance stance, SasquatchPart part, float length, Vector3 end, string where)
        {
            Vector3 tip = stance.At(part) + stance.Turn(part) * (Vector3.up * length);
            Assert.Less(Vector3.Distance(end, tip), 0.005f, where + " " + part);
        }

        private static void AssertTogether(in SasquatchPose pose, string where)
        {
            var stance = new SasquatchStance();
            stance.Place(pose);
            AssertReaches(stance, SasquatchPart.UpperArmLeft, SasquatchGait.UpperArmLength, pose.ElbowLeft, where);
            AssertReaches(stance, SasquatchPart.ForearmLeft, SasquatchGait.ForearmLength, pose.HandLeft, where);
            AssertReaches(stance, SasquatchPart.UpperArmRight, SasquatchGait.UpperArmLength, pose.ElbowRight, where);
            AssertReaches(stance, SasquatchPart.ForearmRight, SasquatchGait.ForearmLength, pose.HandRight, where);
            AssertReaches(stance, SasquatchPart.ThighLeft, SasquatchGait.ThighLength, pose.KneeLeft, where);
            AssertReaches(stance, SasquatchPart.ShinLeft, SasquatchGait.ShinLength, pose.FootLeft, where);
            AssertReaches(stance, SasquatchPart.ThighRight, SasquatchGait.ThighLength, pose.KneeRight, where);
            AssertReaches(stance, SasquatchPart.ShinRight, SasquatchGait.ShinLength, pose.FootRight, where);

            for (int i = 0; i < SasquatchStance.Count; i++)
            {
                Quaternion turn = stance.Turn((SasquatchPart)i);
                float size = turn.x * turn.x + turn.y * turn.y + turn.z * turn.z + turn.w * turn.w;
                Assert.AreEqual(1f, size, 0.001f, where + " " + (SasquatchPart)i);
            }

            // The fingers go on where the forearm ends
            Vector3 fingers = stance.Turn(SasquatchPart.HandRight) * Vector3.down;
            Assert.Greater(Vector3.Dot(fingers, (pose.HandRight - pose.ElbowRight).normalized), 0.99f, where);
        }

        [Test]
        public void EveryLimb_RunsFromJointToJoint_InAllItDoes()
        {
            var gait = new SasquatchGait();
            for (int frame = 0; frame < 480; frame++)
            {
                if (frame == 120) gait.Roar();
                if (frame == 260) gait.Lunge();
                SasquatchPose pose = gait.Step(frame < 60 ? 0f : 20f, frame > 400, Dt);
                AssertTogether(pose, "frame " + frame);
            }
        }

        [Test]
        public void AFoot_LiesFlatOnTheSnow_AndTurnsOffIt()
        {
            var gait = new SasquatchGait();
            var stance = new SasquatchStance();
            float turned = 0f;
            for (int frame = 0; frame < 300; frame++)
            {
                SasquatchPose pose = gait.Step(20f, false, Dt);
                stance.Place(pose);
                float angle = Quaternion.Angle(Quaternion.identity, stance.Turn(SasquatchPart.FootLeft));
                if (pose.FootLeft.y <= SasquatchGait.AnkleHeight + 0.0001f) Assert.Less(angle, 0.5f, "frame " + frame);
                turned = Mathf.Max(turned, angle);
            }
            Assert.Greater(turned, 25f, "a foot comes off its toes");
        }

        [Test]
        public void ItsMouth_IsShutAtRest_AndOpensToRoar()
        {
            var gait = new SasquatchGait();
            Assert.AreEqual(0f, gait.Step(0f, false, Dt).Jaw, 0.01f);
            gait.Roar();
            float jaw = 0f;
            for (int frame = 0; frame < 60; frame++) jaw = Mathf.Max(jaw, gait.Step(0f, false, Dt).Jaw);
            Assert.AreEqual(1f, jaw, 0.05f);
        }

        [Test]
        public void ItsAnger_ShakesIt_AndLeavesItWhole()
        {
            var gait = new SasquatchGait();
            float moved = 0f;
            for (int frame = 0; frame < 120; frame++)
            {
                SasquatchPose pose = gait.Step(20f, false, Dt);
                SasquatchPose calm = SasquatchFury.Shaken(pose, 0f, frame * Dt);
                Assert.Less(Vector3.Distance(pose.Head, calm.Head), 0.0005f);

                SasquatchPose angry = SasquatchFury.Shaken(pose, 1f, frame * Dt);
                AssertTogether(angry, "angry frame " + frame);
                Assert.AreEqual(pose.FootLeft, angry.FootLeft);
                Assert.AreEqual(pose.FootRight, angry.FootRight);
                moved = Mathf.Max(moved, Vector3.Distance(pose.Head, angry.Head));
            }
            Assert.That(moved, Is.InRange(0.03f, 0.25f));
        }

        [Test]
        public void ItsAnger_IsRed_OnADarkCoatAndOnAWhiteOne()
        {
            foreach (float lightness in new[] { 0.2f, 1f })
            {
                Color calm = SasquatchFury.Tint(0f, lightness);
                Assert.AreEqual(1f, Mathf.Min(calm.r, Mathf.Min(calm.g, calm.b)), 0.001f);
                Color tint = SasquatchFury.Tint(1f, lightness);
                Assert.Greater(tint.r, 2f * tint.g);
                Assert.Greater(tint.r, 2f * tint.b);
                Color flush = SasquatchFury.Flush(1f, lightness, 0f);
                Assert.Greater(flush.r, 4f * flush.g);
            }
            Assert.Greater(SasquatchFury.EyeGlow(1f), 1.5f);
            Assert.AreEqual(1f, SasquatchFury.EyeGlow(0f), 0.001f);
            Assert.Greater(SasquatchFury.Hurried(Dt, 1f), Dt);
        }
    }
}
