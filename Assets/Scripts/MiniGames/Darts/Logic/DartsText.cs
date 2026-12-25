namespace Shredsquatch.MiniGames
{
    /// <summary>What is said while darts are thrown. Constants, but for the lines with a number in them, which are made once. Engine-free.</summary>
    public static class DartsText
    {
        /// <summary>The other side, on its panel.</summary>
        public const string Regular = "REGULAR";

        public const string RegularsTurn = "THE REGULAR THROWS";
        public const string YourTurn = "YOUR TURN!";
        public const string Lean = "LEAN IT TO THE MIDDLE";
        public const string HoldLonger = "HOLD IT A LITTLE LONGER";
        public const string Steady = "STEADY...";
        public const string LetGoNow = "NOW! LET GO!";
        public const string Tired = "YOUR ARM IS SHAKING!";

        // The big button
        public const string Hold = "HOLD TO STEADY";
        public const string LetGo = "LET GO TO THROW";
        public const string HoldToHurry = "HOLD TO HURRY";

        private const string Ahead = "YOU ARE AHEAD!";

        private static readonly string[] RoundsOf = { "", "ROUND 1 OF 3", "ROUND 2 OF 3", "LAST ROUND" };

        public static string RoundOf(int round) => round > 0 && round < RoundsOf.Length ? RoundsOf[round] : string.Empty;

        /// <summary>What one dart made.</summary>
        public static string Points(int score)
        {
            switch (score)
            {
                case 50: return "BULLSEYE! 50!";
                case 25: return "25! SO CLOSE!";
                case 15: return "15! NICE!";
                case 10: return "10 POINTS";
                case 5: return "5 POINTS";
                default: return "MISSED THE RINGS!";
            }
        }

        /// <summary>...and all three of a turn.</summary>
        public static string Total(bool yours, int total) => (yours ? "YOU MADE " : "THE REGULAR MADE ") + MiniGameText.Number(total);

        /// <summary>The last round: what is still to be made with the darts that are left.</summary>
        public static string Need(int need, int left)
        {
            if (need <= 0) return Ahead;
            return left > 0 ? "YOU NEED " + MiniGameText.Number(need) + " TO WIN" : string.Empty;
        }
    }
}
