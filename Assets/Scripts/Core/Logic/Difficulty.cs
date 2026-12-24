namespace Shredsquatch.Core
{
    /// <summary>
    /// How hard a run is, in any mode. Saved by number, and Normal is 0 so that a save from before
    /// there was a choice reads as Normal: add new ones at the end.
    /// </summary>
    public enum Difficulty
    {
        Normal = 0,
        Easy = 1,
        Hard = 2,
        /// <summary>Past Hard: everything Hard does, and more of it.</summary>
        Extreme = 3
    }

    /// <summary>The difficulties in the title's order, and what each one changes.</summary>
    public static class Difficulties
    {
        /// <summary>Easiest first, as the title steps through them.</summary>
        public static readonly Difficulty[] Order = { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard, Difficulty.Extreme };

        /// <summary>A saved number as a difficulty; Normal for one nobody knows.</summary>
        public static Difficulty Resolve(int saved)
        {
            var difficulty = (Difficulty)saved;
            return System.Array.IndexOf(Order, difficulty) >= 0 ? difficulty : Difficulty.Normal;
        }

        /// <summary>
        /// Whether the title names a difficulty at all. Extreme, whose key is a secret, is not there
        /// until it is open, not even as something locked (as GameModes.IsListed has it with the ghost).
        /// </summary>
        public static bool IsListed(Difficulty difficulty, PlayerProgress progress)
        {
            return difficulty != Difficulty.Extreme || (progress != null && progress.IsDifficultyUnlocked(difficulty));
        }

        /// <summary>
        /// The difficulty the player picked last (its saved number) as far as this progress lists it: the
        /// hardest open one in place of one that is not, which a cleared save can leave behind.
        /// </summary>
        public static Difficulty ResolveListed(int saved, PlayerProgress progress)
        {
            Difficulty difficulty = Resolve(saved);
            return IsListed(difficulty, progress) ? difficulty : Difficulty.Hard;
        }

        /// <summary>The listed difficulty after (+1) or before (-1) another in the title's order, wrapping round.</summary>
        public static Difficulty Next(Difficulty current, int direction, PlayerProgress progress)
        {
            int at = System.Array.IndexOf(Order, Resolve((int)current));
            int step = direction < 0 ? -1 : 1;
            for (int i = 1; i <= Order.Length; i++)
            {
                Difficulty next = Order[((at + step * i) % Order.Length + Order.Length) % Order.Length];
                if (IsListed(next, progress)) return next;
            }
            return current;
        }

        /// <summary>Its name as the title and the HUD write it.</summary>
        public static string Name(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return "EASY";
                case Difficulty.Hard: return "HARD";
                case Difficulty.Extreme: return "EXTREME";
                default: return "NORMAL";
            }
        }

        /// <summary>What it changes, in the words of the title's line under the modes.</summary>
        public static string Hint(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return "No trick can make you wreck, and the Sasquatch takes it easier.";
                case Difficulty.Hard: return "The Sasquatch is faster and never gives up. Rails are harder too.";
                case Difficulty.Extreme: return "The Sasquatch is right behind you. One fall can be the end.";
                default: return "The mountain as it comes. Land your tricks, and keep moving.";
            }
        }

        /// <summary>Hard or past it. Ask this, not == Hard: what is said of Hard goes for Extreme too unless Extreme has its own number.</summary>
        public static bool IsHardOrMore(Difficulty difficulty) => difficulty == Difficulty.Hard || difficulty == Difficulty.Extreme;

        /// <summary>
        /// Whether a trick can end in a wreck. On Easy it cannot: a landing is always ridden away, and
        /// whatever the rider meets in the air is a graze.
        /// </summary>
        public static bool TricksCannotWreck(Difficulty difficulty) => difficulty == Difficulty.Easy;
    }
}
