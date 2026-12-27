using System;
using NUnit.Framework;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The look back up the slope: quickly round while the key is held, and quickly to straight ahead again.</summary>
    [TestFixture]
    public class LookBackTurnTests
    {
        private const float Frame = 1f / 60f;

        private static void Run(LookBackTurn turn, bool held, ref float yaw, ref float pitch, float seconds, bool cut = false)
        {
            for (float t = 0f; t < seconds; t += Frame) turn.Step(held, ref yaw, ref pitch, -10f, cut, Frame);
        }

        [Test]
        public void Held_ItSwingsDeadBehind_AndComesBack()
        {
            var turn = new LookBackTurn();
            float yaw = 0f, pitch = 0f, last = 0f, most = 0f;
            int frames = 0;
            while (MathF.Abs(turn.Yaw) < 179.9f && frames++ < 60)
            {
                turn.Step(true, ref yaw, ref pitch, -10f, false, Frame);
                Assert.GreaterOrEqual(MathF.Abs(turn.Yaw), last, "always on its way");
                most = MathF.Max(most, MathF.Abs(turn.Yaw) - last);
                last = MathF.Abs(turn.Yaw);
            }
            Assert.That(frames * Frame, Is.InRange(0.15f, 0.22f));
            Assert.Less(most, 40f, "eased, not a jump");
            Assert.AreEqual(-10f, turn.Pitch, 0.1f, "up the slope");
            Assert.AreEqual(1f, turn.Share, 0.01f);

            Run(turn, false, ref yaw, ref pitch, 0.25f);
            Assert.AreEqual(0f, turn.Yaw);
            Assert.AreEqual(0f, turn.Pitch);
        }

        [Test]
        public void ItsShare_IsEased_WhateverWayThePlayerWasLooking()
        {
            var turn = new LookBackTurn();
            float yaw = 120f, pitch = 0f;
            turn.Step(true, ref yaw, ref pitch, -10f, false, 0f);
            Assert.AreEqual(0f, turn.Share, "the lens stays as the key goes down");
            Run(turn, true, ref yaw, ref pitch, 0.25f);
            Assert.AreEqual(1f, turn.Share, 1e-4f);

            yaw = 90f;
            turn.Step(false, ref yaw, ref pitch, -10f, false, 0f);
            Assert.AreEqual(1f, turn.Share, 1e-4f, "and as it comes up");
            Run(turn, false, ref yaw, ref pitch, 0.25f);
            Assert.AreEqual(0f, turn.Share);
        }

        [Test]
        public void ItTakesOverALookTheOtherWay_ByTheNearWay_WithoutAJump()
        {
            var turn = new LookBackTurn();
            float yaw = -70f, pitch = 20f;
            turn.Step(true, ref yaw, ref pitch, -10f, false, 0f);
            Assert.AreEqual(0f, yaw);
            Assert.AreEqual(0f, pitch);
            Assert.AreEqual(-70f, turn.Yaw, 1e-3f, "from where it was");
            Assert.AreEqual(20f, turn.Pitch, 1e-3f);
            Run(turn, true, ref yaw, ref pitch, 0.25f);
            Assert.AreEqual(-180f, turn.Yaw, 1e-3f);

            // The mouse moves on from there, and is put back to straight ahead with it
            yaw = 30f;
            turn.Step(false, ref yaw, ref pitch, -10f, false, 0f);
            Assert.AreEqual(-150f, turn.Yaw, 1e-3f);
            Run(turn, false, ref yaw, ref pitch, 0.25f);
            Assert.AreEqual(0f, turn.Yaw + yaw);
        }

        [Test]
        public void ATap_TurnsRoundHalfWay()
        {
            var turn = new LookBackTurn();
            float yaw = 0f, pitch = 0f;
            Run(turn, true, ref yaw, ref pitch, 0.08f);
            float at = turn.Yaw;
            Assert.That(at, Is.InRange(20f, 160f));
            turn.Step(false, ref yaw, ref pitch, -10f, false, Frame);
            Assert.Less(turn.Yaw, at);
            Assert.Greater(turn.Yaw, at - 40f);
        }

        [Test]
        public void ACalmView_Cuts_AndAClearedOneIsStraightAhead()
        {
            var turn = new LookBackTurn();
            float yaw = 0f, pitch = 0f;
            turn.Step(true, ref yaw, ref pitch, -10f, true, Frame);
            Assert.AreEqual(180f, turn.Yaw);
            turn.Clear();
            Assert.AreEqual(0f, turn.Yaw);
            Assert.IsFalse(turn.Held);
            yaw = float.NaN;
            turn.Step(true, ref yaw, ref pitch, -10f, false, Frame);
            Assert.IsFalse(float.IsNaN(turn.Yaw));
        }
    }
}
