using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The balance on a rail (GrindBalance): a long line leans the rider over slowly and is held to
    /// its end by a small push every few seconds, at any frame rate; a short rail keeps its old rule.
    /// </summary>
    [TestFixture]
    public class GrindBalanceTests
    {
        // The slowest ride of a whole line that is likely: 100 m at 6 m/s
        private const float LongRide = 100f / 6f;

        private static bool Fell(GrindBalance balance, float steer, float dt, float time)
        {
            return balance.Step(steer, dt, 2f, 0.3f, time, Constants.Rail.BalanceDecayTime, 1f);
        }

        [Test]
        public void ASmallCorrectionEveryThreeSeconds_HoldsAHundredMetres([Values(60, 120, 240)] int fps)
        {
            var balance = new GrindBalance();
            balance.Start(true);
            float dt = 1f / fps, most = 0f;
            for (int frame = 0; frame < LongRide * fps; frame++)
            {
                float t = frame * dt, into = t % 3f;
                // A tap of 0.2 s against the lean, the way the meter shows it
                float steer = t > 1f && into < 0.2f && Math.Abs(balance.Value) > 0.05f ? Math.Sign(balance.Value) : 0f;
                Assert.IsFalse(Fell(balance, steer, dt, t), $"fell after {t:F1} s");
                most = Math.Max(most, Math.Abs(balance.Value));
            }
            Assert.Less(most, 0.75f, "with room to spare");
        }

        [Test]
        public void NoSteeringAtAll_LastsAtLeastSixSeconds([Values(30, 60, 120, 240)] int fps)
        {
            var balance = new GrindBalance();
            balance.Start(true);
            float t = 0f, dt = 1f / fps, warnedAt = -1f;
            while (!Fell(balance, 0f, dt, t))
            {
                t += dt;
                if (warnedAt < 0f && balance.Risk(Constants.Rail.BalanceDecayTime) > 0f) warnedAt = t;
                Assert.Less(t, 20f, "it must be answered some time");
            }
            Assert.That(t, Is.InRange(6f, 7.5f));
            Assert.That(warnedAt, Is.InRange(2.5f, 5f), "the meter warns about the time to answer it");
        }

        [Test]
        public void TheLean_ShowsOnTheMeter_AndGrowsOneWay()
        {
            var balance = new GrindBalance();
            balance.Start(true);
            float before = 0f;
            for (int i = 0; i < 300; i++)
            {
                Fell(balance, 0f, 1f / 60f, i / 60f);
                Assert.Greater(Math.Abs(balance.Value), before);
                before = Math.Abs(balance.Value);
            }
        }

        [Test]
        public void ShortRails_StillDropAnIdleRiderAfterTheirTime()
        {
            var balance = new GrindBalance();
            balance.Start(false);
            float t = 0f, dt = 1f / 60f;
            while (!Fell(balance, 0f, dt, t))
            {
                t += dt;
                Assert.AreEqual(Math.Min(1f, balance.Idle / Constants.Rail.BalanceDecayTime), balance.Risk(Constants.Rail.BalanceDecayTime), 1e-5f);
                Assert.Less(t, 10f);
            }
            Assert.AreEqual(Constants.Rail.BalanceDecayTime, t, 0.05f);
        }

        [Test]
        public void SteeringTooFar_FallsOffEitherKind([Values(true, false)] bool longLine)
        {
            var balance = new GrindBalance();
            balance.Start(longLine);
            float t = 0f;
            while (!Fell(balance, 1f, 1f / 60f, t) && t < 5f) t += 1f / 60f;
            Assert.Less(t, 1.5f);
        }

        [Test]
        public void ANewGrind_StartsUpright()
        {
            var balance = new GrindBalance();
            balance.Start(true);
            for (int i = 0; i < 120; i++) Fell(balance, 0f, 1f / 60f, 0f);
            balance.Start(false);
            Assert.AreEqual(0f, balance.Value);
            Assert.AreEqual(0f, balance.Idle);
            Assert.IsFalse(balance.Long);
        }

        [Test]
        public void ALongLine_IsGroupedAndOverFortyMetres()
        {
            Assert.IsTrue(GrindLineRules.IsLong(7, 100f));
            Assert.IsFalse(GrindLineRules.IsLong(7, 40f));
            Assert.IsFalse(GrindLineRules.IsLong(0, 100f), "a line on its own is not");
            Assert.IsFalse(GrindLineRules.IsLong(7, 0f));
        }
    }
}
