using Shredsquatch.Tricks;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The HUD's words for how a landing went, a perfect pop off a kicker, and the bonuses from the
    /// town's traffic and the lifts' chairs. They show in the trick popup's slot.
    /// </summary>
    public static class LandingText
    {
        /// <summary>A trick landed within 10 degrees.</summary>
        public const string Stomped = "STOMPED!";

        /// <summary>A landing within 45 degrees but past 25.</summary>
        public const string Sketchy = "SKETCHY";

        /// <summary>A landing past 45 degrees: a wipeout.</summary>
        public const string Bail = "BAIL";

        /// <summary>A trick that was turning for most of the air (StyleMeter), beside whatever the landing was.</summary>
        public const string Smooth = "SMOOTH";

        /// <summary>A trick or a grind marked down for being the same one over and over (ComboRules.RepeatFactor).</summary>
        public const string Again = "AGAIN";

        /// <summary>A grind that was jumped to from another rail: it pays twice.</summary>
        public const string RailToRail = "RAIL TO RAIL!";

        /// <summary>A jump fired in the last moment before a kicker's lip.</summary>
        public const string PerfectPop = "PERFECT POP";

        /// <summary>A jump over a car, over a snow plow, and a vehicle passing very close.</summary>
        public const string CarHop = "CAR HOP";
        public const string PlowHop = "PLOW HOP";
        public const string CloseCall = "CLOSE CALL";

        /// <summary>A hop over a chair, or a gondola cabin, while grinding a lift's cable.</summary>
        public const string ChairHop = "CHAIR HOP";
        public const string CabinHop = "CABIN HOP";

        /// <summary>How long a callout stays up, seconds.</summary>
        public const float CalloutSeconds = 1.2f;

        /// <summary>How long a bail and its reason stay up, seconds: there is time to read on the way down.</summary>
        public const float BailSeconds = 2f;

        /// <summary>What went wrong, under "BAIL"; null when there is nothing to say.</summary>
        public static string Reason(BailReason reason)
        {
            switch (reason)
            {
                case BailReason.UpsideDown: return "UPSIDE DOWN";
                case BailReason.UnderTurned: return "UNDER-TURNED";
                case BailReason.OverTurned: return "OVER-TURNED";
                case BailReason.SpinShort: return "SPIN CUT SHORT";
                case BailReason.OverSpun: return "OVER-SPUN";
                case BailReason.Sideways: return "SIDEWAYS";
                default: return null;
            }
        }

        /// <summary>The grade's word: "STOMPED!", "SKETCHY", "BAIL", or null for a clean landing.</summary>
        public static string Word(LandingGrade grade)
        {
            switch (grade)
            {
                case LandingGrade.Stomp: return Stomped;
                case LandingGrade.Sketchy: return Sketchy;
                case LandingGrade.Crash: return Bail;
                default: return null;
            }
        }

        /// <summary>
        /// The popup's points line with the grade: "+1,234  STOMPED!", "+1,234  SKETCHY", or "+1,234"
        /// for a clean landing (a crash pays nothing, so it reads "BAIL" alone).
        /// </summary>
        public static string Points(int points, LandingGrade grade)
        {
            string word = Word(grade);
            if (points <= 0) return word ?? string.Empty;
            string paid = "+" + UiText.Number(points);
            return word == null ? paid : paid + "  " + word;
        }

        /// <summary>The same with the word for a smooth one after it: "+3,094  STOMPED!  SMOOTH", "+2,375  SMOOTH".</summary>
        public static string Points(int points, LandingGrade grade, bool smooth)
        {
            string line = Points(points, grade);
            return smooth && points > 0 ? line + "  " + Smooth : line;
        }

        /// <summary>The same, and marked down: "+6,000  AGAIN", "+6,000  STOMPED!  AGAIN". It takes SMOOTH's place, for there is room for two words.</summary>
        public static string Points(int points, LandingGrade grade, bool smooth, bool again)
        {
            return again && points > 0 ? Points(points, grade) + "  " + Again : Points(points, grade, smooth);
        }
    }
}
