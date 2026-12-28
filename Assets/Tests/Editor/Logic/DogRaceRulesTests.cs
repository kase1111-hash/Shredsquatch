using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Laps, splits, times, places and coins of a dogsled race.</summary>
    [TestFixture]
    public class DogRaceRulesTests
    {
        [Test]
        public void ALap_IsEverySectionOnce_FromRiverToRiver()
        {
            Assert.AreEqual(CourseSection.Lake, DogRaceRules.SplitAt(0));
            Assert.AreEqual(CourseSection.IceRiver, DogRaceRules.SplitAt(DogRaceRules.Splits - 1));
            double last = DogRaceRules.LapZ(1);
            for (int i = 0; i < DogRaceRules.Splits; i++)
            {
                double z = DogRaceRules.SplitZ(1, i);
                Assert.Greater(z, last);
                Assert.AreEqual(DogRaceRules.SplitAt(i), CourseMap.SectionAt(z + 1));
                Assert.IsNotEmpty(CourseMap.Title(DogRaceRules.SplitAt(i)));
                last = z;
            }
            Assert.AreEqual(DogRaceRules.LapZ(2), last, 1e-6);
            Assert.AreEqual(DogRaceRules.LapLength, DogRaceRules.LapZ(2) - DogRaceRules.LapZ(1), 1e-6);
        }

        [Test]
        public void TheClock_CountsLapsAndSplits_ToTheHundredth()
        {
            var clock = new DogRaceClock();
            double z = DogRaceRules.LapZ(0);
            clock.Begin(0, z);
            int splits = 0, laps = 0;
            double seconds = 0;
            // 20 m/s, then a quicker lap, then a slower one, in frames that never fall on a line
            foreach (double speed in new[] { 20.0, 25.0, 16.0 })
            {
                while (clock.Laps == laps)
                {
                    const double dt = 0.0173;
                    z += speed * dt;
                    seconds += dt;
                    if (!clock.Step(dt, z, laps + 1, out DogRaceNews news)) continue;
                    Assert.AreEqual(laps + 1, news.Lap);
                    if (news.Moment == DogRaceMoment.Split)
                    {
                        splits++;
                        Assert.AreEqual(laps > 0, news.Compared);
                        if (laps == 1) Assert.Less(news.Behind, 0);
                        if (laps == 2) Assert.Greater(news.Behind, 0);
                        continue;
                    }
                    Assert.AreEqual(DogRaceMoment.Lap, news.Moment);
                    Assert.AreEqual(CourseSection.IceRiver, news.Section);
                    Assert.AreEqual(DogRaceRules.LapLength / speed * 100, news.Hundredths, 3);
                    Assert.AreEqual(laps == 1, news.Best);
                    Assert.AreEqual(DogRaceRules.Coins(laps + 1), news.Coins);
                }
                laps++;
            }
            Assert.AreEqual(3, clock.Laps);
            Assert.AreEqual(4, clock.Lap);
            Assert.AreEqual(36, splits);
            Assert.AreEqual(DogRaceRules.LapLength / 25 * 100, clock.BestLap, 3);
            Assert.AreEqual(DogRaceRules.LapLength / 16 * 100, clock.LastLap, 3);
            Assert.AreEqual(3, clock.LastPlace);
            Assert.AreEqual(40 + 25 + 15, clock.Coins);
            Assert.AreEqual(seconds, clock.RaceSeconds, 1e-6);
            Assert.AreEqual(3, clock.Cycle);

            clock.Begin(3, DogRaceRules.LapZ(3));
            Assert.AreEqual(0, clock.Laps + clock.BestLap + clock.LastLap + clock.Coins + clock.LastPlace);
        }

        [Test]
        public void RidingBackUp_IsNoSecondLap_AndALongStepMissesNoLine()
        {
            var clock = new DogRaceClock();
            double lake = DogRaceRules.SplitZ(0, 0);
            clock.Begin(0, lake - 10);
            Assert.IsTrue(clock.Step(1, lake + 10, 1, out DogRaceNews news));
            Assert.AreEqual(CourseSection.Lake, news.Section);
            Assert.AreEqual(50, news.Hundredths, "crossed half way through the step");
            Assert.IsFalse(clock.Step(1, lake - 10, 1, out _));
            Assert.IsFalse(clock.Step(1, lake + 10, 1, out _));

            // Three sections in one step are three splits, one a call
            double far = DogRaceRules.SplitZ(0, 3) + 5;
            int told = 0;
            while (clock.Step(told == 0 ? 1 : 0, far, 1, out news))
            {
                Assert.AreEqual(DogRaceRules.SplitAt(++told), news.Section);
            }
            Assert.AreEqual(3, told);
            Assert.IsFalse(clock.Step(double.NaN, double.NaN, 1, out _));
        }

        [Test]
        public void AHigherPlace_PaysMore()
        {
            for (int place = 1; place < DogRaceRules.Sleds; place++) Assert.Greater(DogRaceRules.Coins(place), DogRaceRules.Coins(place + 1));
            Assert.AreEqual(40, DogRaceRules.Coins(1));
            Assert.Greater(DogRaceRules.Coins(4), 0, "everybody who comes round is paid");
            Assert.AreEqual(DogRaceRules.Coins(1), DogRaceRules.Coins(0));
            Assert.AreEqual(DogRaceRules.Coins(4), DogRaceRules.Coins(9));
        }

        [Test]
        public void TheRivals_AreQuickerOnEveryDifficulty_AndEveryLap()
        {
            for (int i = 1; i < Difficulties.Order.Length; i++)
            {
                DogRaceLevel before = DogRaceLevel.For(Difficulties.Order[i - 1]), after = DogRaceLevel.For(Difficulties.Order[i]);
                for (int lap = 0; lap < 9; lap++) Assert.Greater(after.PaceOn(lap), before.PaceOn(lap));
                Assert.Less(after.Slips, before.Slips);
                Assert.LessOrEqual(after.Wait, before.Wait);
            }
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                DogRaceLevel level = DogRaceLevel.For(difficulty);
                for (int lap = 1; lap <= DogRaceLevel.MostLaps; lap++) Assert.Greater(level.PaceOn(lap), level.PaceOn(lap - 1));
                Assert.AreEqual(level.PaceOn(DogRaceLevel.MostLaps), level.PaceOn(40), "and no further");
                Assert.Less(level.PaceOn(40), 1.4);
            }
        }

        [Test]
        public void ASledAcrossTheHill_ComesDownItSlower()
        {
            double lake = CourseMap.SectionStart(CourseSection.Lake, 0) + 600, couloir = CourseMap.SectionStart(CourseSection.Couloir, 0) + 600;
            Assert.AreEqual(20, DogRaceRules.CourseSpeed(72, 0, lake), 0.1);
            Assert.Less(DogRaceRules.CourseSpeed(72, 0, couloir), DogRaceRules.CourseSpeed(72, 0, lake));
            Assert.Less(DogRaceRules.CourseSpeed(72, 0.5, lake), DogRaceRules.CourseSpeed(72, 0, lake));
        }
    }
}
