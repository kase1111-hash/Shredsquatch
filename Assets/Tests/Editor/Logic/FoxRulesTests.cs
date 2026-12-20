using System;
using NUnit.Framework;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The snow foxes' numbers hang together, and a fox that bolts runs away from what scared it
    /// and off the rider's line, cutting one way and the other.
    /// </summary>
    [TestFixture]
    public class FoxRulesTests
    {
        [Test]
        public void TheNumbers_AreTheOnesTheGameAskedFor()
        {
            Assert.AreEqual(55f, FoxRules.AlertRange);
            Assert.AreEqual(6.5f, FoxRules.BoltRange);
            Assert.AreEqual(5f, FoxRules.CreepBoltRange);
            Assert.AreEqual(4f, FoxRules.NearMissRange);
            Assert.AreEqual(0.06f, FoxRules.SinkDepth);
            Assert.AreEqual(2, FoxRules.MaxAlive);
            Assert.AreEqual(0.2, FoxRules.PairChance);
        }

        [Test]
        public void TheNumbers_HangTogether()
        {
            Assert.Less(FoxRules.CreepBoltRange, FoxRules.BoltRange);
            Assert.Less(FoxRules.BoltRange, FoxRules.AlertRange);
            Assert.Less(FoxRules.NearMissRange, FoxRules.BoltRange);
            Assert.Less(FoxRules.AlertRange, FoxRules.AheadMin, "a new fox does not see the rider at once");
            Assert.LessOrEqual(FoxRules.CamouflageInSeconds, FoxRules.HideMinSeconds, "the coat turns while it lies down");
            Assert.LessOrEqual(FoxRules.AlertMinSeconds, FoxRules.AlertMaxSeconds);
            Assert.LessOrEqual(FoxRules.HideMinSeconds, FoxRules.HideMaxSeconds);
            Assert.Less(FoxRules.TrotSpeed, FoxRules.RunMinSpeed);
            Assert.LessOrEqual(FoxRules.RunMinSpeed, FoxRules.RunMaxSpeed);
            Assert.Less(FoxRules.SideMin, FoxRules.SideMax);
            Assert.Less(FoxRules.AheadMax, WildlifeRules.DespawnDistance, "placed well inside the despawn distance");
            Assert.Less(FoxRules.CamouflageOutSeconds, FoxRules.CamouflageInSeconds, "it breaks cover faster than it hides");
            Assert.Less(FoxRules.RetryStep, FoxRules.GapMin);
            Assert.Greater(FoxRules.MissedBy, FoxRules.RetryStep);
        }

        [Test]
        public void ABoltingFox_RunsAwayFromWhatScaredIt()
        {
            float[] speeds = { 0f, 1f, 12f, 30f };
            for (int i = 0; i < 24; i++)
            {
                float angle = i * MathF.PI / 12f;
                float foxX = MathF.Sin(angle) * 15f;
                float foxZ = MathF.Cos(angle) * 15f;
                foreach (float speed in speeds)
                {
                    foreach (float travel in new[] { 0f, 0.6f, -1.2f })
                    {
                        float vx = MathF.Sin(travel) * speed;
                        float vz = MathF.Cos(travel) * speed;
                        float heading = FoxRules.FleeHeading(foxX, foxZ, 0f, 0f, vx, vz);
                        float away = MathF.Sin(heading) * foxX + MathF.Cos(heading) * foxZ;
                        Assert.Greater(away, 0f, $"fox at {angle:0.00} rad, threat moving {speed} m/s at {travel} rad");
                    }
                }
            }
        }

        [Test]
        public void AFoxOnTheRidersLine_GetsOutOfItsWay()
        {
            // The rider comes straight down at 25 m/s; foxes ahead of it
            float straight = FoxRules.FleeHeading(0f, 20f, 0f, 0f, 0f, 25f);
            Assert.Greater(MathF.Abs(MathF.Sin(straight)), 0.6f, "well off the line, not straight on down it");

            float right = FoxRules.FleeHeading(5f, 20f, 0f, 0f, 0f, 25f);
            Assert.Greater(MathF.Sin(right), 0.6f, "a fox right of the line goes right");

            float left = FoxRules.FleeHeading(-5f, 20f, 0f, 0f, 0f, 25f);
            Assert.Less(MathF.Sin(left), -0.6f, "a fox left of the line goes left");

            // A still threat (a snowball's landing): straight away from it
            float still = FoxRules.FleeHeading(0f, 3f, 0f, 0f, 0f, 0f);
            Assert.AreEqual(0f, still, 1e-5f);

            // Right on top of it: it still runs somewhere
            float onTop = FoxRules.FleeHeading(2f, 2f, 2f, 2f, 0f, 0f);
            Assert.IsFalse(float.IsNaN(onTop));
        }

        [Test]
        public void TheZigZag_CutsOneWayThenTheOther()
        {
            Assert.AreEqual(FoxRules.ZigZagAngle, FoxRules.ZigZag(0));
            Assert.AreEqual(-FoxRules.ZigZagAngle, FoxRules.ZigZag(1));
            Assert.AreEqual(FoxRules.ZigZagAngle, FoxRules.ZigZag(2));

            float sum = 0f;
            for (int leg = 0; leg < 10; leg++) sum += FoxRules.ZigZag(leg);
            Assert.AreEqual(0f, sum, 1e-5f, "on average it runs the way it flees");
            Assert.Less(FoxRules.ZigZagAngle, 0.5f * MathF.PI, "never back toward the threat");
        }

        [Test]
        public void Turns_TakeTheShortWayRound()
        {
            Assert.AreEqual(-0.2f, FoxRules.DeltaAngle(0.1f, -0.1f), 1e-5f);
            Assert.AreEqual(2f * MathF.PI - 6f, FoxRules.DeltaAngle(3f, -3f), 1e-4f);
            Assert.AreEqual(6f - 2f * MathF.PI, FoxRules.DeltaAngle(-3f, 3f), 1e-4f);
            Assert.AreEqual(0f, FoxRules.DeltaAngle(1f, 1f + 4f * MathF.PI), 1e-4f);
            Assert.AreEqual(MathF.PI, MathF.Abs(FoxRules.DeltaAngle(0f, MathF.PI)), 1e-5f);
        }
    }
}
