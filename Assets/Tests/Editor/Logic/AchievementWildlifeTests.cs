using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Progression;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The animals' achievements, fed sequences of wildlife news the way AchievementManager feeds
    /// them: tag a bear, tag five over any number of runs, flush 25 flocks, find a hidden fox.
    /// </summary>
    [TestFixture]
    public class AchievementWildlifeTests
    {
        /// <summary>Keeps achievements the way AchievementManager does: unlock once, cumulative ones at their target.</summary>
        private sealed class Keeper : IAchievementKeeper
        {
            private static readonly Dictionary<AchievementId, float> Targets = new Dictionary<AchievementId, float>
            {
                { AchievementId.BearTracker, WildlifeAchievements.BearsForTracker },
                { AchievementId.Birdwatcher, WildlifeAchievements.FlocksForBirdwatcher },
                { AchievementId.WildlifeSpotter, WildlifeAchievements.KindsForSpotter }
            };

            public readonly List<AchievementId> Unlocked = new List<AchievementId>();
            public readonly Dictionary<AchievementId, float> Progress = new Dictionary<AchievementId, float>();

            public bool TryUnlock(AchievementId id)
            {
                if (Unlocked.Contains(id)) return false;
                Unlocked.Add(id);
                return true;
            }

            public void UpdateProgress(AchievementId id, float currentValue)
            {
                Assert.IsTrue(Targets.ContainsKey(id), id + " is not cumulative");
                if (Unlocked.Contains(id)) return;
                Progress[id] = currentValue;
                if (currentValue >= Targets[id]) TryUnlock(id);
            }
        }

        private Keeper _keeper;
        private int _bears;
        private int _flocks;

        [SetUp]
        public void SetUp()
        {
            _keeper = new Keeper();
            _bears = 0;
            _flocks = 0;
        }

        private bool Hear(WildlifeMoment moment, bool wasHidden = false)
        {
            return WildlifeAchievements.Count(moment, wasHidden, ref _bears, ref _flocks, _keeper);
        }

        /// <summary>A chase from start to end: it appears, trips once, and is tagged or gets away.</summary>
        private void Chase(bool tagged)
        {
            Hear(WildlifeMoment.BearAppeared);
            Hear(WildlifeMoment.BearStumbled);
            Hear(tagged ? WildlifeMoment.BearTagged : WildlifeMoment.BearGotAway);
        }

        [Test]
        public void Ids_AreAppendedAfterTheEasterEgg()
        {
            // Saved as numbers: the old ones keep theirs
            Assert.AreEqual(0, (int)AchievementId.FirstRun);
            Assert.AreEqual(13, (int)AchievementId.CloseCall);
            Assert.AreEqual(16, (int)AchievementId.GetMeOff);
            Assert.AreEqual(17, (int)AchievementId.BearTag);
            Assert.AreEqual(18, (int)AchievementId.BearTracker);
            Assert.AreEqual(19, (int)AchievementId.Birdwatcher);
            Assert.AreEqual(20, (int)AchievementId.FoxSpotter);
            Assert.AreEqual(21, (int)AchievementId.HostileTakeover);
            Assert.AreEqual(22, (int)AchievementId.EscapeArtist);
            Assert.AreEqual(23, (int)AchievementId.SlalomAce);
            Assert.AreEqual(24, (int)AchievementId.SkiPatrol);
            Assert.AreEqual(25, (int)AchievementId.CurlingWin);
            Assert.AreEqual(26, (int)AchievementId.SnowBike);
            Assert.AreEqual(27, (int)AchievementId.WholeRail);
            Assert.AreEqual(28, (int)AchievementId.NotWaldo);
            Assert.AreEqual(29, (int)AchievementId.SnowGauntlet);
            Assert.AreEqual(30, (int)AchievementId.GoneFishing);
            Assert.AreEqual(31, (int)AchievementId.Bullseye);
            Assert.AreEqual(32, (int)AchievementId.HouseChampion);
            Assert.AreEqual(33, (int)AchievementId.UnderTheIce);
            Assert.AreEqual(34, (int)AchievementId.SecondRail);
            Assert.AreEqual(35, (int)AchievementId.Score100K);
            Assert.AreEqual(36, (int)AchievementId.Score500K);
            Assert.AreEqual(37, (int)AchievementId.Score1M);
            Assert.AreEqual(38, (int)AchievementId.WildlifeSpotter);
            Assert.AreEqual(39, Enum.GetValues(typeof(AchievementId)).Length);
        }

        [Test]
        public void EveryKindSeen_UnlocksWildlifeSpotter_AndSevenDoNot()
        {
            WildlifeAchievements.CountKinds(0, _keeper);
            Assert.IsEmpty(_keeper.Progress, "nothing seen, nothing said");

            WildlifeAchievements.CountKinds(SpottingRules.All & ~(1 << (int)AnimalKind.Moose), _keeper);
            Assert.AreEqual(7f, _keeper.Progress[AchievementId.WildlifeSpotter]);
            Assert.IsEmpty(_keeper.Unlocked);

            WildlifeAchievements.CountKinds(SpottingRules.All, _keeper);
            WildlifeAchievements.CountKinds(SpottingRules.All, _keeper);
            CollectionAssert.AreEqual(new[] { AchievementId.WildlifeSpotter }, _keeper.Unlocked);
        }

        [Test]
        public void AChaseThatGetsAway_UnlocksNothing()
        {
            Chase(false);
            Assert.IsEmpty(_keeper.Unlocked);
            Assert.AreEqual(0, _bears);
        }

        [Test]
        public void TheFirstTag_UnlocksBearTag_AndStartsTheCount()
        {
            Chase(true);
            CollectionAssert.AreEqual(new[] { AchievementId.BearTag }, _keeper.Unlocked);
            Assert.AreEqual(1, _bears);
            Assert.AreEqual(1f, _keeper.Progress[AchievementId.BearTracker]);
        }

        [Test]
        public void FiveTags_OverSeveralRuns_UnlockBearTracker()
        {
            // The count is a lifetime one: runs come and go, and some chases get away
            for (int run = 0; run < 4; run++)
            {
                Chase(true);
                Chase(false);
                Assert.IsFalse(_keeper.Unlocked.Contains(AchievementId.BearTracker), "after " + (run + 1) + " tags");
            }
            Chase(true);

            Assert.AreEqual(WildlifeAchievements.BearsForTracker, _bears);
            Assert.IsTrue(_keeper.Unlocked.Contains(AchievementId.BearTracker));
            Assert.AreEqual(1, _keeper.Unlocked.FindAll(id => id == AchievementId.BearTag).Count, "BearTag once");
        }

        [Test]
        public void TwentyFiveFlocks_UnlockBirdwatcher()
        {
            for (int i = 1; i < WildlifeAchievements.FlocksForBirdwatcher; i++)
            {
                Assert.IsTrue(Hear(WildlifeMoment.FlockFlushed), "a flock changes the lifetime count");
            }
            Assert.IsFalse(_keeper.Unlocked.Contains(AchievementId.Birdwatcher), "24 flocks");

            Hear(WildlifeMoment.FlockFlushed);
            Assert.IsTrue(_keeper.Unlocked.Contains(AchievementId.Birdwatcher));
            Assert.AreEqual(25, _flocks);
        }

        [Test]
        public void OnlyAFoxFoundInHiding_UnlocksFoxSpotter()
        {
            // Seen, lay down, but bolted before it had blended in: it was in plain sight
            Hear(WildlifeMoment.FoxAlerted);
            Hear(WildlifeMoment.FoxBolted, false);
            Assert.IsEmpty(_keeper.Unlocked);

            // Hidden, then ridden up to (or hit): found
            Hear(WildlifeMoment.FoxAlerted);
            Hear(WildlifeMoment.FoxHidden);
            Assert.IsFalse(Hear(WildlifeMoment.FoxBolted, true), "a fox changes no lifetime count");
            CollectionAssert.AreEqual(new[] { AchievementId.FoxSpotter }, _keeper.Unlocked);
        }

        [Test]
        public void TheOtherNews_CountsForNothing()
        {
            foreach (WildlifeMoment moment in new[]
            {
                WildlifeMoment.HerdAlerted, WildlifeMoment.HerdScattered, WildlifeMoment.FoxAlerted, WildlifeMoment.FoxHidden,
                WildlifeMoment.BearAppeared, WildlifeMoment.BearStumbled, WildlifeMoment.BearGotAway
            })
            {
                Assert.IsFalse(Hear(moment, true), moment.ToString());
            }
            Assert.IsEmpty(_keeper.Unlocked);
            Assert.IsEmpty(_keeper.Progress);
            Assert.AreEqual(0, _bears);
            Assert.AreEqual(0, _flocks);
        }

        [Test]
        public void ACountFromAnOldSave_CarriesOn()
        {
            // Four tags saved in earlier runs: the next one is the fifth
            _bears = 4;
            _keeper.TryUnlock(AchievementId.BearTag);
            Chase(true);
            Assert.IsTrue(_keeper.Unlocked.Contains(AchievementId.BearTracker));
        }

        [Test]
        public void WithNoKeeper_TheCountsStillMove()
        {
            int bears = 0;
            int flocks = 0;
            Assert.IsTrue(WildlifeAchievements.Count(WildlifeMoment.BearTagged, false, ref bears, ref flocks, null));
            Assert.IsTrue(WildlifeAchievements.Count(WildlifeMoment.FlockFlushed, false, ref bears, ref flocks, null));
            Assert.IsFalse(WildlifeAchievements.Count(WildlifeMoment.FoxBolted, true, ref bears, ref flocks, null));
            Assert.AreEqual(1, bears);
            Assert.AreEqual(1, flocks);
        }
    }
}
