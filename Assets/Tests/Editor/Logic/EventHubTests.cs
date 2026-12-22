using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Lifts;
using Shredsquatch.Sasquatch;
using Shredsquatch.Slalom;
using Shredsquatch.Town;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The four static event hubs (traffic, slalom, lifts, chase): news reaches every listener as
    /// raised, a listener that throws is skipped without stopping the others or the raiser, and a
    /// listener that unsubscribed hears nothing more. The enums' values are pinned: they are logged
    /// and compared across the workstreams.
    /// </summary>
    [TestFixture]
    public class EventHubTests
    {
        private static void Throws<T>(T news)
        {
            throw new InvalidOperationException("a broken listener");
        }

        [Test]
        public void Traffic_ReachesEveryListener_PastOneThatThrows()
        {
            var heard = new List<TrafficNews>();
            Action<TrafficNews> broken = Throws;
            Action<TrafficNews> listen = n => heard.Add(n);
            TrafficEvents.OnNews += broken;
            TrafficEvents.OnNews += listen;
            try
            {
                Assert.DoesNotThrow(() => TrafficEvents.Raise(new TrafficNews(TrafficMoment.PlowHop, 1500, 1f, 2f, 3f, true)));
                Assert.AreEqual(1, heard.Count);
                Assert.AreEqual(TrafficMoment.PlowHop, heard[0].Moment);
                Assert.AreEqual(1500, heard[0].Points);
                Assert.AreEqual(1f, heard[0].X);
                Assert.AreEqual(2f, heard[0].Y);
                Assert.AreEqual(3f, heard[0].Z);
                Assert.IsTrue(heard[0].IsPlow);
                Assert.IsFalse(new TrafficNews(TrafficMoment.Horn, 0, 0f, 0f, 0f).IsPlow, "a car unless said");
            }
            finally
            {
                TrafficEvents.OnNews -= broken;
                TrafficEvents.OnNews -= listen;
            }

            TrafficEvents.Raise(new TrafficNews(TrafficMoment.Horn, 0, 0f, 0f, 0f));
            Assert.AreEqual(1, heard.Count, "unsubscribed: nothing more");
        }

        [Test]
        public void Slalom_ReachesEveryListener_PastOneThatThrows()
        {
            var heard = new List<SlalomNews>();
            Action<SlalomNews> broken = Throws;
            Action<SlalomNews> listen = n => heard.Add(n);
            SlalomEvents.OnNews += broken;
            SlalomEvents.OnNews += listen;
            try
            {
                Assert.DoesNotThrow(() => SlalomEvents.Raise(new SlalomNews(SlalomMoment.Finished, 2, 9, 10, 10, 5000, 31.5f, true)));
                Assert.AreEqual(1, heard.Count);
                SlalomNews n = heard[0];
                Assert.AreEqual(SlalomMoment.Finished, n.Moment);
                Assert.AreEqual(2, n.CourseIndex);
                Assert.AreEqual(9, n.Gate);
                Assert.AreEqual(10, n.Gates);
                Assert.AreEqual(10, n.Streak);
                Assert.AreEqual(5000, n.Points);
                Assert.AreEqual(31.5f, n.Seconds);
                Assert.IsTrue(n.Clean);
            }
            finally
            {
                SlalomEvents.OnNews -= broken;
                SlalomEvents.OnNews -= listen;
            }

            SlalomEvents.Raise(new SlalomNews(SlalomMoment.Abandoned, 0, 0, 10, 0, 0, 0f, false));
            Assert.AreEqual(1, heard.Count, "unsubscribed: nothing more");
        }

        [Test]
        public void Lifts_ReachEveryListener_PastOneThatThrows()
        {
            var heard = new List<LiftNews>();
            Action<LiftNews> broken = Throws;
            Action<LiftNews> listen = n => heard.Add(n);
            LiftEvents.OnNews += broken;
            LiftEvents.OnNews += listen;
            try
            {
                Assert.DoesNotThrow(() => LiftEvents.Raise(new LiftNews(LiftMoment.CabinHop, 800, 4f, 5f, 6f)));
                Assert.AreEqual(1, heard.Count);
                Assert.AreEqual(LiftMoment.CabinHop, heard[0].Moment);
                Assert.AreEqual(800, heard[0].Points);
                Assert.AreEqual(4f, heard[0].X);
                Assert.AreEqual(5f, heard[0].Y);
                Assert.AreEqual(6f, heard[0].Z);
            }
            finally
            {
                LiftEvents.OnNews -= broken;
                LiftEvents.OnNews -= listen;
            }

            LiftEvents.Raise(new LiftNews(LiftMoment.KnockOff, 0, 0f, 0f, 0f));
            Assert.AreEqual(1, heard.Count, "unsubscribed: nothing more");
        }

        [Test]
        public void Chase_ReachesEveryListener_PastOneThatThrows()
        {
            var heard = new List<ChaseNews>();
            Action<ChaseNews> broken = Throws;
            Action<ChaseNews> listen = n => heard.Add(n);
            ChaseEvents.Happened += broken;
            ChaseEvents.Happened += listen;
            try
            {
                Assert.DoesNotThrow(() => ChaseEvents.Raise(new ChaseNews(ChaseMoment.Escaped, 2, 5000, 1000f, 1, 0)));
                Assert.AreEqual(1, heard.Count);
                ChaseNews n = heard[0];
                Assert.AreEqual(ChaseMoment.Escaped, n.Moment);
                Assert.AreEqual(2, n.Generation);
                Assert.AreEqual(5000, n.Points);
                Assert.AreEqual(1000f, n.Gap);
                Assert.AreEqual(1, n.Escapes);
                Assert.AreEqual(0, n.GiveUps);
            }
            finally
            {
                ChaseEvents.Happened -= broken;
                ChaseEvents.Happened -= listen;
            }

            ChaseEvents.Raise(new ChaseNews(ChaseMoment.Spawned, 3, 0, 600f, 1, 0));
            Assert.AreEqual(1, heard.Count, "unsubscribed: nothing more");
        }

        [Test]
        public void Raising_WithNoListeners_DoesNothing()
        {
            Assert.DoesNotThrow(() => TrafficEvents.Raise(new TrafficNews(TrafficMoment.TownEntered, 0, 0f, 0f, 0f)));
            Assert.DoesNotThrow(() => SlalomEvents.Raise(new SlalomNews(SlalomMoment.Entered, 0, 0, 10, 0, 0, 0f, false)));
            Assert.DoesNotThrow(() => LiftEvents.Raise(new LiftNews(LiftMoment.ChairHop, 0, 0f, 0f, 0f)));
            Assert.DoesNotThrow(() => ChaseEvents.Raise(new ChaseNews(ChaseMoment.None, 0, 0, 0f, 0, 0)));
        }

        [Test]
        public void TheMoments_KeepTheirValues()
        {
            Assert.AreEqual(new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, Values<TrafficMoment>());
            Assert.AreEqual(new[] { "Horn", "PlowScrape", "CarHop", "PlowHop", "CloseCall", "Knockdown", "TownEntered", "TownLeft" },
                Enum.GetNames(typeof(TrafficMoment)));
            Assert.AreEqual(new[] { "Entered", "GatePassed", "GateMissed", "Finished", "Abandoned" }, Enum.GetNames(typeof(SlalomMoment)));
            Assert.AreEqual(new[] { 0, 1, 2, 3, 4 }, Values<SlalomMoment>());
            Assert.AreEqual(new[] { "ChairHop", "CabinHop", "KnockOff" }, Enum.GetNames(typeof(LiftMoment)));
            Assert.AreEqual(new[] { 0, 1, 2 }, Values<LiftMoment>());
            Assert.AreEqual(new[] { "None", "Escaped", "GaveUp", "Respawned", "Spawned", "SteppedUp" }, Enum.GetNames(typeof(ChaseMoment)));
            Assert.AreEqual(new[] { 0, 1, 2, 3, 4, 5 }, Values<ChaseMoment>());
            Assert.AreEqual(new[] { "Waiting", "Hunting", "Gone" }, Enum.GetNames(typeof(ChasePhase)));
        }

        private static int[] Values<T>() where T : Enum
        {
            var values = (T[])Enum.GetValues(typeof(T));
            var ints = new int[values.Length];
            for (int i = 0; i < values.Length; i++) ints[i] = Convert.ToInt32(values[i]);
            return ints;
        }
    }
}
