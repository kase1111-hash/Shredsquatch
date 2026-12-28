using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A dogsled race that is cut off goes on where it was: the same lap, the same times, the same rivals in the same places. And what the race's
    /// way tells of itself while it is worked out: never less than before, and all of it only when it is so.
    /// </summary>
    [TestFixture]
    public class DogRaceKeptTests
    {
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();
        private const double Frame = 0.1;
        private const int Seed = 42;

        private sealed class Race
        {
            public readonly DogRaceClock Clock = new DogRaceClock();
            public readonly DogRaceRivals Rivals = new DogRaceRivals();
            public double Z;

            public void Begin()
            {
                Z = DogRaceStart.At(Seed, 0, 0).RowZ;
                Rivals.Begin(Seed, Settings, 0, 0, Difficulty.Normal);
                Clock.Begin(0, Z);
                Rivals.Go();
            }

            public void Ride(double seconds)
            {
                for (int i = 0; i < (int)Math.Round(seconds / Frame); i++)
                {
                    Z += 16 * Frame;
                    Rivals.Step(Frame, DogRaceLine.XAt(Seed, Settings, 0, Z), Z, 58);
                    Clock.Step(Frame, Z, DogRaceRules.Place(Z, Rivals), out _);
                }
            }
        }

        private static KeptRace Kept(Race race)
        {
            var kept = new KeptRace { On = true, Lane = 0 };
            race.Clock.Keep(kept);
            race.Rivals.Keep(kept);
            return kept;
        }

        [Test]
        public void ARaceCutOff_InItsFirstLapOrItsSecond_GoesOnTheSame()
        {
            foreach (double at in new[] { 100.0, 1400.0 })
            {
                var whole = new Race();
                whole.Begin();
                whole.Ride(at);
                KeptRace kept = Kept(whole);
                Assert.AreEqual(0, kept.Cycle, "the river it all began at");

                var again = new Race { Z = whole.Z };
                Assert.IsTrue(again.Clock.Restore(kept));
                Assert.IsTrue(again.Rivals.Restore(Seed, Settings, 0, Difficulty.Normal, kept));
                Assert.AreEqual(whole.Clock.Laps, again.Clock.Laps);
                Assert.AreEqual(at > 1000 ? 1 : 0, again.Clock.Laps, "laps");
                Assert.AreEqual(whole.Clock.RaceSeconds, again.Clock.RaceSeconds);
                Assert.AreEqual(whole.Clock.LapSeconds, again.Clock.LapSeconds);
                Assert.AreEqual(whole.Clock.BestLap, again.Clock.BestLap);
                Assert.AreEqual(whole.Clock.Coins, again.Clock.Coins);
                for (int i = 0; i < DogRaceRules.Rivals; i++)
                {
                    Assert.AreEqual(whole.Rivals[i].Z, again.Rivals[i].Z, 1e-9);
                    Assert.AreEqual(whole.Rivals[i].X, again.Rivals[i].X, 1e-6);
                    Assert.AreEqual(whole.Rivals[i].Kmh, again.Rivals[i].Kmh, 1e-9);
                }
                Assert.AreEqual(DogRaceRules.Place(whole.Z, whole.Rivals), DogRaceRules.Place(again.Z, again.Rivals));

                // And it is still the same race a minute on
                whole.Ride(60);
                again.Ride(60);
                Assert.AreEqual(whole.Clock.Laps, again.Clock.Laps);
                Assert.AreEqual(whole.Clock.RaceSeconds, again.Clock.RaceSeconds, 1e-6);
                for (int i = 0; i < DogRaceRules.Rivals; i++) Assert.AreEqual(whole.Rivals[i].Z, again.Rivals[i].Z, 25, "rival " + i);
            }
        }

        [Test]
        public void WhatMakesNoSense_IsNotGoneOnWith()
        {
            var race = new Race();
            race.Begin();
            race.Ride(60);
            Assert.IsTrue(new DogRaceClock().Restore(Kept(race)));
            Assert.IsFalse(new DogRaceClock().Restore(null));
            Assert.IsFalse(new DogRaceClock().Restore(new KeptRace()), "a run that was no race");
            Assert.IsFalse(new DogRaceClock().Restore(new KeptRace { On = true }), "from a page of another time");
            foreach (Action<KeptRace> spoil in new Action<KeptRace>[]
            {
                k => k.On = false, k => k.Laps = -1, k => k.Next = DogRaceRules.Splits, k => k.LapSeconds = double.NaN, k => k.Furthest = 0, k => k.Splits = null,
                k => k.Best = new double[1], k => k.RaceSeconds = -5, k => k.Cycle = -1
            })
            {
                KeptRace kept = Kept(race);
                spoil(kept);
                var clock = new DogRaceClock();
                clock.Begin(0, race.Z);
                Assert.IsFalse(clock.Restore(kept));
                Assert.AreEqual(0, clock.RaceSeconds, "nothing changed");
            }
            foreach (Action<KeptRace> spoil in new Action<KeptRace>[]
            {
                k => k.RivalZ = null, k => k.RivalZ[1] = 0, k => k.RivalOff[0] = double.PositiveInfinity, k => k.RivalKmh[2] = double.NaN, k => k.RivalSlipped = new int[2]
            })
            {
                KeptRace kept = Kept(race);
                spoil(kept);
                Assert.IsFalse(new DogRaceRivals().Restore(Seed, Settings, 0, Difficulty.Normal, kept));
            }
        }

        [Test]
        public void ARivalLeftFarBehind_IsBroughtUp_AndOneFarAhead_Waits()
        {
            var race = new Race();
            race.Begin();
            race.Ride(60);
            KeptRace kept = Kept(race);
            double furthest = DogRaceRivals.Furthest + 100, rider = kept.RivalZ[0] + 3 * DogRaceRules.LapLength;
            Assert.Less(furthest, DogRaceRules.LapLength, "never more laps than the way keeps");
            for (int i = 0; i < DogRaceRules.Rivals; i++)
            {
                double near = DogRaceRivals.InReach(i, kept.RivalZ[i], rider);
                Assert.That(rider - near, Is.InRange(DogRaceRivals.Furthest - 1e-6, furthest));
                if (i > 0) Assert.Greater(Math.Abs(near - DogRaceRivals.InReach(i - 1, kept.RivalZ[i - 1], rider)), DogRaceRivals.Behind);
                Assert.AreEqual(rider - 500, DogRaceRivals.InReach(i, rider - 500, rider), "one in reach stays where it is");
            }

            // Ahead of a rider who sits down at the gate, they stop before they are out of reach
            double z = IceRiverLayout.Start(0) + DogRaceStart.RowV;
            for (int i = 0; i < 60 * 25; i++) race.Rivals.Step(1, DogRaceLine.XAt(Seed, Settings, 0, z), z, 0);
            for (int i = 0; i < DogRaceRules.Rivals; i++)
            {
                Assert.That(race.Rivals[i].Z - z, Is.InRange(DogRaceRivals.Furthest - 1, furthest));
                Assert.Less(race.Rivals[i].Kmh, 1);
            }
        }

        [Test]
        public void TheRiversBank_IsKnownForGood()
        {
            for (int cycle = 0; cycle < 3; cycle++)
            {
                for (int lane = -1; lane <= 1; lane++)
                {
                    int side = DogRaceWay.SideOf(Seed, cycle, lane);
                    Assert.AreEqual(side, DogRaceLine.BankSide(Seed, cycle, lane));
                    Assert.AreEqual(side, DogRaceLine.BankSide(Seed, cycle, lane));
                    Assert.AreEqual(DogRaceWay.SideOf(Seed + 1, cycle, lane), DogRaceLine.BankSide(Seed + 1, cycle, lane), "another mountain's is its own");
                }
            }
        }

        [Test]
        public void ARivalRunInto_LosesSpeed_AndPicksItUpAgain()
        {
            var race = new Race();
            race.Begin();
            race.Ride(40);
            double was = race.Rivals[1].Kmh;
            race.Rivals.Bumped(1, 0.7);
            Assert.AreEqual(was * 0.7, race.Rivals[1].Kmh, 1e-9);
            race.Ride(10);
            Assert.Greater(race.Rivals[1].Kmh, was * 0.85);
        }

        [Test]
        public void TheWay_SaysHowMuchOfItIsKnown_AndNeverLessThanBefore()
        {
            // A mountain nobody else asks about
            const int seed = 770077;
            double z = DogRaceStart.At(seed, 0, 0).RowZ, share = 0;
            Assert.IsFalse(DogRaceLine.IsReady(seed, Settings, 0, z));
            Assert.AreEqual(0, DogRaceLine.ReadyShare(seed, Settings, 0, z), 1e-9);
            int steps = 0, moved = 0;
            while (!DogRaceLine.Prepare(seed, Settings, 0, z))
            {
                double now = DogRaceLine.ReadyShare(seed, Settings, 0, z);
                Assert.GreaterOrEqual(now, share);
                if (now > share + 1e-6) moved++;
                share = now;
                Assert.Less(++steps, 20000);
            }
            Assert.Greater(moved, 100, "a bar that moves, over " + steps + " steps");
            Assert.AreEqual(1, DogRaceLine.ReadyShare(seed, Settings, 0, z), 1e-9);
            Assert.IsTrue(DogRaceLine.IsReady(seed, Settings, 0, z));
            Assert.IsTrue(DogRaceLine.IsReady(seed, Settings, 0, z + 9000), "right down the lap");
            Assert.IsFalse(DogRaceLine.IsReady(seed, Settings, 0, 3000), "there is none up there");
            Assert.IsFalse(DogRaceLine.IsReady(seed, null, 0, z));
        }

        [Test]
        public void BareSnow_IsAnsweredAsAnyOther()
        {
            // The way's ground remembers squares with nothing in them: whatever a layout itself says stands there it must say too
            foreach (int seed in new[] { 42, 1055 })
            {
                int bare = 0, taken = 0;
                foreach (CourseSection section in new[] { CourseSection.TreeLine, CourseSection.Couloir, CourseSection.LightShow, CourseSection.Glacier, CourseSection.Lodge, CourseSection.Moguls })
                {
                    double start = CourseMap.SectionStart(section, 1);
                    var ground = new DogRaceGround(seed, Settings, 0);
                    for (int strip = DogRaceGround.StripOf(start) - 1; strip <= DogRaceGround.StripOf(start + 420); strip++) ground.Gather(strip, 1000);
                    var random = new Random(seed);
                    for (int i = 0; i < 2500; i++)
                    {
                        double x = random.NextDouble() * 200 - 100, z = start + 10 + random.NextDouble() * 380;
                        bool narrow = ground.Blocked(x, z, 1.5);
                        if (narrow) taken++;
                        else bare++;
                        if (section == CourseSection.TreeLine && CourseMap.NearestTree(seed, x, z, 4, _trees) < 1.8) Assert.IsTrue(narrow, $"a trunk, seed {seed} at {z - start:0}, {x:0.0}");
                        if (section == CourseSection.Glacier && GlacierLayout.NearCrevasse(seed, Settings, x, z, 1.5)) Assert.IsTrue(narrow, $"a crevasse, seed {seed} at {z - start:0}, {x:0.0}");
                        if (section == CourseSection.Lodge && LodgeLayout.BlocksRider(seed, Settings, x, z)) Assert.IsTrue(narrow, $"a wall, seed {seed} at {z - start:0}, {x:0.0}");
                        if (section == CourseSection.LightShow && LightShowLayout.BlocksRider(seed, Settings, x, z)) Assert.IsTrue(narrow, $"a light, seed {seed} at {z - start:0}, {x:0.0}");
                    }
                }
                Assert.Greater(bare, 1000);
                Assert.Greater(taken, 1000);
            }
        }

        private static readonly System.Collections.Generic.List<TreeLineTree> _trees = new System.Collections.Generic.List<TreeLineTree>();

        [Test]
        public void TheWoodByTheRiver_LeavesTheWay_AndTheCamp_Alone()
        {
            for (int k = 0; k < 8; k++)
            {
                int seed = 42 + 1013 * k, lane = k % 3 - 1;
                DogRacePlace place = DogRaceStart.At(seed, 0, lane);
                for (double u = DogRaceStart.GateInner; u <= DogRaceStart.CampOuter; u += 2)
                {
                    for (double v = 0; v <= DogRaceStart.CampV1 + 2; v += 3) Assert.IsFalse(IceRiverWood.NearTrunk(seed, Settings, place.Out(u), place.StartZ + v, 1), $"the camp, seed {seed}");
                }
                for (double v = 20; v < CourseMap.SectionStart(CourseSection.Lake, 0) - place.StartZ; v += 3)
                {
                    for (int column = DogRaceWay.FirstColumn; column <= DogRaceWay.LastColumn; column++)
                    {
                        double x = DogRaceLine.XAt(seed, Settings, lane, place.StartZ + v, column);
                        Assert.IsFalse(IceRiverWood.NearTrunk(seed, Settings, x, place.StartZ + v, 1.8), $"seed {seed}, column {column} at {v:0}");
                    }
                }
            }
        }

        [Test]
        public void OnlyTheGlacier_HasStrewnTreesToKeepOff()
        {
            double glacier = CourseMap.SectionStart(CourseSection.Glacier, 1);
            Assert.IsTrue(DogRaceLine.MayKeepClear(glacier - 500, 640));
            Assert.IsTrue(DogRaceLine.MayKeepClear(glacier + 100, 640));
            Assert.IsFalse(DogRaceLine.MayKeepClear(glacier - 2000, 640));
            Assert.IsFalse(DogRaceLine.MayKeepClear(DogRaceStart.At(Seed, 0, 0).RowZ, 640), "nor the start");
        }
    }
}
