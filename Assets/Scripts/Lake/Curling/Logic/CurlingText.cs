using Shredsquatch.UI.Layout;

namespace Shredsquatch.Lake.Curling
{
    /// <summary>
    /// Everything the curling says: on the way to it, on its card, over the ice while it is played, and at the
    /// score. Short, and the same few words every time, for somebody who has only just learnt to read. Engine-free;
    /// what is shown while a stone slides is made of constants.
    /// </summary>
    public static class CurlingText
    {
        public const string Sign = "CURLING";

        // On the snow, riding
        private const string OnTheLeft = "CURLING ON THE LEFT\n", OnTheRight = "CURLING ON THE RIGHT\n", StraightAhead = "CURLING STRAIGHT AHEAD\n";
        private const string PastTheIce = "AFTER THE NEXT THIN ICE", OnTheSnow = "SLOW DOWN ON THE SNOW";
        public const string TooFast = "SLOW DOWN TO PLAY CURLING";
        public const string Towing = "TAKE THE SKIER HOME FIRST";

        public const string Card = "Closest to the middle wins!\n1. Point your stone\n2. Hold, and let go in the green\n3. Sweep to make it go farther\nThree stones each. Have fun!";

        public const string LookedAway = "TAP TO GO ON";
        public const string LookedAwayKeys = "PRESS SPACE TO GO ON";

        // The big button
        public const string HoldToThrow = "HOLD TO THROW";
        public const string LetGo = "LET GO ON GREEN";
        public const string HoldToSweep = "HOLD TO SWEEP";
        public const string Sweeping = "SWEEPING!";
        public const string HoldToHurry = "HOLD TO HURRY";

        public const string CurlsLeft = "CURLS LEFT";
        public const string CurlsRight = "CURLS RIGHT";

        public const string KeepersStone = "THE KEEPER'S STONE";
        public const string HoldLonger = "HOLD IT A LITTLE LONGER";
        private static readonly string[] YourStone = { "YOUR STONE: 1 OF 3", "YOUR STONE: 2 OF 3", "YOUR LAST STONE!" };

        public const string Sweep = "SWEEP! SWEEP!";
        public const string LetItSlide = "GOOD! LET IT SLIDE";
        public const string WayTooFast = "WOAH, TOO FAST!";

        private const string KeeperMissed = "THE KEEPER MISSED!";

        private static readonly string[] Counts = { "", "1", "2", "3" };

        /// <summary>A good way before it: which side to keep to (-1 left, 0 straight on, +1 right).</summary>
        public static string ComingUp(int side) => Where(side) + PastTheIce;

        /// <summary>And just before the snow the mat lies on.</summary>
        public static string SlowDown(int side) => Where(side) + OnTheSnow;

        private static string Where(int side) => side < 0 ? OnTheLeft : side > 0 ? OnTheRight : StraightAhead;

        /// <summary>The line across the top. told: the button was let go too soon a moment ago.</summary>
        public static string Headline(CurlingGame game, bool told)
        {
            switch (game.Phase)
            {
                case CurlingPhase.KeeperReady:
                case CurlingPhase.KeeperSlide:
                    return KeepersStone;
                case CurlingPhase.Aim:
                    return told ? HoldLonger : YourStone[game.PlayerStone - 1];
                case CurlingPhase.Weight:
                    return YourStone[game.PlayerStone - 1];
                case CurlingPhase.Slide:
                    switch (game.Coach)
                    {
                        case CurlingCoach.Sweep: return Sweep;
                        case CurlingCoach.TooFast: return WayTooFast;
                        default: return LetItSlide;
                    }
                case CurlingPhase.Settle:
                    return Verdict(game);
                default:
                    return string.Empty;
            }
        }

        /// <summary>A word for the stone that has just come to rest.</summary>
        public static string Verdict(CurlingGame game)
        {
            CurlingStone stone = game.LastStone;
            bool yours = stone.Side == CurlingSide.Player;
            if (stone.State == CurlingStoneState.Out)
            {
                if (stone.Z < CurlingRink.ShortZ) return yours ? "TOO SHORT. HOLD LONGER!" : "THE KEEPER FELL SHORT";
                if (stone.Z > CurlingRink.OutZ - 0.5f)
                {
                    if (!yours) return "THE KEEPER WENT TOO FAR";
                    // A good throw that was swept out of the back is not the throw's fault
                    return game.ThrowStopsAt > CurlingRink.OutZ ? "TOO FAR. LET GO SOONER!" : "TOO FAR. SWEEP LESS!";
                }
                return yours ? "OVER THE SIDE. OOPS!" : KeeperMissed;
            }
            if (game.Score.Closest == game.Sim.Current) return yours ? "YOURS IS THE CLOSEST!" : "THE KEEPER IS CLOSEST";
            if (stone.FromTee <= CurlingRink.CountsWithin) return yours ? "IN THE RINGS. NICE!" : "KEEPER: IN THE RINGS";
            return yours ? "SO CLOSE TO THE RINGS!" : KeeperMissed;
        }

        /// <summary>What the big button would do now, or null while there is nothing to hold it for.</summary>
        public static string Button(CurlingGame game)
        {
            switch (game.Phase)
            {
                case CurlingPhase.KeeperSlide: return HoldToHurry;
                case CurlingPhase.Aim: return HoldToThrow;
                case CurlingPhase.Weight: return LetGo;
                case CurlingPhase.Slide: return game.Sweeping ? Sweeping : HoldToSweep;
                default: return null;
            }
        }

        public static string Curl(int side) => side < 0 ? CurlsLeft : CurlsRight;

        /// <summary>3, 2, 1.</summary>
        public static string Count(int left) => left > 0 && left < Counts.Length ? Counts[left] : string.Empty;

        /// <summary>The score, big: made once a game.</summary>
        public static string ScoreLine(CurlingScore score)
        {
            switch (score.Result)
            {
                case CurlingResult.Won: return "YOU WIN " + score.Player + " TO " + score.Keeper + "!";
                case CurlingResult.Lost: return "THE KEEPER WINS " + score.Keeper + " TO " + score.Player;
                default: return "ALL SQUARE!";
            }
        }

        /// <summary>...and what it paid.</summary>
        public static string PayLine(CurlingResult result)
        {
            return "Good curling!   +" + UiText.Number(CurlingPay.Points(result)) + " points, +" + CurlingPay.Coins(result) + " coins";
        }
    }
}
