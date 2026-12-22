namespace Shredsquatch.Terrain
{
    /// <summary>What lies on the line from one creek of the boulder field to the next (BoulderCreeks).</summary>
    public enum BoulderCrossingKind
    {
        /// <summary>Boulders, as everywhere else.</summary>
        None = 0,
        /// <summary>A creek that dead-ends in an ice ramp, and the head of the next one in line with it.</summary>
        Ramp = 1,
        /// <summary>A long line of logs across the boulders.</summary>
        Logs = 2
    }

    /// <summary>One place for a way across between two neighbouring creeks: a straight line, Start to Start + BoulderCreeks.Bend.</summary>
    public struct BoulderCrossing
    {
        public BoulderCrossingKind Kind;

        /// <summary>It lies between creek Gap and creek Gap + 1, and is the Place-th down the slope there.</summary>
        public int Gap, Place;

        /// <summary>1 when it leads to the right (+x), -1 to the left.</summary>
        public int Way;

        /// <summary>The creek it leaves and the creek it joins.</summary>
        public int From, To;

        /// <summary>Metres into the section where it leaves its creek.</summary>
        public double Start;
    }
}
