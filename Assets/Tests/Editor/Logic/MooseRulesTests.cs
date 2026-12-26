using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The plain geometry of a moose's temper: how near a line passes, where it aims, whether the two touched, which
    /// way it runs off, where the hazard mark goes, and a table that gets harder with every difficulty.
    /// </summary>
    [TestFixture]
    public class MooseRulesTests
    {
        [Test]
        public void Passing_IsHowNearTheLineLeads()
        {
            // 40 m up the slope and 5 m aside, coming straight down at 20 m/s
            Assert.AreEqual(5f, MooseRules.Passing(5f, -40f, 0f, 20f, out float seconds), 1e-3f);
            Assert.AreEqual(2f, seconds, 1e-3f);

            // Gone by: as near as it will get now
            Assert.AreEqual(MathF.Sqrt(25f + 100f), MooseRules.Passing(5f, 10f, 0f, 20f, out seconds), 1e-3f);
            Assert.AreEqual(0f, seconds);

            Assert.AreEqual(13f, MooseRules.Passing(5f, -12f, 0f, 0f, out seconds), 1e-3f, "standing");
            Assert.AreEqual(0f, seconds);
        }

        [Test]
        public void TheWarning_StartsFarEnoughOffToBeOverBeforeItComes()
        {
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                MooseLevel level = MooseLevel.For(difficulty);
                float before = 0f;
                for (float speed = 0f; speed <= 45f; speed += 5f)
                {
                    float range = MooseRules.WarnRange(level, speed);
                    Assert.GreaterOrEqual(range, before, "further the faster");
                    Assert.GreaterOrEqual(range, MooseRules.WarnLeast);
                    Assert.Greater(range, speed * (level.WarnSeconds + level.LaunchSeconds), difficulty + " at " + speed);
                    before = range;
                }
                Assert.AreEqual(MooseRules.WarnLeast, MooseRules.WarnRange(level, float.NaN));
            }
        }

        [Test]
        public void EveryDifficulty_HasItsOwnTemper_AndEasyIsTheMildest()
        {
            for (int i = 1; i < Difficulties.Order.Length; i++)
            {
                MooseLevel a = MooseLevel.For(Difficulties.Order[i - 1]), b = MooseLevel.For(Difficulties.Order[i]);
                string what = Difficulties.Order[i].ToString();
                Assert.Less(b.WarnSeconds, a.WarnSeconds, what);
                Assert.Greater(b.TooClose, a.TooClose, what);
                Assert.Greater(b.ChargeSpeed, a.ChargeSpeed, what);
                Assert.Greater(b.ChargeLength, a.ChargeLength, what);
                Assert.Greater(b.TurnRate, a.TurnRate, what);
                Assert.Greater(b.Lead, a.Lead, what);
            }
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                MooseLevel level = MooseLevel.For(difficulty);
                Assert.GreaterOrEqual(level.WarnSeconds, 0.8f, "always time to see it and turn");
                Assert.LessOrEqual(level.ChargeLength, 25f, "a short charge");
                Assert.Less(level.TooClose, MooseRules.WarnPass, "it warns before it minds");
                Assert.Less(level.TooClose * MooseRules.TurnedAway, MooseRules.WarnPass + 0.1f, "turned away is still in sight of the warning");
            }
        }

        [Test]
        public void ItAims_WhereTheRiderIs_OrWhereTheyWillBe()
        {
            // The rider 20 m to its right, crossing down the slope
            Assert.AreEqual(90f, MooseRules.AimYaw(20f, 0f, 0f, 15f, 10f, 0f), 1e-3f, "no lead: at them");
            float led = MooseRules.AimYaw(20f, 0f, 0f, 15f, 10f, 1f);
            Assert.That(led, Is.InRange(30f, 80f), "ahead of them");
            float half = MooseRules.AimYaw(20f, 0f, 0f, 15f, 10f, 0.5f);
            Assert.That(half, Is.InRange(led, 90f));
            Assert.IsFalse(float.IsNaN(MooseRules.AimYaw(0f, 0f, 0f, 0f, 10f, 1f)));
        }

        [Test]
        public void ATouch_IsNotMissedBetweenTwoFrames_AndAJumpGoesOver()
        {
            const float Reach = MooseRules.FrontReach;
            Assert.IsTrue(MooseRules.Touched(0.5f, 0f, -1f, 0.5f, 0f, 1f, Reach), "through");
            Assert.IsTrue(MooseRules.Touched(0.5f, 0f, -5f, 0.5f, 0f, 5f, Reach), "a fast one, in one frame");
            Assert.IsFalse(MooseRules.Touched(0.5f, 0f, -9f, 0.5f, 0f, -4f, Reach), "not there yet");
            Assert.IsFalse(MooseRules.Touched(Reach + 0.1f, 0f, -5f, Reach + 0.1f, 0f, 5f, Reach), "past its side");
            Assert.IsFalse(MooseRules.Touched(0f, 0f, 2f, 0f, 0f, 4f, Reach), "leaving");
            Assert.IsTrue(MooseRules.Touched(0.2f, 0f, 0f, 0.2f, 0f, 0f, Reach), "standing in it");

            Assert.IsFalse(MooseRules.Touched(0f, 2f, -5f, 0f, 2.2f, 5f, Reach), "over it");
            Assert.IsTrue(MooseRules.Touched(0f, 0.6f, -5f, 0f, 0.6f, 5f, Reach), "a hop is not enough");
            Assert.IsTrue(MooseRules.Touched(0f, 3f, -4f, 0f, 0f, 1f, Reach), "coming down onto it");
            Assert.IsFalse(MooseRules.Touched(0f, 0f, -40f, 0f, 0f, 40f, Reach), "put somewhere else, not ridden");
            Assert.IsFalse(MooseRules.Touched(float.NaN, 0f, 0f, 0f, 0f, 0f, Reach));
        }

        [Test]
        public void ItRunsOff_AwayFromTheRider_NeverUpTheSlope()
        {
            for (int i = 0; i < 72; i++)
            {
                float angle = i * 5f * MathF.PI / 180f;
                foreach (float facing in new[] { -90f, 90f, 0f, 180f })
                {
                    float yaw = MooseRules.LeaveYaw(10f * MathF.Sin(angle), 10f * MathF.Cos(angle), facing);
                    Assert.LessOrEqual(Math.Abs(yaw), ElkRules.UphillLimit + 1e-3f);
                }
            }
            Assert.AreEqual(-90f, MooseRules.LeaveYaw(10f, 0f, 90f), 1f, "the rider on its right: off to the left");
            Assert.AreEqual(0f, MooseRules.LeaveYaw(0f, -10f, 90f), 1f, "above it: down the slope");
            Assert.AreEqual(ElkRules.UphillLimit, MooseRules.LeaveYaw(0f, 10f, 90f), 1f, "right below it: across, the way it faces");
            Assert.AreEqual(-ElkRules.UphillLimit, MooseRules.LeaveYaw(0f, 10f, -90f), 1f);
        }

        [Test]
        public void TheHazardMark_IsOnItsSide_OrOnBothWhenItIsDeadAhead()
        {
            MooseRules.Sides(10f, 20f, 0f, 1f, out bool left, out bool right);
            Assert.IsTrue(right && !left, "to the right");
            MooseRules.Sides(-10f, 20f, 0f, 1f, out left, out right);
            Assert.IsTrue(left && !right, "to the left");
            MooseRules.Sides(1f, 30f, 0f, 1f, out left, out right);
            Assert.IsTrue(left && right, "dead ahead");
            MooseRules.Sides(20f, 20f, 1f, 0f, out left, out right);
            Assert.IsTrue(left && !right, "heading across to the right, what is down the slope is on the left");
        }

        [Test]
        public void TheDodge_PaysAndSaysSoInItsOwnWord()
        {
            Assert.AreEqual(300, MooseRules.DodgePoints);
            Assert.AreEqual("MOOSE DODGED", MooseRules.DodgeWord);
            Assert.LessOrEqual(MooseRules.HazardLabel.Length, 9, "it fits the mark");
        }
    }
}
