using System;
using NUnit.Framework;
using Shredsquatch.Modes;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Where the hurt skiers of a ski rescue wait and where they are brought, down ten laps of the course.</summary>
    [TestFixture]
    public class RescuePlanTests
    {
        private const int Legs = RescuePlan.UpperLegs + 10 * RescuePlan.LegsPerLap;

        [Test]
        public void Rescues_FollowEachOther_WithRoomBetween()
        {
            double last = 0.0;
            for (int i = 0; i < Legs; i++)
            {
                RescueLeg leg = RescuePlan.Leg(i);
                Assert.AreEqual(i, leg.Index);
                Assert.GreaterOrEqual(leg.PickupZ - last, 300.0, "leg " + i + " begins after the one before is over");
                Assert.That(leg.Length, Is.InRange(950.0, 2700.0), "leg " + i + " is worth the ride, and no more than two minutes of it");
                Assert.IsTrue(RescuePlan.MayWaitAt(leg.PickupZ), "leg " + i + " begins where somebody may lie");
                last = leg.DropZ;
            }
        }

        [Test]
        public void TheFirst_IsSoonUnderWay()
        {
            Assert.That(RescuePlan.Leg(0).PickupZ, Is.InRange(300.0, 700.0));
            Assert.AreEqual(RescuePlan.Leg(0).PickupZ, RescuePlan.Leg(-3).PickupZ, "there is none before it");
        }

        [Test]
        public void EveryThird_OnALap_IsBroughtToTheAlpineLodge()
        {
            for (int i = 0; i < Legs; i++)
            {
                RescueLeg leg = RescuePlan.Leg(i);
                Assert.AreEqual(i >= RescuePlan.UpperLegs && (i - RescuePlan.UpperLegs) % RescuePlan.LegsPerLap == 2, leg.AtAlpineLodge, "leg " + i);
                if (leg.AtAlpineLodge) Assert.AreEqual(CourseSection.Lodge, CourseMap.SectionAt(leg.DropZ));
            }
        }

        [Test]
        public void NobodyIsTowed_AcrossTheGlaciersCrevasses()
        {
            for (int i = 0; i < Legs; i++)
            {
                RescueLeg leg = RescuePlan.Leg(i);
                for (double z = leg.PickupZ; z < leg.DropZ; z += 20.0)
                {
                    if (CourseMap.SectionAt(z) != CourseSection.Glacier) continue;
                    Assert.IsTrue(RescuePlan.MayWaitAt(z), "leg " + i + " crosses the ice at " + z);
                }
            }
        }

        [Test]
        public void NobodyWaits_InTheLightShow_OrTheResort_NorIsTowedThroughEither()
        {
            foreach (CourseSection section in new[] { CourseSection.LightShow, CourseSection.Resort })
            {
                double start = CourseMap.SectionStart(section, 2), end = CourseMap.SectionEnd(section, 2);
                for (double z = start; z < end; z += 20.0) Assert.IsFalse(RescuePlan.MayWaitAt(z), section + " at " + (z - start));
                for (int i = 0; i < Legs; i++)
                {
                    RescueLeg leg = RescuePlan.Leg(i);
                    int cycle = Math.Max(0, CourseMap.CycleOf(leg.PickupZ));
                    Assert.IsFalse(leg.PickupZ < CourseMap.SectionEnd(section, cycle) && leg.DropZ > CourseMap.SectionStart(section, cycle), "leg " + i + ", " + section);
                }
            }
        }

        [Test]
        public void AMissedSkier_WaitsFurtherOn_UntilTooLittleIsLeft()
        {
            RescueLeg leg = RescuePlan.Leg(0);
            Assert.IsTrue(RescuePlan.TryAgain(in leg, leg.PickupZ, out double again));
            Assert.AreEqual(leg.PickupZ + RescuePlan.AgainAfter, again);
            Assert.IsFalse(RescuePlan.TryAgain(in leg, again, out _), "the tow would be over at once");
            for (int i = 0; i < Legs; i++)
            {
                leg = RescuePlan.Leg(i);
                for (double z = leg.PickupZ; z < leg.DropZ; z += 50.0)
                {
                    if (!RescuePlan.TryAgain(in leg, z, out again)) continue;
                    Assert.GreaterOrEqual(leg.DropZ - again, RescuePlan.ShortestTow);
                    Assert.IsTrue(RescuePlan.MayWaitAt(again));
                }
            }
        }

        [Test]
        public void Spots_LieBesideTheRidersLine_TheNearSideFirst()
        {
            for (int side = -1; side <= 1; side += 2)
            {
                RescuePlan.Spot(0, side, out float first, out float along);
                Assert.AreEqual(side, Math.Sign(first));
                Assert.AreEqual(0f, along);
                RescuePlan.Spot(1, side, out float second, out _);
                Assert.AreEqual(-first, second, "then as far to the other side");
                for (int i = 0; i < RescuePlan.Spots; i++)
                {
                    RescuePlan.Spot(i, side, out float dx, out float dz);
                    Assert.That(Math.Abs(dx), Is.InRange(RescueRun.PickupReach + 1.0, 45.0), "never straight in the way, never out of reach");
                    Assert.LessOrEqual(Math.Abs(dz), RescuePlan.SpotReach);
                }
            }
        }
    }
}
