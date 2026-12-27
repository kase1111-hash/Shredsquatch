namespace Shredsquatch.UI
{
    /// <summary>
    /// The words under the HUD's hazard marks. An arrow under a danger's own name reads as "it is over
    /// there", so a panel that points one way round it says to go that way. Engine-free.
    /// </summary>
    public static class HazardText
    {
        public const string GoLeft = "GO LEFT", GoRight = "GO RIGHT";

        /// <summary>The words of a panel that says which way to go.</summary>
        public static bool IsWay(string label) => label == GoLeft || label == GoRight;

        /// <summary>
        /// What the panels say of a danger called this: the way to go where the arrows point the one way
        /// round it, else its name (a plain alarm on its side, or arrows to both sides, either being well).
        /// </summary>
        public static string Label(string name, bool left, bool right, bool arrows)
        {
            if (!arrows || left == right) return name;
            return left ? GoLeft : GoRight;
        }
    }
}
