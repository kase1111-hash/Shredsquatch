namespace Shredsquatch.MiniGames
{
    /// <summary>What is said at the shuffleboard. Constants. Engine-free.</summary>
    public static class ShuffleText
    {
        /// <summary>The other side, on her panel.</summary>
        public const string Rival = "GRANNY";

        public const string RivalsTurn = "GRANNY PUSHES";
        public const string YourTurn = "YOUR TURN!";
        public const string Point = "POINT YOUR PUCK";
        public const string LetGoGreen = "LET GO IN THE GREEN!";
        public const string Slides = "THERE IT GOES...";
        public const string Longer = "HOLD IT LONGER!";

        public const string Edge = "ON THE EDGE! 4 POINTS!";
        public const string Three = "3 POINTS!";
        public const string Two = "2 POINTS!";
        public const string One = "1 POINT";
        public const string TooShort = "TOO SHORT!";
        public const string NoPoints = "NOT FAR ENOUGH!";
        public const string Over = "OVER THE EDGE!";
        public const string Gutter = "IN THE GUTTER!";
        public const string KnockedOff = "KNOCKED OFF!";

        // The big button
        public const string Hold = "HOLD TO PUSH";
        public const string LetGo = "LET GO!";
        public const string HoldToHurry = "HOLD TO HURRY";

        private const string LastPuck = "YOUR LAST PUCK", LastAhead = "YOU ARE AHEAD! LAST PUCK", LastLevel = "ALL LEVEL! LAST PUCK";
        private static readonly string[] Left = { null, LastPuck, "2 PUCKS LEFT", "3 PUCKS LEFT", "4 PUCKS LEFT" };

        /// <summary>The smaller line, with so many pucks of one's own to come.</summary>
        public static string Hint(int left, int ahead)
        {
            if (left == 1) return ahead > 0 ? LastAhead : ahead == 0 ? LastLevel : LastPuck;
            return left > 0 && left < Left.Length ? Left[left] : null;
        }

        public static string Points(int points)
        {
            switch (points)
            {
                case 4: return Edge;
                case 3: return Three;
                case 2: return Two;
                case 1: return One;
                default: return NoPoints;
            }
        }
    }
}
