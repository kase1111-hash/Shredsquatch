using System;
using NUnit.Framework;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Nobody is held on the mountain for ever: the way along a face of built ground (WallRules.OpenWay,
    /// TurnAlong), the way out from between two things (CornerSwing), and the watchdog for whatever is left
    /// (OutdoorRescue), which leaves alone everyone who stands still on purpose.
    /// </summary>
    [TestFixture]
    public class HeldRiderTests
    {
        private const float Dt = 1f / 60f;

        #region Along a face

        [Test]
        public void SquareOn_TheNoseTurnsToTheNearerEnd()
        {
            // A face across the fall line, toward the rider: (0, -1). Its first way is +x
            Assert.AreEqual(1, WallRules.OpenWay(0f, 0f, -1f, 2f, 12f, 4f, 12f));
            Assert.AreEqual(-1, WallRules.OpenWay(0f, 0f, -1f, 4f, 12f, 2f, 12f));
            Assert.AreEqual(1, WallRules.OpenWay(5f, 0f, -1f, 3f, 12f, 3f, 12f), "the same either way: the way it leans");
            Assert.AreEqual(-1, WallRules.OpenWay(-5f, 0f, -1f, 3f, 12f, 3f, 12f));
        }

        [Test]
        public void AWayThatIsShutAtItsEnd_IsNotTaken()
        {
            // The terrace against its shop: the shop's side is nearer, or leant to, and shut
            Assert.AreEqual(-1, WallRules.OpenWay(0f, 0f, -1f, 1f, 1f, 5f, 12f));
            Assert.AreEqual(-1, WallRules.OpenWay(40f, 0f, -1f, 1f, 1f, 5f, 12f), "even leaning at it");
            Assert.AreEqual(1, WallRules.OpenWay(-40f, 0f, -1f, 5f, 4f, 5f, 1f), "both shut: the way with more room");
        }

        [Test]
        public void ALeaningBoard_GoesOnTheWayItLeans_WhenBothAreOpen()
        {
            Assert.AreEqual(-1, WallRules.OpenWay(-30f, 0f, -1f, 1f, 12f, 6f, 12f));
            Assert.AreEqual(1, WallRules.OpenWay(30f, 0f, -1f, 6f, 12f, 1f, 12f));
        }

        [Test]
        public void TurnAlong_RunsTheBoardAlongTheFace_AndNeverUphill()
        {
            foreach (int way in new[] { -1, 1 })
            {
                float heading = 0f;
                for (int i = 0; i < 30; i++) heading += WallRules.TurnAlong(heading, 0f, -1f, way, Dt);
                Assert.AreEqual(80f * way, heading, 0.01f, "as far round as the heading goes, within half a second");
            }

            // The side of a deck beside the rider: down along it, whichever way was asked for
            float down = 20f;
            for (int i = 0; i < 60; i++) down += WallRules.TurnAlong(down, -1f, 0f, -1, Dt);
            Assert.AreEqual(0f, down, 0.01f);
            Assert.AreEqual(0f, WallRules.TurnAlong(-10f, -1f, 0f, 1, Dt), "pointing away from it already");
        }

        [Test]
        public void ARiderPinnedOnATerrace_SlidesOffItsOpenEnd()
        {
            // 11.2 to 17.7 m off the street's middle, its shop at the far side: from anywhere across it, at any speed
            foreach (float start in new[] { 11.6f, 13f, 14.6f, 16.9f })
            {
                foreach (float lean in new[] { -30f, 0f, 30f })
                {
                    float x = start, heading = lean;
                    float inner = x - 11.2f, outer = 17.7f - x;
                    int way = WallRules.OpenWay(heading, 0f, -1f, outer, outer, inner, 12f);
                    float t = 0f;
                    while (x > 11.2f - 0.58f && t < 3f)
                    {
                        heading += WallRules.TurnAlong(heading, 0f, -1f, way, Dt);
                        x += (float)Math.Sin(heading * Math.PI / 180) * (WallRules.SpeedAfter(60f, 60f) / 3.6f) * Dt;
                        t += Dt;
                    }
                    Assert.Less(t, 1.5f, $"from {start} leaning {lean}: past the terrace's end");
                }
            }
        }

        #endregion

        #region Corners

        [Test]
        public void OneFace_IsNoCorner()
        {
            var corner = new CornerSwing();
            for (int i = 0; i < 60; i++) Assert.IsFalse(corner.Touch(0f, 0f, -1f, i * Dt));
        }

        [Test]
        public void BetweenAWallAheadAndOneBeside_TheNoseGoesToTheOpenSide()
        {
            foreach (int open in new[] { -1, 1 })
            {
                var corner = new CornerSwing();
                float heading = open * -20f;        // leaning into the wall beside
                for (int i = 0; i < 60; i++)
                {
                    float now = i * Dt;
                    corner.Touch(heading, 0f, -1f, now);
                    Assert.IsTrue(corner.Touch(heading, open, 0f, now));
                    heading += corner.Turn(heading, TreeBump.SwingRate, Dt);
                }
                Assert.AreEqual(open, corner.Side);
                Assert.AreEqual(80f * open, heading, 0.01f, "held there, not swung back by the other face");
            }
        }

        [Test]
        public void InAShallowNotch_TheBoardPicksAWayAndKeepsToIt()
        {
            var corner = new CornerSwing();
            float heading = 2f;
            for (int i = 0; i < 40; i++)
            {
                bool left = (i & 1) == 0;       // now against one side of the notch, now the other
                corner.Touch(heading, left ? 0.2f : -0.25f, -0.97f, i * Dt);
                float before = heading;
                heading += corner.Turn(heading, TreeBump.SwingRate, Dt);
                Assert.GreaterOrEqual(heading, before - 1e-4f, "never back and forth");
            }
            Assert.AreEqual(80f, heading, 0.01f);
        }

        [Test]
        public void PastTheCorner_TheOrdinaryRulesAreBack()
        {
            var corner = new CornerSwing();
            corner.Touch(0f, 0f, -1f, 0f);
            Assert.IsTrue(corner.Touch(10f, -1f, 0f, 0f));
            Assert.IsTrue(corner.Touch(-60f, 0f, -1f, 0.3f), "a moment later still on the way out");
            Assert.IsFalse(corner.Touch(-60f, 0f, -1f, 0.6f), "the other face is behind it: along the one it is on");
        }

        #endregion

        #region The watchdog

        private static float SecondsToARescue(OutdoorRescue watch, bool watching, float speed, bool pushing, float moving, float most = 30f)
        {
            float z = 0f;
            for (float t = 0f; t < most; t += Dt)
            {
                z += moving * Dt;
                if (watch.Tick(watching, 0f, z, speed, pushing, Dt)) return t;
            }
            return -1f;
        }

        [Test]
        public void ABoardThatShowsSpeedAndGetsNowhere_IsRescuedInAFewSeconds()
        {
            foreach (float kmh in new[] { 6f, 14f, 60f, 160f })
            {
                Assert.That(SecondsToARescue(new OutdoorRescue(), true, kmh / 3.6f, true, 0f), Is.InRange(2.5f, 4f), $"{kmh} km/h");
                Assert.That(SecondsToARescue(new OutdoorRescue(), true, kmh / 3.6f, false, 0.1f), Is.InRange(2.5f, 4f), $"{kmh} km/h, creeping");
            }
            Assert.That(SecondsToARescue(new OutdoorRescue(), true, 0.2f, true, 0f), Is.InRange(2.5f, 4f), "hardly any speed, but pushing on something");
        }

        [Test]
        public void StandingStillOnPurpose_IsLeftAlone()
        {
            Assert.AreEqual(-1f, SecondsToARescue(new OutdoorRescue(), true, 0f, false, 0f, 120f), "level ground, no speed");
            Assert.AreEqual(-1f, SecondsToARescue(new OutdoorRescue(), false, 20f, true, 0f, 120f), "braking, down, indoors, on a rail");
        }

        [Test]
        public void SlowRiding_IsNoReason()
        {
            foreach (float ms in new[] { 0.6f, 1f, 3f, 30f }) Assert.AreEqual(-1f, SecondsToARescue(new OutdoorRescue(), true, ms, false, ms, 60f), $"{ms} m/s");
            Assert.AreEqual(-1f, SecondsToARescue(new OutdoorRescue(), true, 3f, true, 1f, 60f), "sliding along a wall");
        }

        [Test]
        public void BrakingForAMoment_StartsTheCountAgain()
        {
            var watch = new OutdoorRescue();
            for (float t = 0f; t < 2.5f; t += Dt) Assert.IsFalse(watch.Tick(true, 0f, 0f, 10f, true, Dt));
            watch.Tick(false, 0f, 0f, 10f, true, Dt);
            for (float t = 0f; t < 2.5f; t += Dt) Assert.IsFalse(watch.Tick(true, 0f, 0f, 10f, true, Dt));
            Assert.IsFalse(watch.Tick(true, 0f, 0f, 10f, true, 0f), "nor does paused time count");
        }

        [Test]
        public void ToAndFroInTheSamePocket_IsHeldToo()
        {
            var watch = new OutdoorRescue();
            float when = -1f;
            for (float t = 0f; t < 20f && when < 0f; t += Dt)
            {
                if (watch.Tick(true, 1.4f * (float)Math.Sin(3 * t), 0f, 4f, false, Dt)) when = t;
            }
            Assert.That(when, Is.InRange(8f, 13f));
        }

        [Test]
        public void HeldAgainSoonAfter_GoesFurther()
        {
            var watch = new OutdoorRescue();
            Assert.IsFalse(watch.Again);
            watch.Rescued();
            Assert.IsTrue(watch.Again);
            SecondsToARescue(watch, true, 5f, false, 5f, OutdoorRescue.AgainSeconds + 1f);
            Assert.IsFalse(watch.Again, "a while of riding later it is a new matter");
        }

        [Test]
        public void AMoveOfTheWorld_IsNoMoveOfTheRider()
        {
            var watch = new OutdoorRescue();
            float z = 4400f;
            int shifts = 0;
            for (float t = 0f; t < 6f; t += Dt)
            {
                if (t > 2f && shifts == 0)
                {
                    shifts++;
                    z -= 4096f;
                    watch.Shift(0f, -4096f);
                }
                if (!watch.Tick(true, 0f, z, 10f, true, Dt)) continue;
                Assert.Less(t, 3.2f);
                return;
            }
            Assert.Fail("never rescued");
        }

        [Test]
        public void TheSpots_AreAllDownhill_NearestRowFirst_OnBothSides()
        {
            float last = 0f, least = 0f, most = 0f;
            for (int i = 0; i < OutdoorRescue.SpotCount; i++)
            {
                OutdoorRescue.Spot(i, out float dx, out float dz);
                Assert.Greater(dz, 0f);
                Assert.GreaterOrEqual(dz, last);
                last = dz;
                least = Math.Min(least, dx);
                most = Math.Max(most, dx);
            }
            Assert.AreEqual(most, -least, 1e-4f);
            Assert.Greater(last, OutdoorRescue.FurtherMetres * 2, "there is a further to go to");
        }

        #endregion
    }
}
