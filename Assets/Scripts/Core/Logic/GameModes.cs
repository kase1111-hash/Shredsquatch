namespace Shredsquatch.Core
{
    /// <summary>What the game modes have in common.</summary>
    public static class GameModes
    {
        /// <summary>
        /// The mountain by itself, with its bears and its falling rocks and nothing else on the
        /// rider's heels: the standard run, and the race against the ghost.
        /// </summary>
        public static bool IsMountain(GameMode mode) => mode == GameMode.Standard || mode == GameMode.Ghost;

        /// <summary>
        /// Whether a run's distance and trick score count toward the bests, the unlocks and the boards.
        /// A ski rescue keeps bests of its own: with nothing on the rider's heels it can be ridden for ever.
        /// </summary>
        public static bool CountsForBests(GameMode mode) => mode != GameMode.Rescue;

        /// <summary>Whether the Sasquatch hunts the rider. Not in a ski rescue, except on Hard and past it.</summary>
        public static bool HasSasquatch(GameMode mode, Difficulty difficulty)
        {
            return mode != GameMode.Rescue || Difficulties.IsHardOrMore(difficulty);
        }

        /// <summary>
        /// Whether rocks come rolling down the couloir. In a ski rescue only from Hard on: a rock out of
        /// nowhere is no way to lose a patient unless the rider has asked for it.
        /// </summary>
        public static bool HasRockfall(GameMode mode, Difficulty difficulty)
        {
            return IsMountain(mode) || (mode == GameMode.Rescue && Difficulties.IsHardOrMore(difficulty));
        }

        /// <summary>
        /// Whether icicles break off the ceiling under the ice river. In every mode, for whoever rides under the ice has gone there; but in a ski rescue,
        /// as the rocks, only from Hard on.
        /// </summary>
        public static bool HasIcicles(GameMode mode, Difficulty difficulty)
        {
            return mode != GameMode.Rescue || Difficulties.IsHardOrMore(difficulty);
        }

        /// <summary>
        /// Whether the title names a mode at all. One that is still locked is listed with what opens it,
        /// but the ghost, whose key is a secret, is not there until it is open.
        /// </summary>
        public static bool IsListed(GameMode mode, PlayerProgress progress)
        {
            return mode != GameMode.Ghost || (progress != null && progress.IsModeUnlocked(mode));
        }

        /// <summary>The listed mode after (+1) or before (-1) another in the title's order, wrapping round.</summary>
        public static GameMode Next(GameMode[] order, GameMode current, int direction, PlayerProgress progress)
        {
            int at = System.Array.IndexOf(order, current);
            int step = direction < 0 ? -1 : 1;
            for (int i = 1; i <= order.Length; i++)
            {
                int next = ((at + step * i) % order.Length + order.Length) % order.Length;
                if (IsListed(order[next], progress)) return order[next];
            }
            return current;
        }
    }
}
