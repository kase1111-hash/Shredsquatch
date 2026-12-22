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
                Foxes = 999, Powerups = 999
            };
            run.RecordGrind(12345f);
            foreach (ScoreSource source in Enum.GetValues(typeof(ScoreSource)))
            {
                run.AddPoints(source, 12345678);
                run.AddPoints(source, 1);
            }
            return run;
        }

        private static List<string[]> Receipt(RunStats run)
        {
            var labels = new List<string>();
            var values = new List<string>();
            ReceiptText.Build(run, labels, values);
            Assert.AreEqual(labels.Count, values.Count);
            var rows = new List<string[]>();
            for (int i = 0; i < labels.Count; i++) rows.Add(new[] { labels[i], values[i] });
            return rows;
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
        public void TheReceipt_FitsItsPaper_InEveryVersion()
        {
            RunStats run = LongRun();
            run.BuyCoffee();
            List<string[]> rows = Receipt(run);
            Assert.AreEqual(ReceiptText.MaxLines, rows.Count, "a full paper");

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

                    Assert.GreaterOrEqual(box.H, (ReceiptText.MaxLines + MenuLayout.ReceiptFootLines) * LineHeight * font, at);
                    foreach (string[] row in rows)
                    {
                        Assert.LessOrEqual((row[0].Length + row[1].Length + 1) * CharWidth * font, box.W, $"{at}: {row[0]} {row[1]}");
                    }
                    Assert.LessOrEqual(ReceiptText.Foot.Length * 0.72f * font, box.W, at);
                    Assert.AreEqual(font, page.Find(MenuLayout.ReceiptValues).FontSize, at);
                    Assert.AreEqual(font, page.Find(MenuLayout.ReceiptFoot).FontSize, at);

                    // The head and the lines sit where GameFlowUI thinks they do when it cuts the paper
                    Assert.AreEqual(rects[MenuLayout.ReceiptPaper].Top - MenuLayout.ReceiptTop, box.Top, 0.01f, at);
                    Assert.LessOrEqual(box.Top, rects[MenuLayout.ReceiptHead].Y, at);
                }
            }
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
        public void TheCredits_FitTheirColumns_InEveryVersion()
        {
            var credits = new CreditsText(LongRun());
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
