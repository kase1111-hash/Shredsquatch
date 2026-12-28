using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The receipt and the credits: what they say, that it fits every version of their pages, and
    /// the clocks that print the one and roll the other.
    /// </summary>
    [TestFixture]
    public class EndingTextTests
    {
        // The built-in font: a line is 1.15 x its size; a mixed-case character runs about half of
        // it and a bold one a little more
        private const float LineHeight = 1.15f;
        private const float CharWidth = 0.56f;

        private static readonly UiFormat[] Formats = { UiFormat.Wide, UiFormat.Tall };
        private static readonly bool[] Versions = { false, true };

        /// <summary>A run that did everything there is, a lot of it.</summary>
        private static RunStats LongRun()
        {
            var run = new RunStats
            {
                Distance = 1234.56f, RunSeconds = 59999.999, CoinsCollected = 123456, MaxSpeed = 141f, MaxCombo = 88,
                TrickCount = 12345, Wipeouts = 1234, Throws = 12345, Hits = 12345, BestAir = 12.34f, Grabs = 9999,
                BestTrick = 123456, NearMisses = 1234, Slaloms = 123, CleanSlaloms = 99, Flocks = 999, Herds = 999,
                Foxes = 999, Powerups = 999, GauntletGames = 99, GauntletWins = 99, GauntletTaken = 999, MiniGameWins = 99, BiggestFish = 12340
            };
            run.RecordGrind(12345f);
            foreach (ScoreSource source in Enum.GetValues(typeof(ScoreSource)))
            {
                run.AddPoints(source, 12345678);
                run.AddPoints(source, 1);
            }
            return run;
        }

        private static List<string[]> Receipt(RunStats run, Difficulty difficulty = Difficulty.Normal)
        {
            var labels = new List<string>();
            var values = new List<string>();
            ReceiptText.Build(run, labels, values);
            Assert.AreEqual(ReceiptText.FixedLines, labels.Count);
            List<string[]> rows = Rows(labels, values);
            rows.AddRange(Counts(run, difficulty));
            return rows;
        }

        /// <summary>What the receipt has in its two columns, in reading order.</summary>
        private static List<string[]> Counts(RunStats run, Difficulty difficulty = Difficulty.Normal)
        {
            var labels = new List<string>();
            var values = new List<string>();
            ReceiptText.BuildCounts(run, labels, values, difficulty);
            return Rows(labels, values);
        }

        private static List<string[]> Rows(List<string> labels, List<string> values)
        {
            Assert.AreEqual(labels.Count, values.Count);
            var rows = new List<string[]>();
            for (int i = 0; i < labels.Count; i++) rows.Add(new[] { labels[i], values[i] });
            return rows;
        }

        private static string Text(List<string[]> rows)
        {
            return string.Join("\n", rows.ConvertAll(r => r[0] + " " + r[1]));
        }

        private static string Value(List<string[]> rows, string label)
        {
            string[] row = rows.Find(r => r[0] == label);
            Assert.IsNotNull(row, label);
            return row[1];
        }

        [Test]
        public void TheReceipt_ListsWhatEveryCoffeeCameWith()
        {
            var run = new RunStats
            {
                CoinsCollected = 412, Distance = 23.456f, RunSeconds = 4264.3829, BestAir = 3.4159f, Throws = 57, Hits = 36
            };
            run.AddPoints(ScoreSource.Bear, 500);
            run.AddPoints(ScoreSource.Bear, 500);
            run.AddPoints(ScoreSource.Snowman, 100);
            Assert.AreEqual(CoffeeSale.Sold, run.BuyCoffee());

            List<string[]> rows = Receipt(run);
            Assert.AreEqual("412", Value(rows, "Total coins"));
            Assert.AreEqual("-100", Value(rows, "Coffee"));
            Assert.AreEqual("312", Value(rows, "Coins left"));
            Assert.AreEqual("63% (36 of 57)", Value(rows, "Snowball hits"));
            Assert.AreEqual("71:04.382", Value(rows, "Time to buy a coffee"));
            Assert.AreEqual("23.45 km", Value(rows, "Distance traveled"));
            Assert.AreEqual("3.42 s", Value(rows, "Max hang time"));
            Assert.AreEqual("2", Value(rows, "Bears tagged"));
            Assert.AreEqual("1", Value(rows, "Snowmen disassembled"));

            // The second coffee adds up as well
            Assert.AreEqual(CoffeeSale.Sold, run.BuyCoffee());
            rows = Receipt(run);
            Assert.AreEqual("312", Value(rows, "Total coins"));
            Assert.AreEqual("212", Value(rows, "Coins left"));
        }

        [Test]
        public void TheReceipt_OfAQuietRun_StillNamesTheBearsAndTheSnowmen()
        {
            var run = new RunStats { CoinsCollected = 100 };
            run.BuyCoffee();
            List<string[]> rows = Receipt(run);
            Assert.AreEqual("0", Value(rows, "Bears tagged"));
            Assert.AreEqual("0", Value(rows, "Snowmen disassembled"));
            Assert.AreEqual(ReceiptText.NoThrows, Value(rows, "Snowball hits"));
            Assert.AreEqual(11, rows.Count, "nothing else to say");
        }

        [Test]
        public void BothSales_PrintTheSameReceipt()
        {
            // Told apart by one point of score only: that line aside, the same paper, and no word of
            // what the other one does
            RunStats sold = new RunStats { CoinsCollected = 150, Distance = 101f };
            RunStats done = new RunStats { CoinsCollected = 150, Distance = 101f };
            sold.AddPoints(ScoreSource.Trick, CoffeeRules.FinishScore - 1);
            done.AddPoints(ScoreSource.Trick, CoffeeRules.FinishScore);
            Assert.AreEqual(CoffeeSale.Sold, sold.BuyCoffee());
            Assert.AreEqual(CoffeeSale.SoldAndDone, done.BuyCoffee());

            List<string[]> a = Receipt(sold);
            List<string[]> b = Receipt(done);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i][0], b[i][0]);
                if (a[i][0] != "Trick score") Assert.AreEqual(a[i][1], b[i][1], a[i][0]);
            }
        }

        [Test]
        public void EverySource_IsCountedOnTheReceipt()
        {
            foreach (ScoreSource source in Enum.GetValues(typeof(ScoreSource)))
            {
                // The coins are the receipt's first line, and the bears and the snowmen are on every one
                if (source == ScoreSource.Coin) continue;
                var run = new RunStats { CoinsCollected = 100 };
                run.BuyCoffee();
                for (int i = 0; i < 37; i++) run.AddPoints(source, 10);
                List<string[]> rows = Receipt(run).FindAll(r => r[1] == "37");
                Assert.AreEqual(1, rows.Count, source + " has one line of its own");
                if (source != ScoreSource.Bear && source != ScoreSource.Snowman) Assert.AreEqual(1, Counts(run).Count, source.ToString());
            }
        }

        [Test]
        public void EveryNumberTheRunKeeps_IsOnTheReceipt()
        {
            // The ones that are not, and why: a new one has to be put on the receipt or named here
            var aside = new Dictionary<string, string>
            {
                { nameof(RunStats.TrickCount), "tricks landed go by their source, as grinds do" },
                { nameof(RunStats.Grinds), "grinds go by their source, the lines fallen off included" },
                { nameof(RunStats.TargetsHit), "each kind of target has its own line" },
                { nameof(RunStats.TargetPoints), "in the trick score" },
                { nameof(RunStats.CleanSince), "where a stretch began, not a count" },
                { nameof(RunStats.BestCleanStretch), "a distance, on the credits" },
                { nameof(RunStats.Hits), "a share of the throws" },
                { nameof(RunStats.Rescued), "skiers go by their source, as tricks do" },
                { nameof(RunStats.RescueMetresLeft), "said while somebody is on the sled (Towing)" },
                { nameof(RunStats.CurlingGames), "games of curling go by their source, as tricks do" },
                { nameof(RunStats.GauntletGames), "snow gauntlets go by theirs" },
                { nameof(RunStats.DogLaps), "no dogsled race stops for a coffee" },
                { nameof(RunStats.DogPlace), "nor this" },
                { nameof(RunStats.BestDogLap), "nor this" }
            };
            var plain = new RunStats { CoinsCollected = 500 };
            string without = Text(Receipt(plain));
            foreach (System.Reflection.FieldInfo field in typeof(RunStats).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
            {
                var run = new RunStats { CoinsCollected = 500 };
                field.SetValue(run, Convert.ChangeType(7, field.FieldType));
                Assert.AreEqual(!aside.ContainsKey(field.Name), Text(Receipt(run)) != without, field.Name);
            }
        }

        [Test]
        public void TheReceipt_NamesTheDifficulty_UnlessItIsNormal()
        {
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                var labels = new List<string>();
                var values = new List<string>();
                ReceiptText.BuildCounts(new RunStats { TrickCount = 3 }, labels, values, difficulty);
                Assert.AreEqual(difficulty == Difficulty.Normal ? -1 : 0, labels.IndexOf("Difficulty"));
                if (difficulty != Difficulty.Normal) Assert.AreEqual(Difficulties.Name(difficulty), values[0]);
            }
        }

        [Test]
        public void ALongRun_LosesNothingFromItsReceipt()
        {
            RunStats run = LongRun();
            run.Coffees = 2;
            run.BuyCoffee();
            List<string[]> rows = Receipt(run);
            Assert.Greater(rows.Count, 40);
            foreach (string label in new[]
            {
                "Foxes found", "Flocks put up", "Elk herds scattered", "Wipeouts", "Cars jumped", "Plows jumped", "Chairs hopped",
                "Gondolas hopped", "Boulders hopped", "Car close calls", "Rock/ice close calls", "Grabs", "Moguls mugged", "Power-ups"
            })
            {
                Value(rows, label);
            }
            var once = new HashSet<string>();
            foreach (string[] row in rows)
            {
                Assert.IsTrue(once.Add(row[0]), row[0] + " twice");
                Assert.AreNotEqual("0", row[1], row[0]);
            }
        }

        [Test]
        public void OneNameMeansOneNumber_OnTheReceipt_TheResults_AndTheCredits()
        {
            var run = new RunStats { CoinsCollected = 100, TrickCount = 65 };
            for (int i = 0; i < 40; i++) run.AddPoints(ScoreSource.Trick, 100);
            for (int i = 0; i < 25; i++) run.AddPoints(ScoreSource.Grind, 100);
            run.BuyCoffee();

            List<string[]> receipt = Receipt(run);
            Dictionary<string, string> results = Results(run);
            var credits = new CreditsText(run);
            foreach (KeyValuePair<string, string> count in new Dictionary<string, string> { { "Tricks landed", "40" }, { "Grinds", "25" } })
            {
                Assert.AreEqual(count.Value, Value(receipt, count.Key));
                Assert.AreEqual(count.Value, results[count.Key]);
                Assert.AreEqual(count.Value, credits.Counts.Split('\n')[Array.IndexOf(credits.Labels.Split('\n'), count.Key)]);
            }
        }

        private static Dictionary<string, string> Results(RunStats run)
        {
            string[] labels = ResultsText.Labels(run).Split('\n');
            string[] values = ResultsText.Values(run).Split('\n');
            Assert.AreEqual(labels.Length, values.Length, "two columns of the same lines");
            var rows = new Dictionary<string, string>();
            for (int i = 0; i < labels.Length; i++) rows.Add(labels[i], values[i]);
            return rows;
        }

        [Test]
        public void TheResults_LeaveTheTargetsOut_OfARunThatHitNone()
        {
            var run = new RunStats { Distance = 20f, RunSeconds = 600.0, MaxCombo = 3, CoinsCollected = 12, MaxSpeed = 140f };
            run.AddPoints(ScoreSource.Trick, 5000);
            Dictionary<string, string> rows = Results(run);
            Assert.IsFalse(rows.ContainsKey("Targets hit"));
            Assert.AreEqual("12 (x2 tricks)", rows["Coins"]);
            Assert.AreEqual("10:00", rows["Time"]);
            Assert.AreEqual("x2 no-crash  x1.5 speed", rows["Bonus"]);
            Assert.AreEqual("90,000", rows["Total score"]);

            run.RecordTarget(100);
            rows = Results(run);
            Assert.AreEqual("1  (+100)", rows["Targets hit"]);
            Assert.AreEqual("none", Results(new RunStats())["Bonus"]);
        }

        [Test]
        public void TheCredits_NameWhatTheTotalWasMultipliedBy_JustBeforeIt()
        {
            var fast = new RunStats { Distance = 20f, RunSeconds = 600.0 };
            fast.AddPoints(ScoreSource.Trick, 5000);
            var credits = new CreditsText(fast);
            string[] labels = credits.Labels.Split('\n');
            string[] values = credits.Values.Split('\n');
            int total = Array.IndexOf(labels, "Total score");
            Assert.AreEqual("Streak bonus", labels[total - 2]);
            Assert.AreEqual("x2", values[total - 2]);
            Assert.AreEqual("Speed bonus", labels[total - 1]);
            Assert.AreEqual("x1.5", values[total - 1]);
            Assert.AreEqual("90,000", values[total], "20 km x 1.5 for the tricks x 2 x 1.5");

            // One alone: 3 km without a wipeout, slowly
            labels = new CreditsText(new RunStats { Distance = 3f, RunSeconds = 600.0 }).Labels.Split('\n');
            Assert.AreEqual("Streak bonus", labels[Array.IndexOf(labels, "Total score") - 1]);
            Assert.AreEqual(-1, Array.IndexOf(labels, "Speed bonus"));

            // And neither when the total is the plain one
            labels = new CreditsText(new RunStats { Distance = 0.5f, RunSeconds = 600.0 }).Labels.Split('\n');
            Assert.AreEqual(-1, Array.IndexOf(labels, "Streak bonus"));
            Assert.AreEqual(-1, Array.IndexOf(labels, "Speed bonus"));
        }

        [Test]
        public void TheReceiptsColumns_RunLevel_AndComeOutWithTheirLines()
        {
            var labels = new List<string> { "a", "b", "c", "d", "e" };
            var to = new System.Text.StringBuilder();
            Assert.AreEqual(3, ReceiptText.CountRows(5));
            Assert.AreEqual(ReceiptText.FixedLines + 4, ReceiptText.Lines(5));
            Assert.AreEqual(ReceiptText.FixedLines, ReceiptText.Lines(0), "no blank line under a quiet run's");

            int blank = ReceiptText.FixedLines + 1;
            for (int printed = 0; printed <= blank; printed++) Assert.AreEqual(0, ReceiptText.RowsPrinted(printed, 5));
            Assert.AreEqual(1, ReceiptText.RowsPrinted(blank + 1, 5));
            Assert.AreEqual(3, ReceiptText.RowsPrinted(blank + 3, 5));
            Assert.AreEqual(3, ReceiptText.RowsPrinted(blank + 5, 5), "the foot is no row");

            string above = new string('\n', blank);
            ReceiptText.WriteColumn(to, labels, 0, 0);
            Assert.AreEqual(string.Empty, to.ToString());
            ReceiptText.WriteColumn(to, labels, 0, 2);
            Assert.AreEqual(above + "a\nc", to.ToString());
            ReceiptText.WriteColumn(to, labels, 1, 3);
            Assert.AreEqual(above + "b\nd\n", to.ToString(), "an odd one out leaves its neighbour empty");
            ReceiptText.Write(to, labels, 2);
            Assert.AreEqual("a\nb", to.ToString());
            ReceiptText.Write(to, labels, 99);
            Assert.AreEqual("a\nb\nc\nd\ne", to.ToString());
        }

        [Test]
        public void TheReceipt_FitsItsPaper_InEveryVersion()
        {
            RunStats run = LongRun();
            run.BuyCoffee();
            List<string[]> rows = Receipt(run).GetRange(0, ReceiptText.FixedLines);
            List<string[]> counts = Counts(run);
            foreach (string[] count in counts)
            {
                // A run's points and metres can be long; the longest names have small numbers
                Assert.LessOrEqual(count[0].Length + 1 + count[1].Length, ReceiptText.ColumnCharacters, count[0] + " " + count[1]);
            }

            foreach (UiFormat format in Formats)
            {
                foreach (bool phone in Versions)
                {
                    UiScreen page = MenuLayout.BuildReceipt(format, phone);
                    float height = format == UiFormat.Wide ? 935f : 1290f;
                    float width = format == UiFormat.Wide ? 1610f : 900f;
                    Dictionary<string, UiRect> rects = UiLayoutSolver.Solve(page, width, height);
                    int font = page.Find(MenuLayout.ReceiptLabels).FontSize;
                    UiRect box = rects[MenuLayout.ReceiptLabels];
                    string at = $"{format} phone {phone}";

                    foreach (string[] row in rows)
                    {
                        Assert.LessOrEqual((row[0].Length + row[1].Length + 1) * CharWidth * font, box.W, $"{at}: {row[0]} {row[1]}");
                    }
                    Assert.LessOrEqual(ReceiptText.Foot.Length * 0.72f * font, box.W, at);

                    // Both columns hold their widest, side by side with a gap between them
                    UiRect left = rects[MenuLayout.ReceiptLeftLabels];
                    UiRect right = rects[MenuLayout.ReceiptRightLabels];
                    Assert.GreaterOrEqual(left.W, ReceiptText.ColumnCharacters * CharWidth * font, at);
                    Assert.AreEqual(left.W, right.W, 0.01f, at);
                    Assert.GreaterOrEqual(right.X - left.Right, 30f, at);
                    Assert.AreEqual(left, rects[MenuLayout.ReceiptLeftValues], at);
                    Assert.AreEqual(right, rects[MenuLayout.ReceiptRightValues], at);

                    // One size and one top for every text, so that their lines run level, where
                    // GameFlowUI thinks they are when it cuts the paper
                    foreach (string id in new[]
                    {
                        MenuLayout.ReceiptLabels, MenuLayout.ReceiptValues, MenuLayout.ReceiptLeftLabels, MenuLayout.ReceiptLeftValues,
                        MenuLayout.ReceiptRightLabels, MenuLayout.ReceiptRightValues, MenuLayout.ReceiptFoot
                    })
                    {
                        Assert.AreEqual(font, page.Find(id).FontSize, $"{at} {id}");
                        Assert.AreEqual(rects[MenuLayout.ReceiptPaper].Top - MenuLayout.ReceiptTop, rects[id].Top, 0.01f, $"{at} {id}");
                    }
                    Assert.LessOrEqual(box.Top, rects[MenuLayout.ReceiptHead].Y, at);

                    // The window reaches the top of the screen, and stands on the till's slot
                    UiRect window = rects[MenuLayout.ReceiptWindow];
                    Assert.AreEqual(height, window.Top, 0.01f, at);
                    Assert.AreEqual(window.Y, rects[MenuLayout.ReceiptPaper].Y, 0.01f, at);
                    Assert.That(window.Top - rects[MenuLayout.ReceiptPaper].Top, Is.InRange(8f, 60f), at + ": the head clear of the screen's edge");
                    Assert.Less(window.Y - rects["receiptSlot"].Top, 1f, at);
                }
            }
        }

        [TestCase(1600f, 900f, false, 30, TestName = "OnADesktop_ThirtyCountsShowAtOnce")]
        [TestCase(844f, 390f, true, 18, TestName = "OnAPhoneSideways_EighteenCountsShowAtOnce")]
        [TestCase(390f, 844f, true, 40, TestName = "OnAPhoneUpright_EveryCountShowsAtOnce")]
        public void HowMuchOfTheReceiptShowsAtOnce(float screenWidth, float screenHeight, bool phone, int counts)
        {
            UiFormat format = UiFormats.ForScreen(screenWidth, screenHeight);
            UiLayoutSolver.CanvasSize(screenWidth, screenHeight, out float width, out float height, out _);
            UiScreen page = MenuLayout.BuildReceipt(format, phone);
            float room = UiLayoutSolver.Solve(page, width, height)[MenuLayout.ReceiptPaper].H;
            float line = page.Find(MenuLayout.ReceiptLabels).FontSize * LineHeight;
            float length = MenuLayout.ReceiptTop + (ReceiptText.Lines(counts) + MenuLayout.ReceiptFootLines) * line + MenuLayout.ReceiptBottom;
            Assert.LessOrEqual(length, room);
        }

        [Test]
        public void ThePrinter_PrintsTheSameLines_AtAnyFrameRate()
        {
            foreach (float fps in new[] { 24f, 60f, 144f, 240f })
            {
                var printer = new ReceiptPrinter();
                printer.Start(20);
                Assert.IsFalse(printer.Done);
                int came = 0;
                float seconds = 0f;
                float fed = 0f;
                while (!printer.Done)
                {
                    came += printer.Step(1f / fps);
                    seconds += 1f / fps;
                    Assert.AreEqual(came, printer.Printed);
                    Assert.GreaterOrEqual(printer.Feed, fed, "the paper never goes back in");
                    Assert.LessOrEqual(printer.Feed, 20f);
                    fed = printer.Feed;
                    Assert.Less(seconds, 10f);
                }
                Assert.AreEqual(20, came);
                Assert.AreEqual(ReceiptPrinter.LeadSeconds + 20 * ReceiptPrinter.LineSeconds, seconds, 1.5f / fps + 0.001f, fps + " fps");
                Assert.AreEqual(20f, printer.Feed);
                Assert.AreEqual(0, printer.Step(1f), "nothing more to print");
            }
        }

        [Test]
        public void ThePrinter_TakesAHitchCalmly_AndCanBeHurried()
        {
            var printer = new ReceiptPrinter();
            Assert.IsTrue(printer.Done, "nothing to print yet");
            printer.Start(18);
            Assert.AreEqual(0, printer.Step(5f), "a hitch as the page opens prints nothing");
            Assert.AreEqual(0, printer.Step(0f));
            Assert.AreEqual(0, printer.Step(float.NaN));
            printer.Finish();
            Assert.IsTrue(printer.Done);
            Assert.AreEqual(18, printer.Printed);

            printer.Start(3);
            Assert.IsFalse(printer.Done, "the next receipt starts over");
            Assert.AreEqual(0, printer.Printed);
        }

        [Test]
        public void EverySource_HasAnEntryOnTheCredits()
        {
            var labels = new HashSet<string>();
            foreach (ScoreSource source in Enum.GetValues(typeof(ScoreSource)))
            {
                string label = CreditsText.LabelOf(source);
                Assert.IsNotEmpty(label);
                Assert.LessOrEqual(label.Length, 24, label);
                Assert.IsTrue(labels.Add(label), label + " twice");

                var run = new RunStats();
                run.AddPoints(source, 1234);
                run.AddPoints(source, 1000);
                var credits = new CreditsText(run);
                int line = Array.IndexOf(credits.Labels.Split('\n'), label);
                Assert.GreaterOrEqual(line, 0, label);
                Assert.AreEqual("2", credits.Counts.Split('\n')[line]);
                Assert.AreEqual("+2,234", credits.Values.Split('\n')[line]);
            }
        }

        [Test]
        public void TheCreditsLines_AddUpToTheTrickScore()
        {
            var run = new RunStats();
            int points = 10;
            foreach (ScoreSource source in Enum.GetValues(typeof(ScoreSource))) run.AddPoints(source, points += 7);
            var credits = new CreditsText(run);
            int sum = 0;
            foreach (string value in credits.Values.Split('\n'))
            {
                if (value.StartsWith("+")) sum += int.Parse(value.Substring(1).Replace(",", ""));
            }
            Assert.AreEqual(run.TrickScore, sum);
        }

        [Test]
        public void TheCredits_EndWithTheNames_AndAThankYouFromBoth()
        {
            var credits = new CreditsText(LongRun());
            string[] centre = credits.Centre.Split('\n');
            Assert.AreEqual(credits.Lines, centre.Length);
            Assert.AreEqual(credits.Lines, credits.Labels.Split('\n').Length);
            Assert.AreEqual(credits.Lines, credits.Counts.Split('\n').Length);
            Assert.AreEqual(credits.Lines, credits.Values.Split('\n').Length);

            int kase = Array.IndexOf(centre, "Kase");
            int claude = Array.IndexOf(centre, "Claude");
            int thanks = Array.IndexOf(centre, CreditsText.ThankYou[0]);
            Assert.Greater(kase, centre.Length - credits.LastBlock);
            Assert.Greater(claude, kase);
            Assert.Greater(thanks, claude);
            StringAssert.Contains("Thank you", centre[thanks]);
            Assert.AreEqual("Kase and Claude", centre[centre.Length - 1]);

            // The last block fits the narrowest view it comes to rest in: the sideways phone's roll
            Assert.LessOrEqual(credits.LastBlock * LineHeight * 32f, 935f - 160f);
        }

        [Test]
        public void FromHardOn_TheCreditsEndWithANoteFromTheHunters()
        {
            CollectionAssert.AreEqual(new CreditsText(LongRun()).Centre.Split('\n'), new CreditsText(LongRun(), Difficulty.Normal).Centre.Split('\n'));
            Assert.AreSame(CreditsText.ThankYou, CreditsText.NoteFor(Difficulty.Easy));
            Assert.AreSame(CreditsText.ThankYou, CreditsText.NoteFor(Difficulty.Normal));
            Assert.AreNotSame(CreditsText.NoteFor(Difficulty.Hard), CreditsText.NoteFor(Difficulty.Extreme));
            Assert.Less(CreditsText.ExtremeNote.Length, CreditsText.HardNote.Length, "Extreme's is short: more comes after it");

            foreach (Difficulty difficulty in new[] { Difficulty.Hard, Difficulty.Extreme })
            {
                var credits = new CreditsText(LongRun(), difficulty);
                string[] centre = credits.Centre.Split('\n');
                string[] note = CreditsText.NoteFor(difficulty);
                Assert.AreEqual(credits.Lines, centre.Length);
                CollectionAssert.IsSubsetOf(CreditsText.Names, centre, "who made it is still said");
                CollectionAssert.AreEqual(note, new List<string>(centre).GetRange(centre.Length - note.Length, note.Length));
                Assert.AreEqual("the Sasquatch and all the yetis", centre[centre.Length - 1], "signed by them");
                CollectionAssert.DoesNotContain(centre, CreditsText.ThankYou[0]);

                // At rest on the narrowest view, and no line longer than the one from the makers
                Assert.LessOrEqual(credits.LastBlock * LineHeight * 32f, 935f - 160f, difficulty.ToString());
                foreach (string line in note)
                {
                    Assert.LessOrEqual(line.Length, 37, line);

                    // The results say what is open now, and nothing here says it before them
                    foreach (string secret in new[] { "extreme", "unlock", "mode", "film", "again" })
                    {
                        Assert.Less(line.IndexOf(secret, StringComparison.OrdinalIgnoreCase), 0, line);
                    }
                }
            }
        }

        [Test]
        public void TheCredits_FitTheirColumns_InEveryVersion([Values] Difficulty difficulty)
        {
            var credits = new CreditsText(LongRun(), difficulty);
            string[] centre = credits.Centre.Split('\n');
            string[] labels = credits.Labels.Split('\n');
            string[] counts = credits.Counts.Split('\n');
            string[] values = credits.Values.Split('\n');
            foreach (UiFormat format in Formats)
            {
                foreach (bool phone in Versions)
                {
                    UiScreen page = MenuLayout.BuildCredits(format, phone);
                    Dictionary<string, UiRect> rects = UiLayoutSolver.Solve(page,
                        format == UiFormat.Wide ? 1610f : 900f, format == UiFormat.Wide ? 935f : 1290f);
                    int font = page.Find(MenuLayout.CreditsLabels).FontSize;
                    foreach (string id in new[] { MenuLayout.CreditsCentre, MenuLayout.CreditsCounts, MenuLayout.CreditsValues })
                    {
                        Assert.AreEqual(font, page.Find(id).FontSize, "the columns' lines run level");
                        Assert.AreEqual(rects[MenuLayout.CreditsLabels].Top, rects[id].Top, 0.01f, id);
                    }

                    float width = rects[MenuLayout.CreditsPage].W;
                    float countRight = rects[MenuLayout.CreditsCounts].Right - rects[MenuLayout.CreditsPage].X;
                    float wide = CharWidth * font;
                    for (int i = 0; i < labels.Length; i++)
                    {
                        string at = $"{format} phone {phone}: {centre[i]}{labels[i]} {counts[i]} {values[i]}";
                        Assert.LessOrEqual(centre[i].Length * wide, width, at);
                        Assert.LessOrEqual(labels[i].Length * wide, countRight - counts[i].Length * wide, at);
                        Assert.LessOrEqual(values[i].Length * wide, counts[i].Length > 0 ? width - countRight : width - labels[i].Length * wide, at);
                    }
                }
            }
        }

        [Test]
        public void TheRoll_TakesTheSameTime_AtAnyFrameRate()
        {
            foreach (float fps in new[] { 30f, 60f, 240f })
            {
                var roll = new CreditRoll();
                Assert.IsTrue(roll.Done);
                roll.Start(80, 16);
                float seconds = 0f;
                while (!roll.Done)
                {
                    double before = roll.Line;
                    roll.Step(1f / fps, false);
                    seconds += 1f / fps;
                    Assert.GreaterOrEqual(roll.Line, before);
                    Assert.Less(seconds, 120f);
                }
                Assert.AreEqual(72.0, roll.Line, 1e-6, "the middle of the last block in the middle of the screen");
                Assert.AreEqual(CreditRoll.HoldSeconds + 72f / CreditRoll.LinesPerSecond, seconds, 2f / fps + 0.01f, fps + " fps");
            }
        }

        [Test]
        public void TheRoll_CanBeHurried_AndSkipped()
        {
            var slow = new CreditRoll();
            var fast = new CreditRoll();
            slow.Start(80, 16);
            fast.Start(80, 16);
            for (int i = 0; i < 300; i++)
            {
                slow.Step(0.01f, false);
                fast.Step(0.01f, true);
            }
            Assert.Greater(fast.Line, slow.Line * 4.0);

            slow.Finish();
            Assert.IsTrue(slow.Done);
            Assert.AreEqual(72.0, slow.Line);
            slow.Step(10f, true);
            Assert.AreEqual(72.0, slow.Line, "it stays on the note");
        }

        [Test]
        public void ShortOfCoins_TheRiderHearsThePriceAndTheCoins_AndNothingElse()
        {
            Assert.AreEqual("A coffee is 100 coins.\nYou have 37.", CoffeeText.TooPoor(37));
            Assert.AreEqual("A coffee is 100 coins.\nYou have 0.", CoffeeText.TooPoor(0));
        }

        [Test]
        public void TheResults_OfAFinishedGame_NameTheCoffee()
        {
            Assert.AreEqual("COFFEE BREAK", RunEndText.Title(RunEndReason.Coffee));
            StringAssert.Contains("101.32 km", RunEndText.Subtitle(RunEndReason.Coffee, "101.32 km"));
        }
    }
}
