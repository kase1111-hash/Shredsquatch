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
    }
}
