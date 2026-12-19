using NUnit.Framework;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// An elk herd's mind: it grazes, watches the rider go by, scatters when the rider, the
    /// Sasquatch or a throw comes too close, and tells each of those once per herd.
    /// </summary>
    [TestFixture]
    public class ElkMindTests
    {
        private const float Dt = 0.1f;
        private const float Far = float.MaxValue;

        [Test]
        public void Ranges_AreTheDesignedOnes()
        {
            Assert.AreEqual(110f, ElkRules.WatchRange);
            Assert.AreEqual(32f, ElkRules.ScatterRange);
            Assert.AreEqual(70f, ElkRules.SasquatchRange);
            Assert.AreEqual(10f, ElkRules.NearMissRange);
            Assert.Less(ElkRules.ScatterRange, ElkRules.WatchRange, "they watch before they run");
            Assert.Greater(ElkRules.CalmRange, ElkRules.WatchRange, "they settle a little way past where they looked up");
            Assert.Less(ElkRules.WatchRange, WildlifeRules.DespawnDistance);
        }

        [Test]
        public void ANewHerd_Grazes()
        {
            var mind = new ElkMind();
            Assert.AreEqual(ElkState.Grazing, mind.State);
            Assert.IsFalse(mind.AlertTold);
            Assert.IsFalse(mind.ScatterTold);

            Assert.AreEqual(ElkNews.None, mind.Sense(Dt, ElkRules.WatchRange + 1f, Far));
            Assert.AreEqual(ElkState.Grazing, mind.State, "the rider is still too far off");
        }

        [Test]
        public void TheRiderWithinWatchRange_TheHerdWatches()
        {
            var mind = new ElkMind();
            Assert.AreEqual(ElkNews.Alerted, mind.Sense(Dt, ElkRules.WatchRange, Far));
            Assert.AreEqual(ElkState.Watching, mind.State);
            Assert.IsTrue(mind.AlertTold);

            Assert.AreEqual(ElkNews.None, mind.Sense(Dt, 60f, Far), "already watching");
            Assert.AreEqual(ElkState.Watching, mind.State);
        }

        [Test]
        public void JustOutsideScatterRange_TheHerdOnlyWatches()
        {
            var mind = new ElkMind();
            mind.Sense(Dt, ElkRules.ScatterRange + 0.5f, Far);
            Assert.AreEqual(ElkState.Watching, mind.State);
        }

        [Test]
        public void TheRiderWithinScatterRange_TheHerdScatters()
        {
            var mind = new ElkMind();
            mind.Sense(Dt, 80f, Far);
            Assert.AreEqual(ElkNews.Scattered, mind.Sense(Dt, ElkRules.ScatterRange, Far));
            Assert.AreEqual(ElkState.Fleeing, mind.State);
            Assert.IsTrue(mind.ScatterTold);
        }

        [Test]
        public void TheRiderArrivingInOneGo_ScattersWithoutWatchingFirst()
        {
            var mind = new ElkMind();
            Assert.AreEqual(ElkNews.Scattered, mind.Sense(Dt, 5f, Far));
            Assert.AreEqual(ElkState.Fleeing, mind.State);
            Assert.IsFalse(mind.AlertTold, "it never stood watching");
        }

        [Test]
        public void TheSasquatchClose_ScattersTheHerd()
        {
            var calm = new ElkMind();
            Assert.AreEqual(ElkNews.None, calm.Sense(Dt, 500f, ElkRules.SasquatchRange + 1f));
            Assert.AreEqual(ElkState.Grazing, calm.State, "the Sasquatch still too far");

            var mind = new ElkMind();
            Assert.AreEqual(ElkNews.Scattered, mind.Sense(Dt, 500f, ElkRules.SasquatchRange));
            Assert.AreEqual(ElkState.Fleeing, mind.State, "the rider far off, the Sasquatch close");
        }

        [Test]
        public void AThrow_ScattersTheHerd_Once()
        {
            var mind = new ElkMind();
            Assert.AreEqual(ElkNews.Scattered, mind.Startle());
            Assert.AreEqual(ElkState.Fleeing, mind.State);

            Assert.AreEqual(ElkNews.None, mind.Startle(), "a second hit on a running herd tells nothing new");
            Assert.AreEqual(ElkNews.None, mind.Sense(Dt, 10f, 10f));
            Assert.AreEqual(ElkState.Fleeing, mind.State);
        }

        [Test]
        public void AWatchingHerd_ScattersWhenHit()
        {
            var mind = new ElkMind();
            mind.Sense(Dt, 90f, Far);
            Assert.AreEqual(ElkNews.Scattered, mind.Startle());
            Assert.AreEqual(ElkState.Fleeing, mind.State);
        }

        [Test]
        public void NearMisses_CountWithinTenMetres()
        {
            Assert.IsTrue(ElkRules.IsNearMiss(0f));
            Assert.IsTrue(ElkRules.IsNearMiss(ElkRules.NearMissRange));
            Assert.IsFalse(ElkRules.IsNearMiss(ElkRules.NearMissRange + 0.01f));
        }

        [Test]
        public void AScatteredHerd_NeverSettles()
        {
            var mind = new ElkMind();
            mind.Startle();
            for (int i = 0; i < 200; i++) mind.Sense(Dt, 1000f, Far);
            Assert.AreEqual(ElkState.Fleeing, mind.State);
        }

        [Test]
        public void AWatchingHerd_GoesBackToGrazingOnceTheRiderIsWellPast()
        {
            var mind = new ElkMind();
            mind.Sense(Dt, 50f, Far);

            // Between the two ranges it keeps watching, however long
            for (int i = 0; i < 100; i++) mind.Sense(Dt, 0.5f * (ElkRules.WatchRange + ElkRules.CalmRange), Far);
            Assert.AreEqual(ElkState.Watching, mind.State);

            // Well past, it settles only after a while
            float waited = 0f;
            while (waited + Dt < ElkRules.CalmSeconds - 0.05f)
            {
                mind.Sense(Dt, ElkRules.CalmRange + 5f, Far);
                waited += Dt;
            }
            Assert.AreEqual(ElkState.Watching, mind.State, "not yet");

            for (int i = 0; i < 3; i++) mind.Sense(Dt, ElkRules.CalmRange + 5f, Far);
            Assert.AreEqual(ElkState.Grazing, mind.State);
        }

        [Test]
        public void TheRiderComingBack_DoesNotSettleTheHerd()
        {
            var mind = new ElkMind();
            mind.Sense(Dt, 50f, Far);
            for (int i = 0; i < 20; i++) mind.Sense(Dt, ElkRules.CalmRange + 5f, Far);
            mind.Sense(Dt, 100f, Far);
            for (int i = 0; i < 20; i++) mind.Sense(Dt, ElkRules.CalmRange + 5f, Far);
            Assert.AreEqual(ElkState.Watching, mind.State, "the calm starts over when the rider comes back");
        }

        [Test]
        public void HerdAlerted_IsToldOncePerHerd()
        {
            var mind = new ElkMind();
            Assert.AreEqual(ElkNews.Alerted, mind.Sense(Dt, 100f, Far));

            // Settle, then the rider comes by again
            for (int i = 0; i < 50; i++) mind.Sense(Dt, 400f, Far);
            Assert.AreEqual(ElkState.Grazing, mind.State);
            Assert.AreEqual(ElkNews.None, mind.Sense(Dt, 100f, Far));
            Assert.AreEqual(ElkState.Watching, mind.State, "they look up again...");
            Assert.IsTrue(mind.AlertTold, "...but it was told the first time");
        }

        [Test]
        public void AGoneHerd_IgnoresEverything()
        {
            var mind = new ElkMind();
            mind.Leave();
            Assert.AreEqual(ElkState.Gone, mind.State);
            Assert.AreEqual(ElkNews.None, mind.Sense(Dt, 1f, 1f));
            Assert.AreEqual(ElkNews.None, mind.Startle());
            Assert.AreEqual(ElkState.Gone, mind.State);
        }

        [Test]
        public void Reset_StartsANewHerd()
        {
            var mind = new ElkMind();
            mind.Sense(Dt, 100f, Far);
            mind.Startle();
            mind.Leave();

            mind.Reset();
            Assert.AreEqual(ElkState.Grazing, mind.State);
            Assert.IsFalse(mind.AlertTold);
            Assert.IsFalse(mind.ScatterTold);
            Assert.AreEqual(ElkNews.Alerted, mind.Sense(Dt, 100f, Far));
            Assert.AreEqual(ElkNews.Scattered, mind.Startle());
        }
    }
}
