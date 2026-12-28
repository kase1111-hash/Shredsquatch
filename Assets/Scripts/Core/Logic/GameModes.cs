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
        /// A ski rescue and a dogsled race keep bests of their own: with nothing on the rider's heels they can be ridden for ever.
        /// </summary>
        public static bool CountsForBests(GameMode mode) => mode != GameMode.Rescue && mode != GameMode.DogSled;

        /// <summary>
        /// Whether the Sasquatch hunts the rider. Not in a ski rescue, except on Hard and past it; never in a dogsled race;
        /// and not where a wall of snow does it instead (HasWall).
        /// </summary>
        public static bool HasSasquatch(GameMode mode, Difficulty difficulty)
        {
            if (mode == GameMode.DogSled || HasWall(mode, difficulty)) return false;
            return mode != GameMode.Rescue || Difficulties.IsHardOrMore(difficulty);
        }

        /// <summary>Whether a wall of snow comes down after the rider: in an avalanche, but on Easy, where the Sasquatch does.</summary>
        public static bool HasWall(GameMode mode, Difficulty difficulty) => mode == GameMode.Avalanche && difficulty != Difficulty.Easy;

        /// <summary>Whether anything gives chase that ends the run when it has the rider.</summary>
        public static bool HasChaser(GameMode mode, Difficulty difficulty) => HasSasquatch(mode, difficulty) || HasWall(mode, difficulty);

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
        /// as the rocks, only from Hard on. A dogsled race goes over the ice.
        /// </summary>
        public static bool HasIcicles(GameMode mode, Difficulty difficulty)
        {
            if (mode == GameMode.DogSled) return false;
            return mode != GameMode.Rescue || Difficulties.IsHardOrMore(difficulty);
        }

        /// <summary>
        /// Whether what invites a rider to stop or to play about does so: the shops, the coffee, the mini games, the jump gaps, the snowball fight. Not in
        /// a dogsled race.
        /// </summary>
        public static bool HasStops(GameMode mode) => mode != GameMode.DogSled;

        /// <summary>Whether cars drive in the town and in the resort. Not on the day of a dogsled race, whose way goes down their streets.</summary>
        public static bool HasTraffic(GameMode mode) => mode != GameMode.DogSled;

        /// <summary>
        /// Whether the title names a mode at all. One that is still locked is listed with what opens it,
        /// but the ghost and the dogsleds, whose keys are secrets, are not there until they are open.
        /// </summary>
        public static bool IsListed(GameMode mode, PlayerProgress progress)
        {
            return (mode != GameMode.Ghost && mode != GameMode.DogSled) || (progress != null && progress.IsModeUnlocked(mode));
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
