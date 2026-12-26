using Shredsquatch.UI.Layout;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// The words that go round every mini game: its name, its card, the buttons, the score. What is said while one is
    /// played is the game's own. Short, for somebody who has only just learnt to read. Engine-free.
    /// </summary>
    public static class MiniGameText
    {
        public const string Play = "PLAY";
        public const string RideOn = "RIDE ON";
        public const string Another = "ANOTHER GAME";
        public const string Ask = "LEAVE THE GAME?";
        public const string LookedAway = "TAP TO GO ON";
        public const string LookedAwayKeys = "PRESS SPACE TO GO ON";
        /// <summary>The sign over the lodge's games.</summary>
        public const string Corner = "GAME CORNER";

        public const string TooFast = "SLOW DOWN TO PLAY";
        public const string Towing = "TAKE THE SKIER HOME FIRST";
        public const string You = "YOU";
        public const string NewBest = "YOUR BEST YET!";

        private static readonly string[] Counts = { "", "1", "2", "3" };

        // The numbers a page shows from frame to frame, made as they first come up
        private static readonly string[] Numbers = new string[1000];

        // On the way to a mat: which side it is on (-1 left, 0 straight ahead, +1 right), and once more just before it
        private static readonly string[] GamesAhead = { "GAMES ON THE LEFT\n", "GAMES STRAIGHT AHEAD\n", "GAMES ON THE RIGHT\n" };
        private static readonly string[] FishingAhead = { "ICE FISHING ON THE LEFT\n", "ICE FISHING STRAIGHT AHEAD\n", "ICE FISHING ON THE RIGHT\n" };
        private const string InTheLodge = "IN THE LODGE, PAST THE STAIRS", OnTheIce = "NEAR THE SHORE", OnTheRug = "SLOW DOWN ON THE RUG", OnTheMat = "SLOW DOWN ON THE MAT";

        /// <summary>A good way before it.</summary>
        public static string ComingUp(bool lake, int side) => (lake ? FishingAhead : GamesAhead)[side + 1] + (lake ? OnTheIce : InTheLodge);

        /// <summary>...and in time to brake.</summary>
        public static string SlowDown(bool lake, int side) => (lake ? FishingAhead : GamesAhead)[side + 1] + (lake ? OnTheMat : OnTheRug);

        public static string Name(MiniGameKind kind)
        {
            switch (kind)
            {
                case MiniGameKind.Curling: return "CURLING";
                case MiniGameKind.IceFishing: return "ICE FISHING";
                case MiniGameKind.Darts: return "DARTS";
                case MiniGameKind.Marshmallow: return "MARSHMALLOWS";
                case MiniGameKind.Shuffleboard: return "SHUFFLEBOARD";
                default: return string.Empty;
            }
        }

        /// <summary>How it is played: four lines on its card.</summary>
        public static string Card(MiniGameKind kind)
        {
            switch (kind)
            {
                case MiniGameKind.IceFishing:
                    return "Fill the rack before time is up!\n1. Tap to wiggle the bait\n2. A bite! Press at once\n3. Hold to reel, let go when it pulls";
                case MiniGameKind.Darts:
                    return "Beat the regular!\n1. Lean the dart to the middle\n2. Hold to steady your hand\n3. Let go to throw. Three rounds of three";
                case MiniGameKind.Marshmallow:
                    return "Toast three, golden all round!\n1. Hold the button to keep turning\n2. Left or right: stay in the green\n3. All golden? Pull it back";
                case MiniGameKind.Shuffleboard:
                    return "Stop near the far edge, not over it!\n1. Point your puck\n2. Hold, and let go in the green\n3. Knock the others off. Four pucks each";
                default:
                    return string.Empty;
            }
        }

        /// <summary>Over the card of a game that is the only one there, or the last of three.</summary>
        public static string Note(MiniGameKind kind) => kind == MiniGameKind.IceFishing ? "ON THE FROZEN LAKE" : "IN THE GAME CORNER";

        /// <summary>3, 2, 1.</summary>
        public static string Count(int left) => left > 0 && left < Counts.Length ? Counts[left] : string.Empty;

        /// <summary>A score as text: the same string every time, up to 999.</summary>
        public static string Number(int value)
        {
            if (value < 0 || value >= Numbers.Length) return UiText.Number(value);
            return Numbers[value] ?? (Numbers[value] = UiText.Number(value));
        }

        /// <summary>A score as it is said of its game: fish are weighed.</summary>
        public static string Score(MiniGameKind kind, int score)
        {
            return kind == MiniGameKind.IceFishing ? UiText.Kilos(score) : Number(score);
        }

        /// <summary>The score, big: made once a game.</summary>
        public static string ScoreLine(in MiniGameResult result)
        {
            string yours = Score(result.Kind, result.Score), other = Score(result.Kind, result.Against);
            bool against = result.Kind == MiniGameKind.Darts || result.Kind == MiniGameKind.Shuffleboard;
            switch (result.Outcome)
            {
                case MiniGameOutcome.Won: return against ? "YOU WIN " + yours + " TO " + other + "!" : yours + ": YOU DID IT!";
                case MiniGameOutcome.Lost: return against ? "THEY WIN " + other + " TO " + yours : yours + " OF " + other;
                default: return against ? "ALL SQUARE!" : yours + ": SO CLOSE!";
            }
        }

        /// <summary>...and what it paid.</summary>
        public static string PayLine(MiniGameOutcome outcome)
        {
            return (outcome == MiniGameOutcome.Won ? "Well played!" : "Good game!") + "   +" + UiText.Number(MiniGamePay.Points(outcome))
                + " points, +" + MiniGamePay.Coins(outcome) + " coins";
        }
    }
}
