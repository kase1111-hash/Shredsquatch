using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.MiniGames;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The mini games' page and its words, in all four versions on the shapes of canvas there are: the parts of each
    /// layer apart, everything it can say on its line, and the game in the middle left clear.
    /// </summary>
    [TestFixture]
    public class MiniGamePageLayoutTests
    {
        private static readonly float[][] Wide = { new[] { 1610f, 1288f }, new[] { 1663f, 1247f }, new[] { 1920f, 1080f }, new[] { 2218f, 935f } };
        private static readonly float[][] Tall = { new[] { 1440f, 1440f }, new[] { 1247f, 1663f }, new[] { 980f, 2116f }, new[] { 900f, 2304f } };
        private static readonly MiniGameKind[] Kinds = { MiniGameKind.Darts, MiniGameKind.Marshmallow, MiniGameKind.Shuffleboard, MiniGameKind.IceFishing };

        private delegate void Look(UiScreen page, Dictionary<string, UiRect> r, string at);

        private static void Everywhere(Look look)
        {
            foreach (bool phone in new[] { false, true })
            {
                foreach (float[] c in Wide) See(UiFormat.Wide, c);
                foreach (float[] c in Tall) See(UiFormat.Tall, c);

                void See(UiFormat format, float[] c)
                {
                    UiScreen page = MenuLayout.BuildMiniGame(format, phone);
                    look(page, UiLayoutSolver.Solve(page, c[0], c[1]), $"{format}{(phone ? " phone" : "")} {c[0]}x{c[1]}");
                }
            }
        }

        // A capital of the built-in font in bold is about 0.62 of its size wide, a mixed-case letter half
        private static float Bold(string text, int size) => text.Length * size * 0.62f;

        private static void Fits(UiScreen page, Dictionary<string, UiRect> r, string id, string line, string at)
        {
            int size = page.Find(id).FontSize;
            Assert.LessOrEqual(Bold(line, size), r[id].W, $"\"{line}\" in {id}, {at}");
            Assert.LessOrEqual(size * 1.1f, r[id].H, id + ", " + at);
        }

        [Test]
        public void TheGamesParts_AreApart()
        {
            string[] parts =
            {
                "miniTop", MenuLayout.MiniHintPanel, MenuLayout.MiniYou, MenuLayout.MiniOther, MenuLayout.MiniLeave, MenuLayout.MiniBar, MenuLayout.MiniScale,
                MenuLayout.MiniArrowLow, MenuLayout.MiniArrowHigh, MenuLayout.MiniHold, "miniFoot"
            };
            Everywhere((page, r, at) =>
            {
                for (int i = 0; i < parts.Length; i++)
                {
                    for (int j = i + 1; j < parts.Length; j++) Assert.IsFalse(r[parts[i]].Overlaps(r[parts[j]]), $"{parts[i]} on {parts[j]}, {at}");
                }

                // The needle's ends are clear of the button, and no thumb on the button is on the page's foot
                Assert.Greater(r[MenuLayout.MiniNeedle].Y, r[MenuLayout.MiniHold].Top, at);
                Assert.Greater(r[MenuLayout.MiniHold].Y, r["miniFoot"].Top, at);
                Assert.Less(r[MenuLayout.MiniNeedle].Top, r[MenuLayout.MiniScale].Y, at);
            });
        }

        [Test]
        public void OverTheBar_ItsEndsAndTheMarks_HaveRoom_AndTheArrowsAreBesideIt()
        {
            Everywhere((page, r, at) =>
            {
                UiRect row = r[MenuLayout.MiniScale], bar = r[MenuLayout.MiniBar];
                Assert.AreEqual(bar.X, row.X, 0.01f, at);
                Assert.AreEqual(bar.W, row.W, 0.01f, at);
                Fits(page, r, MenuLayout.MiniLow, ToastText.Cold, at);
                Fits(page, r, MenuLayout.MiniHigh, ToastText.Hot, at);

                float left = r[MenuLayout.MiniLow].X + Bold(ToastText.Cold, page.Find(MenuLayout.MiniLow).FontSize), right = r[MenuLayout.MiniHigh].Right - Bold(ToastText.Hot, page.Find(MenuLayout.MiniHigh).FontSize);
                for (int i = 0; i < MenuLayout.MiniPips; i++)
                {
                    // One of them is drawn bigger, any of them
                    UiRect pip = r[MenuLayout.MiniPip + i];
                    float more = 0.5f * (MenuLayout.MiniPipSwell - 1f) * pip.W;
                    Assert.Greater(pip.X - more, left + 8f, at);
                    Assert.Less(pip.Right + more, right - 8f, at);
                    Assert.LessOrEqual(pip.H + 2f * more, row.H, at);
                    if (i > 0) Assert.GreaterOrEqual(pip.X - more, r[MenuLayout.MiniPip + (i - 1)].Right, at);
                }

                UiRect low = r[MenuLayout.MiniArrowLow], high = r[MenuLayout.MiniArrowHigh];
                Assert.Less(low.Right, bar.X, at);
                Assert.Greater(high.X, bar.Right, at);
                Assert.AreEqual(bar.Y + 0.5f * bar.H, low.Y + 0.5f * low.H, 0.01f, at);
                Assert.AreEqual(low.Y, high.Y, 0.01f, at);
                foreach (string id in new[] { MenuLayout.MiniScale, MenuLayout.MiniArrowLow, MenuLayout.MiniArrowHigh }) Assert.IsTrue(page.Find(id).Hidden, "for the game that asks for it");
            });
            Assert.AreEqual(MenuLayout.MiniPips, ToastGame.Sides);
            Assert.AreEqual(System.Enum.GetValues(typeof(MiniGamePip)).Length, MenuLayout.MiniPipColours.Length);
        }

        [Test]
        public void TheOtherGames_HaveNoArrows_AndNoMarks()
        {
            IMiniGame darts = new DartsGame(), fish = new FishingGame(), shuffle = new ShuffleGame();
            foreach (IMiniGame game in new[] { darts, fish, shuffle })
            {
                game.Begin(Difficulty.Normal, 3);
                bool bar = false;
                for (int i = 0; i < 60 * 90 && !game.Over; i++)
                {
                    game.Step(1f / 60f, new MiniGameInput { Button = i % 100 < 60, X = i % 300 < 20 ? 1f : 0f });
                    var view = new MiniGameView();
                    game.Tell(ref view);
                    bar |= view.HasBar;
                    Assert.IsNull(view.LowLabel);
                    Assert.IsNull(view.HighLabel);
                    Assert.IsNull(view.HeadlineKeys);
                    Assert.AreEqual(0u, view.Pips);
                    Assert.AreEqual(0, view.Lean);
                    Assert.AreEqual(MiniGameButton.AsTheBar, view.ButtonLit);
                }
                Assert.IsTrue(bar, game.Kind.ToString());
            }
        }

        [Test]
        public void TheMiddle_IsLeftClear()
        {
            Everywhere((page, r, at) =>
            {
                UiRect screen = r[MenuLayout.MiniGame];
                var middle = new UiRect(screen.W * 0.5f - 130f, screen.H * 0.4f, 260f, screen.H * 0.3f);
                foreach (UiNode node in page.Nodes)
                {
                    if (node.Parent != MenuLayout.MiniGame || node.Id == MenuLayout.MiniPad) continue;
                    Assert.IsFalse(r[node.Id].Overlaps(middle), node.Id + ", " + at);
                }
            });
        }

        [Test]
        public void AFramesCounter_IsClearOfIt()
        {
            foreach (UiFormat format in new[] { UiFormat.Wide, UiFormat.Tall })
            foreach (float[] c in format == UiFormat.Wide ? Wide : Tall)
            {
                UiRect counter = UiLayoutSolver.Solve(FpsLayout.Build(format, true, true), c[0], c[1])[FpsLayout.Counter];
                Dictionary<string, UiRect> r = UiLayoutSolver.Solve(MenuLayout.BuildMiniGame(format, true), c[0], c[1]);
                foreach (string id in new[] { "miniTop", MenuLayout.MiniYou, MenuLayout.MiniOther, MenuLayout.MiniLeave }) Assert.IsFalse(counter.Overlaps(r[id]), id);
            }
        }

        [Test]
        public void EveryCard_FitsItsPanel()
        {
            Everywhere((page, r, at) =>
            {
                foreach (MiniGameKind kind in Kinds)
                {
                    Fits(page, r, MenuLayout.MiniTitle, MiniGameText.Name(kind), at);
                    Fits(page, r, MenuLayout.MiniNote, MiniGameText.Note(kind), at);
                    for (int i = 0; i < MenuLayout.MiniTabs; i++) Fits(page, r, MenuLayout.MiniTabItems[i], MiniGameText.Name(kind), at);

                    UiNode text = page.Find(MenuLayout.MiniCardText);
                    string[] lines = MiniGameText.Card(kind).Split('\n');
                    Assert.LessOrEqual(lines.Length * text.FontSize * 1.15f, r[MenuLayout.MiniCardText].H, at);
                    foreach (string line in lines) Assert.LessOrEqual(line.Length * text.FontSize * 0.5f, r[MenuLayout.MiniCardText].W, $"\"{line}\", {at}");
                }
                Assert.Greater(r[MenuLayout.MiniTab + "0"].Y, r[MenuLayout.MiniTitle].Top, at);
                Assert.Greater(r[MenuLayout.MiniTitle].Y, r[MenuLayout.MiniCardText].Top - 1f, at);
                Assert.Greater(r[MenuLayout.MiniCardText].Y, r[MenuLayout.MiniPlay].Top, at);
            });
        }

        [Test]
        public void ThreeTabsOrTwo_StayOnTheCard()
        {
            // GameFlowUI centres as many as there are, by the width they have
            Everywhere((page, r, at) =>
            {
                float width = r[MenuLayout.MiniTab + "0"].W, panel = r["miniCardPanel"].W;
                Assert.LessOrEqual(3 * width + 2 * MenuLayout.MiniTabGap, panel, at);
                Assert.AreEqual(width + MenuLayout.MiniTabGap, r[MenuLayout.MiniTab + "1"].X - r[MenuLayout.MiniTab + "0"].X, 0.5f, at);
                Assert.AreEqual(r[MenuLayout.MiniDone].W + MenuLayout.MiniEndGap, r[MenuLayout.MiniDone].X - r[MenuLayout.MiniAnother].X, 0.5f, at + ": the score's two buttons");
            });
        }

        [Test]
        public void EverythingItSaysOfTheDarts_FitsItsLine()
        {
            var headlines = new List<string>
            {
                DartsText.RegularsTurn, DartsText.YourTurn, DartsText.Lean, DartsText.HoldLonger, DartsText.Steady, DartsText.LetGoNow, DartsText.Tired,
                DartsText.Total(false, 150), DartsText.Total(true, 150)
            };
            for (int i = 0; i < DartsBoard.Rings; i++) headlines.Add(DartsText.Points(DartsBoard.PointsOf(i)));
            headlines.Add(DartsText.Points(0));
            Everywhere((page, r, at) =>
            {
                foreach (string line in headlines) Fits(page, r, MenuLayout.MiniHeadline, line, at);
                foreach (string line in new[] { DartsText.Hold, DartsText.LetGo, DartsText.HoldToHurry }) Fits(page, r, MenuLayout.MiniHold, line, at);
                foreach (string line in new[] { DartsText.RoundOf(1), DartsText.RoundOf(3), DartsText.Need(1, 3), DartsText.Need(150, 3) }) Fits(page, r, MenuLayout.MiniHint, line, at);
                Fits(page, r, MenuLayout.MiniOther + MenuLayout.MiniSideName, DartsText.Regular, at);
                Fits(page, r, MenuLayout.MiniYou + MenuLayout.MiniSideName, MiniGameText.You, at);
                Fits(page, r, MenuLayout.MiniYou + MenuLayout.MiniSideValue, "450", at);
            });
        }

        [Test]
        public void EverythingSaidInTheOtherGames_FitsItsLine()
        {
            // Every line each game comes up with while a clumsy and a good hand play it through
            var said = new Dictionary<string, HashSet<string>>();
            void Say(string id, string line)
            {
                if (string.IsNullOrEmpty(line)) return;
                if (!said.TryGetValue(id, out HashSet<string> lines)) said[id] = lines = new HashSet<string>();
                lines.Add(line);
            }
            void Listen(IMiniGame game, System.Func<MiniGameInput> hand, Difficulty difficulty, int seed)
            {
                game.Begin(difficulty, seed);
                for (int frame = 0; frame < 60 * 400 && !game.Over; frame++)
                {
                    game.Step(1f / 60f, hand());
                    game.TakeNews();
                    var view = new MiniGameView();
                    game.Tell(ref view);
                    Say(MenuLayout.MiniHeadline, view.Headline);
                    Say(MenuLayout.MiniHeadline, view.HeadlineKeys);
                    Say(MenuLayout.MiniHint, view.Hint);
                    Say(MenuLayout.MiniHold, view.Button);
                    Say(MenuLayout.MiniYou + MenuLayout.MiniSideName, view.Player.Name);
                    Say(MenuLayout.MiniYou + MenuLayout.MiniSideValue, view.Player.Value);
                    Say(MenuLayout.MiniOther + MenuLayout.MiniSideName, view.Other.Name);
                    Say(MenuLayout.MiniOther + MenuLayout.MiniSideValue, view.Other.Value);
                }
                Assert.IsTrue(game.Over, game.Kind.ToString());
            }
            foreach (int skill in new[] { Hand.Clumsy, Hand.Good })
            foreach (Difficulty difficulty in new[] { Difficulty.Easy, Difficulty.Hard })
            for (int seed = 1; seed <= 4; seed++)
            {
                FishingGame fish = new FishingGame();
                ToastGame toast = new ToastGame();
                ShuffleGame shuffle = new ShuffleGame();
                Hand a = new Hand(skill, seed), b = new Hand(skill, seed), c = new Hand(skill, seed);
                Listen(fish, () => a.Fishing(fish), difficulty, seed);
                Listen(toast, () => b.Toasting(toast), difficulty, seed);
                Listen(shuffle, () => c.Shuffling(shuffle), difficulty, seed);
            }
            Assert.Greater(said[MenuLayout.MiniHeadline].Count, 20);
            foreach (string line in new[] { ToastText.HoldTheButton, ToastText.HoldTheKey, ToastText.Nearer, ToastText.Back, ToastText.JustRight, ToastText.PullOut, ToastText.Finished, ToastText.Burns }) Say(MenuLayout.MiniHeadline, line);
            Everywhere((page, r, at) =>
            {
                foreach (KeyValuePair<string, HashSet<string>> lines in said)
                foreach (string line in lines.Value) Fits(page, r, lines.Key, line, at);
            });
        }

        [Test]
        public void TheScore_FitsItsPanel()
        {
            Everywhere((page, r, at) =>
            {
                foreach (MiniGameKind kind in Kinds)
                foreach (MiniGameOutcome outcome in new[] { MiniGameOutcome.Won, MiniGameOutcome.Even, MiniGameOutcome.Lost })
                {
                    var result = new MiniGameResult { Kind = kind, Outcome = outcome, Score = 288, Against = 288 };
                    Fits(page, r, MenuLayout.MiniEndTitle, MiniGameText.ScoreLine(result), at);
                    Assert.LessOrEqual(MiniGameText.PayLine(outcome).Length * page.Find(MenuLayout.MiniEndText).FontSize * 0.5f, r[MenuLayout.MiniEndText].W, at);
                }
                Fits(page, r, MenuLayout.MiniEndBest, MiniGameText.NewBest, at);
                Assert.Greater(r[MenuLayout.MiniEndBest].Y, r[MenuLayout.MiniDone].Top, at);
                Fits(page, r, MenuLayout.MiniWaitText, MiniGameText.LookedAway, at);
                Fits(page, r, MenuLayout.MiniWaitText, MiniGameText.LookedAwayKeys, at);
                for (int i = 1; i <= MiniGameSession.CountFrom; i++) Fits(page, r, MenuLayout.MiniCount, MiniGameText.Count(i), at);
            });
        }

        [Test]
        public void TheMarks_StayOnTheirPanel()
        {
            Everywhere((page, r, at) =>
            {
                float half = r[MenuLayout.MiniYou].W * 0.5f, mark = r[MenuLayout.MiniYou + MenuLayout.MiniSideLeft + "0"].W * 0.5f;
                for (int of = 1; of <= MenuLayout.MiniMarks; of++)
                {
                    Assert.LessOrEqual(MenuLayout.MiniMarkX(of - 1, of) + mark, half, at);
                    Assert.AreEqual(0f, MenuLayout.MiniMarkX(0, of) + MenuLayout.MiniMarkX(of - 1, of), 1e-3f);
                }
            });
        }

        [Test]
        public void TheButtons_AreThereToBePressed()
        {
            foreach (string[] items in new[]
            {
                MenuLayout.MiniCardItems, MenuLayout.MiniTabItems, MenuLayout.MiniGameItems, MenuLayout.MiniAskItems, MenuLayout.MiniEndItems, MenuLayout.MiniLastItems
            })
            {
                foreach (string id in items) CollectionAssert.Contains(MenuLayout.MiniItems, id);
            }
            UiScreen page = MenuLayout.BuildMiniGame();
            foreach (string id in MenuLayout.MiniItems) Assert.AreEqual(UiKind.Button, page.Find(id).Kind, id);
            Assert.AreEqual("PLAY", page.Find(MenuLayout.MiniPlay).Text);
            Assert.AreEqual("RIDE ON", page.Find(MenuLayout.MiniLeave).Text);
            Assert.AreEqual(MenuLayout.MiniStay, MenuLayout.MiniAskItems[0], "a hasty press leaves nothing");
        }
    }
}
