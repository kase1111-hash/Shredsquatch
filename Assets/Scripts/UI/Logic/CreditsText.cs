using System;
using System.Text;
using Shredsquatch.Core;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The credits of a finished game: what became of everybody on the slope (CreditsCast), then
    /// everything the run was paid for, how often and how much, then what else it counted, then who
    /// made the game and a thank-you: from both of them, or, on Hard and past it, a note from the ones who ran
    /// behind the rider all that way (NoteFor). Four columns of the same number of lines, laid over
    /// one another so that they read as one page: Centre (headings, names, the note), Labels at the
    /// left, Counts in the middle and Values at the right. The cast's cards are no text: the columns
    /// leave their lines empty (CastLine).
    /// Engine-free.
    /// </summary>
    public sealed class CreditsText
    {
        /// <summary>Who made the game, in this order.</summary>
        public static readonly string[] Names = { "Kase", "Claude" };

        /// <summary>The note under the names, a line at a time (they never wrap).</summary>
        public static readonly string[] ThankYou =
        {
            "Thank you for riding with us.",
            "We loved building this mountain,",
            "and we hope you loved coming down it.",
            "Finish your coffee while it's hot.",
            "The snow will still be here.",
            "",
            "Kase and Claude"
        };

        /// <summary>The note in its place on Hard. The hunters' own words; nothing in it says that anything is open now.</summary>
        public static readonly string[] HardNote =
        {
            "Dear small rider,",
            "",
            "We are sorry about the roaring.",
            "It is how we say hello.",
            "We waved the whole way down,",
            "but you never once looked back.",
            "Then you stopped for coffee,",
            "and it smelled wonderful.",
            "Bring a spare board next time.",
            "One of us has always wanted a go.",
            "",
            "With muddy hugs,",
            "the Sasquatch and all the yetis"
        };

        /// <summary>...and past Hard: short, as what they really have to show comes after it (SasquatchFilmGate).</summary>
        public static readonly string[] ExtremeNote =
        {
            "Dear fast rider,",
            "",
            "We ran as hard as we could.",
            "You were quicker. We checked twice.",
            "So sit down and warm your toes.",
            "It is our turn now.",
            "",
            "the Sasquatch and all the yetis"
        };

        /// <summary>The note a run of a difficulty ends its credits with.</summary>
        public static string[] NoteFor(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Hard: return HardNote;
                case Difficulty.Extreme: return ExtremeNote;
                default: return ThankYou;
            }
        }

        private static readonly ScoreSource[] Sources = (ScoreSource[])Enum.GetValues(typeof(ScoreSource));

        private readonly StringBuilder _centre = new StringBuilder(1024);
        private readonly StringBuilder _labels = new StringBuilder(1024);
        private readonly StringBuilder _counts = new StringBuilder(512);
        private readonly StringBuilder _values = new StringBuilder(1024);

        public string Centre => _centre.ToString();
        public string Labels => _labels.ToString();
        public string Counts => _counts.ToString();
        public string Values => _values.ToString();

        /// <summary>Lines in every column.</summary>
        public int Lines { get; private set; }

        /// <summary>The lines at the end that stay on the screen: the names and the note.</summary>
        public int LastBlock { get; private set; }

        /// <summary>The line the first of the cast's cards begins at; the next is CreditsCast.BlockLines on.</summary>
        public int CastLine { get; }

        public CreditsText(RunStats run, Difficulty difficulty = Difficulty.Normal)
        {
            Heading("SHREDSQUATCH");
            Gap();
            Heading(CreditsCast.Heading);
            Gap();
            CastLine = Lines;
            for (int i = 0; i < CreditsCast.Count * CreditsCast.BlockLines; i++) Gap();
            Gap();
            if (run != null)
            {
                Row("Distance", UiText.Km(run.Distance));
                Row("Time", UiText.ClockMs(run.RunSeconds));
                Row("Top speed", UiText.Whole(run.MaxSpeed) + " km/h");
                Row("Average speed", UiText.Whole(run.AverageSpeedKmh) + " km/h");
                Gap();

                Heading("WHAT IT PAID");
                Gap();
                for (int i = 0; i < Sources.Length; i++)
                {
                    int times = run.TimesFrom(Sources[i]);
                    if (times <= 0) continue;
                    Line(string.Empty, LabelOf(Sources[i]), UiText.Number(times), "+" + UiText.Number(run.PointsFrom(Sources[i])));
                }
                Row("Trick score", UiText.Number(run.TrickScore));
                Gap();

                Heading("AND ALSO");
                Gap();
                Tally("Best single trick", run.BestTrick);
                Tally("Best combo", run.MaxCombo);
                Tally("Grabs", run.Grabs);
                if (run.BestAir > 0f) Row("Max hang time", UiText.Seconds(run.BestAir));
                if (run.GrindMetres > 0f) Row("Ground along the way", UiText.Whole(run.GrindMetres) + " m");
                if (run.LongestGrind > 0f) Row("Longest grind", UiText.Whole(run.LongestGrind) + " m");
                Tally("Snowballs thrown", run.Throws);
                if (run.Throws > 0) Row("Snowball hits", UiText.Percent(run.HitRate));
                Tally("Slaloms finished", run.Slaloms);
                Tally("Slaloms ridden clean", run.CleanSlaloms);
                Tally("Curling games won", run.CurlingWins);
                Tally("Snow gauntlets won", run.GauntletWins);
                Tally("Gauntlet snowballs taken", run.GauntletTaken);
                Tally("Mini games won", run.MiniGameWins);
                if (run.BiggestFish > 0) Row("Biggest fish", UiText.Kilos(run.BiggestFish));
                Tally("Flocks put up", run.Flocks);
                Tally("Elk herds scattered", run.Herds);
                Tally("Foxes found", run.Foxes);
                Tally("Trees and rocks brushed", run.NearMisses);
                Tally("Power-ups", run.Powerups);
                Tally("Wipeouts", run.Wipeouts);
                Row("Longest without a wipeout", UiText.Km(run.LongestCleanStretch));
                Tally("Coins collected", run.CoinsCollected);
                Tally("Coins spent on coffee", run.CoinsSpent);
                Tally("Coins spent on a snow bike", run.BikePrice);

                // What the total below was multiplied by, as the results page says it
                if (run.StreakMultiplier > 1f) Row("Streak bonus", UiText.Times(run.StreakMultiplier));
                if (run.SpeedMultiplier > 1f) Row("Speed bonus", UiText.Times(run.SpeedMultiplier));
                Row("Total score", UiText.Tenths(run.CalculateTotalScore()));
                Gap();
            }
            Gap();
            Gap();
            Gap();

            int before = Lines;
            Heading("MADE BY");
            Gap();
            for (int i = 0; i < Names.Length; i++) Heading(Names[i]);
            Gap();
            Gap();
            string[] note = NoteFor(difficulty);
            for (int i = 0; i < note.Length; i++) Heading(note[i]);
            LastBlock = Lines - before;
        }

        /// <summary>What a source is called on the roll. Every one has a name, so no points go unexplained.</summary>
        public static string LabelOf(ScoreSource source)
        {
            switch (source)
            {
                case ScoreSource.Other: return "Odds and ends";
                case ScoreSource.Trick: return "Tricks landed";
                case ScoreSource.Grind: return "Grinds";
                case ScoreSource.Coin: return "Coins";
                case ScoreSource.PerfectPop: return "Perfect pops";
                case ScoreSource.SlalomBonus: return "Slalom bonuses";
                case ScoreSource.Escape: return "Sasquatches escaped";
                case ScoreSource.GiveUp: return "Sasquatches worn out";
                case ScoreSource.ChairHop: return "Lift chairs hopped";
                case ScoreSource.CabinHop: return "Gondolas hopped";
                case ScoreSource.CarHop: return "Cars jumped";
                case ScoreSource.PlowHop: return "Snow plows jumped";
                case ScoreSource.TrafficCloseCall: return "Close calls with cars";
                case ScoreSource.RockCloseCall: return "Rock and ice close calls";
                case ScoreSource.BoulderHop: return "Boulders hopped";
                case ScoreSource.Sweat: return "Sweats worked up";
                case ScoreSource.Rescue: return "Skiers rescued";
                case ScoreSource.Snowman: return "Snowmen disassembled";
                case ScoreSource.WarningSign: return "Warning signs hit";
                case ScoreSource.InfoSign: return "Trail signs hit";
                case ScoreSource.Balloon: return "Balloons popped";
                case ScoreSource.ChristmasTree: return "Trees switched off";
                case ScoreSource.SasquatchStun: return "Sasquatches dazed";
                case ScoreSource.Bear: return "Bears tagged";
                case ScoreSource.Mogul: return "Business moguls mugged";
                case ScoreSource.SlalomGate: return "Slalom gates";
                case ScoreSource.HockeyPass: return "Hockey games crossed";
                case ScoreSource.HockeyGoal: return "Hockey goals";
                case ScoreSource.Curling: return "Curling games";
                case ScoreSource.SnowGauntlet: return "Snow gauntlets";
                case ScoreSource.GauntletHit: return "Gauntlet hits";
                case ScoreSource.IceFishing: return "Fishing trips";
                case ScoreSource.Darts: return "Darts games";
                case ScoreSource.Toasting: return "Marshmallow roasts";
                case ScoreSource.Shuffleboard: return "Shuffleboard games";
                case ScoreSource.SecondRail: return "Second rails caught";
                case ScoreSource.SleighPass: return "Sleighs passed";
                case ScoreSource.JumpGap: return "Gaps cleared";
                case ScoreSource.MooseDodge: return "Moose dodged";
                default: return source.ToString();
            }
        }

        private void Heading(string text) => Line(text, string.Empty, string.Empty, string.Empty);

        private void Gap() => Line(string.Empty, string.Empty, string.Empty, string.Empty);

        private void Row(string label, string value) => Line(string.Empty, label, string.Empty, value);

        private void Tally(string label, int count)
        {
            if (count > 0) Row(label, UiText.Number(count));
        }

        private void Line(string centre, string label, string count, string value)
        {
            if (Lines > 0)
            {
                _centre.Append('\n');
                _labels.Append('\n');
                _counts.Append('\n');
                _values.Append('\n');
            }
            _centre.Append(centre);
            _labels.Append(label);
            _counts.Append(count);
            _values.Append(value);
            Lines++;
        }
    }
}
