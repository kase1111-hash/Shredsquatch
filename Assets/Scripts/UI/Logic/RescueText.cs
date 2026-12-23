using System;
using System.Globalization;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// Every word of a ski rescue: the mode's line on the title, the metres on the HUD, the banners, the
    /// results and what the patients and the patrol say. The injured are in good spirits, and nobody is
    /// ever blamed. Engine-free.
    /// </summary>
    public static class RescueText
    {
        /// <summary>Seconds from one writing of the metres to the next.</summary>
        public const float RefreshSeconds = 0.2f;

        /// <summary>Seconds a banner stays up.</summary>
        public const float BannerSeconds = 3f;

        /// <summary>The mode's line on the title.</summary>
        public const string Hint = "Tow hurt skiers down to the lodge. Wreck with one on the sled and it is over.";

        /// <summary>The mode on the title's row and the pause page.</summary>
        public const string ModeName = "Ski Rescue";

        public const string StartTitle = "SKI RESCUE";
        public const string StartLine = "Somebody is hurt below. Follow the orange smoke!";

        /// <summary>The arrow shows while the skier is further than this off the rider's line (m).</summary>
        public const float ArrowBeyond = 5f;

        /// <summary>The arrow's words, on the side the skier is.</summary>
        public const string Arrow = "SKIER";

        /// <summary>The row that fills up on the way to the lodge.</summary>
        public const string TowRow = "TO LODGE";

        /// <summary>What a delivery is called where its points pop up.</summary>
        public const string Bonus = "Skier Rescued";

        /// <summary>Under the title's name of a rescue run that broke a record.</summary>
        public const string NewBest = "BEST RESCUE YET!";

        /// <summary>Under this far short the end is a near thing (m).</summary>
        public const double SoCloseWithin = 200;

        #region HUD

        /// <summary>"SKIER 320 m" on the way to one.</summary>
        public static string ToSkier(double metres) => "SKIER " + Metres(metres);

        /// <summary>"LODGE 840 m" with one on the sled.</summary>
        public static string ToLodge(double metres) => "LODGE " + Metres(metres);

        /// <summary>
        /// Metres as they are shown: to the metre when near, in tens from 100 m and hundreds from a kilometre.
        /// Rounded up, so it says 0 only when it is over. Two that show the same are the same number.
        /// </summary>
        public static int Shown(double metres)
        {
            int whole = (int)Math.Ceiling(Math.Max(0.0, metres) - 1e-6);
            if (whole <= 100) return whole;
            int step = whole <= 1000 ? 10 : 100;
            return (whole + step - 1) / step * step;
        }

        private static string Metres(double metres)
        {
            int shown = Shown(metres);
            return shown < 1000
                ? shown.ToString(CultureInfo.InvariantCulture) + " m"
                : (shown / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + " km";
        }

        /// <summary>The best under the distance: "BEST 3 SAVED", or that this is the first run.</summary>
        public static string Best(int rescued, int score)
        {
            return rescued > 0 ? "BEST " + rescued + " SAVED" : score > 0 ? "BEST 0 SAVED" : "FIRST RESCUE";
        }

        #endregion

        #region Banners

        public static string Title(in RescueNews news)
        {
            switch (news.Moment)
            {
                case RescueMoment.PickedUp: return "SKIER ON BOARD";
                case RescueMoment.Delivered: return news.AtAlpineLodge ? "SAFE AT THE ALPINE LODGE" : "SAFE AT THE LODGE";
                case RescueMoment.Missed: return news.SameSkier ? "YOU RODE PAST" : "PATROL HAS THEM";
                case RescueMoment.Hurt: return news.Metres < SoCloseWithin ? "SO CLOSE!" : "YOUR PATIENT!";
                default: return string.Empty;
            }
        }

        public static string Line(in RescueNews news)
        {
            switch (news.Moment)
            {
                case RescueMoment.PickedUp: return Metres(news.Metres) + " to the lodge. Easy does it!";
                case RescueMoment.Delivered:
                    return "+" + UiText.Number(news.Points) + ". " + Skiers(news.Delivered) + " so far. On to the next!";
                case RescueMoment.Missed:
                    return news.SameSkier ? "They wait further down. Follow the smoke." : "Another skier needs you further down.";
                case RescueMoment.Hurt: return Short(news.Metres);
                default: return string.Empty;
            }
        }

        #endregion

        #region Results

        /// <summary>"340 m short of the lodge".</summary>
        public static string Short(double metres) => Exact(metres) + " short of the lodge";

        /// <summary>The headline of a run that ended with somebody on the sled.</summary>
        public static string Headline(double metres) => Exact(metres) + " SHORT OF THE LODGE";

        // The score line itself: to the metre, however far
        private static string Exact(double metres)
        {
            double whole = Math.Ceiling(Math.Max(0.0, metres) - 1e-6);
            return whole < 1000.0
                ? whole.ToString("0", CultureInfo.InvariantCulture) + " m"
                : (whole / 1000.0).ToString("0.00", CultureInfo.InvariantCulture) + " km";
        }

        /// <summary>Lines Results may take beside what the results always say of a run.</summary>
        public const int ResultLines = 2;

        /// <summary>What a rescue came to, for the results: a line each.</summary>
        public static string Results(RunStats run, RunResult result, RunEndReason reason, Difficulty difficulty)
        {
            string text = string.Empty;

            // The headline has it already when the patient was hurt
            if (run.Towing && reason != RunEndReason.PatientHurt) text = "Last skier: " + Short(run.RescueMetresLeft) + "\n";
            text += "Skiers brought in: " + UiText.Number(run.Rescued) + "\n";
            text += "Rescue score: " + UiText.Number(run.RescueScore) + "\n";
            if (result.NewBestRescue)
            {
                return text + (result.PreviousBestRescueScore > 0
                    ? "Your old best was " + UiText.Number(result.PreviousBestRescueScore) + "."
                    : "The first one to beat.");
            }
            return text + DifficultyText.On("Best", difficulty) + ": " + UiText.Number(result.PreviousBestRescueScore)
                + " (" + Skiers(Math.Max(result.PreviousBestRescued, run.Rescued)) + ")";
        }

        private static string Skiers(int count) => count == 1 ? "1 skier" : UiText.Number(count) + " skiers";

        #endregion

        #region Said on the slope

        private static readonly string[] Waiting =
        {
            "Over here! I'm the horizontal one!", "Yoo-hoo! Follow the smoke!", "Take your time. I'm not going anywhere.",
            "I tried to pet a tree. At 60.", "The mogul started it!", "Hello! Is this sled taken?", "My skis went left. I didn't."
        };

        private static readonly string[] OnBoard =
        {
            "Best ambulance ever!", "Home, please. Scenic route is fine.", "Ooh, a blanket!",
            "I've always wanted a chauffeur.", "Mind the bumps! I am one big bruise.", "Is there a snack trolley?", "Wagons ho!"
        };

        private static readonly string[] InTheAir =
        {
            "Wheee! I mean, ow!", "Are we FLYING?!", "I can see the lodge from here!", "Tell me when it's over!",
            "My doctor said no jumping!", "Again! Again!"
        };

        private static readonly string[] Hurt =
        {
            "Ow! That was my GOOD leg!", "I'm fine! Mostly. Partly.", "And I had just stopped hurting!",
            "Not your fault. That bump was rude.", "Can we try that again, but slower?"
        };

        private static readonly string[] Thanks =
        {
            "You are my hero! Cocoa is on me!", "Five stars. Would crash again!", "We made it! Feel my heart!",
            "I'll name my next cast after you!", "Smoothest ride of my life!", "Thank you, thank you, thank you!"
        };

        private static readonly string[] PatrolAtSite =
        {
            "Over here! Sled's all packed!", "Swing by close, I'll hook you on!", "One to go, and hold the bumps!",
            "Nice and easy down to the lodge!", "They're all yours. Ride safe!"
        };

        private static readonly string[] PatrolAtLodge =
        {
            "We'll take it from here. Nice riding!", "Another one safe! Great job!", "Kettle's on. Brilliant work!",
            "That is how you do it!", "Good hands! More smoke below."
        };

        public const string PatrolAfterMiss = "No worries! I'll meet you further down.";

        /// <summary>The skier in the snow, as the rider comes near.</summary>
        public static string PatientWaiting(int turn) => Of(Waiting, turn);

        /// <summary>On the sled, as the rope comes tight.</summary>
        public static string PatientOnBoard(int turn) => Of(OnBoard, turn);

        /// <summary>On the sled, over a big jump.</summary>
        public static string PatientInTheAir(int turn) => Of(InTheAir, turn);

        /// <summary>After the wreck that ends the run.</summary>
        public static string PatientHurt(int turn) => Of(Hurt, turn);

        /// <summary>At the lodge.</summary>
        public static string PatientThanks(int turn) => Of(Thanks, turn);

        /// <summary>The patroller beside the skier.</summary>
        public static string Patroller(int turn) => Of(PatrolAtSite, turn);

        /// <summary>The patroller at the lodge.</summary>
        public static string PatrollerThanks(int turn) => Of(PatrolAtLodge, turn);

        private static string Of(string[] lines, int turn) => lines[(turn % lines.Length + lines.Length) % lines.Length];

        /// <summary>Every line there is (for tests).</summary>
        public static string[][] AllLines => new[] { Waiting, OnBoard, InTheAir, Hurt, Thanks, PatrolAtSite, PatrolAtLodge, new[] { PatrolAfterMiss } };

        #endregion
    }
}
