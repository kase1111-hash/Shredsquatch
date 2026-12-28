using System;
using System.Globalization;
using Shredsquatch.Core;
using Shredsquatch.Terrain;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// Every word of a dogsled race: the mode's line on the title, the rivals' names, the place, the lap and the splits on the HUD, the banners, the
    /// results, and what is said at the camp and out on the way. Nobody is ever mocked for losing, and every dog is a good dog. Engine-free.
    /// </summary>
    public static class DogRaceText
    {
        public const string ModeName = "Dogsled Race";

        /// <summary>The mode's line on the title.</summary>
        public const string Hint = "Four teams, one mountain. Every ice river you come back to is a lap.";

        public const string StartTitle = "DOGSLED RACE";
        public const string StartLine = "Follow the flags. Back to the ice river is a lap!";

        /// <summary>The count at the gate: three beats, and GO.</summary>
        public const string Ready = "READY", Set = "SET", Go = "MUSH!";

        /// <summary>Under the title's name of a race whose quickest lap broke the record.</summary>
        public const string NewBest = "QUICKEST LAP YET!";

        /// <summary>What the coins of a lap are called where they pop up.</summary>
        public const string Prize = "Lap prize";

        #region The rivals

        private static readonly string[] Names = { "Juniper Quill", "Bram Thistle", "Pip Larkspur" };
        private static readonly string[] Short = { "JUNIPER", "BRAM", "PIP" };

        /// <summary>A rival's name (0 to 2), and as the HUD writes it.</summary>
        public static string Name(int rival) => Names[Turn(rival, Names.Length)];
        public static string HudName(int rival) => Short[Turn(rival, Short.Length)];

        /// <summary>The rider's own, among them.</summary>
        public const string You = "YOU";

        #endregion

        #region HUD

        private static readonly string[] Places = { "1ST", "2ND", "3RD", "4TH" };

        /// <summary>"2ND", and "2ND OF 4".</summary>
        public static string Place(int place) => Places[Math.Max(1, Math.Min(Places.Length, place)) - 1];
        public static string Standing(int place) => Place(place) + " OF 4";

        /// <summary>"LAP 2".</summary>
        public static string Lap(int lap) => "LAP " + lap.ToString(CultureInfo.InvariantCulture);

        /// <summary>Hundredths of a second as a clock: "16:04.27".</summary>
        public static string Time(int hundredths)
        {
            int whole = Math.Max(0, hundredths);
            return (whole / 6000).ToString(CultureInfo.InvariantCulture) + ":" + (whole / 100 % 60).ToString("00", CultureInfo.InvariantCulture)
                + "." + (whole % 100).ToString("00", CultureInfo.InvariantCulture);
        }

        /// <summary>"BEST 15:58.10" under the clock, or that there is none yet.</summary>
        public static string Best(int hundredths) => hundredths > 0 ? "BEST " + Time(hundredths) : "FIRST LAP";

        /// <summary>
        /// The nearest rival ahead, or the nearest behind for whoever leads: "JUNIPER +120 m" or "BRAM -45 m". Metres are to the metre when near and
        /// in tens from 100 on, so that the line does not flicker; two that Gap makes the same are the same line.
        /// </summary>
        public static string Rival(int rival, int gap)
        {
            return HudName(rival) + (gap < 0 ? " -" : " +") + Math.Abs(gap).ToString(CultureInfo.InvariantCulture) + " m";
        }

        /// <summary>Metres to a rival as they are shown: more than 0 ahead of the rider.</summary>
        public static int Gap(double metres)
        {
            double much = Math.Min(99990, Math.Abs(metres));
            int whole = much < 100 ? (int)Math.Round(much) : (int)(Math.Round(much / 10) * 10);
            return metres < 0 ? -whole : whole;
        }

        /// <summary>The rival the HUD's line is about: the nearest ahead of the rider, else the nearest behind.</summary>
        public static int Nearest(double riderZ, DogRaceRivals rivals)
        {
            int best = 0;
            double cost = double.MaxValue;
            for (int i = 0; i < DogRaceRules.Rivals; i++)
            {
                double off = rivals[i].Z - riderZ, much = off > 0 ? off : 1e6 - off;
                if (much >= cost) continue;
                cost = much;
                best = i;
            }
            return best;
        }

        #endregion

        #region Banners

        /// <summary>The big line when something was crossed.</summary>
        public static string Title(in DogRaceNews news)
        {
            switch (news.Moment)
            {
                case DogRaceMoment.Split: return CourseMap.Title(news.Section);
                case DogRaceMoment.Lap: return news.Best ? "BEST LAP!" : "LAP " + news.Lap.ToString(CultureInfo.InvariantCulture) + ": " + Place(news.Place);
                default: return string.Empty;
            }
        }

        /// <summary>...and the one under it: "4:12.05  -1.30", "15:58.10  +40 coins".</summary>
        public static string Line(in DogRaceNews news)
        {
            switch (news.Moment)
            {
                case DogRaceMoment.Split: return Time(news.Hundredths) + (news.Compared ? "  " + Behind(news.Behind) : "  " + Place(news.Place));
                case DogRaceMoment.Lap:
                    return Time(news.Hundredths) + (news.Compared ? "  " + Behind(news.Behind) : string.Empty) + "  +" + news.Coins.ToString(CultureInfo.InvariantCulture) + " coins";
                default: return string.Empty;
            }
        }

        /// <summary>"-1.30" ahead of the best lap, "+0.45" behind it.</summary>
        public static string Behind(int hundredths)
        {
            double seconds = Math.Min(9999.99, Math.Abs((long)hundredths) / 100.0);
            return (hundredths < 0 ? "-" : "+") + seconds.ToString("0.00", CultureInfo.InvariantCulture);
        }

        /// <summary>Said when the rider's place changes: what it is now.</summary>
        public static string Passed(int rival, bool byRider) => byRider ? "PAST " + HudName(rival) + "!" : HudName(rival) + " GOES BY";

        #endregion

        #region Results

        /// <summary>The headline: the place of the last lap ridden to its end.</summary>
        public static string Headline(int laps, int place)
        {
            if (laps <= 0) return "NO LAP THIS TIME";
            return place == 1 ? "FIRST ACROSS THE RIVER!" : Place(place) + " ACROSS THE RIVER";
        }

        /// <summary>What a race came to, for the results: a line each.</summary>
        public static string Results(RunStats run, RunResult result, Difficulty difficulty)
        {
            string text = "Laps: " + UiText.Number(run.DogLaps) + "\n";
            if (run.DogLaps <= 0)
            {
                return text + (result.PreviousBestDogLap > 0
                    ? On("Best lap", difficulty) + ": " + Time(result.PreviousBestDogLap)
                    : "A lap goes from one ice river to the next.");
            }
            text += "Last lap: " + Place(run.DogPlace).ToLowerInvariant() + " of 4\n";
            text += "Quickest lap: " + Time(run.BestDogLap) + "\n";
            if (result.NewBestDogLap)
            {
                return text + (result.PreviousBestDogLap > 0 ? "Your old best was " + Time(result.PreviousBestDogLap) + "." : "The first one to beat.");
            }
            return text + On("Best lap", difficulty) + ": " + Time(result.PreviousBestDogLap);
        }

        private static string On(string words, Difficulty difficulty) => difficulty == Difficulty.Normal ? words : words + " on " + difficulty;

        #endregion

        #region At the camp

        /// <summary>The musher who sits out this season.</summary>
        public const string Musher = "Hattie Burr";

        /// <summary>The words on the mat's little sign.</summary>
        public const string Mat = "SLOW: SLED CAMP";

        // Said one after the other, some three seconds each
        private static readonly string[] Story =
        {
            "No racing for me. We had a crash.", "My leg's hurt. So is my lead dog's.", "If you had a dog to lead the pack...", "...I'd let you use my sled!"
        };

        private static readonly string[] Offer =
        {
            "Is that Chris's dog? What a leader!", "That dog was born to lead a team!", "The team's keen. Take my sled!", "Bring them home happy, and win!"
        };

        private static readonly string[] Slow = { "Whoa! Slow down and say hello!", "Easy! There's a dog resting here.", "Stop by, if you've a minute!" };

        /// <summary>A line for a rider without a dog, or with one.</summary>
        public static string Camp(bool hasLeader, int turn) => hasLeader ? Offer[Turn(turn, Offer.Length)] : Story[Turn(turn, Story.Length)];

        /// <summary>...and for one who is too fast for the mat.</summary>
        public static string TooFast(int turn) => Slow[Turn(turn, Slow.Length)];

        /// <summary>To a rider with a hurt skier on the sled.</summary>
        public const string Towing = "Get them home first! We'll be here.";

        /// <summary>How many lines the whole story has.</summary>
        public static int StoryLines => Story.Length;

        /// <summary>What a rider on the mat is asked. Taking the sled ends the run they are on, and it says so.</summary>
        public const string AskTitle = "TAKE THE DOGSLED?", AskLine = "This run ends here, and a race begins.";
        public const string AskYes = "RACE", AskNo = "RIDE ON";

        /// <summary>Under the camp's welcome for somebody without a dog.</summary>
        public const string NeedLeader = "THE TEAM NEEDS A LEAD DOG";

        #endregion

        #region Said on the way

        private static readonly string[] RivalPassing = { "On by! Lovely team you've got!", "Coming through! Hello, dogs!", "See you at the river!", "Hup hup! Good dogs!" };
        private static readonly string[] RivalPassed = { "Ooh, nicely done!", "We'll catch you by the lake!", "Look at them go!", "Save us some snow!" };
        private static readonly string[] Tangled = { "Not that way! The OTHER left!", "Who tied this knot?", "Everybody hold still. Not you, sled." };
        private static readonly string[] Tipped = { "Whoa, one runner!", "Lean! Lean the other way!", "I meant to do that!" };
        private static readonly string[] Smelled = { "Leave it! It's only a squirrel!", "No sniffing in a race!", "Yes, a tree. Very nice. Go on!" };

        /// <summary>A rival going by the rider, and one the rider goes by.</summary>
        public static string Passing(int turn) => RivalPassing[Turn(turn, RivalPassing.Length)];
        public static string BeingPassed(int turn) => RivalPassed[Turn(turn, RivalPassed.Length)];

        /// <summary>A rival whose team has made a mistake.</summary>
        public static string Slipped(DogRaceSlip slip, int turn)
        {
            switch (slip)
            {
                case DogRaceSlip.Tangle: return Tangled[Turn(turn, Tangled.Length)];
                case DogRaceSlip.Tip: return Tipped[Turn(turn, Tipped.Length)];
                case DogRaceSlip.Nosy: return Smelled[Turn(turn, Smelled.Length)];
                default: return string.Empty;
            }
        }

        /// <summary>Every line that is said (for tests).</summary>
        public static string[][] AllLines => new[] { Story, Offer, Slow, new[] { Towing }, RivalPassing, RivalPassed, Tangled, Tipped, Smelled };

        private static int Turn(int turn, int count) => (turn % count + count) % count;

        #endregion
    }
}
