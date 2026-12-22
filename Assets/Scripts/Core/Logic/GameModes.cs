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
