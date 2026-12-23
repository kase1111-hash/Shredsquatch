using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Lake.Curling;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The curling's page and its words, in all four versions on the shapes of canvas there are: the parts of each
    /// layer apart, everything it can say on its line, and the ice in the middle left clear.
    /// </summary>
    [TestFixture]
    public class CurlingPageLayoutTests
    {
        private static readonly float[][] Wide = { new[] { 1610f, 1288f }, new[] { 1663f, 1247f }, new[] { 1920f, 1080f }, new[] { 2218f, 935f } };
        private static readonly float[][] Tall = { new[] { 1440f, 1440f }, new[] { 1247f, 1663f }, new[] { 980f, 2116f }, new[] { 900f, 2304f } };

        private delegate void Look(UiScreen page, Dictionary<string, UiRect> r, string at);

        private static void Everywhere(Look look)
        {
            foreach (bool phone in new[] { false, true })
            {
                foreach (float[] c in Wide) See(UiFormat.Wide, c);
                foreach (float[] c in Tall) See(UiFormat.Tall, c);

                void See(UiFormat format, float[] c)
                {
                    UiScreen page = MenuLayout.BuildCurling(format, phone);
                    look(page, UiLayoutSolver.Solve(page, c[0], c[1]), $"{format}{(phone ? " phone" : "")} {c[0]}x{c[1]}");
                }
            }
        }

        // A capital of the built-in font in bold is about 0.62 of its size wide, a mixed-case letter half
        private static float Bold(string text, int size) => text.Length * size * 0.62f;

        [Test]
        public void TheGamesParts_AreApart()
        {
            string[] parts =
            {
                "curlTop", MenuLayout.CurlMap, MenuLayout.CurlLeft, MenuLayout.CurlLeave, MenuLayout.CurlBar,
                MenuLayout.CurlHold, MenuLayout.CurlTurn, "curlFoot"
            };
            Everywhere((page, r, at) =>
            {
                for (int i = 0; i < parts.Length; i++)
                {
                    for (int j = i + 1; j < parts.Length; j++) Assert.IsFalse(r[parts[i]].Overlaps(r[parts[j]]), $"{parts[i]} on {parts[j]}, {at}");
                }

                // The needle's ends are clear of the button
                Assert.Greater(r[MenuLayout.CurlNeedle].Y, r[MenuLayout.CurlHold].Top, at);
            });
        }

        [Test]
        public void TheMiddleOfTheIce_IsLeftClear()
        {
            Everywhere((page, r, at) =>
            {
                UiRect screen = r[MenuLayout.CurlGame];
                var middle = new UiRect(screen.W * 0.5f - 130f, screen.H * 0.38f, 260f, screen.H * 0.3f);
                foreach (UiNode node in page.Nodes)
                {
                    if (node.Parent != MenuLayout.CurlGame || node.Id == MenuLayout.CurlPad) continue;
                    Assert.IsFalse(r[node.Id].Overlaps(middle), node.Id + ", " + at);
                }
            });
        }

        [Test]
        public void AFramesCounter_IsClearOfTheRings()
        {
            foreach (UiFormat format in new[] { UiFormat.Wide, UiFormat.Tall })
            foreach (float[] c in format == UiFormat.Wide ? Wide : Tall)
            {
                UiRect counter = UiLayoutSolver.Solve(FpsLayout.Build(format, true, true), c[0], c[1])[FpsLayout.Counter];
                Dictionary<string, UiRect> r = UiLayoutSolver.Solve(MenuLayout.BuildCurling(format, true), c[0], c[1]);
                foreach (string id in new[] { "curlTop", MenuLayout.CurlMap, MenuLayout.CurlLeave }) Assert.IsFalse(counter.Overlaps(r[id]), id);
            }
        }

        [Test]
        public void EverythingItSays_FitsItsLine()
        {
            var headlines = new HashSet<string>
            {
                CurlingText.KeepersStone, CurlingText.HoldLonger, CurlingText.Sweep, CurlingText.LetItSlide, CurlingText.WayTooFast
            };
            for (int seed = 0; seed < 60; seed++) foreach (string line in SaidInAGame(seed)) headlines.Add(line);
            Assert.Greater(headlines.Count, 15, "most of what it can say was heard");

            string[] buttons = { CurlingText.HoldToThrow, CurlingText.LetGo, CurlingText.HoldToSweep, CurlingText.Sweeping, CurlingText.HoldToHurry };
            Everywhere((page, r, at) =>
            {
                foreach (string line in headlines) Fits(MenuLayout.CurlHeadline, line);
                foreach (string line in buttons) Fits(MenuLayout.CurlHold, line);
                foreach (int side in new[] { -1, 1 }) Fits(MenuLayout.CurlTurn, CurlingText.Curl(side));
                foreach (CurlingScore score in new[] { new CurlingScore { Player = 3 }, new CurlingScore { Keeper = 3 }, new CurlingScore() })
                {
                    Fits(MenuLayout.CurlEndTitle, CurlingText.ScoreLine(score));
                    Assert.LessOrEqual(CurlingText.PayLine(score.Result).Length * page.Find(MenuLayout.CurlEndText).FontSize * 0.5f, r[MenuLayout.CurlEndText].W, at);
                }
                Fits(MenuLayout.CurlWaitText, CurlingText.LookedAway);
                Fits(MenuLayout.CurlWaitText, CurlingText.LookedAwayKeys);
                for (int i = 1; i <= 3; i++) Fits(MenuLayout.CurlCount, CurlingText.Count(i));

                // The card: a line for each thing to know
                UiNode card = page.Find(MenuLayout.CurlCardText);
                string[] lines = CurlingText.Card.Split('\n');
                Assert.GreaterOrEqual(r[MenuLayout.CurlCardText].H, lines.Length * card.FontSize * 1.15f, at);
                foreach (string line in lines) Assert.LessOrEqual(line.Length * card.FontSize * 0.5f, r[MenuLayout.CurlCardText].W, $"\"{line}\", {at}");
                Assert.Greater(r[MenuLayout.CurlCardText].Y, r[MenuLayout.CurlPlay].Top, at);

                void Fits(string id, string line)
                {
                    int size = page.Find(id).FontSize;
                    Assert.LessOrEqual(Bold(line, size), r[id].W, $"\"{line}\" in {id}, {at}");
                    Assert.LessOrEqual(size * 1.1f, r[id].H, id + ", " + at);
                }
            });
        }

        // The headlines of one game, thrown any old how
        private static IEnumerable<string> SaidInAGame(int seed)
        {
            var game = new CurlingGame();
            var random = new System.Random(seed);
            game.Begin(CurlingLevel.For((Difficulty)(seed % 3)), seed);
            game.Play();
            string last = null;
            float stop = 0.5f;
            for (int i = 0; i < 60 * 300 && game.Phase != CurlingPhase.Result; i++)
            {
                if (game.Phase == CurlingPhase.Aim && game.InPhase < 0.05f)
                {
                    stop = (float)random.NextDouble();
                    game.PointBy((float)(random.NextDouble() - 0.5) * 0.16f);
                }
                game.Advance(1f / 60f, 0f, game.Phase == CurlingPhase.Aim && game.InPhase > 0.2f || game.Phase == CurlingPhase.Weight && game.Bar < stop);
                string said = CurlingText.Headline(game, false);
                if (said != last && said.Length > 0) yield return said;
                last = said;
            }
        }

        [Test]
        public void TheWords_AreShortAndPlain()
        {
            var all = new List<string>
            {
                CurlingText.Sign, CurlingText.TooFast, CurlingText.Towing, CurlingText.Card, CurlingText.LookedAway, CurlingText.LookedAwayKeys, TouchText.CurlingNav
            };
            foreach (int side in new[] { -1, 0, 1 })
            {
                foreach (string line in new[] { CurlingText.ComingUp(side), CurlingText.SlowDown(side) })
                {
                    all.Add(line);
                    // The prompt's two lines of 840 at 28
                    foreach (string half in line.Split('\n')) Assert.LessOrEqual(half.Length * 28 * 0.62f, 840f, half);
                    Assert.LessOrEqual(line.Split('\n').Length, 2);
                }
            }
            StringAssert.Contains("LEFT", CurlingText.SlowDown(-1));
            StringAssert.Contains("RIGHT", CurlingText.ComingUp(1));
            for (int seed = 0; seed < 30; seed++) all.AddRange(SaidInAGame(seed));
            foreach (string text in all)
            {
                foreach (char c in text) Assert.That(c, Is.InRange('\n', '~'), "the font has it: " + text);
            }
        }

        [Test]
        public void TheButtons_AreThereToBePressed()
        {
            foreach (string[] items in new[] { MenuLayout.CurlCardItems, MenuLayout.CurlGameItems, MenuLayout.CurlAskItems, MenuLayout.CurlEndItems })
            {
                foreach (string id in items) CollectionAssert.Contains(MenuLayout.CurlItems, id);
            }
            UiScreen page = MenuLayout.BuildCurling();
            foreach (string id in MenuLayout.CurlItems) Assert.AreEqual(UiKind.Button, page.Find(id).Kind, id);
            Assert.AreEqual("PLAY", page.Find(MenuLayout.CurlPlay).Text);
            Assert.AreEqual("RIDE ON", page.Find(MenuLayout.CurlLeave).Text);
        }

        [Test]
        public void TheNeedle_RunsTheLengthOfTheBar_ThroughTheGreen()
        {
            UiScreen page = MenuLayout.BuildCurling();
            page.Move(MenuLayout.CurlNeedle, MenuLayout.NeedleAt(CurlingBar.Middle));
            Dictionary<string, UiRect> r = UiLayoutSolver.Solve(page, 1920f, 1080f);
            UiRect needle = r[MenuLayout.CurlNeedle], green = r[MenuLayout.CurlGreen];
            Assert.Greater(needle.X, green.X);
            Assert.Less(needle.Right, green.Right);
            Assert.AreEqual(MenuLayout.CurlNeedleWidth, needle.W, 0.01f);
        }
    }
}
