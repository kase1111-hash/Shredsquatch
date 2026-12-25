using System.Globalization;

namespace Shredsquatch.Yukigassen
{
    /// <summary>What a snow gauntlet says on the screen: short, and in capitals where it is called out.</summary>
    public static class YukigassenText
    {
        public const string Title = "SNOW GAUNTLET", Subtitle = "Swerve their snowballs. Throw some back!";

        /// <summary>Somebody hurt is on the sled: they stop, and wave.</summary>
        public const string TruceTitle = "SNOW GAUNTLET", TruceSubtitle = "They hold their fire: patrol coming through!";

        public const string Landed = "GOT ONE!", Taken = "SNOWBALLED!", WallDown = "THROUGH THE WALL!", Incoming = "SNOWBALL!";

        /// <summary>The last of a team is down.</summary>
        public const string TeamOut = "WHOLE TEAM OUT!";

        /// <summary>Seconds the two banners stay up. Nothing is paused for them.</summary>
        public const float AheadSeconds = 3f, ResultSeconds = 3.2f;

        public static string ResultTitle(YukigassenResult result)
        {
            switch (result)
            {
                case YukigassenResult.Won: return "GAUNTLET WON!";
                case YukigassenResult.Even: return "GAUNTLET: A DRAW";
                default: return "GAUNTLET LOST";
            }
        }

        /// <summary>"6 landed, 2 taken   +1,500   15 coins": without what is nothing (points: 0 when it has been paid before).</summary>
        public static string ResultSubtitle(in YukigassenScore score, int points, int coins)
        {
            string line = Number(score.Landed) + " landed, " + Number(score.Taken) + " taken";
            if (points > 0) line += "   +" + points.ToString("N0", CultureInfo.InvariantCulture);
            if (coins > 0) line += "   " + Number(coins) + (coins == 1 ? " coin" : " coins");
            return line;
        }

        /// <summary>The two ends of the score's row.</summary>
        public static string You(int landed) => "YOU " + Number(landed);
        public static string Them(int taken) => "THEM " + Number(taken);

        private static string Number(int n) => (n < 0 ? 0 : n).ToString(CultureInfo.InvariantCulture);
    }
}
