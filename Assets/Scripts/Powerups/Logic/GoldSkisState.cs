namespace Shredsquatch.Powerups
{
    /// <summary>Whether a run holds the gold skis: won once, kept to the end of the run.</summary>
    public struct GoldSkisState
    {
        public bool Held;

        /// <summary>Hand them over; true only the first time in a run (a second mug pays points alone).</summary>
        public bool Award()
        {
            if (Held) return false;
            Held = true;
            return true;
        }

        /// <summary>A new run or the menu takes them away; true when they were held.</summary>
        public bool Clear()
        {
            bool was = Held;
            Held = false;
            return was;
        }
    }
}
