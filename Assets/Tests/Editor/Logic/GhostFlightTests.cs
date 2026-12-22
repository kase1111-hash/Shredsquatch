using System;
using NUnit.Framework;
using Shredsquatch.Modes;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The ghost's height: on the snow, off jumps and edges, and through what stands in the way.</summary>
    [TestFixture]
    public class GhostFlightTests
    {
        private const double Frame = 1.0 / 60.0;

        [Test]
        public void Lip_ThrowsItAsHighAsARider_AndItComesDown()
        {
            var flight = new GhostFlight();
            flight.Step(10.0, 0.0, Frame);
            Assert.AreEqual(10.0, flight.Height);
            double jump = GhostFlight.JumpHeight(2.0, 1.0);
            Assert.AreEqual(3.0, jump);

            flight.Step(10.0, jump, Frame);
            Assert.IsTrue(flight.TookOff);
            Assert.IsFalse(flight.Grounded);
            double top = 0.0;
            int frames = 0;
            while (!flight.Grounded && frames++ < 600)
            {
                flight.Step(10.0, 0.0, Frame);
                Assert.IsFalse(flight.TookOff);
                top = Math.Max(top, flight.Height);
            }
            Assert.IsTrue(flight.Landed);
            Assert.AreEqual(13.0, top, 0.1);
            Assert.AreEqual(2.0 * Math.Sqrt(2.0 * 3.0 / 20.0), flight.AirTime, 0.05);
            flight.Step(10.0, 0.0, Frame);
            Assert.IsFalse(flight.Landed);
        }

        [Test]
        public void BiggestJump_StaysInTheView()
        {
            Assert.AreEqual(GhostFlight.MostJump, GhostFlight.JumpHeight(2.0, 6.5));
            Assert.AreEqual(2.0, GhostFlight.JumpHeight(2.0, -1.0));
        }

        [Test]
        public void Edge_ItFliesOff_AndFallsAsABodyDoes()
        {
            var flight = new GhostFlight();
            flight.Step(0.0, 0.0, Frame);
            for (int i = 0; i < 60; i++) flight.Step(0.0, 0.0, Frame);
            int frames = 0;
            do
            {
                double before = flight.Height;
                flight.Step(-12.0, 0.0, Frame);
                Assert.LessOrEqual(before - flight.Height, 0.45, "it dropped like a stone");
                frames++;
            }
            while (!flight.Grounded && frames < 600);
            Assert.AreEqual(-12.0, flight.Height);
            Assert.AreEqual(Math.Sqrt(2.0 * 12.0 / 20.0), frames * Frame, 0.12);
        }

        [Test]
        public void OrdinarySnow_ItNeverLeaves()
        {
            // 25 m/s down a rolling slope: swells 40 m long and half a metre high
            var flight = new GhostFlight();
            for (int i = 0; i < 1200; i++)
            {
                double z = i * Frame * 25.0;
                double floor = -0.25 * z + 0.25 * Math.Sin(z * 2.0 * Math.PI / 40.0);
                flight.Step(floor, 0.0, Frame);
                Assert.IsTrue(flight.Grounded, "at " + z);
                Assert.AreEqual(floor, flight.Drawn, 0.12, "at " + z);
            }
        }

        [Test]
        public void Deck_IsRidden_AndAWallIsNot()
        {
            Assert.AreEqual(5.6, GhostFlight.Floor(5.0, 4.0, true, 5.6));
            Assert.AreEqual(4.0, GhostFlight.Floor(5.0, 4.0, true, 9.0), "a roof far over it");
            Assert.AreEqual(4.0, GhostFlight.Floor(5.0, 4.0, false, 0.0));
            Assert.AreEqual(4.0, GhostFlight.Floor(5.0, 4.0, true, 3.0), "a floor under the snow");
        }

        [Test]
        public void KerbIsEasedOver_InTheDrawing()
        {
            var flight = new GhostFlight();
            for (int i = 0; i < 10; i++) flight.Step(0.0, 0.0, Frame);
            flight.Step(0.8, 0.0, Frame);
            Assert.AreEqual(0.8, flight.Height);
            Assert.Less(flight.Drawn, 0.2);
            for (int i = 0; i < 30; i++) flight.Step(0.8, 0.0, Frame);
            Assert.IsTrue(flight.Grounded);
            Assert.AreEqual(0.8, flight.Drawn, 0.02);
        }

        [Test]
        public void WorldMoves_AndItWithIt()
        {
            var flight = new GhostFlight();
            for (int i = 0; i < 10; i++) flight.Step(100.0, 0.0, Frame);
            flight.Shift(-90.0);
            flight.Step(10.0, 0.0, Frame);
            Assert.IsTrue(flight.Grounded);
            Assert.AreEqual(10.0, flight.Height);
            Assert.AreEqual(10.0, flight.Drawn, 1e-6);
        }

        [Test]
        public void Lips_AreMetOnTheWayOver_AndEdgedOverTo()
        {
            Assert.IsTrue(GhostRamps.Crosses(-0.3, 0.2, 0.0, 1.0, 2.0));
            Assert.IsFalse(GhostRamps.Crosses(-0.3, -0.1, 0.0, 1.0, 2.0));
            Assert.IsFalse(GhostRamps.Crosses(0.1, 0.5, 0.0, 1.0, 2.0));
            Assert.IsFalse(GhostRamps.Crosses(-0.3, 0.2, 0.0, 2.5, 2.0), "past the deck's side");
            Assert.IsTrue(GhostRamps.Crosses(-0.3, 0.2, 0.0, 40.0, 0.0));
            Assert.AreEqual(1.5, GhostRamps.Lure(1.5));
            Assert.AreEqual(0.0, GhostRamps.Lure(-6.0));
        }
    }
}
