using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The mountain guide's two pages in all four versions on every shape of canvas: every word is a button in
    /// reading order, a card has room for the longest text it may be given, its picture is as wide as it was taken,
    /// and the steps of the cursor come to every word. (PhoneLayoutTests and UiLayoutTests check the pages as they do
    /// every other: on the canvas, apart, fingertip rows, text sizes, footers.)
    /// </summary>
    [TestFixture]
    public class GlossaryPageTests
    {
        private static readonly bool[] Versions = { false, true };
        private static readonly UiFormat[] Formats = { UiFormat.Wide, UiFormat.Tall };

        // A line of the built-in font, as shares of its size: how high, and how wide a mixed-case letter, on the safe side; a bold capital
        private const float LineHeight = 1.15f, Letter = 0.55f, BoldCapital = 0.62f;

        private struct Canvas
        {
            public float W, H;
            public override string ToString() => W.ToString("0") + "x" + H.ToString("0");
        }

        // Every canvas the game can get of this shape (as PhoneLayoutTests' sweep)
        private static List<Canvas> Canvases(UiFormat format)
        {
            const float area = UiLayoutSolver.ReferenceWidth * UiLayoutSolver.ReferenceHeight;
            var all = new List<Canvas>();
            if (format == UiFormat.Wide)
            {
                all.Add(new Canvas { W = 1920f, H = 1080f });
                for (float h = 1288f; h >= UiLayoutSolver.WideMinHeight; h -= 16f) all.Add(new Canvas { W = area / h, H = h });
                all.Add(new Canvas { W = area / UiLayoutSolver.WideMinHeight, H = UiLayoutSolver.WideMinHeight });
                all.Add(new Canvas { W = 2600f, H = UiLayoutSolver.WideMinHeight });
            }
            else
            {
                for (float h = 1290f; h <= 2304f; h += 16f) all.Add(new Canvas { W = Math.Max(UiLayoutSolver.TallMinWidth, area / h), H = h });
                all.Add(new Canvas { W = UiLayoutSolver.TallMinWidth, H = 2700f });
            }
            return all;
        }

        private static void EachCard(Action<UiScreen, Dictionary<string, UiRect>, string> check) => Each(MenuLayout.BuildCard, check);

        private static void Each(Func<UiFormat, bool, UiScreen> page, Action<UiScreen, Dictionary<string, UiRect>, string> check)
        {
            foreach (UiFormat format in Formats)
            foreach (bool phone in Versions)
            {
                UiScreen screen = page(format, phone);
                foreach (Canvas c in Canvases(format)) check(screen, UiLayoutSolver.Solve(screen, c.W, c.H), format + (phone ? " phone " : " ") + c);
            }
        }

        [Test]
        public void Card_HoldsTheLongestTexts()
        {
            EachCard((card, r, at) =>
            {
                AssertHolds(card, r, MenuLayout.CardWhat, GlossaryText.MaxWhat, at);
                AssertHolds(card, r, MenuLayout.CardMeet, GlossaryText.MaxMeet, at);
                AssertHolds(card, r, MenuLayout.CardCare, GlossaryText.MaxCare, at);

                AssertOneBoldLine(card, r, MenuLayout.CardTitle, GlossaryText.MaxName, at);
                AssertOneBoldLine(card, r, MenuLayout.CardSay, GlossaryText.SayHead.Length + GlossaryText.MaxSay, at);
                AssertOneBoldLine(card, r, MenuLayout.CardMeetHead, GlossaryText.MeetHead.Length, at);
                AssertOneBoldLine(card, r, MenuLayout.CardCareHead, GlossaryText.CareHead.Length, at);
            });
        }

        private static void AssertHolds(UiScreen card, Dictionary<string, UiRect> r, string id, int letters, string at)
        {
            UiNode node = card.Find(id);
            Assert.IsTrue(node.Wrap, id);
            int lines = (int)Math.Ceiling(letters * node.FontSize * Letter / r[id].W);
            Assert.GreaterOrEqual(r[id].H, lines * LineHeight * node.FontSize, $"{id} at {at}: {letters} letters take {lines} lines");
        }

        [Test]
        public void Card_HoldsEveryWordOfToday_BrokenAtTheSpaces()
        {
            EachCard((page, r, at) =>
            {
                foreach (GlossaryCard card in GlossaryText.Cards)
                {
                    AssertHolds(page, r, MenuLayout.CardWhat, card.What, at);
                    AssertHolds(page, r, MenuLayout.CardMeet, card.Meet, at);
                    if (card.Care != null) AssertHolds(page, r, MenuLayout.CardCare, card.Care, at);
                }
            });
        }

        private static void AssertHolds(UiScreen card, Dictionary<string, UiRect> r, string id, string text, string at)
        {
            UiNode node = card.Find(id);
            int most = (int)(r[id].W / (node.FontSize * Letter)), lines = 1, line = 0;
            foreach (string word in text.Split(' '))
            {
                int longer = line == 0 ? word.Length : line + 1 + word.Length;
                if (longer > most)
                {
                    lines++;
                    longer = word.Length;
                }
                line = longer;
            }
            Assert.GreaterOrEqual(r[id].H, lines * LineHeight * node.FontSize, $"{id} at {at} takes {lines} lines: {text}");
        }

        private static void AssertOneBoldLine(UiScreen card, Dictionary<string, UiRect> r, string id, int letters, string at)
        {
            UiNode node = card.Find(id);
            Assert.IsFalse(node.Wrap, id);
            Assert.LessOrEqual(letters * node.FontSize * BoldCapital, r[id].W, id + " at " + at);
            Assert.GreaterOrEqual(r[id].H, LineHeight * node.FontSize, id + " at " + at);
        }

        [Test]
        public void CardsPicture_IsAsWideAsItWasTaken_AndNoCropping()
        {
            const float Taken = GlossaryText.PictureWidth / (float)GlossaryText.PictureHeight;
            EachCard((card, r, at) =>
            {
                UiRect picture = r[MenuLayout.CardPicture];
                Assert.AreEqual(Taken, picture.W / picture.H, 0.001f, at);
                Assert.IsTrue(picture.Inside(r[MenuLayout.CardPicturePanel], 0.01f), at);
                Assert.Greater(r[MenuLayout.CardPicturePanel].W, picture.W, at + ": a frame about it, that stays when there is none");
            });
        }

        [Test]
        public void CardsTexts_StayInTheirPanel_OneUnderTheOther()
        {
            string[] down = { MenuLayout.CardSay, MenuLayout.CardWhat, MenuLayout.CardMeetHead, MenuLayout.CardMeet, MenuLayout.CardCareHead, MenuLayout.CardCare };
            EachCard((card, r, at) =>
            {
                for (int i = 0; i < down.Length; i++)
                {
                    Assert.IsTrue(r[down[i]].Inside(r[MenuLayout.CardPanel], 0.01f), down[i] + " at " + at);
                    if (i > 0) Assert.LessOrEqual(r[down[i]].Top, r[down[i - 1]].Y + 0.01f, down[i] + " at " + at);
                }
            });
        }

        [Test]
        public void Words_AreInReadingOrder_AndBackIsLast()
        {
            int words = GlossaryText.Cards.Length;
            Assert.AreEqual(words + 1, MenuLayout.GlossaryItems.Length);
            Assert.AreEqual(MenuLayout.GlossaryBack, MenuLayout.GlossaryItems[words]);
            foreach (UiFormat format in Formats)
            foreach (bool phone in Versions)
            {
                UiScreen page = MenuLayout.BuildGlossary(format, phone);
                int columns = MenuLayout.GlossaryColumns(format);
                foreach (Canvas c in Canvases(format))
                {
                    string at = format + (phone ? " phone " : " ") + c;
                    Dictionary<string, UiRect> r = UiLayoutSolver.Solve(page, c.W, c.H);
                    UiRect back = r[MenuLayout.GlossaryBack];
                    for (int i = 0; i < words; i++)
                    {
                        UiRect word = r[MenuLayout.WordItem(i)];
                        Assert.AreEqual(GlossaryText.Cards[i].Name, page.Find(MenuLayout.WordItem(i)).Text);
                        Assert.AreEqual(r[MenuLayout.WordItem(0)].W, word.W, 0.1f, "all alike at " + at);
                        Assert.GreaterOrEqual(word.Y, back.Top, at);
                        if (i % columns > 0) Assert.Greater(word.X, r[MenuLayout.WordItem(i - 1)].Right, at);
                        if (i % columns > 0) Assert.AreEqual(r[MenuLayout.WordItem(i - 1)].Y, word.Y, 0.01f, at);
                        if (i >= columns) Assert.Less(word.Top, r[MenuLayout.WordItem(i - columns)].Y, at);
                        if (i >= columns) Assert.AreEqual(r[MenuLayout.WordItem(i - columns)].X, word.X, 0.01f, at);
                    }
                }
            }
        }

        [Test]
        public void ThreeInARow_HoldTheirWords()
        {
            string[] title = { MenuLayout.TitleGear, MenuLayout.TitleSettings, MenuLayout.TitleGuide };
            string[] pause = { MenuLayout.PauseGear, MenuLayout.PauseSettings, MenuLayout.PauseGuide };
            Each(MenuLayout.BuildTitle, (page, r, at) => AssertThree(page, r, title, MenuLayout.TitleMode, at));
            Each((format, phone) => MenuLayout.BuildTitle(format, phone, true), (page, r, at) => AssertThree(page, r, title, MenuLayout.TitleMode, at + " with CONTINUE"));
            Each(MenuLayout.BuildPause, (page, r, at) => AssertThree(page, r, pause, MenuLayout.PauseRestart, at));
        }

        private static void AssertThree(UiScreen page, Dictionary<string, UiRect> r, string[] row, string over, string at)
        {
            UiRect whole = r[over];
            Assert.AreEqual(whole.X, r[row[0]].X, 0.1f, at + ": as wide as the row over it");
            Assert.AreEqual(whole.Right, r[row[2]].Right, 0.1f, at);
            for (int i = 0; i < row.Length; i++)
            {
                UiNode node = page.Find(row[i]);
                Assert.AreEqual(r[row[0]].Y, r[row[i]].Y, 0.01f, at);
                Assert.AreEqual(whole.H, r[row[i]].H, 0.01f, at);
                Assert.LessOrEqual(node.Text.Length * node.FontSize * BoldCapital, r[row[i]].W, node.Text + " at " + at);
                if (i > 0) Assert.Greater(r[row[i]].X, r[row[i - 1]].Right, at);
            }
        }

        [Test]
        public void Steps_ReachEveryWordAndBack([Values(20, 19)] int words, [Values(2, 4)] int columns)
        {
            for (int at = 0; at <= words; at++)
            {
                foreach ((int dx, int dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int to = GlossaryGrid.Step(at, columns, words, dx, dy);
                    Assert.GreaterOrEqual(to, 0);
                    Assert.LessOrEqual(to, words);
                }
            }

            // Across: every word, round the end; BACK stays BACK
            var seen = new HashSet<int>();
            for (int at = 0, i = 0; i < words; i++, at = GlossaryGrid.Step(at, columns, words, 1, 0)) seen.Add(at);
            Assert.AreEqual(words, seen.Count);
            Assert.AreEqual(0, GlossaryGrid.Step(words - 1, columns, words, 1, 0));
            Assert.AreEqual(words - 1, GlossaryGrid.Step(0, columns, words, -1, 0));
            Assert.AreEqual(words, GlossaryGrid.Step(words, columns, words, 1, 0));

            // Down from any word of the first row: its column, BACK and round again
            for (int column = 0; column < columns; column++)
            {
                int at = column, steps = 0;
                while (at != words && steps++ < 30)
                {
                    int to = GlossaryGrid.Step(at, columns, words, 0, 1);
                    if (to != words && at + columns < words) Assert.AreEqual(at + columns, to);
                    at = to;
                }
                Assert.AreEqual(words, at, "BACK is under the last row");
                Assert.AreEqual(words, GlossaryGrid.Step(column, columns, words, 0, -1), "and over the first");
            }
            Assert.AreEqual(0, GlossaryGrid.Step(words, columns, words, 0, 1));
            Assert.AreEqual((words - 1) / columns, GlossaryGrid.Step(words, columns, words, 0, -1) / columns, "up from BACK is the last row");
        }

        [Test]
        public void Turn_GoesRound()
        {
            int words = GlossaryText.Cards.Length;
            Assert.AreEqual(1, GlossaryGrid.Turn(0, 1, words));
            Assert.AreEqual(words - 1, GlossaryGrid.Turn(0, -1, words));
            Assert.AreEqual(0, GlossaryGrid.Turn(words - 1, 1, words));
        }
    }
}
