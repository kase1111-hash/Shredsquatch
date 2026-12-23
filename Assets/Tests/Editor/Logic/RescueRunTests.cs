using System;
using NUnit.Framework;
using Shredsquatch.Modes;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The rules of a ski rescue, ridden in steps: the pickup, the tow, the drop, the wreck, the miss and the score.</summary>
    [TestFixture]
    public class RescueRunTests
    {
        private RescueRun _run;
        private double _x, _z;

        [SetUp]
        public void SetUp()
        {
            _run = new RescueRun();
            _x = _z = 0.0;
        }

        private RescueMoment Ride(double x, double z)
        {
            RescueMoment moment = _run.Step(_x, _z, x, z);
            _x = x;
            _z = z;
            return moment;
        }

        // Down to where the skier can be put up, and there they are, side metres off the line
        private void PutUp(double side)
        {
            Ride(0.0, _run.WantedZ - 300.0);
            Assert.IsTrue(_run.WantsSpot);
            Assert.AreEqual(RescueMoment.Placed, _run.SiteAt(side, _run.WantedZ));
            Assert.IsFalse(_run.WantsSpot);
        }

        private void PickUp()
        {
            PutUp(5.0);
            Ride(0.0, _run.SiteZ - 20.0);
            Assert.AreEqual(RescueMoment.PickedUp, Ride(0.0, _run.SiteZ + 1.0));
        }

        [Test]
        public void ASkier_IsGivenASpot_OnlyOnceNear()
        {
            Assert.IsFalse(_run.WantsSpot && _run.WantedZ > RescueRun.PlaceWithin);
            Ride(0.0, _run.WantedZ - RescueRun.PlaceWithin - 5.0);
            Assert.IsFalse(_run.WantsSpot);
            Assert.AreEqual(RescueRun.PlaceWithin + 5.0, _run.MetresToSkier, 1e-6, "the metres count down all the same");
            Ride(0.0, _run.WantedZ - RescueRun.PlaceWithin + 5.0);
            Assert.IsTrue(_run.WantsSpot);
        }

        [Test]
        public void RidingBy_WithinSixMetres_HooksTheSledOn()
        {
            PutUp(RescueRun.PickupReach - 0.1);
            Assert.AreEqual(RescueMoment.None, Ride(0.0, _run.SiteZ - 7.0));
            Assert.AreEqual(RescueMoment.PickedUp, Ride(0.0, _run.SiteZ));
            Assert.AreEqual(RescueState.Towing, _run.State);
            Assert.AreEqual(_run.Leg.DropZ - _z, _run.MetresToGo, 1e-6);
        }

        [Test]
        public void At180KmH_OnATenFramePhone_NobodyIsRiddenPast()
        {
            // 50 m/s, 5 m a frame, and no frame lands level with the skier
            PutUp(5.9);
            Ride(0.0, _run.SiteZ - 52.5);
            RescueMoment moment = RescueMoment.None;
            for (int i = 0; i < 30 && moment == RescueMoment.None; i++) moment = Ride(0.0, _z + 5.0);
            Assert.AreEqual(RescueMoment.PickedUp, moment);
        }

        [Test]
        public void FurtherOff_IsAMiss_AndTheSameSkierWaitsFurtherOn()
        {
            PutUp(RescueRun.PickupReach + 0.5);
            double site = _run.SiteZ;
            int leg = _run.Leg.Index;
            Assert.AreEqual(RescueMoment.None, Ride(0.0, site + 5.0));
            Assert.AreEqual(RescueMoment.Missed, Ride(0.0, site + RescueRun.MissedAfter + 1.0));
            Assert.IsTrue(_run.SameSkier);
            Assert.IsFalse(_run.Placed);
            Assert.AreEqual(leg, _run.Leg.Index);
            Assert.AreEqual(site + RescuePlan.AgainAfter, _run.WantedZ, 1e-6);

            // Missed again: too little of that tow is left, and it is on to the next
            PutUp(20.0);
            Ride(0.0, _run.SiteZ);
            Assert.AreEqual(RescueMoment.Missed, Ride(0.0, _run.SiteZ + RescueRun.MissedAfter + 1.0));
            Assert.IsFalse(_run.SameSkier);
            Assert.AreEqual(leg + 1, _run.Leg.Index);
        }

        [Test]
        public void TheDropLine_ReachesRightAcrossTheHill()
        {
            PickUp();
            double drop = _run.Leg.DropZ;
            Assert.AreEqual(RescueMoment.None, Ride(-400.0, drop - 1.0));
            Assert.AreEqual(1.0, _run.MetresToGo, 1e-6);
            Assert.AreEqual(RescueMoment.Delivered, Ride(-400.0, drop + 0.5));
            Assert.AreEqual(1, _run.Delivered);
            Assert.AreEqual(1, _run.Leg.Index);
            Assert.AreEqual(RescueState.Searching, _run.State);
            Assert.AreEqual(0.0, _run.MetresToGo);
        }

        [Test]
        public void AWreckWithNobodyOnTheSled_CostsNothing()
        {
            Assert.AreEqual(RescueMoment.None, _run.Wreck(100.0));
            Assert.AreEqual(RescueState.Searching, _run.State);
            PutUp(5.0);
            Assert.AreEqual(RescueMoment.None, _run.Wreck(_z));
            Assert.IsTrue(_run.Placed, "they wait");
        }

        [Test]
        public void AWreckOnTheWay_EndsIt_AsFarShortAsItWas()
        {
            PickUp();
            double drop = _run.Leg.DropZ;
            Ride(3.0, drop - 340.0);
            Assert.AreEqual(RescueMoment.Hurt, _run.Wreck(drop - 340.0));
            Assert.AreEqual(RescueState.Hurt, _run.State);
            Assert.AreEqual(340.0, _run.MetresToGo, 1e-6);

            // The tumble slides on, over the line even: too late
            Assert.AreEqual(RescueMoment.None, Ride(3.0, drop + 5.0));
            Assert.AreEqual(340.0, _run.MetresToGo, 1e-6);
            Assert.AreEqual(RescueMoment.None, _run.Wreck(drop - 5.0), "once");
        }

        [Test]
        public void TheScore_IsAThousandASkier_AndUpToAThousandForTheLast()
        {
            for (int i = 0; i < 3; i++)
            {
                PickUp();
                Ride(0.0, _run.Leg.DropZ + 1.0);
            }
            Assert.AreEqual(3000, _run.Score);

            PickUp();
            double from = _run.MetresToGo, drop = _run.Leg.DropZ;
            Assert.AreEqual(3000, _run.Score);
            double left = 0.17 * from;
            Ride(0.0, drop - left);
            _run.Wreck(drop - left);
            Assert.AreEqual(0.83, _run.TowShare, 1e-6);
            Assert.That(_run.Score, Is.InRange(3829, 3830));
        }

        [Test]
        public void ARiderMovedFarDown_FindsTheNextSkierAhead()
        {
            Ride(0.0, 20000.0);
            Assert.GreaterOrEqual(_run.WantedZ - 20000.0, RescueRun.TooLateToPlace);
            Assert.Less(_run.WantedZ - 20000.0, 4000.0);
            Assert.IsTrue(RescuePlan.MayWaitAt(_run.WantedZ));
        }

        [Test]
        public void WhereNoSpotIsFound_ThePlaceMovesOn()
        {
            double wanted = _run.WantedZ;
            Ride(0.0, wanted - RescueRun.TooLateToPlace + 1.0);
            Assert.AreEqual(wanted + RescuePlan.AgainAfter, _run.WantedZ, 1e-6);
            Assert.IsFalse(_run.Placed);
        }

        [Test]
        public void Reset_StartsAgainFromTheTop()
        {
            PickUp();
            Ride(0.0, _run.Leg.DropZ + 1.0);
            _run.Reset();
            Assert.AreEqual(0, _run.Delivered);
            Assert.AreEqual(0, _run.Score);
            Assert.AreEqual(0, _run.Leg.Index);
        }
    }
}
