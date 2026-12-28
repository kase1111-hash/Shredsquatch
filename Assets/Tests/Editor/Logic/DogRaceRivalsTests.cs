using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The three rivals of a dogsled race, raced against riders of every pace: one who rides well can win and one who dawdles loses, the same race is
    /// always the same race, and no sled is ever in another or in the rider.
    /// </summary>
    [TestFixture]
    public class DogRaceRivalsTests
    {
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();
        private const double Frame = 0.1;

        private struct Race
        {
            public int[] Places;        // at the end of each lap
            public double[] Times;      // of each lap (s)
            public double Worst;        // the nearest two sleds came while in one another's track (m from runners to runners)
            public string Where;
            public double MostBack;     // metres any rival went backward
        }

        // A rider at one speed down the middle of the way, whose sled the rivals have to go round
        private static Race Ride(int seed, Difficulty difficulty, double kmh, int laps, double from = 0)
        {
            var rivals = new DogRaceRivals();
            var clock = new DogRaceClock();
            DogRacePlace place = DogRaceStart.At(seed, 0, 0);
            rivals.Begin(seed, Settings, 0, 0, difficulty);
            rivals.Go();
            double z = place.RowZ, x = place.RiderX, speed = 0, zEnd = DogRaceRules.LapZ(laps);
            clock.Begin(0, z);
            var race = new Race { Places = new int[laps], Times = new double[laps], Worst = double.MaxValue, Where = "" };
            double[] last = new double[3], off = new double[3];
            while (z < zEnd + 1 && clock.RaceSeconds < 3 * 3600)
            {
                speed = Math.Min(kmh, speed + 2.2 * 3.6 * Frame);
                DogRaceLine.TryAt(seed, Settings, 0, z, 0, out double way, out double slope);
                z += DogRaceRules.CourseSpeed(speed, slope, z) * Frame;
                way = DogRaceLine.XAt(seed, Settings, 0, z);
                x += Math.Max(-2 * Frame, Math.Min(2 * Frame, way - x)) + slope * DogRaceRules.CourseSpeed(speed, slope, z) * Frame;
                rivals.Step(Frame, x, z, speed);
                for (int i = 0; i < 3; i++) off[i] = rivals[i].X - DogRaceLine.XAt(seed, Settings, 0, rivals[i].Z);
                for (int i = 0; i < 3; i++)
                {
                    race.MostBack = Math.Max(race.MostBack, last[i] - rivals[i].Z);
                    last[i] = rivals[i].Z;
                    for (int j = i + 1; j < 3; j++) Near(ref race, off[i] - off[j], rivals[i].Z - rivals[j].Z, i + " and " + j, z);
                }
                if (clock.Step(Frame, z, DogRaceRules.Place(z, rivals), out DogRaceNews news) && news.Moment == DogRaceMoment.Lap)
                {
                    race.Places[news.Lap - 1] = news.Place;
                    race.Times[news.Lap - 1] = news.Hundredths / 100.0;
                }
            }
            return race;
        }

        // Across is what they are apart beside the way: on a slope a team runs along it and not straight down
        private static void Near(ref Race race, double across, double down, string who, double z)
        {
            if (Math.Abs(across) >= 1.6 || Math.Abs(down) >= race.Worst) return;
            race.Worst = Math.Abs(down);
            CourseSpan at = CourseMap.SpanAt(z);
            race.Where = who + " in " + at.Section + " at " + (z - at.Start).ToString("0");
        }

        private static void NobodyIsInAnybody(Race race, string who)
        {
            Assert.Greater(race.Worst, DogRaceRivals.TeamLength, who + ": " + race.Where);
            Assert.AreEqual(0, race.MostBack, who + " rode backward");
        }

        [Test]
        public void OnNormal_ASteadyRider_FightsForTheFirstPlaces_AndASlowOne_ComesLast()
        {
            int firsts = 0, seconds = 0;
            for (int k = 0; k < 4; k++)
            {
                Race steady = Ride(42 + 977 * k, Difficulty.Normal, 62, 1), slow = Ride(42 + 977 * k, Difficulty.Normal, 50, 1);
                Assert.LessOrEqual(steady.Places[0], 2, "seed " + k);
                if (steady.Places[0] == 1) firsts++; else seconds++;
                Assert.AreEqual(4, slow.Places[0], "seed " + k);
                NobodyIsInAnybody(steady, "62 on seed " + k);
                NobodyIsInAnybody(slow, "50 on seed " + k);
                Assert.AreEqual(15.8 * 60, steady.Times[0], 45, "a lap at 62 is some sixteen minutes");
            }
            Assert.Greater(firsts, 0, "it can be won");
            Assert.Greater(seconds, 0, "...and not without trying");
        }

        [Test]
        public void EveryDifficulty_CanBeWon_AndLost()
        {
            Assert.AreEqual(1, Ride(42, Difficulty.Easy, 56, 1).Places[0]);
            Assert.Greater(Ride(42, Difficulty.Easy, 46, 1).Places[0], 2);
            Assert.AreEqual(1, Ride(42, Difficulty.Hard, 70, 1).Places[0]);
            Assert.Greater(Ride(42, Difficulty.Hard, 58, 1).Places[0], 2);
            Assert.AreEqual(1, Ride(42, Difficulty.Extreme, 76, 1).Places[0]);
            Assert.Greater(Ride(42, Difficulty.Extreme, 64, 1).Places[0], 2);
        }

        [Test]
        public void TheRivals_AreQuickerWithEveryLap()
        {
            Race race = Ride(42, Difficulty.Normal, 59, 3);
            Assert.Less(race.Places[0], 4);
            Assert.GreaterOrEqual(race.Places[2], race.Places[0], string.Join(",", race.Places));
            NobodyIsInAnybody(race, "three laps");
        }

        [Test]
        public void TheSameRace_IsTheSameRace_AndMostRivalsSlipNowAndThen()
        {
            var one = new DogRaceRivals();
            var two = new DogRaceRivals();
            var kinds = new bool[4];
            two.Begin(7, Settings, 1, 2, Difficulty.Easy);
            for (int i = 0; i < 2; i++) (i == 0 ? one : two).Begin(42, Settings, 0, 0, Difficulty.Easy);
            one.Step(1, 0, IceRiverLayout.Start(0), 0);
            Assert.AreEqual(IceRiverLayout.Start(0) + DogRaceStart.RowV, one[0].Z, "nobody goes before the start");
            one.Go();
            two.Go();
            double z = IceRiverLayout.Start(0) + 20;
            for (int frame = 0; frame < 9000; frame++)
            {
                z += 1.5;
                one.Step(0.1, 0, z, 54);
                two.Step(0.1, 0, z, 54);
                for (int i = 0; i < 3; i++)
                {
                    Assert.AreEqual(one[i].Z, two[i].Z);
                    Assert.AreEqual(one[i].X, two[i].X);
                    Assert.LessOrEqual(one[i].Kmh, DogRaceLine.TopKmh + 0.01);
                    kinds[(int)one[i].Slip] = true;
                }
            }
            Assert.IsTrue(kinds[1] || kinds[2] || kinds[3], "nobody made a mistake on a whole lap");
        }

        [Test]
        public void ARiderInTheirWay_IsNeverRiddenThrough_AndIsGoneRound()
        {
            // Stopped in each of the columns, in open country and where the way is narrow; and dawdling from side to side
            foreach (double ahead in new[] { 700.0, 4200, 6200, 9900 })
            {
                for (int column = -1; column <= 1; column++) Past(ahead, column, 0);
            }
            Past(700, 0, 14);
            Past(9900, 1, 14);
        }

        private static void Past(double ahead, int column, double kmh)
        {
            var rivals = new DogRaceRivals();
            rivals.Begin(42, Settings, 0, 0, Difficulty.Normal);
            rivals.Go();
            double z = IceRiverLayout.Start(0) + ahead, end = z + 500, off = 0;
            for (int frame = 0; frame < 15000; frame++)
            {
                double step = kmh / 3.6 * 0.1;
                z += step;
                // A sled that weaves, but never sideways into one beside it
                double to = DogRaceLine.XAt(42, Settings, 0, z, column) + (kmh > 0 ? 3 * Math.Sin(frame * 0.02) : 0);
                bool beside = false;
                for (int i = 0; i < 3; i++) beside |= Math.Abs(rivals[i].Z - z) < 16;
                double x = beside && kmh > 0 ? DogRaceLine.XAt(42, Settings, 0, z, column) + off : to;
                off = x - DogRaceLine.XAt(42, Settings, 0, z, column);
                rivals.Step(0.1, x, z, kmh);
                int through = 0;
                for (int i = 0; i < 3; i++)
                {
                    DogRaceRival rival = rivals[i];
                    double down = z - rival.Z, across = rival.X - DogRaceLine.XAt(42, Settings, 0, rival.Z) - (x - DogRaceLine.XAt(42, Settings, 0, z));
                    if (Math.Abs(across) < 1.6) Assert.IsFalse(down > -2 && down < DogRaceRivals.TeamLength, $"rival {i} is in a rider {ahead} m on in column {column}: {down:0.0} m, {across:0.0} m");
                    if (rival.Z > Math.Max(end, z + 100)) through++;
                }
                if (through == 3) return;
            }
            Assert.Fail($"somebody is still held up {ahead} m on in column {column}");
        }

        [Test]
        public void ARace_AllocatesNothing()
        {
            var rivals = new DogRaceRivals();
            for (int turn = 0; turn < 2; turn++)
            {
                rivals.Begin(42, Settings, 0, 0, Difficulty.Normal);
                rivals.Go();
                double z = IceRiverLayout.Start(0) + 20;
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int frame = 0; frame < 6000; frame++) rivals.Step(0.1, 0, z += 1.6, 58);
                long used = GC.GetAllocatedBytesForCurrentThread() - before;
                if (turn == 1) Assert.AreEqual(0, used);
            }
        }

        [Test]
        public void ThePlaces_AreByWhoeverIsFurtherDown()
        {
            var rivals = new DogRaceRivals();
            rivals.Begin(42, Settings, 0, 0, Difficulty.Normal);
            double row = rivals[0].Z;
            Assert.AreEqual(1, DogRaceRules.Place(row, rivals), "level is not behind");
            Assert.AreEqual(4, DogRaceRules.Place(row - 1, rivals));
            Assert.AreEqual(1, DogRaceRules.Place(row + 1, rivals));
            rivals.Go();
            for (int i = 0; i < 1200; i++) rivals.Step(0.1, 0, row, 0);
            int nearest = DogRaceText.Nearest(row, rivals), most = 0;
            for (int i = 0; i < 3; i++) if (rivals[i].Z > rivals[most].Z) most = i;
            Assert.AreEqual(2, DogRaceRules.Place(rivals[most].Z, rivals) + 1);
            for (int i = 0; i < 3; i++) Assert.LessOrEqual(rivals[nearest].Z, rivals[i].Z);
        }
    }
}
