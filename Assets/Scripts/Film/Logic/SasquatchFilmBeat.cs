namespace Shredsquatch.Film
{
    /// <summary>What the two of them are up to, one thing at a time, with a stretch of plain riding between.</summary>
    public enum SasquatchFilmBeat
    {
        Cruise,         // between two of the others: turning together
        Carve,          // the biggest turns there are, side by side
        Braid,          // in and out of each other's line
        HighFive,
        Hops,           // one, the other, one, the other
        Grabs,
        Spin,           // once round, both at once
        Flip,
        Race,           // tucked right down
        Wave,           // at whoever is watching
        Howl,
        FistPump,
        Wiggle,
        Snowball,
        Tumble          // and the other one stops, laughs and waits
    }

    /// <summary>One entry of the timetable.</summary>
    public struct SasquatchFilmTurn
    {
        public SasquatchFilmBeat Beat;

        /// <summary>Whose it is where only one of them can have it: who throws, who falls, who hops first.</summary>
        public bool Buddys;

        /// <summary>Seconds of plain riding before it.</summary>
        public double Rest;

        /// <summary>A roll of its own, 0 to 1, for whatever else there is to choose.</summary>
        public double Roll;
    }
}
