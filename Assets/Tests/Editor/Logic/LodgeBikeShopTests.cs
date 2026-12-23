using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Npc;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The snow bike shop's place in the lodge's court: its mat lies on open floor before its windows, in
    /// reach of a rider at any speed, well away from the coffee's, with nothing and nobody on it.
    /// </summary>
    [TestFixture]
    public class LodgeBikeShopTests
    {
        private static IEnumerable<LodgePlan> Plans()
        {
            foreach (int seed in new[] { 42, 7, 90210, -31 })
            for (int cycle = 0; cycle < 3; cycle++) yield return new LodgePlan(seed, cycle, cycle - 1);
        }

        [Test]
        public void TheTwoMats_LieAcrossTheCourtFromEachOther()
        {
            foreach (LodgePlan plan in Plans())
            {
                plan.Mat(out double a0, out double a1);
                plan.BikeMat(out double b0, out double b1);
                Assert.Less(a0, a1);
                Assert.Less(b0, b1);
                Assert.AreEqual(-Math.Sign(a0 + a1), Math.Sign(b0 + b1), "one on either side");
                Assert.GreaterOrEqual(Math.Max(a0, b0) - Math.Min(a1, b1), 9.9, "room to ride between them");
                Assert.LessOrEqual(Math.Max(Math.Abs(b0), Math.Abs(b1)), LodgePlan.CourtHalf + 1e-9);
            }
        }

        [Test]
        public void TheMat_IsOnOpenFloor()
        {
            foreach (LodgePlan plan in Plans())
            {
                plan.BikeMat(out double x0, out double x1);
                foreach (LodgeSolid s in plan.Solids)
                {
                    if (s.Overhead) continue;
                    // The shop front itself stands along the mat's far edge
                    bool on = s.X1 > x0 + 0.5 && s.X0 < x1 - 0.5 && s.V1 > LodgePlan.BikeMatV0 && s.V0 < LodgePlan.BikeMatV1;
                    Assert.IsFalse(on, s.Kind + " stands on the mat");
                }
            }
        }

        [Test]
        public void TheMat_LiesBeforeItsOwnShop_AndIsLongEnoughToMeetAt110()
        {
            Assert.Less(LodgePlan.BikeMatV0, LodgePlan.BikeShopV1);
            Assert.Greater(LodgePlan.BikeMatV1, LodgePlan.BikeShopV0);
            // Half a second and more over it at top speed: no physics step can miss it
            Assert.Greater((LodgePlan.BikeMatV1 - LodgePlan.BikeMatV0) / (110 / 3.6), 0.5);
            // From the middle of the court it is a few metres across, with the whole court before it to steer in
            Assert.LessOrEqual(Math.Abs(LodgePlan.BikeMatInner), 6);
            Assert.GreaterOrEqual(LodgePlan.BikeMatV0 - LodgePlan.CourtV, 30);
        }

        [Test]
        public void SomebodyKeepsTheShop_AndNobodyStandsOnTheMat()
        {
            foreach (LodgePlan plan in Plans())
            {
                plan.BikeMat(out double x0, out double x1);
                bool keeper = false;
                var people = new List<PersonSpot>();
                LodgePeopleLayout.Spots(plan, people);
                foreach (PersonSpot person in people)
                {
                    double x = person.X - plan.CentreX, v = person.Z - plan.StartZ;
                    bool on = x > x0 && x < x1 && v > LodgePlan.BikeMatV0 && v < LodgePlan.BikeMatV1;
                    Assert.IsFalse(on, "somebody stands on the mat at " + x + ", " + v);
                    if (person.Activity == PersonActivity.Keeper && v > LodgePlan.BikeMatV1 && v < LodgePlan.BikeMatV1 + 5
                        && Math.Sign(x) == Math.Sign(x0 + x1)) keeper = true;
                }
                Assert.IsTrue(keeper, "the shopkeeper stands just past the mat");
            }
        }
    }
}
