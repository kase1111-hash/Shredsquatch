namespace Shredsquatch.Slalom
{
    /// <summary>A finished course. Total = GatePoints + CleanBonus + TimeBonus.</summary>
    public struct SlalomResult
    {
        /// <summary>Gates on the course, gates passed and gates missed.</summary>
        public int Gates, Passed, Missed;
        /// <summary>Start line to finish line, and the course's par.</summary>
        public double Seconds, ParSeconds;
        /// <summary>The points of the gates passed, the clean bonus (all passed) and the time bonus.</summary>
        public int GatePoints, CleanBonus, TimeBonus;

        /// <summary>Every gate passed.</summary>
        public bool Clean => Gates > 0 && Passed == Gates;

        /// <summary>Everything the course paid.</summary>
        public int Total => GatePoints + CleanBonus + TimeBonus;
    }
}
