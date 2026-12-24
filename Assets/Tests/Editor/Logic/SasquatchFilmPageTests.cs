using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The page over the closing film (PhoneLayoutTests and UiLayoutTests hold it to what every page keeps to),
    /// ENCORE on the title, and that neither tells anybody of the film who has not seen it.
    /// </summary>
    [TestFixture]
    public class SasquatchFilmPageTests
    {
        private static readonly bool[] Either = { false, true };

        private static void Everywhere(Action<UiFormat, bool, float, float, string> check)
        {
            foreach (UiFormat format in new[] { UiFormat.Wide, UiFormat.Tall })
            foreach (bool phone in Either)
            foreach (float[] c in format == UiFormat.Wide
                ? new[] { new[] { 1920f, 1080f }, new[] { 1610f, 935f }, new[] { 2300f, 935f }, new[] { 1610f, 1290f } }
                : new[] { new[] { 900f, 1950f }, new[] { 900f, 1290f }, new[] { 1200f, 1700f } })
            {
                check(format, phone, c[0], c[1], $"{format}{(phone ? " phone" : "")} {c[0]}x{c[1]}");
            }
        }

        [Test]
        public void ThePage_IsTheCardUnderThePad_UnderTwoButtons_AndLeavesThePictureFree()
        {
            Everywhere((format, phone, w, h, at) =>
            {
                UiScreen page = MenuLayout.BuildFilm(format, phone);
                Dictionary<string, UiRect> r = UiLayoutSolver.Solve(page, w, h);
                List<string> order = page.Nodes.Select(n => n.Id).ToList();
                foreach (string whole in new[] { MenuLayout.FilmCard, MenuLayout.FilmPad })
                {
                    Assert.AreEqual(w, r[whole].W, 0.01f, at);
                    Assert.AreEqual(h, r[whole].H, 0.01f, at);
                    foreach (string button in MenuLayout.FilmItems) Assert.Less(order.IndexOf(whole), order.IndexOf(button), at + ": there is always a way out");
                }
                Assert.AreEqual(0u, page.Find(MenuLayout.FilmPad).Color & 0xFFu, "nothing to see of it");

                // Over what they ride through there is nothing at all
                foreach (UiNode node in page.Nodes)
                {
                    if (node.Kind == UiKind.Group || node.Id == MenuLayout.FilmCard || node.Id == MenuLayout.FilmPad) continue;
                    UiRect box = r[node.Id];
                    Assert.IsTrue(box.Y >= h * 0.84f || box.Top <= h * 0.12f, node.Id + " " + at);
                }
            });
        }

        [Test]
        public void Encore_StandsBesideTheRide_InItsRow_AndItsWordsFit()
        {
            Everywhere((format, phone, w, h, at) =>
            {
                foreach (bool cutOff in Either)
                foreach (bool quit in Either)
                {
                    UiScreen title = MenuLayout.BuildTitle(format, phone, cutOff);
                    if (!quit) title = MenuLayout.WithoutQuit(title);
                    title = MenuLayout.WithEncore(title, quit);
                    Dictionary<string, UiRect> r = UiLayoutSolver.Solve(title, w, h);
                    UiRect menu = r["titleMenu"], ride = r[MenuLayout.TitleRide], encore = r[MenuLayout.TitleEncore], last = r[MenuLayout.TitleQuit];

                    Assert.AreEqual(ride.Y, encore.Y, 0.01f, at);
                    Assert.AreEqual(ride.H, encore.H, 0.01f, at);
                    Assert.AreEqual(menu.X, ride.X, 0.01f, at);
                    float gap = encore.X - ride.Right;
                    Assert.That(gap, Is.InRange(8f, 20f), at);
                    Assert.AreEqual(menu.Right, quit ? last.Right : encore.Right, 0.01f, at);
                    if (quit) Assert.AreEqual(gap, last.X - encore.Right, 0.01f, at);

                    // 0.62 of the size a letter, bold capitals: what the other pages reckon with
                    var words = new List<(string, string)> { (MenuLayout.TitleEncore, MenuLayout.EncoreLabel), (MenuLayout.TitleRide, BikeShopText.TitleButton(Core.RideKind.Snowboard)) };
                    if (quit) words.Add((MenuLayout.TitleQuit, TouchText.ConfirmQuit));
                    foreach ((string id, string text) in words)
                    {
                        Assert.LessOrEqual(text.Length * title.Find(id).FontSize * 0.62f, r[id].W, $"{text} {at}");
                    }
                }
            });
        }

        [Test]
        public void Encore_IsNotThere_UntilItIsAskedFor()
        {
            Everywhere((format, phone, w, h, at) =>
            {
                foreach (bool cutOff in Either)
                {
                    Assert.IsTrue(MenuLayout.BuildTitle(format, phone, cutOff).Find(MenuLayout.TitleEncore).Hidden, at);
                }
            });
            CollectionAssert.DoesNotContain(MenuLayout.TitleItems, MenuLayout.TitleEncore);
            CollectionAssert.DoesNotContain(MenuLayout.TitleItemsCutOff, MenuLayout.TitleEncore);

            // And it is asked for in one place, by somebody who has finished on the hardest of them
            string root = GameSources.Root();
            if (root == null) Assert.Ignore("the game's code is not beside the tests");
            string ui = File.ReadAllText(Path.Combine(root, "Assets", "Scripts", "UI", "GameFlowUI.Film.cs"));
            StringAssert.Contains("bool show = gm != null && gm.Progress.BeatenExtreme;", ui);
            Assert.AreEqual(1, Regex.Matches(ui, @"\bWithEncore\(").Count);
        }
    }
}
