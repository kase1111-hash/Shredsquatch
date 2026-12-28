using System;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>What a rider has just crossed.</summary>
    public enum DogRaceMoment
    {
        None = 0,
        /// <summary>A section's first metre: a split.</summary>
        Split = 1,
        /// <summary>The next river: a lap.</summary>
        Lap = 2
    }

    /// <summary>...and what there is to say about it.</summary>
    public struct DogRaceNews
    {
        public DogRaceMoment Moment;

        /// <summary>The section that begins here.</summary>
        public CourseSection Section;

        /// <summary>The lap it was in (1 the first), and its time so far or, for a lap, all of it (hundredths of a second).</summary>
        public int Lap, Hundredths;

        /// <summary>Hundredths behind the best lap at the same place, less than 0 when ahead of it. Only when there is a best lap to compare with.</summary>
        public int Behind;
        public bool Compared;

        /// <summary>The rider's place there, and what it pays: coins for a lap.</summary>
        public int Place, Coins;

        /// <summary>The quickest lap of this race so far. Not said of the first.</summary>
        public bool Best;
    }

    /// <summary>
    /// The clock of a dogsled race: the lap under way, its splits and the laps ridden. Goes by how far down the hill the rider has come, so that riding
    /// back up over a line counts for nothing. Times are to the hundredth, taken between two frames where the line was crossed. Engine-free.
    /// </summary>
    public sealed class DogRaceClock
    {
        private readonly double[] _splits = new double[DogRaceRules.Splits], _best = new double[DogRaceRules.Splits];
        private int _cycle, _next;
        private double _furthest;

        /// <summary>Laps ridden to their end, and the number of the one under way (1 the first).</summary>
        public int Laps { get; private set; }
        public int Lap => Laps + 1;

        /// <summary>Seconds since this lap began, and since the start.</summary>
        public double LapSeconds { get; private set; }
        public double RaceSeconds { get; private set; }

        /// <summary>The last lap's time and the quickest one's (hundredths of a second), 0 before there is one.</summary>
        public int LastLap { get; private set; }
        public int BestLap { get; private set; }

        /// <summary>The place the last lap was ended in, 0 before there is one.</summary>
        public int LastPlace { get; private set; }

        /// <summary>Coins all the laps have paid.</summary>
        public int Coins { get; private set; }

        /// <summary>The section the next split ends at, and how far it is (m).</summary>
        public CourseSection NextSection => DogRaceRules.SplitAt(_next);
        public double NextZ => DogRaceRules.SplitZ(_cycle, _next);

        /// <summary>The cycle whose river the lap under way began at.</summary>
        public int Cycle => _cycle;

        /// <summary>How much of the lap is ridden, 0 to 1.</summary>
        public double Share => Math.Max(0, Math.Min(1, (_furthest - DogRaceRules.LapZ(_cycle)) / DogRaceRules.LapLength));

        /// <summary>The start: from cycle's river, the rider at riderZ.</summary>
        public void Begin(int cycle, double riderZ)
        {
            _cycle = cycle;
            _next = 0;
            _furthest = riderZ;
            Laps = LastLap = BestLap = LastPlace = Coins = 0;
            LapSeconds = RaceSeconds = 0;
        }

        /// <summary>Writes down how the race stands, for a run that is cut off.</summary>
        public void Keep(KeptRace race)
        {
            race.Cycle = _cycle - Laps;
            race.Laps = Laps;
            race.Next = _next;
            race.LastLap = LastLap;
            race.BestLap = BestLap;
            race.LastPlace = LastPlace;
            race.Coins = Coins;
            race.LapSeconds = LapSeconds;
            race.RaceSeconds = RaceSeconds;
            race.Furthest = _furthest;
            race.Splits = (double[])_splits.Clone();
            race.Best = (double[])_best.Clone();
        }

        /// <summary>Goes on from what Keep wrote. False, and nothing changed, when it makes no sense: the race is begun anew then.</summary>
        public bool Restore(KeptRace race)
        {
            if (race == null || !race.On || race.Laps < 0 || race.Cycle < 0 || race.Next < 0 || race.Next >= DogRaceRules.Splits
                || race.Splits == null || race.Splits.Length != DogRaceRules.Splits || race.Best == null || race.Best.Length != DogRaceRules.Splits
                || !(race.LapSeconds >= 0) || !(race.RaceSeconds >= race.LapSeconds) || double.IsInfinity(race.RaceSeconds)) return false;
            int cycle = race.Cycle + race.Laps;
            if (!(race.Furthest >= DogRaceRules.LapZ(cycle) - 1) || !(race.Furthest < DogRaceRules.LapZ(cycle + 1) + 1)) return false;
            _cycle = cycle;
            _next = race.Next;
            _furthest = race.Furthest;
            Laps = race.Laps;
            LastLap = Math.Max(0, race.LastLap);
            BestLap = Math.Max(0, race.BestLap);
            LastPlace = race.LastPlace;
            Coins = Math.Max(0, race.Coins);
            LapSeconds = race.LapSeconds;
            RaceSeconds = race.RaceSeconds;
            Array.Copy(race.Splits, _splits, _splits.Length);
            Array.Copy(race.Best, _best, _best.Length);
            return true;
        }

        /// <summary>Time passes, and the rider is at riderZ in this place among the four. True when a line was crossed: one a call, any more the next time.</summary>
        public bool Step(double dt, double riderZ, int place, out DogRaceNews news)
        {
            news = default;
            dt = dt > 0 ? dt : 0;
            LapSeconds += dt;
            RaceSeconds += dt;
            if (!(riderZ > _furthest)) riderZ = _furthest;
            double line = NextZ, from = _furthest;
            if (riderZ < line)
            {
                _furthest = riderZ;
                return false;
            }

            // So long ago the line was crossed. Another one crossed in the same step is told of next time, from here on
            double since = riderZ > from ? dt * (riderZ - line) / (riderZ - from) : 0;
            _furthest = line;
            double seconds = Math.Max(0, LapSeconds - since);
            news.Section = NextSection;
            news.Lap = Lap;
            news.Place = place;
            news.Hundredths = Hundredths(seconds);
            if (BestLap > 0)
            {
                news.Compared = true;
                news.Behind = Hundredths(seconds) - Hundredths(_best[_next]);
            }
            _splits[_next] = seconds;
            if (++_next < DogRaceRules.Splits)
            {
                news.Moment = DogRaceMoment.Split;
                return true;
            }

            news.Moment = DogRaceMoment.Lap;
            news.Coins = DogRaceRules.Coins(place);
            news.Best = BestLap > 0 && news.Hundredths < BestLap;
            if (BestLap == 0 || news.Best)
            {
                BestLap = news.Hundredths;
                Array.Copy(_splits, _best, _splits.Length);
            }
            LastLap = news.Hundredths;
            LastPlace = place;
            Coins += news.Coins;
            Laps++;
            _cycle++;
            _next = 0;
            LapSeconds = since;
            return true;
        }

        /// <summary>Seconds as hundredths, rounded down as every clock is; never 0 for a time there is.</summary>
        public static int Hundredths(double seconds) => (int)Math.Max(1, Math.Floor(Math.Min(seconds, 3600 * 24) * 100 + 1e-6));
    }
}
