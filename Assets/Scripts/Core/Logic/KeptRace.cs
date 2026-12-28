using System;

namespace Shredsquatch.Core
{
    /// <summary>
    /// A dogsled race as it stood a moment ago, part of the run that is written down while it is ridden (KeptRun): the lap under way with its
    /// splits, the best lap, and where the rivals were. JsonUtility writes it, so everything here is a public field. Places are on the course.
    /// </summary>
    [Serializable]
    public sealed class KeptRace
    {
        /// <summary>The race was under way. Before the start there is nothing to go on with: it begins anew.</summary>
        public bool On;

        /// <summary>The river the first lap began at, and the 512 m lane.</summary>
        public int Cycle, Lane;

        // The clock (DogRaceClock)
        public int Laps, Next, LastLap, BestLap, LastPlace, Coins;
        public double LapSeconds, RaceSeconds, Furthest;
        public double[] Splits = Array.Empty<double>(), Best = Array.Empty<double>();

        // The rivals (DogRaceRivals): course z, metres off the way's middle, km/h, and the section each has made its mistake in
        public double[] RivalZ = Array.Empty<double>(), RivalOff = Array.Empty<double>(), RivalKmh = Array.Empty<double>();
        public int[] RivalSlipped = Array.Empty<int>();
    }
}
