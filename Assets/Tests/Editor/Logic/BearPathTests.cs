using System;
using NUnit.Framework;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where the bear goes: placed out of sight ahead on the rider's line, a weaving run down the
    /// fall line that keeps to a groomed run when one is near and finds its way round trees, the
    /// way it leaves, and when the snow drops away under it.
    /// </summary>
    [TestFixture]
    public class BearPathTests
    {
        [Test]
        public void Placed_JustPastTheFog_NeverTooNear_NeverTooFar()
        {
            for (double roll = 0.0; roll < 1.0; roll += 0.1)
            {
                Assert.That(BearPath.PlaceAhead(198f, roll), Is.InRange(208f, 208f + BearPath.AheadSpread), "past the dawn fog");
                Assert.That(BearPath.PlaceAhead(264f, roll), Is.InRange(274f, 274f + BearPath.AheadSpread), "past the midday fog");
                Assert.That(BearPath.PlaceAhead(60f, roll), Is.InRange(BearPath.AheadMin, BearPath.AheadMin + BearPath.AheadSpread),
                    "thick fog: still not on top of the rider");
                Assert.That(BearPath.PlaceAhead(float.MaxValue, roll),
                    Is.InRange(BearPath.AheadFog + BearPath.AheadPast, BearPath.AheadFog + BearPath.AheadPast + BearPath.AheadSpread),
                    "no fog");
                Assert.That(BearPath.PlaceSide(roll), Is.InRange(-BearPath.SideReach, BearPath.SideReach));
            }

            Assert.Greater(BearPath.AheadMin, BearChase.StartleGap, "it never startles the moment it is placed");
            Assert.Less(BearPath.AheadFog + BearPath.AheadPast + BearPath.AheadSpread + BearPath.SideReach,
                WildlifeRules.DespawnDistance, "never so far ahead it would be cleared away at once");
            Assert.AreEqual(-BearPath.SideReach, BearPath.PlaceSide(0.0), 1e-4f);
        }

        [Test]
        public void RidersLine_DriftsWithItsHeading_WithinLimits()
        {
            Assert.AreEqual(0f, BearPath.LineDrift(0f, 1f), "straight down");
            Assert.AreEqual(0.5f, BearPath.LineDrift(0.447f, 0.894f), 0.01f, "angled across");
            Assert.AreEqual(BearPath.LineDriftMax, BearPath.LineDrift(1f, 0.3f), 1e-4f, "steeply across: kept in");
            Assert.AreEqual(0f, BearPath.LineDrift(1f, 0f), "across the slope");
            Assert.AreEqual(0f, BearPath.LineDrift(0f, -1f), "uphill");
        }

        [Test]
        public void Weave_StaysWithinFifteenDegrees()
        {
            float most = 0f;
            for (float t = 0f; t < 10f; t += 0.05f) most = Math.Max(most, Math.Abs(BearPath.Weave(t, 0.3f)));
            Assert.LessOrEqual(most, BearPath.WeaveAmplitude + 1e-5f);
            Assert.Greater(most, BearPath.WeaveAmplitude * 0.95f, "it does weave");
            Assert.AreEqual(15f * MathF.PI / 180f, BearPath.WeaveAmplitude, 0.005f);
        }

        [Test]
        public void GroomedRun_DrawsItIn_OnlyWhenNear()
        {
            Assert.AreEqual(0f, BearPath.TowardRun(0.0, BearPath.RunReach + 1.0), "out of reach");
            Assert.AreEqual(0f, BearPath.TowardRun(0.0, BearPath.RunKeep - 1.0), "already on it");
            Assert.Greater(BearPath.TowardRun(0.0, 30.0), 0f, "the run is toward +X");
            Assert.Less(BearPath.TowardRun(0.0, -30.0), 0f, "the run is toward -X");
            Assert.LessOrEqual(Math.Abs(BearPath.TowardRun(0.0, 44.0)), BearPath.RunPull + 1e-5f);
        }

        [Test]
        public void Heading_IsKeptOffTheTraverse_AndTurnsAtItsRate()
        {
            Assert.AreEqual(BearPath.MaxHeading, BearPath.ClampHeading(1.4f));
            Assert.AreEqual(-BearPath.MaxHeading, BearPath.ClampHeading(-3f));
            Assert.AreEqual(45f * MathF.PI / 180f, BearPath.MaxHeading, 0.005f);

            Assert.AreEqual(BearPath.TurnRate * 0.1f, BearPath.TurnToward(0f, 1f, 0.1f), 1e-4f, "no faster than its turn rate");
            Assert.AreEqual(0.1f, BearPath.TurnToward(0f, 0.1f, 0.1f), 1e-4f, "and no further than asked");
            Assert.Less(BearPath.TurnToward(3f, -3f, 0.01f), 3.2f, "the short way round");

            Assert.AreEqual(0.5f, BearPath.WrapPi(0.5f + 4f * MathF.PI), 1e-4f);
            Assert.AreEqual(MathF.PI, BearPath.WrapPi(-MathF.PI), 1e-4f);
        }

        [Test]
        public void TreeAhead_TriesTheNearWaysThenTheWideWays()
        {
            Assert.AreEqual(BearPath.AvoidNear, BearPath.AvoidOffset(0, 1f));
            Assert.AreEqual(-BearPath.AvoidNear, BearPath.AvoidOffset(1, 1f));
            Assert.AreEqual(BearPath.AvoidWide, BearPath.AvoidOffset(2, 1f));
            Assert.AreEqual(-BearPath.AvoidWide, BearPath.AvoidOffset(3, 1f));
            Assert.AreEqual(BearPath.AvoidNear, BearPath.AvoidOffset(4, 1f), "and round again");
            Assert.AreEqual(-BearPath.AvoidNear, BearPath.AvoidOffset(0, -1f), "the other side first");

            Assert.AreEqual(BearPath.LookAheadMin, BearPath.LookAhead(0f));
            Assert.AreEqual(BearPath.LookAheadMax, BearPath.LookAhead(40f));
            Assert.AreEqual(10f, BearPath.LookAhead(20f), 1e-4f);
        }

        [Test]
        public void Leaving_VeersAwayFromWhatItFlees()
        {
            Assert.AreEqual(1f, BearPath.AwayFrom(10f, 0f, 0.2));
            Assert.AreEqual(-1f, BearPath.AwayFrom(-10f, 0f, 0.9));
            Assert.AreEqual(-1f, BearPath.AwayFrom(0.1f, 0f, 0.2), "right in line: the roll picks");
            Assert.AreEqual(1f, BearPath.AwayFrom(0.1f, 0f, 0.7));

            for (double roll = 0.0; roll < 1.0; roll += 0.1)
            {
                Assert.That(BearPath.LeaveHeading(1f, roll, false), Is.InRange(BearPath.VeerMin, BearPath.VeerMax));
                Assert.That(BearPath.LeaveHeading(-1f, roll, false), Is.InRange(-BearPath.VeerMax, -BearPath.VeerMin));
            }
            Assert.AreEqual(35f, BearPath.VeerMin * 180f / MathF.PI, 0.5f);
            Assert.AreEqual(60f, BearPath.VeerMax * 180f / MathF.PI, 0.5f);
            Assert.AreEqual(-BearPath.LumberVeer, BearPath.LeaveHeading(-1f, 0.5, true), "off to the side after a tag");
        }

        [Test]
        public void SnowDroppingAway_SendsItIntoTheAir()
        {
            const float dt = 1f / 60f;
            Assert.IsFalse(BearPath.LeavesGround(10f, 0f, 10f, dt), "flat snow");
            Assert.IsFalse(BearPath.LeavesGround(10f, -4.5f, 10f - 4.5f * dt, dt), "a steady slope");
            Assert.IsTrue(BearPath.LeavesGround(10f, -4.5f, 7f, dt), "a lip: the snow falls away");
            Assert.IsFalse(BearPath.LeavesGround(10f, -4.5f, 12f, dt), "a rise: it climbs");
        }

        [Test]
        public void Ease_ApproachesTheTarget_WhateverTheFrameRate()
        {
            float coarse = 0f;
            for (int i = 0; i < 10; i++) coarse = BearPath.Ease(coarse, 10f, 3f, 0.1f);
            float fine = 0f;
            for (int i = 0; i < 100; i++) fine = BearPath.Ease(fine, 10f, 3f, 0.01f);

            Assert.AreEqual(10f * (1f - MathF.Exp(-3f)), coarse, 1e-3f);
            Assert.AreEqual(coarse, fine, 1e-3f);
            Assert.AreEqual(4f, BearPath.Ease(4f, 10f, 3f, 0f), "no time, no change");
        }
    }
}
