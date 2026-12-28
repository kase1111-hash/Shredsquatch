using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Lake.Curling;
using Shredsquatch.Modes;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The HUD, the menus and the touch controls on phones and tablets held either way, and on
    /// the desktop sizes: each screen built in the format UiFormats.ForScreen picks for the size
    /// and solved on the canvas UiCanvasFit gives it. Phone sizes are CSS pixels, which are the
    /// screen's pixels too (the web build draws at a devicePixelRatio of 1). Sweeps across every
    /// canvas shape of each format back the listed sizes up.
    /// </summary>
    [TestFixture]
    public class PhoneLayoutTests
    {
        private static readonly float[][] PhonesLandscape =
        {
            new[] { 844f, 390f }, new[] { 932f, 430f }, new[] { 800f, 360f }, new[] { 667f, 375f },
            new[] { 915f, 412f }, new[] { 844f, 340f }, new[] { 932f, 358f }, new[] { 640f, 360f }
        };

        private static readonly float[][] PhonesUpright =
        {
            new[] { 390f, 844f }, new[] { 430f, 932f }, new[] { 360f, 800f }, new[] { 375f, 667f },
            new[] { 412f, 915f }, new[] { 390f, 600f }, new[] { 360f, 640f }
        };

        private static readonly float[][] Tablets = { new[] { 1024f, 768f }, new[] { 768f, 1024f } };

        private static readonly float[][] Desktops =
        {
            new[] { 1920f, 1080f }, new[] { 1280f, 720f }, new[] { 1680f, 1050f }, new[] { 1024f, 768f }, new[] { 2560f, 1080f }
        };

        // A line of Unity's built-in font is 1.15 x its size
        private const float LineHeight = 1.15f;

        // The smallest a touch button may be drawn on a phone, in CSS px: a fingertip's 44 for
        // VIEW and PAUSE, half as much again for GRAB and THROW, twice it for JUMP
        private const float SmallButtonPx = 44f;
        private const float ActionButtonPx = 64f;
        private const float JumpButtonPx = 88f;

        // ...and in canvas units, whatever the screen
        private const float SmallButtonUnits = 110f;
        private const float ActionButtonUnits = 160f;
        private const float JumpButtonUnits = 220f;

        // Between a touch control and the canvas's edge
        private const float TouchMargin = 16f;

        private struct Case
        {
            public float W, H;          // the canvas, in reference units
            public float Scale;         // screen pixels per unit; 0 for a canvas from a sweep
            public bool Phone;
            public UiFormat Format;
            public string Name;

            public override string ToString()
            {
                return Name;
            }
        }

        private static Case ForScreen(float[] size, bool phone)
        {
            UiLayoutSolver.CanvasSize(size[0], size[1], out float w, out float h, out float scale);
            return new Case
            {
                W = w, H = h, Scale = scale, Phone = phone,
                Format = UiFormats.ForScreen(size[0], size[1]),
                Name = $"{size[0]}x{size[1]} ({w:0}x{h:0} canvas)"
            };
        }

        private static Case ForCanvas(float w, float h)
        {
            return new Case { W = w, H = h, Format = UiFormats.For(w, h), Name = $"{w:0}x{h:0} canvas" };
        }

        /// <summary>Every listed screen size.</summary>
        private static List<Case> ScreenCases()
        {
            var cases = new List<Case>();
            foreach (float[] size in PhonesLandscape) cases.Add(ForScreen(size, true));
            foreach (float[] size in PhonesUpright) cases.Add(ForScreen(size, true));
            foreach (float[] size in Tablets) cases.Add(ForScreen(size, false));
            foreach (float[] size in Desktops) cases.Add(ForScreen(size, false));
            return cases;
        }

        /// <summary>
        /// The listed sizes, then every canvas shape the game can get: landscape from 5:4 (1610x1288)
        /// out to the floor of 935 tall and on past it, and upright from just under 5:4 to the floor
        /// of 900 wide (2304 tall) and past that.
        /// </summary>
        private static List<Case> AllCases()
        {
            List<Case> cases = ScreenCases();
            const float area = UiLayoutSolver.ReferenceWidth * UiLayoutSolver.ReferenceHeight;
            for (float h = 1288f; h >= UiLayoutSolver.WideMinHeight; h -= 16f) cases.Add(ForCanvas(area / h, h));
            cases.Add(ForCanvas(area / UiLayoutSolver.WideMinHeight, UiLayoutSolver.WideMinHeight));
            cases.Add(ForCanvas(2600f, UiLayoutSolver.WideMinHeight));

            for (float h = 1290f; h <= 2304f; h += 16f) cases.Add(ForCanvas(System.Math.Max(UiLayoutSolver.TallMinWidth, area / h), h));
            cases.Add(ForCanvas(UiLayoutSolver.TallMinWidth, area / UiLayoutSolver.TallMinWidth));
            cases.Add(ForCanvas(UiLayoutSolver.TallMinWidth, 2700f));
            return cases;
        }

        private static List<Case> Upright()
        {
            return AllCases().FindAll(c => c.Format == UiFormat.Tall);
        }

        private static UiScreen[] Menus(UiFormat format)
        {
            return new[]
            {
                MenuLayout.BuildTitle(format), MenuLayout.BuildPause(format),
                MenuLayout.BuildGameOver(format), MenuLayout.BuildSettings(format),
                MenuLayout.BuildDisplay(format),
                MenuLayout.BuildReceipt(format), MenuLayout.BuildCredits(format),
                MenuLayout.BuildGear(format), MenuLayout.BuildHat(format),
                MenuLayout.BuildTint(format), MenuLayout.BuildPicture(format),
                MenuLayout.BuildClothes(format), MenuLayout.BuildCurling(format),
                MenuLayout.BuildRide(format), MenuLayout.BuildShop(format),
                MenuLayout.BuildTitle(format, false, true), MenuLayout.BuildFilm(format),
                Encore(format, false, false), Encore(format, false, true),
                MenuLayout.BuildHair(format), MenuLayout.BuildGoggle(format),
                MenuLayout.BuildGlove(format), MenuLayout.BuildBoots(format),
                MenuLayout.BuildMiniGame(format),
                MenuLayout.BuildGlossary(format), MenuLayout.BuildCard(format),
                MenuLayout.BuildSledCamp(format, false)
            };
        }

        /// <summary>The pages in their versions for a phone (UiFormats.IsPhone), or in the standard ones.</summary>
        private static UiScreen[] Menus(UiFormat format, bool phone)
        {
            return new[]
            {
                MenuLayout.BuildTitle(format, phone), MenuLayout.BuildPause(format, phone),
                MenuLayout.BuildGameOver(format, phone), MenuLayout.BuildSettings(format, phone),
                MenuLayout.BuildDisplay(format, phone),
                MenuLayout.BuildReceipt(format, phone), MenuLayout.BuildCredits(format, phone),
                MenuLayout.BuildGear(format, phone), MenuLayout.BuildHat(format, phone),
                MenuLayout.BuildTint(format, phone), MenuLayout.BuildPicture(format, phone),
                MenuLayout.BuildClothes(format, phone), MenuLayout.BuildCurling(format, phone),
                MenuLayout.BuildRide(format, phone), MenuLayout.BuildShop(format, phone),
                MenuLayout.BuildTitle(format, phone, true), MenuLayout.BuildFilm(format, phone),
                Encore(format, phone, false), Encore(format, phone, true),
                MenuLayout.BuildHair(format, phone), MenuLayout.BuildGoggle(format, phone),
                MenuLayout.BuildGlove(format, phone), MenuLayout.BuildBoots(format, phone),
                MenuLayout.BuildMiniGame(format, phone),
                MenuLayout.BuildGlossary(format, phone), MenuLayout.BuildCard(format, phone),
                MenuLayout.BuildSledCamp(format, phone)
            };
        }

        /// <summary>The title of somebody who has finished it all: one button more beside the ride.</summary>
        private static UiScreen Encore(UiFormat format, bool phone, bool cutOff)
        {
            return MenuLayout.WithEncore(MenuLayout.BuildTitle(format, phone, cutOff), true);
        }

        private static string[] TitleRowsOf(UiScreen title)
        {
            string[] rows = HasContinue(title) ? MenuLayout.TitleItemsCutOff : MenuLayout.TitleItems;
            return title.Find(MenuLayout.TitleEncore).Hidden ? rows : rows.Append(MenuLayout.TitleEncore).ToArray();
        }

        // Each format's pages come in two versions: the standard one and the phone's
        private static readonly bool[] Versions = { false, true };

        // The title with a run to ride on, among Menus
        private const int CutOffTitle = 15;

        /// <summary>The title in its version with the CONTINUE row (the other has the row too, hidden).</summary>
        private static bool HasContinue(UiScreen menu)
        {
            UiNode row = menu.Find(MenuLayout.TitleContinue);
            return row != null && !row.Hidden;
        }

        /// <summary>A page's name in a message: "Pause", or "Pause (phone)" for its phone version.</summary>
        private static string Named(UiScreen menu, bool phone)
        {
            string name = HasContinue(menu) ? menu.Name + " with CONTINUE" : menu.Name;
            return phone ? name + " (phone)" : name;
        }

        private static string[] MenuItems(UiScreen menu)
        {
            switch (menu.Name)
            {
                case "Title": return TitleRowsOf(menu);
                case "Pause": return MenuLayout.PauseItems;
                case "GameOver": return MenuLayout.OverItems;
                case "Display": return MenuLayout.DisplayItems;
                case "Receipt": return MenuLayout.ReceiptItems;
                case "Credits": return MenuLayout.CreditsItems;
                case "Gear": return MenuLayout.GearItems;
                case "Hat": return MenuLayout.HatItems;
                case "Clothes": return MenuLayout.ClothesItems;
                case "Hair": return MenuLayout.HairItems;
                case "Goggle": return MenuLayout.GoggleItems;
                case "Glove": return MenuLayout.GloveItems;
                case "Boots": return MenuLayout.BootsItems;
                case "Tint": return MenuLayout.TintItems;
                case "Picture": return MenuLayout.PictureItems;
                case "Curling": return MenuLayout.CurlItems;
                case "MiniGame": return MenuLayout.MiniItems;
                case "Ride": return MenuLayout.RideItems;
                case "Shop": return MenuLayout.ShopItems;
                case "Film": return MenuLayout.FilmItems;
                case "Glossary": return MenuLayout.GlossaryItems;
                case "Card": return MenuLayout.CardItems;
                case "SledCamp": return MenuLayout.CampItems;
                default: return MenuLayout.SettingsItems;
            }
        }

        /// <summary>
        /// The curling's page and the mini games' are made of layers over the world (the card, the game, the question, the
        /// score, the wait, the count), of which one is up at a time: parts of two of them are never seen together.
        /// CurlingPageLayoutTests and MiniGamePageLayoutTests hold the parts of each apart.
        /// </summary>
        private static bool TakeTurns(UiScreen menu, string a, string b)
        {
            return (menu.Name == "Curling" || menu.Name == "MiniGame") && Layer(menu, a) != Layer(menu, b);
        }

        private static string Layer(UiScreen menu, string id)
        {
            UiNode node = menu.Find(id);
            while (node.Parent != null) node = menu.Find(node.Parent);
            return node.Id;
        }

        private static Dictionary<string, UiRect> Solve(UiScreen screen, Case c)
        {
            return UiLayoutSolver.Solve(screen, c.W, c.H);
        }

        /// <summary>The HUD as the game draws it on this canvas: the how-to prompt where it has room for one.</summary>
        private static UiScreen Hud(Case c, bool phone)
        {
            return HudLayout.Build(c.Format, phone, HudLayout.PlaceOf(c.Format, phone, c.H));
        }

        /// <summary>The middle of the screen, where the slope ahead is.</summary>
        private static UiRect Sightline(Case c)
        {
            return new UiRect(c.W * 0.5f - HudLayout.SightlineHalfWidth, c.H * 0.5f - HudLayout.SightlineBelow,
                2f * HudLayout.SightlineHalfWidth, HudLayout.SightlineBelow + HudLayout.SightlineAbove);
        }

        /// <summary>Drawn from the start and never hidden: not hidden itself or under anything hidden, and not a bare group.</summary>
        private static bool AlwaysShown(UiScreen screen, UiNode node)
        {
            if (node.Kind == UiKind.Group) return false;
            for (UiNode n = node; n != null; n = n.Parent != null ? screen.Find(n.Parent) : null)
            {
                if (n.Hidden) return false;
            }
            return true;
        }

        #region Formats and canvases

        [Test]
        public void Formats_FollowTheScreensShape()
        {
            AssertFormat(PhonesLandscape, UiFormat.Wide);
            AssertFormat(PhonesUpright, UiFormat.Tall);
            AssertFormat(Desktops, UiFormat.Wide);
            Assert.AreEqual(UiFormat.Wide, UiFormats.ForScreen(1024f, 768f));
            Assert.AreEqual(UiFormat.Tall, UiFormats.ForScreen(768f, 1024f));
        }

        private static void AssertFormat(float[][] sizes, UiFormat expected)
        {
            foreach (float[] size in sizes)
            {
                Assert.AreEqual(expected, UiFormats.ForScreen(size[0], size[1]), $"{size[0]}x{size[1]}");
            }
        }

        [Test]
        public void IsPhone_OnlyForAPhoneSizedScreenWithAFingerToPointWith()
        {
            // The listed phones held either way, when the browser says the pointer is a finger...
            foreach (float[] size in PhonesLandscape) AssertPhone(size, true);
            foreach (float[] size in PhonesUpright) AssertPhone(size, true);

            // ...but a tablet or a desktop keeps the standard pages, even one with a touch screen
            foreach (float[] size in Tablets) AssertPhone(size, false);
            foreach (float[] size in Desktops) AssertPhone(size, false);
        }

        [Test]
        public void IsPhone_MeasuresTheScreenInCssPixels()
        {
            // A page that draws at the phone's own ratio (Unity's default page) has two or three
            // drawing pixels to a CSS px, so the same phone is a far bigger screen in pixels
            foreach (float ratio in new[] { 2f, 3f })
            {
                foreach (float[] size in PhonesLandscape.Concat(PhonesUpright))
                {
                    string at = $"{size[0]}x{size[1]} CSS px at a ratio of {ratio}";
                    Assert.IsTrue(UiFormats.IsPhone(size[0] * ratio, size[1] * ratio, ratio, true), at);
                    Assert.IsFalse(UiFormats.IsPhone(size[0] * ratio, size[1] * ratio, ratio, false), at + " with a mouse");
                }
                foreach (float[] size in Tablets)
                {
                    Assert.IsFalse(UiFormats.IsPhone(size[0] * ratio, size[1] * ratio, ratio, true),
                        $"{size[0]}x{size[1]} CSS px at a ratio of {ratio}");
                }
            }

            // A 390x844 phone drawn at a ratio of 3 is 1170x2532 pixels: a tablet's size, were
            // its ratio not known
            Assert.IsFalse(UiFormats.IsPhone(1170f, 2532f, true));
            Assert.IsTrue(UiFormats.IsPhone(1170f, 2532f, 3f, true));

            // A ratio the page could not give counts as 1
            Assert.AreEqual(UiFormats.IsPhone(390f, 844f, true), UiFormats.IsPhone(390f, 844f, 0f, true));
            Assert.AreEqual(UiFormats.IsPhone(390f, 844f, true), UiFormats.IsPhone(390f, 844f, float.NaN, true));
        }

        private static void AssertPhone(float[] size, bool phone)
        {
            string at = $"{size[0]}x{size[1]}";
            Assert.AreEqual(phone, UiFormats.IsPhone(size[0], size[1], true), at + " with a finger");
            Assert.IsFalse(UiFormats.IsPhone(size[0], size[1], false), at + " with a mouse");
        }

        [Test]
        public void Canvases_StayInsideTheRangeTheLayoutsAreMadeFor()
        {
            foreach (Case c in ScreenCases())
            {
                if (c.Format == UiFormat.Wide)
                {
                    Assert.GreaterOrEqual(c.H, UiLayoutSolver.WideMinHeight - 0.01f, c.Name);
                    Assert.GreaterOrEqual(c.W, c.H * UiFormats.TallBelowAspect - 0.01f, c.Name);
                }
                else
                {
                    Assert.GreaterOrEqual(c.W, UiLayoutSolver.TallMinWidth - 0.01f, c.Name);
                    Assert.Less(c.W, c.H * UiFormats.TallBelowAspect, c.Name);
                    Assert.LessOrEqual(c.H, 2304f, c.Name + ": the listed phones are all inside the proven range");
                }
            }
        }

        [Test]
        public void UprightScreens_KeepTheLandscapeNodes()
        {
            // A built view is re-placed when the screen turns (UiFactory.Relayout), which only works
            // if both versions have the same nodes, in the same order, under the same parents
            AssertSameNodes(HudLayout.Build(UiFormat.Wide), HudLayout.Build(UiFormat.Tall), "upright");
            AssertSameNodes(TouchLayout.Build(UiFormat.Wide), TouchLayout.Build(UiFormat.Tall), "upright");

            // The HUD has a version for a phone in each format too, re-placed the same way
            AssertSameNodes(HudLayout.Build(UiFormat.Wide), HudLayout.Build(UiFormat.Wide, true), "sideways on a phone");
            AssertSameNodes(HudLayout.Build(UiFormat.Wide), HudLayout.Build(UiFormat.Tall, true), "upright on a phone");
            foreach (HudLayout.PromptPlace place in System.Enum.GetValues(typeof(HudLayout.PromptPlace)))
            foreach (bool phone in Versions)
            {
                AssertSameNodes(HudLayout.Build(UiFormat.Wide), HudLayout.Build(UiFormat.Tall, phone, place), "upright, prompt " + place);
                Assert.AreEqual(Placement(HudLayout.Build(UiFormat.Wide, phone)), Placement(HudLayout.Build(UiFormat.Wide, phone, place)), "sideways it stays where it was");
            }

            // Each menu page has four versions, any of which can be re-placed as any other: the
            // page turned, or laid out for a phone (or no longer for one, when a window on a
            // tablet is made bigger)
            UiScreen[] wideMenus = Menus(UiFormat.Wide);
            UiScreen[] tallMenus = Menus(UiFormat.Tall);
            UiScreen[] widePhoneMenus = Menus(UiFormat.Wide, true);
            UiScreen[] tallPhoneMenus = Menus(UiFormat.Tall, true);
            for (int i = 0; i < wideMenus.Length; i++)
            {
                AssertSameNodes(wideMenus[i], tallMenus[i], "upright");
                AssertSameNodes(wideMenus[i], widePhoneMenus[i], "sideways on a phone");
                AssertSameNodes(wideMenus[i], tallPhoneMenus[i], "upright on a phone");
            }

            // ...and the parameterless builders are the landscape ones the desktop always had
            Assert.AreEqual(Placement(HudLayout.Build()), Placement(HudLayout.Build(UiFormat.Wide)));
            Assert.AreEqual(Placement(MenuLayout.BuildTitle()), Placement(wideMenus[0]));
            Assert.AreEqual(Placement(MenuLayout.BuildPause()), Placement(wideMenus[1]));
            Assert.AreEqual(Placement(MenuLayout.BuildGameOver()), Placement(wideMenus[2]));
            Assert.AreEqual(Placement(MenuLayout.BuildSettings()), Placement(wideMenus[3]));
            Assert.AreEqual(Placement(MenuLayout.BuildDisplay()), Placement(wideMenus[4]));
            Assert.AreEqual(Placement(MenuLayout.BuildReceipt()), Placement(wideMenus[5]));
            Assert.AreEqual(Placement(MenuLayout.BuildCredits()), Placement(wideMenus[6]));
            Assert.AreEqual(Placement(MenuLayout.BuildGear()), Placement(wideMenus[7]));
            Assert.AreEqual(Placement(MenuLayout.BuildHat()), Placement(wideMenus[8]));
            Assert.AreEqual(Placement(MenuLayout.BuildTint()), Placement(wideMenus[9]));
            Assert.AreEqual(Placement(MenuLayout.BuildPicture()), Placement(wideMenus[10]));
            Assert.AreEqual(Placement(MenuLayout.BuildClothes()), Placement(wideMenus[11]));
            Assert.AreEqual(Placement(MenuLayout.BuildCurling()), Placement(wideMenus[12]));
            Assert.AreEqual(Placement(MenuLayout.BuildRide()), Placement(wideMenus[13]));
            Assert.AreEqual(Placement(MenuLayout.BuildShop()), Placement(wideMenus[14]));
            Assert.AreEqual(Placement(MenuLayout.BuildFilm()), Placement(wideMenus[16]));
            Assert.AreEqual(Placement(MenuLayout.BuildHair()), Placement(wideMenus[19]));
            Assert.AreEqual(Placement(MenuLayout.BuildGoggle()), Placement(wideMenus[20]));
            Assert.AreEqual(Placement(MenuLayout.BuildGlove()), Placement(wideMenus[21]));
            Assert.AreEqual(Placement(MenuLayout.BuildBoots()), Placement(wideMenus[22]));
            Assert.AreEqual(Placement(MenuLayout.BuildMiniGame()), Placement(wideMenus[23]));
            Assert.AreEqual(Placement(MenuLayout.BuildGlossary()), Placement(wideMenus[24]));
            Assert.AreEqual(Placement(MenuLayout.BuildCard()), Placement(wideMenus[25]));

            // The title goes from four rows to five and back where it stands as well
            foreach (UiFormat format in new[] { UiFormat.Wide, UiFormat.Tall })
            foreach (bool phone in Versions)
            {
                UiScreen five = MenuLayout.BuildTitle(format, phone, true);
                Assert.IsFalse(five.Find(MenuLayout.TitleContinue).Hidden);
                five.Find(MenuLayout.TitleContinue).Hide();
                AssertSameNodes(wideMenus[0], five, "with CONTINUE, " + format + (phone ? " on a phone" : ""));
                Assert.AreEqual(Placement(MenuLayout.BuildTitle(format, phone)), Placement(MenuLayout.BuildTitle(format, phone, false)));
            }

            // ...and the HUD's format builders are its versions for anything but a phone
            Assert.AreEqual(Placement(HudLayout.Build(UiFormat.Wide)), Placement(HudLayout.Build(UiFormat.Wide, false)));
            Assert.AreEqual(Placement(HudLayout.Build(UiFormat.Tall)), Placement(HudLayout.Build(UiFormat.Tall, false)));
        }

        /// <summary>
        /// Two versions of a screen have the same nodes, in the same order, under the same
        /// parents, of the same kinds and looks: only where they sit and how big they are differ.
        /// </summary>
        private static void AssertSameNodes(UiScreen first, UiScreen other, string version)
        {
            Assert.AreEqual(first.Name, other.Name, version);
            Assert.AreEqual(first.Nodes.Count, other.Nodes.Count, $"{first.Name} {version}");
            for (int i = 0; i < first.Nodes.Count; i++)
            {
                UiNode a = first.Nodes[i];
                UiNode b = other.Nodes[i];
                string at = $"{first.Name}/{a.Id} {version}";
                Assert.AreEqual(a.Id, b.Id, at);
                Assert.AreEqual(a.Parent, b.Parent, at);
                Assert.AreEqual(a.Kind, b.Kind, at);
                Assert.AreEqual(a.Text, b.Text, at);
                Assert.AreEqual(a.Color, b.Color, at);
                Assert.AreEqual(a.FillColor, b.FillColor, at);
                Assert.AreEqual(a.Sprite, b.Sprite, at);
                Assert.AreEqual(a.Hidden, b.Hidden, at);
                Assert.AreEqual(a.Bold, b.Bold, at);
                Assert.AreEqual(a.Outline, b.Outline, at);
                Assert.AreEqual(a.Shadow, b.Shadow, at);
            }
        }

        private static string Placement(UiScreen screen)
        {
            var text = new System.Text.StringBuilder();
            foreach (UiNode n in screen.Nodes)
            {
                text.Append(n.Id).Append(' ').Append(n.AnchorMinX).Append(',').Append(n.AnchorMinY).Append(',')
                    .Append(n.AnchorMaxX).Append(',').Append(n.AnchorMaxY).Append(' ').Append(n.PivotX).Append(',')
                    .Append(n.PivotY).Append(' ').Append(n.X).Append(',').Append(n.Y).Append(' ').Append(n.W).Append(',')
                    .Append(n.H).Append(' ').Append(n.FontSize).Append(' ').Append(n.Align).Append(' ').Append(n.Wrap).Append('\n');
            }
            return text.ToString();
        }

        [Test]
        public void EveryScreen_StaysOnTheCanvas()
        {
            foreach (Case c in AllCases())
            {
                foreach (bool phone in Versions)
                {
                    UiScreen hud = Hud(c, phone);
                    AssertOnTheCanvas(hud, Named(hud, phone), c);
                }
                UiScreen touch = TouchLayout.Build(c.Format);
                AssertOnTheCanvas(touch, touch.Name, c);

                // The menus' phone versions too, at every shape: a phone can be any shape (a
                // folding one is near square), even where its rows cannot be a fingertip tall
                foreach (bool phone in Versions)
                {
                    foreach (UiScreen menu in Menus(c.Format, phone)) AssertOnTheCanvas(menu, Named(menu, phone), c);
                }
            }
        }

        private static void AssertOnTheCanvas(UiScreen screen, string name, Case c)
        {
            Dictionary<string, UiRect> rects = Solve(screen, c);
            var canvas = new UiRect(0f, 0f, c.W, c.H);
            foreach (UiNode node in screen.Nodes)
            {
                UiRect rect = rects[node.Id];
                string at = $"{name}/{node.Id} at {c}";
                Assert.Greater(rect.W, 0f, at);
                Assert.Greater(rect.H, 0f, at);

                // The balance marker is taller than its track on purpose, and so are the needles of the games' bars
                if (node.Id == HudLayout.BalanceMarker || node.Id == MenuLayout.CurlNeedle || node.Id == MenuLayout.MiniNeedle) continue;
                Assert.IsTrue(rect.Inside(canvas, 0.5f), $"{at} leaves the canvas: x {rect.X:0}..{rect.Right:0}, y {rect.Y:0}..{rect.Top:0}");

                // Groups are only layout boxes; what they hold may be laid out relative to them
                if (node.Parent == null || screen.Find(node.Parent).Kind == UiKind.Group) continue;
                Assert.IsTrue(rect.Inside(rects[node.Parent], 0.5f), $"{at} sticks out of {node.Parent}");
            }
        }

        #endregion

        #region The HUD upright

        [Test]
        public void Hud_TopLevelElementsNeverOverlap()
        {
            // Everything at once: every popup, meter, toast and warning showing, and the crosshair.
            // The standard landscape HUD is promised from 16:10 out, as on the desktop
            // (UiLayoutTests); narrower, the toast's corner reaches the announcement's second line.
            // The phone's versions hold at every shape of their format, as the phone menus do.
            foreach (Case c in AllCases())
            {
                foreach (bool phone in Versions)
                {
                    if (!phone && c.Format == UiFormat.Wide && c.W / c.H < 1.59f) continue;

                    UiScreen hud = Hud(c, phone);
                    var topLevel = new List<UiNode>();
                    foreach (UiNode node in hud.Nodes)
                    {
                        if (node.Parent == null && node.Id != HudLayout.Vignette) topLevel.Add(node);
                    }

                    Dictionary<string, UiRect> rects = Solve(hud, c);
                    for (int i = 0; i < topLevel.Count; i++)
                    {
                        for (int j = i + 1; j < topLevel.Count; j++)
                        {
                            Assert.IsFalse(rects[topLevel[i].Id].Overlaps(rects[topLevel[j].Id]),
                                $"{Named(hud, phone)}: {topLevel[i].Id} overlaps {topLevel[j].Id} at {c}");
                        }
                    }
                }
            }
        }

        [Test]
        public void Hud_KeepsTheSightlineClear_Upright()
        {
            foreach (bool phone in Versions)
            {
                AssertSightlineClear(phone, Upright());
            }
        }

        [Test]
        public void PhoneHud_KeepsTheSightlineClear_Sideways()
        {
            // The desktop's landscape HUD is checked at 1920x1080 (UiLayoutTests); a phone's,
            // whose texts are bigger, at every landscape shape down to the shortest, 935 tall
            AssertSightlineClear(true, AllCases().FindAll(c => c.Format == UiFormat.Wide));
        }

        private static void AssertSightlineClear(bool phone, List<Case> cases)
        {
            foreach (Case c in cases)
            {
                UiScreen hud = Hud(c, phone);
                Dictionary<string, UiRect> rects = Solve(hud, c);
                UiRect sightline = Sightline(c);
                foreach (UiNode node in hud.Nodes)
                {
                    if (node.Id == HudLayout.Vignette) continue;
                    if (node.Id == HudLayout.Crosshair || node.Parent == HudLayout.Crosshair) continue;
                    Assert.IsFalse(rects[node.Id].Overlaps(sightline), $"{Named(hud, phone)}/{node.Id} covers the sightline at {c}");
                }
            }
        }

        [Test]
        public void Hud_LeavesTheBottomToTheThumbs_Upright()
        {
            // What is always on screen stays out of the lower 45 %, where the stick and the buttons are
            foreach (bool phone in Versions)
            {
                UiScreen hud = HudLayout.Build(UiFormat.Tall, phone);
                var shown = new List<string>();
                foreach (UiNode node in hud.Nodes)
                {
                    if (AlwaysShown(hud, node)) shown.Add(node.Id);
                }
                CollectionAssert.Contains(shown, "distancePanel");
                CollectionAssert.Contains(shown, "speedPanel");
                CollectionAssert.Contains(shown, "scorePanel");

                foreach (Case c in Upright())
                {
                    Dictionary<string, UiRect> rects = Solve(hud, c);
                    foreach (string id in shown)
                    {
                        Assert.GreaterOrEqual(rects[id].Y, 0.45f * c.H, $"{Named(hud, phone)}/{id} at {c}");
                    }
                }
            }
        }

        [Test]
        public void Hud_PromptHoldsTwoLinesOfTheTutorial()
        {
            // The tutorial's lines are written for two lines of 28 px in 840 across, which every
            // version holds on the narrowest canvas of its format (5:4 sideways, 900 wide upright)
            const float area = UiLayoutSolver.ReferenceWidth * UiLayoutSolver.ReferenceHeight;
            foreach (UiFormat format in new[] { UiFormat.Wide, UiFormat.Tall })
            {
                float w = format == UiFormat.Wide ? area / 1288f : UiLayoutSolver.TallMinWidth;
                float h = format == UiFormat.Wide ? 1288f : 2000f;
                foreach (bool phone in Versions)
                {
                    UiScreen hud = HudLayout.Build(format, phone, HudLayout.PlaceOf(format, phone, h));
                    string at = Named(hud, phone) + " " + format;
                    Dictionary<string, UiRect> rects = UiLayoutSolver.Solve(hud, w, h);
                    UiNode text = hud.Find(HudLayout.PromptText);
                    Assert.GreaterOrEqual(rects[HudLayout.Prompt].W, 880f, at);
                    Assert.GreaterOrEqual(rects[HudLayout.PromptText].W, 840f, at);
                    Assert.GreaterOrEqual(text.FontSize, 28, at);
                    Assert.GreaterOrEqual(rects[HudLayout.PromptText].H, 2f * LineHeight * text.FontSize, at);
                }
            }
        }

        [Test]
        public void Hud_PromptIsOffTheSlope_OnEveryUprightPhone()
        {
            // Trees, coins and signs come into view round the middle of the screen, over its whole width: the
            // prompt lies over the chase meter there, high in the sky
            foreach (Case c in Upright())
            {
                foreach (bool phone in Versions)
                {
                    if (HudLayout.PlaceOf(c.Format, phone, c.H) == HudLayout.PromptPlace.Low)
                    {
                        Assert.IsFalse(c.Phone, c.Name + ": a listed phone has the room");
                        Assert.Less(c.H, HudLayout.PromptSkyFrom, c.Name);
                        continue;
                    }
                    Dictionary<string, UiRect> rects = Solve(Hud(c, phone), c);
                    Assert.GreaterOrEqual(rects[HudLayout.Prompt].Y, rects[HudLayout.ChasePanel].Top, $"{c}, phone {phone}");
                    Assert.Less(rects[HudLayout.Prompt].Top, c.H - 132f, $"under the top row at {c}, phone {phone}");
                }
            }
        }

        [Test]
        public void Hud_TheSkyHasRoomForEveryPromptsLines()
        {
            var prompts = new List<string>(TouchText.Prompts);
            prompts.AddRange(TutorialText.Prompts);
            prompts.AddRange(new[] { DogRaceText.DriveKeys, DogRaceText.DriveTouch, DogRaceText.BrakeKeys, DogRaceText.BrakeTouch });
            prompts.AddRange(new[] { ToyHints.ThrowHint(false, false, false, false), ToyHints.Stun, ToyHints.Belt, ToyHints.Smooth, ToyHints.Bear });
            foreach (Case c in Upright())
            {
                foreach (bool phone in Versions)
                {
                    if (HudLayout.PlaceOf(c.Format, phone, c.H) != HudLayout.PromptPlace.Sky) continue;
                    UiScreen hud = Hud(c, phone);
                    UiNode text = hud.Find(HudLayout.PromptText);
                    Assert.IsTrue(text.Wrap, c.Name);
                    UiRect room = Solve(hud, c)[HudLayout.PromptText];
                    foreach (string prompt in prompts)
                    {
                        int lines = 0;
                        foreach (string line in prompt.Split('\n')) lines += WrappedLines(line, room.W / text.FontSize);
                        Assert.LessOrEqual(lines * LineHeight * text.FontSize, room.H, $"\"{prompt}\" in {lines} lines at {c}, phone {phone}");
                    }
                }
            }
        }

        // Broken at spaces as the engine breaks them, a letter 0.475 em wide on average (the widest measured prompt: 0.464)
        private static int WrappedLines(string line, float ems)
        {
            int lines = 1;
            float at = 0f;
            foreach (string word in line.Split(' '))
            {
                float wide = word.Length * 0.475f;
                if (at > 0f && at + 0.475f + wide > ems)
                {
                    lines++;
                    at = 0f;
                }
                at += (at > 0f ? 0.475f : 0f) + wide;
            }
            return lines;
        }

        [Test]
        public void Hud_MetersFitTheirWords_Upright()
        {
            foreach (bool phone in Versions)
            {
                AssertMetersFit(HudLayout.Build(UiFormat.Tall, phone));
            }
        }

        private static void AssertMetersFit(UiScreen hud)
        {
            foreach (Case c in Upright())
            {
                Dictionary<string, UiRect> rects = Solve(hud, c);
                UiRect bear = rects[HudLayout.BearPanel];
                UiRect chase = rects[HudLayout.ChasePanel];

                // The predator behind over the prey ahead, both over the announcement, centred alike
                Assert.LessOrEqual(bear.Top, chase.Y, $"bear vs chase at {c}");
                Assert.GreaterOrEqual(bear.Y, rects[HudLayout.Announce].Top, $"bear vs announcement at {c}");
                Assert.AreEqual(chase.X, bear.X, 0.01f, c.Name);
                Assert.AreEqual(chase.W, bear.W, 0.01f, c.Name);
                Assert.LessOrEqual(rects[HudLayout.BearLabel].Right, rects[HudLayout.BearBar].X, c.Name);
                Assert.LessOrEqual(rects[HudLayout.BearBar].Right, rects[HudLayout.BearDistance].X, c.Name);
                Assert.LessOrEqual(rects[HudLayout.ChaseLabel].Right, rects[HudLayout.ChaseDistance].X, c.Name);
            }

            Dictionary<string, UiRect> r = UiLayoutSolver.Solve(hud, UiLayoutSolver.TallMinWidth, 2000f);
            // The bear row's captions, and the slalom's in its place
            foreach (string caption in new[] { HudLayout.BearName, HudLayout.BearStumbled, HudLayout.BearGotAway,
                SlalomMeter.Missed(10, 10), SlalomMeter.Gate(10, 10) })
            {
                Assert.LessOrEqual(BoldWidth(caption, hud.Find(HudLayout.BearLabel).FontSize), r[HudLayout.BearLabel].W, caption);
            }
            foreach (string caption in new[] { HudLayout.ChaseName, HudLayout.ChaseDazed, HudLayout.ChaseLost })
            {
                Assert.LessOrEqual(BoldWidth(caption, hud.Find(HudLayout.ChaseLabel).FontSize), r[HudLayout.ChaseLabel].W, caption);
            }
            Assert.LessOrEqual(BoldWidth(BearMeter.MaxMetres + " m", hud.Find(HudLayout.BearDistance).FontSize), r[HudLayout.BearDistance].W);
            Assert.LessOrEqual(BoldWidth(SlalomMeter.Time(SlalomMeter.MaxTenths), hud.Find(HudLayout.BearDistance).FontSize), r[HudLayout.BearDistance].W);
            Assert.LessOrEqual(BoldWidth("9999 m", hud.Find(HudLayout.ChaseDistance).FontSize), r[HudLayout.ChaseDistance].W);
            foreach (string id in new[] { HudLayout.BearLabel, HudLayout.BearDistance, HudLayout.ChaseLabel, HudLayout.ChaseDistance })
            {
                Assert.LessOrEqual(hud.Find(id).FontSize * LineHeight, r[id].H, id);
            }
        }

        #endregion

        #region Menus

        [Test]
        public void Menus_ListOnlyButtonsThatExistAndDoNotOverlap()
        {
            foreach (Case c in AllCases())
            {
                foreach (bool phone in Versions)
                {
                    foreach (UiScreen menu in Menus(c.Format, phone))
                    {
                        string page = Named(menu, phone);
                        string[] items = MenuItems(menu);
                        Dictionary<string, UiRect> rects = Solve(menu, c);
                        for (int i = 0; i < items.Length; i++)
                        {
                            Assert.AreEqual(UiKind.Button, menu.Find(items[i]).Kind, $"{page}/{items[i]}");
                            for (int j = i + 1; j < items.Length; j++)
                            {
                                if (TakeTurns(menu, items[i], items[j])) continue;
                                Assert.IsFalse(rects[items[i]].Overlaps(rects[items[j]]), $"{page}: {items[i]} overlaps {items[j]} at {c}");
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void Menus_KeepTheirPartsApart()
        {
            // Titles, hints, footers, panels and the menus themselves, each on its own part of the
            // screen (the dimming behind them aside), and no text on a button
            foreach (Case c in AllCases())
            {
                foreach (bool phone in Versions)
                {
                    foreach (UiScreen menu in Menus(c.Format, phone))
                    {
                        string page = Named(menu, phone);
                        Dictionary<string, UiRect> rects = Solve(menu, c);
                        var parts = new List<UiNode>();
                        foreach (UiNode node in menu.Nodes)
                        {
                            if (node.Parent == null && !IsDim(node, rects, c)) parts.Add(node);
                        }

                        for (int i = 0; i < parts.Count; i++)
                        {
                            for (int j = i + 1; j < parts.Count; j++)
                            {
                                if (TakeTurns(menu, parts[i].Id, parts[j].Id)) continue;
                                Assert.IsFalse(rects[parts[i].Id].Overlaps(rects[parts[j].Id]),
                                    $"{page}: {parts[i].Id} overlaps {parts[j].Id} at {c}");
                            }

                            if (parts[i].Kind != UiKind.Text) continue;
                            foreach (string item in MenuItems(menu))
                            {
                                if (TakeTurns(menu, parts[i].Id, item)) continue;
                                Assert.IsFalse(rects[parts[i].Id].Overlaps(rects[item]), $"{page}: {parts[i].Id} sits on {item} at {c}");
                            }
                        }
                    }
                }
            }
        }

        private static bool IsDim(UiNode node, Dictionary<string, UiRect> rects, Case c)
        {
            UiRect rect = rects[node.Id];
            return node.Kind == UiKind.Panel && rect.W >= c.W - 0.01f && rect.H >= c.H - 0.01f;
        }

        [Test]
        public void Menus_FootersAndHintsWrapToTwoLines_Upright()
        {
            // The texts across the bottom (and the hints whose length depends on the player's
            // progress) break onto a second line on a narrow canvas rather than off its sides
            var wrapping = new Dictionary<string, string[]>
            {
                {
                    "Title", new[]
                    {
                        MenuLayout.TitleControls, MenuLayout.TitleToyControls, MenuLayout.TitleNavHint,
                        MenuLayout.TitleNextUnlock, MenuLayout.TitleModeHint
                    }
                },
                { "Pause", new[] { "pauseNavHint", MenuLayout.PauseStats } },
                { "GameOver", new[] { "overNavHint", MenuLayout.OverSubtitle } },
                { "Settings", new[] { MenuLayout.SetNavHint, MenuLayout.SetHint } },
                { "Display", new[] { MenuLayout.DispNavHint, MenuLayout.DispHint } },
                { "Receipt", new[] { MenuLayout.ReceiptNavHint } },
                { "Credits", new[] { MenuLayout.CreditsNavHint } },
                { "Gear", new[] { MenuLayout.GearNavHint, MenuLayout.GearHint } },
                { "Hat", new[] { MenuLayout.HatNavHint, MenuLayout.HatHint } },
                { "Clothes", new[] { MenuLayout.ClothesNavHint, MenuLayout.ClothesHint } },
                { "Hair", new[] { MenuLayout.HairNavHint, MenuLayout.HairHint } },
                { "Goggle", new[] { MenuLayout.GoggleNavHint, MenuLayout.GoggleHint } },
                { "Glove", new[] { MenuLayout.GloveNavHint, MenuLayout.GloveHint } },
                { "Boots", new[] { MenuLayout.BootsNavHint, MenuLayout.BootsHint } },
                { "Tint", new[] { MenuLayout.TintNavHint, MenuLayout.TintHint } },
                { "Picture", new[] { MenuLayout.PicNavHint, MenuLayout.PicHint } },
                { "Curling", new[] { MenuLayout.CurlNavHint } },
                { "MiniGame", new[] { MenuLayout.MiniNavHint } },
                { "Film", new[] { MenuLayout.FilmNavHint } },
                { "Ride", new[] { MenuLayout.RideNavHint, MenuLayout.RideHint } },
                { "Shop", new[] { MenuLayout.ShopNavHint, MenuLayout.ShopHint } },
                { "Glossary", new[] { MenuLayout.GlossaryNavHint } },
                { "Card", new[] { MenuLayout.CardNavHint } },
                { "SledCamp", new[] { MenuLayout.CampNavHint, MenuLayout.CampBest } }
            };

            foreach (Case c in Upright())
            {
                foreach (bool phone in Versions)
                {
                    foreach (UiScreen menu in Menus(UiFormat.Tall, phone))
                    {
                        string page = Named(menu, phone);
                        Dictionary<string, UiRect> rects = Solve(menu, c);
                        foreach (string id in wrapping[menu.Name])
                        {
                            UiNode node = menu.Find(id);
                            Assert.IsTrue(node.Wrap, $"{page}/{id} wraps");
                            Assert.GreaterOrEqual(rects[id].H, 2f * LineHeight * node.FontSize, $"{page}/{id} holds two lines at {c}");

                            // What it says now fits those two lines (a mixed-case line of the built-in
                            // font runs about half its size per character)
                            if (!string.IsNullOrEmpty(node.Text))
                            {
                                Assert.LessOrEqual(node.Text.Length * node.FontSize * 0.5f, 2f * rects[id].W, $"{page}/{id} at {c}");
                            }
                        }
                    }
                }
            }

            // Landscape keeps every line on one line, as it always was, on a phone too (but for what a
            // card of the guide has to tell: whole sentences, in every version)
            string[] sentences = { MenuLayout.CardWhat, MenuLayout.CardMeet, MenuLayout.CardCare };
            foreach (bool phone in Versions)
            {
                foreach (UiScreen menu in Menus(UiFormat.Wide, phone))
                {
                    foreach (UiNode node in menu.Nodes) Assert.AreEqual(System.Array.IndexOf(sentences, node.Id) >= 0, node.Wrap, $"{Named(menu, phone)}/{node.Id}");
                }
            }
            // (the gold skis' tag aside: its two short words stack in the speed panel's corner; and what an
            // achievement was for, two lines of small print beside the pop-up's medal)
            foreach (UiNode node in HudLayout.Build(UiFormat.Wide).Nodes)
            {
                if (node.Id != HudLayout.GoldSkis && node.Id != HudLayout.ToastSub) Assert.IsFalse(node.Wrap, node.Id);
            }
        }

        [Test]
        public void Menus_StackIntoOneColumn_Upright()
        {
            UiScreen[] wide = Menus(UiFormat.Wide);
            foreach (bool phone in Versions)
            {
                UiScreen[] tall = Menus(UiFormat.Tall, phone);
                string version = phone ? " (phone)" : "";
                Assert.Less(tall[0].Find("titleLogo").FontSize, wide[0].Find("titleLogo").FontSize, "a smaller logo" + version);

                foreach (Case c in Upright())
                {
                    string at = c.Name + version;

                    // Title: the records and the top runs side by side under the menu and its mode line
                    foreach (int page in new[] { 0, CutOffTitle })
                    {
                        Dictionary<string, UiRect> title = Solve(tall[page], c);
                        foreach (string panel in new[] { "titleRecordsPanel", "titleBoardPanel" })
                        {
                            Assert.LessOrEqual(title[panel].Top, title[MenuLayout.TitleModeHint].Y, $"{panel} at {at}");
                            Assert.LessOrEqual(title[MenuLayout.TitleModeHint].Top, title["titleMenu"].Y, $"mode line at {at}");
                        }
                        Assert.LessOrEqual(title["titleRecordsPanel"].Right, title["titleBoardPanel"].X, at);
                    }

                    // Pause: the title over the run so far over the menu
                    Dictionary<string, UiRect> pause = Solve(tall[1], c);
                    Assert.GreaterOrEqual(pause["pauseTitle"].Y, pause[MenuLayout.PauseStats].Top, at);
                    Assert.GreaterOrEqual(pause[MenuLayout.PauseStats].Y, pause["pauseMenu"].Top, at);

                    // Results: the run's numbers over what it earned, the buttons under both
                    Dictionary<string, UiRect> over = Solve(tall[2], c);
                    Assert.GreaterOrEqual(over[MenuLayout.OverStatsPanel].Y, over[MenuLayout.OverNewsPanel].Top, at);
                    Assert.GreaterOrEqual(over[MenuLayout.OverSubtitle].Y, over[MenuLayout.OverStatsPanel].Top, at);
                    foreach (string button in MenuLayout.OverItems)
                    {
                        Assert.LessOrEqual(over[button].Top, over[MenuLayout.OverNewsPanel].Y, $"{button} at {at}");
                    }

                    // Settings: the rider over rows that take the narrow canvas's width, the hint under them
                    Dictionary<string, UiRect> settings = Solve(tall[3], c);
                    Assert.GreaterOrEqual(settings[MenuLayout.SetPreviewPanel].Y, settings["setMenu"].Top, at);
                    Assert.GreaterOrEqual(settings[MenuLayout.SetTitle].Y, settings[MenuLayout.SetPreviewPanel].Top, at);
                    Assert.GreaterOrEqual(settings["setMenu"].W, UiLayoutSolver.TallMinWidth - 2f * 24f, at);
                    Assert.LessOrEqual(settings[MenuLayout.SetHint].Top, settings[MenuLayout.SetBack].Y, at);
                    Assert.GreaterOrEqual(settings[MenuLayout.SetHint].Y, settings[MenuLayout.SetNavHint].Top, at);
                }
            }
        }

        [Test]
        public void Title_PutsContinueOverDropIn_AcrossTheWholeMenu()
        {
            foreach (Case c in AllCases())
            {
                foreach (bool phone in Versions)
                {
                    UiScreen title = MenuLayout.BuildTitle(c.Format, phone, true);
                    string at = Named(title, phone) + " at " + c;
                    Dictionary<string, UiRect> r = Solve(title, c);
                    UiRect row = r[MenuLayout.TitleContinue];
                    Assert.AreEqual(r["titleMenu"].W, row.W, 0.01f, at);
                    Assert.AreEqual(r[MenuLayout.TitlePlay].H, row.H, 0.01f, at + ": a row like the others");
                    foreach (string id in MenuLayout.TitleItems) Assert.Less(r[id].Top, row.Y, $"{id} in {at}");
                    Assert.Greater(r[MenuLayout.TitleNextUnlock].Y, row.Top, at);

                    // On the web QUIT's half goes to the ride in this version too, whose rows lie elsewhere
                    UiScreen web = MenuLayout.WithoutQuit(MenuLayout.BuildTitle(c.Format, phone, true));
                    Assert.AreEqual(row.W, Solve(web, c)[MenuLayout.TitleRide].W, 0.01f, at);

                    // What the line under the rows says there, at the widest: a rescue on Hard
                    int lines = c.Format == UiFormat.Tall ? 2 : 1;
                    UiNode hint = title.Find(MenuLayout.TitleModeHint);
                    foreach (string line in CutOffLines())
                    {
                        Assert.LessOrEqual(line.Length * hint.FontSize * 0.5f, lines * r[hint.Id].W, $"\"{line}\" in {at}");
                    }
                }
            }
        }

        /// <summary>What the line under the title's rows can say of a run that was cut off.</summary>
        private static List<string> CutOffLines()
        {
            var lines = new List<string> { CutOffText.DropInHint };
            foreach (GameMode mode in System.Enum.GetValues(typeof(GameMode)))
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                lines.Add(CutOffText.RowHint(new KeptRun { Mode = mode, Difficulty = difficulty }, new PlayerProgress { GhostModeUnlocked = true, BeatenHard = true }));
            }
            return lines;
        }

        [Test]
        public void Settings_RiderAndChoicesFit_Upright()
        {
            foreach (bool phone in Versions)
            {
                UiScreen settings = MenuLayout.BuildSettings(UiFormat.Tall, phone);
                string version = phone ? " (phone)" : "";
                foreach (Case c in Upright())
                {
                    string at = c.Name + version;
                    Dictionary<string, UiRect> rects = Solve(settings, c);
                    UiRect picture = rects[MenuLayout.SetPreview];
                    Assert.IsTrue(picture.Inside(rects[MenuLayout.SetPreviewPanel]), at);
                    Assert.IsFalse(picture.Overlaps(rects[MenuLayout.SetPreviewName]), at);
                    Assert.IsFalse(picture.Overlaps(rects[MenuLayout.SetPreviewNote]), at);
                    Assert.IsFalse(rects[MenuLayout.SetPreviewName].Overlaps(rects[MenuLayout.SetPreviewNote]), at);
                }

                // The rider picture is 3:4, and so is its box
                Dictionary<string, UiRect> r = UiLayoutSolver.Solve(settings, UiLayoutSolver.TallMinWidth, 2000f);
                Assert.AreEqual(0.75f, r[MenuLayout.SetPreview].W / r[MenuLayout.SetPreview].H, 0.05f, version);

                // The caption holds the longest outfit name and the longest line about what it throws
                UiNode name = settings.Find(MenuLayout.SetPreviewName);
                UiNode note = settings.Find(MenuLayout.SetPreviewNote);
                foreach (RiderSkinDefinition rider in Cosmetics.RiderSkins)
                {
                    Assert.LessOrEqual(BoldWidth(rider.Name.ToUpperInvariant(), name.FontSize), r[MenuLayout.SetPreviewName].W, rider.Name + version);
                    foreach (ToyColorDefinition toy in Cosmetics.ToyColors)
                    {
                        string line = SettingsText.Throws(rider, toy);
                        Assert.LessOrEqual(BoldWidth(line, note.FontSize), r[MenuLayout.SetPreviewNote].W, line + version);
                    }
                }

                // A choice's longest value clears its row's label, and so does the colour chip beside it
                var choices = new Dictionary<string, CosmeticDefinition[]>
                {
                    { MenuLayout.SetRider, Cosmetics.RiderSkins },
                    { MenuLayout.SetColour, Cosmetics.ToyColors },
                    { MenuLayout.SetSkin, Cosmetics.Skins },
                    { MenuLayout.SetTrail, Cosmetics.Trails }
                };
                foreach (KeyValuePair<string, CosmeticDefinition[]> choice in choices)
                {
                    UiNode row = settings.Find(choice.Key);
                    UiNode value = settings.Find(choice.Key + MenuLayout.ValueSuffix);
                    float widest = BoldWidth(WidestChoice(choice.Value), value.FontSize);
                    Assert.GreaterOrEqual(r[value.Id].W, widest, choice.Key + version);

                    float labelRight = r[choice.Key].X + RowLabelPadding + BoldWidth(row.Text, row.FontSize);
                    float valueLeft = r[value.Id].Right - widest;
                    if (choice.Key == MenuLayout.SetColour) valueLeft -= MenuLayout.ChipGap + MenuLayout.ChipSize;
                    Assert.Less(labelRight + 16f, valueLeft, choice.Key + ": its label runs into its value" + version);
                }
            }
        }

        #endregion

        #region Menus on a phone

        // A menu row on a phone, in CSS px: a fingertip tall, and this far from any other row, so
        // a finger that slips off one lands between them; and the smallest text to read in play
        private const float RowPx = 40f;
        private const float RowGapPx = 4f;
        private const float TextPx = 10f;

        [Test]
        public void PhoneMenus_RowsAreAFingertipTallAndApart()
        {
            // At each listed phone, in its CSS px, against every other row of the page, whether
            // stacked over it or beside it
            foreach (Case c in ScreenCases())
            {
                if (!c.Phone) continue;
                foreach (UiScreen menu in Menus(c.Format, true))
                {
                    string[] items = MenuItems(menu);
                    Dictionary<string, UiRect> rects = Solve(menu, c);
                    for (int i = 0; i < items.Length; i++)
                    {
                        UiRect row = rects[items[i]];
                        float tall = row.H * c.Scale;
                        Assert.GreaterOrEqual(tall, RowPx, $"{menu.Name}/{items[i]} is {tall:0.0} px tall at {c}");
                        for (int j = i + 1; j < items.Length; j++)
                        {
                            if (TakeTurns(menu, items[i], items[j])) continue;
                            float apart = Apart(row, rects[items[j]]) * c.Scale;
                            Assert.GreaterOrEqual(apart, RowGapPx, $"{menu.Name}: {items[i]} and {items[j]} are {apart:0.0} px apart at {c}");
                        }
                    }
                }
            }
        }

        /// <summary>How far apart two boxes are, across or up and down, whichever way they part (less than 0 if they overlap).</summary>
        private static float Apart(UiRect a, UiRect b)
        {
            float across = System.Math.Max(b.X - a.Right, a.X - b.Right);
            float upDown = System.Math.Max(b.Y - a.Top, a.Y - b.Top);
            return System.Math.Max(across, upDown);
        }

        [Test]
        public void PhoneMenus_TextIsTenPixelsOrMore()
        {
            foreach (Case c in ScreenCases())
            {
                if (!c.Phone) continue;
                foreach (UiScreen menu in Menus(c.Format, true))
                {
                    foreach (UiNode node in menu.Nodes)
                    {
                        if (node.Kind != UiKind.Text && node.Kind != UiKind.Button) continue;

                        // The version line is small on purpose: it is there for a bug report, not for play
                        if (node.Id == MenuLayout.TitleVersion) continue;
                        float px = node.FontSize * c.Scale;
                        Assert.GreaterOrEqual(px, TextPx, $"{menu.Name}/{node.Id} draws at {px:0.0} px at {c}");
                    }
                }
            }
        }

        [Test]
        public void PhoneMenus_HoldTheirLongestTexts()
        {
            // The bigger text still fits at every shape of canvas: the panels' lines, the footers
            // in the keys' words and in a finger's, and the longest of what GameFlowUI writes into
            // the lines that change, on one line sideways and on two upright
            foreach (Case c in AllCases())
            {
                UiScreen[] menus = Menus(c.Format, true);

                // Title, with CONTINUE and without: the records and the top runs (five of them, under the
                // panel's title) in their seven lines; the next unlock and the line about the mode
                foreach (int page in new[] { 0, CutOffTitle })
                {
                    UiScreen title = menus[page];
                    Dictionary<string, UiRect> t = Solve(title, c);
                    foreach (string id in new[] { "titleRecordLabels", MenuLayout.TitleRecordValues, MenuLayout.TitleBoardRuns, MenuLayout.TitleBoardModes })
                    {
                        AssertHoldsLines(title, t, id, 7, c);
                    }
                    foreach (DistanceUnlock unlock in PlayerProgress.Unlocks)
                    {
                        // As GameFlowUI.RefreshTitle words it
                        string line = "NEXT UNLOCK: " + unlock.Description + " at " + UiText.Whole(unlock.DistanceKm) + " km";
                        AssertFits(title, t, MenuLayout.TitleNextUnlock, line, c);
                    }
                    AssertFits(title, t, MenuLayout.TitleModeHint, ModeLine, c);
                    foreach (bool hasRun in new[] { true, false }) AssertFits(title, t, MenuLayout.TitleModeHint, GhostText.Hint(hasRun), c);
                    foreach (Difficulty difficulty in Difficulties.Order)
                    {
                        AssertFits(title, t, MenuLayout.TitleModeHint, Difficulties.Hint(difficulty), c);
                        AssertFitsBold(title, t, MenuLayout.TitleBoardTitle, DifficultyText.Board(difficulty), c);
                    }
                    foreach (string line in CutOffLines()) AssertFits(title, t, MenuLayout.TitleModeHint, line, c);

                    // ...and with the dogsled race picked
                    AssertFits(title, t, MenuLayout.TitleModeHint, DogRaceText.Hint, c);
                    foreach (Difficulty difficulty in Difficulties.Order) AssertFits(title, t, MenuLayout.TitleModeHint, DogRaceText.DifficultyLine(difficulty), c);
                    AssertFitsBold(title, t, MenuLayout.TitleBoardTitle, DogRaceText.LapsTitle, c);
                }

                // Pause: the run so far, with long numbers and the longest mode's name
                UiScreen pause = menus[1];
                AssertFits(pause, Solve(pause, c), MenuLayout.PauseStats, LongestRunSoFar(), c);

                // Results: the eleven lines of numbers, ten of what the run earned, and the
                // longest way to say how it ended
                UiScreen over = menus[2];
                Dictionary<string, UiRect> o = Solve(over, c);
                foreach (Difficulty difficulty in Difficulties.Order)
                {
                    AssertFitsBold(over, o, MenuLayout.OverStatsTitle, DifficultyText.Heading(MenuLayout.OverStatsHeading, difficulty), c);
                }
                foreach (Difficulty difficulty in Difficulties.Order)
                {
                    AssertFitsOnOneLine(over, o, MenuLayout.OverNews, DifficultyText.On("Previous best", difficulty) + ": 999.99 km", c);
                }
                foreach (string id in new[] { MenuLayout.OverLabels, MenuLayout.OverValues })
                {
                    AssertHoldsLines(over, o, id, MenuLayout.OverRows.Length, c);
                }
                Assert.LessOrEqual(("Bonus".Length + 2) * 0.5f * over.Find(MenuLayout.OverLabels).FontSize
                    + BoldWidth("x1.9 no-crash  x1.5 speed", over.Find(MenuLayout.OverValues).FontSize), o[MenuLayout.OverValues].W, "the bonuses beside their name at " + c);
                AssertHoldsLines(over, o, MenuLayout.OverNews, 10, c);
                foreach (RunEndReason reason in System.Enum.GetValues(typeof(RunEndReason)))
                {
                    AssertFits(over, o, MenuLayout.OverSubtitle, RunEndText.Subtitle(reason, UiText.Km(999.99f)), c);
                }

                // A ski rescue's own lines, one to a line
                var rescue = new RunStats { Rescued = 12, RescueScore = 12987, Towing = true, RescueMetresLeft = 1999f };
                var before = new RunResult { PreviousBestRescueScore = 23987, PreviousBestRescued = 23 };
                foreach (string line in RescueText.Results(rescue, before, RunEndReason.Quit, Difficulty.Normal).Split('\n'))
                {
                    AssertFitsOnOneLine(over, o, MenuLayout.OverNews, line, c);
                }

                // ...and a dogsled race's
                foreach (Difficulty difficulty in Difficulties.Order)
                foreach (bool best in new[] { true, false })
                {
                    var race = new RunStats { DogLaps = 99, DogPlace = 4, BestDogLap = 599999 };
                    string[] results = DogRaceText.Results(race, new RunResult { NewBestDogLap = best, PreviousBestDogLap = 599999 }, difficulty).Split('\n');
                    Assert.LessOrEqual(results.Length, DogRaceText.ResultLines);
                    foreach (string line in results) AssertFitsOnOneLine(over, o, MenuLayout.OverNews, line, c);
                }

                // What the run earned never wraps, so each of its lines fits on one: every unlock
                // as GameFlowUI.RefreshGameOver words it, and the longest achievement's
                foreach (DistanceUnlock unlock in PlayerProgress.Unlocks)
                {
                    AssertFitsOnOneLine(over, o, MenuLayout.OverNews, "Unlocked: " + unlock.Description, c);
                }
                foreach (string unlock in new[] { PlayerProgress.GhostUnlock, PlayerProgress.ExtremeUnlock })
                {
                    AssertFitsOnOneLine(over, o, MenuLayout.OverNews, "Unlocked: " + unlock, c);
                }
                AssertFitsOnOneLine(over, o, MenuLayout.OverNews, "Achievement: " + LongestAchievementName, c);

                // Settings: whatever the line under the rows says
                UiScreen settings = menus[3];
                Dictionary<string, UiRect> s = Solve(settings, c);
                foreach (string hint in SettingsHints()) AssertFits(settings, s, MenuLayout.SetHint, hint, c);

                // Every page's footer, in the keys' words it is built with and in a finger's
                foreach (UiScreen menu in menus)
                {
                    Dictionary<string, UiRect> rects = Solve(menu, c);
                    foreach (KeyValuePair<string, string> footer in TouchFooters)
                    {
                        UiNode node = menu.Find(footer.Key);
                        if (node == null) continue;
                        AssertFits(menu, rects, footer.Key, node.Text, c);
                        AssertFits(menu, rects, footer.Key, footer.Value, c);
                    }
                }
            }
        }

        [Test]
        public void TheSledCampsCard_HoldsItsWords_InEveryVersion()
        {
            foreach (Case c in AllCases())
            foreach (bool phone in Versions)
            {
                UiScreen camp = MenuLayout.BuildSledCamp(c.Format, phone);
                Dictionary<string, UiRect> r = Solve(camp, c);
                UiNode title = camp.Find("campTitle");
                Assert.LessOrEqual(BoldWidth(title.Text, title.FontSize), r[title.Id].W, $"{Named(camp, phone)} at {c}");
                UiNode line = camp.Find(MenuLayout.CampLine);
                Assert.LessOrEqual(line.Text.Length * line.FontSize * 0.55f, r[line.Id].W, $"{Named(camp, phone)} at {c}");
                AssertFits(camp, r, MenuLayout.CampBest, DogRaceText.AskBest(0, Difficulty.Normal), c);
                foreach (Difficulty difficulty in Difficulties.Order) AssertFits(camp, r, MenuLayout.CampBest, DogRaceText.AskBest(599999, difficulty), c);
                Assert.IsTrue(r["campPanel"].Inside(new UiRect(0f, 0f, c.W, c.H)), $"{Named(camp, phone)} at {c}");
                Assert.LessOrEqual(r[MenuLayout.CampNavHint].Top, r["campPanel"].Y, $"{Named(camp, phone)} at {c}");
            }
        }

        // The footers and what each says on touch (GameFlowUI.RefreshControlHints)
        private static readonly Dictionary<string, string> TouchFooters = new Dictionary<string, string>
        {
            { MenuLayout.TitleControls, TouchText.TitleControls },
            { MenuLayout.TitleToyControls, TouchText.TitleToyControls },
            { MenuLayout.TitleNavHint, TouchText.TitleNav },
            { "pauseNavHint", TouchText.PauseNav },
            { "overNavHint", TouchText.ResultsNav },
            { MenuLayout.SetNavHint, TouchText.SettingsNav },
            { MenuLayout.DispNavHint, TouchText.SettingsNav },
            { MenuLayout.ReceiptNavHint, TouchText.ReceiptNav },
            { MenuLayout.CreditsNavHint, TouchText.CreditsNav },
            { MenuLayout.GearNavHint, TouchText.GearNav },
            { MenuLayout.HatNavHint, TouchText.HatNav },
            { MenuLayout.HairNavHint, TouchText.HairNav },
            { MenuLayout.GoggleNavHint, TouchText.GoggleNav },
            { MenuLayout.GloveNavHint, TouchText.GloveNav },
            { MenuLayout.BootsNavHint, TouchText.BootsNav },
            { MenuLayout.ClothesNavHint, TouchText.ClothesNav },
            { MenuLayout.RideNavHint, TouchText.RideNav },
            { MenuLayout.ShopNavHint, TouchText.ShopNav },
            { MenuLayout.TintNavHint, TouchText.TintNav },
            { MenuLayout.PicNavHint, TouchText.PictureNav },
            { MenuLayout.CurlNavHint, TouchText.CurlingNav },
            { MenuLayout.MiniNavHint, TouchText.MiniGameNav },
            { MenuLayout.FilmNavHint, TouchText.FilmNav },
            { MenuLayout.GlossaryNavHint, TouchText.GlossaryNav },
            { MenuLayout.CardNavHint, TouchText.CardNav },
            { MenuLayout.CampNavHint, TouchText.ShopNav }
        };

        // The line under the mode is GameFlowUI's (ModeDescription), 77 characters at the longest
        // (Avalanche's): room for 80
        private static readonly string ModeLine = new string('a', 80);

        /// <summary>The run so far as GameFlowUI.RefreshPause writes it, with long numbers and the longest mode's name.</summary>
        private static string LongestRunSoFar()
        {
            string mode = string.Empty;
            foreach (GameMode one in System.Enum.GetValues(typeof(GameMode)))
            {
                string name = DifficultyText.Mode(one, Difficulty.Extreme);
                if (name.Length > mode.Length) mode = name;
            }
            return UiText.Km(999.99f) + "      " + UiText.Number(9999999) + " trick score      " + mode;
        }

        /// <summary>What the line under the settings rows can say (GameFlowUI.RefreshSettingsHint).</summary>
        private static List<string> SettingsHints()
        {
            var hints = new List<string>();
            foreach (RiderSkinDefinition rider in Cosmetics.RiderSkins)
            {
                hints.Add(rider.Blurb);
                hints.Add(SettingsText.ColourHint(rider));
            }
            hints.Add(SettingsText.ColourHint(null));
            hints.Add(DisplayText.PageHint);

            // How many skins or trails are open and where the next one is, as GameFlowUI.UnlockHint
            // words it, with longer numbers than any there is
            foreach (string plural in new[] { "skins", "trails" })
            {
                hints.Add("9 of 10 " + plural + " unlocked. Next at 100 km (your best: " + UiText.Km(999.99f) + ")");
            }
            return hints;
        }

        /// <summary>A text's box holds this many lines of its size.</summary>
        private static void AssertHoldsLines(UiScreen menu, Dictionary<string, UiRect> rects, string id, int lines, Case c)
        {
            UiNode node = menu.Find(id);
            Assert.GreaterOrEqual(rects[id].H, lines * LineHeight * node.FontSize, $"{menu.Name}/{id} holds {lines} lines at {c}");
        }

        // The longest of AchievementManager's names (a MonoBehaviour, so not in reach here)
        private const string LongestAchievementName = "Get Me Off This Mountain!";

        /// <summary>A heading in bold capitals fits its box.</summary>
        private static void AssertFitsBold(UiScreen menu, Dictionary<string, UiRect> rects, string id, string text, Case c)
        {
            Assert.LessOrEqual(BoldWidth(text, menu.Find(id).FontSize), rects[id].W, $"{menu.Name}/{id} at {c}: \"{text}\"");
        }

        /// <summary>
        /// A line of mixed-case words in a box that never wraps fits its width, at half its size a
        /// character.
        /// </summary>
        private static void AssertFitsOnOneLine(UiScreen menu, Dictionary<string, UiRect> rects, string id, string text, Case c)
        {
            UiNode node = menu.Find(id);
            string at = $"{menu.Name}/{id} at {c}: \"{text}\"";
            Assert.IsFalse(node.Wrap, at + " stays on one line");
            Assert.LessOrEqual(text.Length * node.FontSize * 0.5f, rects[id].W, at);
        }

        /// <summary>
        /// A line of mixed-case words fits its box: on one line sideways, or on two upright, where
        /// it wraps. A mixed-case line of the built-in font runs about half its size a character.
        /// </summary>
        private static void AssertFits(UiScreen menu, Dictionary<string, UiRect> rects, string id, string text, Case c)
        {
            UiNode node = menu.Find(id);
            UiRect box = rects[id];
            int lines = c.Format == UiFormat.Tall ? 2 : 1;
            string at = $"{menu.Name}/{id} at {c}: \"{text}\"";
            Assert.AreEqual(lines == 2, node.Wrap, at + " wraps upright, and only upright");
            Assert.LessOrEqual(text.Length * node.FontSize * 0.5f, lines * box.W, at);
            Assert.GreaterOrEqual(box.H, lines * LineHeight * node.FontSize, at);
        }

        [Test]
        public void PhoneMenus_SettingsLevelsFitTheirRows()
        {
            // A level's name and its number ("100%" at the widest: the look speed reads "1.5x" and
            // the rumble "OFF") apart in its row, and its bar clear of both
            foreach (UiFormat format in new[] { UiFormat.Wide, UiFormat.Tall })
            {
                UiScreen settings = MenuLayout.BuildSettings(format, true);
                Dictionary<string, UiRect> r = format == UiFormat.Wide
                    ? UiLayoutSolver.Solve(settings, 1920f, 1080f)
                    : UiLayoutSolver.Solve(settings, UiLayoutSolver.TallMinWidth, 2000f);
                foreach (string id in new[] { MenuLayout.SetMaster, MenuLayout.SetMusic, MenuLayout.SetSfx, MenuLayout.SetLook, MenuLayout.SetHaptics })
                {
                    string at = $"{id} {format} (phone)";
                    UiNode row = settings.Find(id);
                    UiNode value = settings.Find(id + MenuLayout.ValueSuffix);
                    UiRect rowRect = r[id];
                    float widest = BoldWidth("100%", value.FontSize);
                    Assert.GreaterOrEqual(r[value.Id].W, widest, at);

                    float labelRight = rowRect.X + RowLabelPadding + BoldWidth(row.Text, row.FontSize);
                    float valueLeft = r[value.Id].Right - widest;
                    Assert.Less(labelRight + 16f, valueLeft, at + ": its name runs into its number");

                    // The rumble is on or off: no bar
                    UiNode barNode = settings.Find(id + MenuLayout.BarSuffix);
                    if (barNode == null) continue;
                    UiRect bar = r[barNode.Id];
                    if (format == UiFormat.Wide)
                    {
                        // Sideways the column is too narrow for the bar between them, so it runs
                        // under both, the row's width less the insets: its middle, where a tap
                        // turns from down to up, is the row's
                        Assert.AreEqual(rowRect.W - 2f * MenuLayout.ValueInset, bar.W, 0.01f, at);
                        Assert.AreEqual(rowRect.X + rowRect.W * 0.5f, bar.X + bar.W * 0.5f, 0.01f, at);
                        Assert.LessOrEqual(bar.Top, r[value.Id].Y, at + ": the bar is under the number");
                        float nameBottom = rowRect.Y + rowRect.H * 0.5f - LineHeight * row.FontSize * 0.5f;
                        Assert.LessOrEqual(bar.Top, nameBottom, at + ": the bar is under the name");
                    }
                    else
                    {
                        // Upright, between them, as on a desktop
                        Assert.Less(labelRight, bar.X, at + ": the name runs into the bar");
                        Assert.LessOrEqual(bar.Right, valueLeft, at + ": the bar runs into the number");
                    }
                }
            }
        }

        [Test]
        public void Menus_RowLabelsFitTheirRows()
        {
            // In every version, a centred row holds the longest words it can show in bold
            // capitals: a locked mode's name, and on touch the second-tap prompts, which are longer
            // than RESTART, END RUN and QUIT. (The settings rows' names and values are checked above.)
            foreach (Case c in AllCases())
            {
                foreach (bool phone in Versions)
                {
                    foreach (UiScreen menu in Menus(c.Format, phone))
                    {
                        Dictionary<string, UiRect> rects = Solve(menu, c);
                        foreach (string id in MenuItems(menu))
                        {
                            UiNode row = menu.Find(id);
                            if (row.Align != UiAlign.Center) continue;

                            string at = $"{Named(menu, phone)}/{id} at {c}";
                            Assert.GreaterOrEqual(rects[id].H, LineHeight * row.FontSize, at);
                            foreach (string label in RowLabels(id, row.Text))
                            {
                                float width = label == DifficultyText.Row(Difficulty.Extreme) ? ExtremeRowEm * row.FontSize : BoldWidth(label, row.FontSize);
                                Assert.LessOrEqual(width, rects[id].W, $"{at}: \"{label}\"");
                            }
                        }
                    }
                }
            }
        }

        // "<  EXTREME  >", glyph by glyph (PhoneWidest's measure): by the rule of thumb it would be a unit wider than the desktop's row
        private const float ExtremeRowEm = 7.81f;

        /// <summary>The words a row can show: its own, and what GameFlowUI puts there instead.</summary>
        private static List<string> RowLabels(string id, string text)
        {
            var labels = new List<string> { text };
            switch (id)
            {
                case MenuLayout.TitleDifficulty:
                    foreach (Difficulty difficulty in Difficulties.Order) labels.Add(DifficultyText.Row(difficulty));
                    break;
                case MenuLayout.TitleContinue:
                    labels.Add(CutOffText.Row(999.99f));
                    break;
                case MenuLayout.TitleMode:
                    // As GameFlowUI.RefreshMode writes it for a mode still locked
                    foreach (GameMode mode in System.Enum.GetValues(typeof(GameMode)))
                    {
                        labels.Add("<  " + mode.ToString().ToUpperInvariant() + "  (LOCKED)  >");
                    }
                    break;
                case MenuLayout.TitleRide:
                    foreach (RideKind ride in System.Enum.GetValues(typeof(RideKind))) labels.Add(BikeShopText.TitleButton(ride));
                    break;
                case MenuLayout.ShopYes:
                    labels.AddRange(new[] { BikeShopText.RideNow, BikeShopText.SwapToBike, BikeShopText.SwapToBoard });
                    break;
                case MenuLayout.ShopNo:
                    labels.AddRange(new[] { BikeShopText.KeepBoard, BikeShopText.RideOn });
                    break;
                case MenuLayout.TitleQuit:
                    labels.Add(TouchText.ConfirmQuit);
                    break;
                case MenuLayout.PauseRestart:
                    labels.Add(TouchText.ConfirmRestart);
                    break;
                case MenuLayout.PauseEnd:
                    labels.Add(TouchText.ConfirmEnd);
                    break;
                case MenuLayout.CreditsSkip:
                    labels.Add(MenuLayout.CreditsDoneLabel);
                    break;
                case MenuLayout.GearReset:
                    labels.Add(TouchText.ConfirmReset);
                    break;
                case MenuLayout.CurlTurn:
                    labels.Add(CurlingText.CurlsLeft);
                    labels.Add(CurlingText.CurlsRight);
                    break;
            }
            return labels;
        }

        #endregion

        #region The HUD on a phone

        [Test]
        public void PhoneHud_TextIsTenPixelsOrMore()
        {
            // Every text of the phone's HUD, and every touch button's label, at every listed phone
            foreach (Case c in ScreenCases())
            {
                if (!c.Phone) continue;
                foreach (UiScreen screen in new[] { Hud(c, true), TouchLayout.Build(c.Format) })
                {
                    foreach (UiNode node in screen.Nodes)
                    {
                        if (node.Kind != UiKind.Text) continue;
                        float px = node.FontSize * c.Scale;
                        Assert.GreaterOrEqual(px, TextPx, $"{screen.Name}/{node.Id} draws at {px:0.00} px at {c}");
                    }
                }
            }
        }

        // The widest thing each one-line text of the phone's HUD shows, and how wide it draws, in
        // ems of its size. Measured from the web build's own font (the one regular face in the web
        // player's built-in resources), drawn at the sizes the phone versions use at each listed
        // phone's scale, each glyph's advance rounded to whole pixels, and bold widened by a 24th
        // of the size a glyph, as the font engine's synthetic bold does (the build has no bold
        // face): the widest of those. Plain ems run up to 6 % short at 10 px; the 0.62 rule
        // (BoldWidth) up to 16 % on capitals. A string or a size that changes is measured again.
        private static readonly Dictionary<string, (string Text, float Em)> PhoneWidest = new Dictionary<string, (string, float)>
        {
            { HudLayout.Distance, ("999.99 km", 5.070f) },
            { HudLayout.Best, ("BEST 999.99 km", 7.742f) },
            { HudLayout.ModeLabel, ("AVALANCHE EXTREME", 12.200f) },   // 11.88 by the bold Arial metrics, which come 2 % short on "AVALANCHE MODE" (10.116), plus a margin
            { HudLayout.Coins, ("9999", 2.600f) },
            { HudLayout.LastTrick, ("+99,999", 4.200f) },   // six figures are "+999K", 3.31 (LastTrickLine)
            { HudLayout.RideNote, ("OVER THE COVERED WAGON  +600", 19.850f) },   // as long as a line of RideNews gets
            { HudLayout.ToastTitle, (HudLayout.UnlockTitleShort, 6.330f) },
            { HudLayout.ToastSub, ("1,000,000 points", 7.900f) },   // the widest short goal (AchievementGoals); "best 999,999" is 6.6
            { HudLayout.ScoreLabel, (HudLayout.ScoreCaption + " x4", 8.397f) },
            { HudLayout.Score, ("12,345,678", 5.600f) },
            { HudLayout.Speed, ("188", 1.844f) },
            { "speedUnit", ("km/h", 2.226f) },
            { HudLayout.ChaseLabel, (HudLayout.ChaseDazed, 11.131f) },
            { HudLayout.ChaseDistance, ("9999 m", 3.750f) },
            { HudLayout.BearLabel, (HudLayout.BearStumbled, 9.573f) },
            { HudLayout.BearDistance, (BearMeter.MaxMetres + " m", 3.750f) },
            { HudLayout.Announce, ("SLALOM CLEAN!", 8.660f) },
            { HudLayout.AnnounceSub, (HudLayout.CoinBonusLine(Constants.Score.CoinBonusCoins), 23.000f) },
            { HudLayout.TrickName, ("Double Frontside Rodeo 1080 Nose Grab", 21.0f) },   // 20.57 scaled from the old measure by the bold Arial metrics, plus a margin
            { HudLayout.TrickPoints, ("+1,234,567  STOMPED!  SMOOTH", 17.5f) },   // 17.32 scaled from the old measure (11.914 without the last word) by the Arial metrics, plus a margin
            { HudLayout.Combo, ("x99 COMBO", 6.172f) },
            { HudLayout.HazardLeftLabel, ("GUST COMING", 7.723f) },
            { HudLayout.HazardRightLabel, ("GUST COMING", 7.723f) },
            { "balanceLabel", ("BALANCE", 5.094f) },
            { HudLayout.JumpCueText, (HudLayout.ReleaseCue, 4.400f) },   // 4.35 by the bold Arial metrics, plus a margin; "JUMP!" is 3.310
            { "puGoldenLabel", (HudLayout.PowerupLabels[0], 10.567f) },
            { "puNitroLabel", (HudLayout.PowerupLabels[1], 6.710f) },
            { "puRepellentLabel", (HudLayout.PowerupLabels[2], 9.183f) },
            { "puGoldenTime", ("15.0s", 2.600f) },
            { "puNitroTime", ("15.0s", 2.600f) },
            { "puRepellentTime", ("5.0s", 2.050f) }
        };

        // ...and the texts that wrap on a phone, as two lines that hold them: when the first fits,
        // the wrap puts at least those words on the first line, so the rest fits on the second.
        // The toast's name is the longest achievement's (AchievementManager, not in reach here)
        private static readonly Dictionary<string, (string Text, float Em)[]> PhoneLines = new Dictionary<string, (string, float)[]>
        {
            { HudLayout.ToastText, new[] { ("Get Me Off This", 7.925f), ("Mountain!", 4.975f) } }
        };

        // The touch tutorial's and hints' widest line (TouchText.Prompts), the same way
        private const string WidestTouchPrompt = "Trees and rocks: brush past slowly, or wipe out at speed";
        private const float WidestTouchPromptEm = 26.000f;

        [Test]
        public void PhoneHud_HoldsItsLongestTexts()
        {
            // The tables measured what the game shows: the touch tutorial's line, the coin bonus
            // line, and the longest achievement's name as the menus know it (the pop-up's rows)
            CollectionAssert.Contains(TouchText.Prompts, WidestTouchPrompt + "\nPull the stick down to brake");
            Assert.AreEqual(PhoneWidest[HudLayout.TrickPoints].Text, LandingText.Points(1234567, Shredsquatch.Tricks.LandingGrade.Stomp, true));
            Assert.Less(LandingText.Again.Length, LandingText.Smooth.Length, "and AGAIN stands in SMOOTH's place");
            Assert.AreEqual("10 coins: double trick points for the rest of the run", HudLayout.CoinBonusLine(Constants.Score.CoinBonusCoins));
            (string Text, float Em)[] achievement = PhoneLines[HudLayout.ToastText];
            Assert.AreEqual(LongestAchievementName, achievement[0].Text + " " + achievement[1].Text);
            foreach (GameMode mode in System.Enum.GetValues(typeof(GameMode)))
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                Assert.LessOrEqual(DifficultyText.Hud(mode, difficulty).Length, PhoneWidest[HudLayout.ModeLabel].Text.Length, mode + " " + difficulty);
            }

            foreach (UiFormat format in new[] { UiFormat.Wide, UiFormat.Tall })
            {
                foreach (Case c in AllCases().FindAll(k => k.Format == format))
                {
                    UiScreen hud = Hud(c, true);
                    Dictionary<string, UiRect> rects = Solve(hud, c);

                    // On one line wherever it is, in the box the words wrap in (in the sky they wrap: see below)
                    UiNode prompt = hud.Find(HudLayout.PromptText);
                    if (HudLayout.PlaceOf(format, true, c.H) != HudLayout.PromptPlace.Sky)
                        Assert.LessOrEqual(WidestTouchPromptEm * prompt.FontSize, rects[HudLayout.PromptText].W, $"{format} phone prompt at {c}");
                    Assert.IsTrue(prompt.Wrap, $"{format} phone prompt");

                    foreach (KeyValuePair<string, (string Text, float Em)> widest in PhoneWidest)
                    {
                        UiNode node = hud.Find(widest.Key);
                        string at = $"{format} phone/{node.Id} at {c}";
                        Assert.IsFalse(node.Wrap, at);
                        Assert.LessOrEqual(widest.Value.Em * node.FontSize, rects[node.Id].W, $"\"{widest.Value.Text}\" in {at}");
                        Assert.GreaterOrEqual(rects[node.Id].H, LineHeight * node.FontSize - 0.01f, at);
                    }
                    foreach (KeyValuePair<string, (string Text, float Em)[]> lines in PhoneLines)
                    {
                        UiNode node = hud.Find(lines.Key);
                        string at = $"{format} phone/{node.Id} at {c}";
                        Assert.IsTrue(node.Wrap, at);
                        foreach ((string text, float em) in lines.Value)
                        {
                            Assert.LessOrEqual(em * node.FontSize, rects[node.Id].W, $"\"{text}\" in {at}");
                        }
                        Assert.GreaterOrEqual(rects[node.Id].H, lines.Value.Length * LineHeight * node.FontSize - 0.01f, at);
                    }
                }
            }
        }

        // What the HUD shows in a dogsled race, in ems by the bold and the regular Arial metrics, with a twelfth more for the web build's font
        private static readonly (string Id, string Text, float Em)[] RaceWidest =
        {
            (HudLayout.ChaseLabel, "3RD OF 4   LAP 99", 9.43f),
            (HudLayout.ChaseDistance, "99:59", 2.77f),
            (HudLayout.Best, "BEST 99:59.99", 7.33f),
            (HudLayout.Score, "99:59.99", 4.28f),
            (HudLayout.LastTrick, "-9:59.99", 4.04f),
            (HudLayout.ModeLabel, "JUNIPER +7860 m", 9.30f),
            (HudLayout.RideNote, "JUNIPER GOES BY", 9.93f)
        };

        [Test]
        public void TheHudInARace_HoldsItsWords_InEveryVersion()
        {
            Assert.AreEqual(RaceWidest[0].Text, DogRaceText.Standing(3) + "   " + DogRaceText.Lap(99));
            Assert.AreEqual(RaceWidest[2].Text, DogRaceText.Best(599999));
            Assert.AreEqual(RaceWidest[4].Text, DogRaceText.Behind(-59999));
            Assert.AreEqual(RaceWidest[5].Text, DogRaceText.Rival(0, 7860));
            Assert.AreEqual(RaceWidest[6].Text, DogRaceText.Passed(0, false));
            foreach (Case c in AllCases())
            foreach (bool phone in Versions)
            {
                UiScreen hud = Hud(c, phone);
                Dictionary<string, UiRect> r = Solve(hud, c);
                string at = $"{Named(hud, phone)} at {c}";
                foreach ((string id, string text, float em) in RaceWidest)
                {
                    Assert.LessOrEqual(em * hud.Find(id).FontSize, r[id].W, $"\"{text}\" in {id}, {at}");
                }

                // While the team is harnessed nothing stands at the row's other end
                Assert.LessOrEqual(13.96f * hud.Find(HudLayout.ChaseLabel).FontSize, r[HudLayout.ChaseDistance].Right - r[HudLayout.ChaseLabel].X, at);

                // The last lap's time is clear of the coins, and the captions are in their places
                Assert.LessOrEqual(BoldWidth(DogRaceText.LastLap, hud.Find(HudLayout.ScoreLabel).FontSize), r[HudLayout.ScoreLabel].W, at);
                Assert.LessOrEqual(DogRaceText.Split.Length, HudLayout.LastTrickCaption.Length);
                Assert.LessOrEqual(DogRaceText.LastLap.Length, HudLayout.ScoreCaption.Length);
            }
        }

        [Test]
        public void PhoneHud_MetersFitTheirWords_Sideways()
        {
            // As UiLayoutTests checks the desktop's: the bear's slim row under the chase meter,
            // over the announcement, centred alike, caption, bar and distance side by side
            UiScreen hud = HudLayout.Build(UiFormat.Wide, true);
            foreach (Case c in AllCases().FindAll(k => k.Format == UiFormat.Wide))
            {
                Dictionary<string, UiRect> rects = Solve(hud, c);
                UiRect bear = rects[HudLayout.BearPanel];
                UiRect chase = rects[HudLayout.ChasePanel];
                Assert.LessOrEqual(bear.Top, chase.Y, $"bear under the chase at {c}");
                Assert.GreaterOrEqual(bear.Y, rects[HudLayout.Announce].Top, $"bear over the announcement at {c}");
                Assert.AreEqual(chase.X, bear.X, 0.01f, c.Name);
                Assert.AreEqual(chase.W, bear.W, 0.01f, c.Name);
                Assert.LessOrEqual(rects[HudLayout.BearLabel].Right, rects[HudLayout.BearBar].X, c.Name);
                Assert.LessOrEqual(rects[HudLayout.BearBar].Right, rects[HudLayout.BearDistance].X, c.Name);
                Assert.LessOrEqual(rects[HudLayout.ChaseLabel].Right, rects[HudLayout.ChaseDistance].X, c.Name);
                Assert.Less(rects[HudLayout.ChaseBar].Top, rects[HudLayout.ChaseLabel].Y + 0.01f, c.Name);
            }
        }

        [Test]
        public void Hud_GoldSkisTagFitsTheSpeedPanel_InEveryVersion()
        {
            foreach (UiFormat format in new[] { UiFormat.Wide, UiFormat.Tall })
            {
                foreach (bool phone in Versions)
                {
                    UiScreen hud = HudLayout.Build(format, phone);
                    UiNode tag = hud.Find(HudLayout.GoldSkis);
                    string name = $"{Named(hud, phone)} {format}";
                    Assert.AreEqual(HudLayout.GoldSkisCaption, tag.Text, name);
                    Assert.AreEqual("speedPanel", tag.Parent, name);
                    Assert.IsTrue(tag.Hidden, name + ": shown only while the run has the gold skis");

                    // Sideways the two words stack in a corner; upright they share a line under the bar
                    Assert.AreEqual(format == UiFormat.Wide, tag.Wrap, name);
                    int lines = tag.Wrap ? 2 : 1;

                    foreach (Case c in AllCases().FindAll(k => k.Format == format))
                    {
                        Dictionary<string, UiRect> rects = Solve(hud, c);
                        UiRect box = rects[HudLayout.GoldSkis];
                        string at = $"{name} at {c}";
                        Assert.IsTrue(box.Inside(rects["speedPanel"], 0.5f), at);
                        Assert.GreaterOrEqual(box.H, lines * LineHeight * tag.FontSize - 0.01f, at);
                        float widest = tag.Wrap ? GoldWordEm * tag.FontSize : GoldSkisEm * tag.FontSize;
                        Assert.LessOrEqual(widest, box.W, at);

                        // Clear of the speed, its unit and its bar
                        foreach (string id in new[] { HudLayout.Speed, "speedUnit", HudLayout.SpeedBar })
                        {
                            Assert.IsFalse(box.Overlaps(rects[id]), $"{at}: the tag covers {id}");
                        }
                    }
                    if (phone)
                    {
                        foreach (Case c in ScreenCases())
                        {
                            if (c.Phone && c.Format == format) Assert.GreaterOrEqual(tag.FontSize * c.Scale, TextPx, $"{name} at {c}");
                        }
                    }
                }
            }
        }

        // "GOLD SKIS" as the phone's widest draws it, and its wider word (PhoneWidest's measure)
        private const float GoldSkisEm = 5.879f;
        private const float GoldWordEm = 3.067f;

        #endregion

        #region World labels on a phone

        [Test]
        public void PhoneWorldLabels_NearWordsAreTenPixelsOrMore()
        {
            // A bubble over a speaker close by (no distance shrink), an edge caption, and a popup
            // at its full size, at every listed phone
            foreach (Case c in ScreenCases())
            {
                if (!c.Phone) continue;
                float bubble = WorldLabelLayout.BubbleFont * WorldLabelLayout.BubbleScale(true) * c.Scale;
                float caption = WorldLabelLayout.BubbleFont * WorldLabelLayout.CaptionScaleFor(true) * c.Scale;
                float word = WorldLabelLayout.PopupWordFont * WorldLabelLayout.PopupScale(true) * c.Scale;
                Assert.GreaterOrEqual(bubble, TextPx, $"a bubble's words at {c}");
                Assert.GreaterOrEqual(caption, TextPx, $"an edge caption's words at {c}");
                Assert.GreaterOrEqual(word, TextPx, $"a popup's word at {c}");
            }

            // Anywhere else the labels keep their sizes
            Assert.AreEqual(1f, WorldLabelLayout.BubbleScale(false));
            Assert.AreEqual(WorldLabelLayout.CaptionScale, WorldLabelLayout.CaptionScaleFor(false));
            Assert.AreEqual(1f, WorldLabelLayout.PopupScale(false));
        }

        [Test]
        public void PhoneWorldLabels_EdgeCaptionsStayClearOfThePhoneHud()
        {
            // As UiLayoutTests checks the desktop: a full stack of the biggest captions up each edge
            float line = WorldLabelLayout.BubbleFont * LineHeight;
            WorldLabelLayout.BubbleSize(WorldLabelLayout.BubbleMaxTextWidth, 2f * line, out float boxWidth, out float boxHeight);
            float w = boxWidth * WorldLabelLayout.CaptionScaleFor(true);
            float h = boxHeight * WorldLabelLayout.CaptionScaleFor(true);

            foreach (Case c in ScreenCases())
            foreach (bool touch in new[] { false, true })
            {
                if (!c.Phone) continue;
                UiScreen hud = Hud(c, true);
                Dictionary<string, UiRect> rects = Solve(hud, c);
                UiScreen pad = TouchLayout.Build(c.Format);
                Dictionary<string, UiRect> padRects = Solve(pad, c);
                var canvas = new UiRect(0f, 0f, c.W, c.H);
                foreach (EdgeSide side in new[] { EdgeSide.Left, EdgeSide.Right })
                {
                    float bottom = LabelPlacement.CaptionBottom;
                    float inset = 0f;
                    float ceiling = float.MaxValue;
                    if (touch) TouchLayout.CaptionRoom(c.Format, side == EdgeSide.Right, c.H, out bottom, out inset, out ceiling);
                    // Every side has room for the tallest caption on touch, but the right of the
                    // shorter upright canvases, where the buttons reach up to the meters: there
                    // a speaker off to the right shows their line once in view
                    bool roomless = c.Format == UiFormat.Tall && side == EdgeSide.Right && c.H < 2000f;
                    if (touch && !roomless) Assert.LessOrEqual(bottom + h, ceiling, $"{side} at {c} has room for the tallest caption on touch");
                    for (int k = 0; k < WorldLabelLayout.BubbleCount && bottom + h <= ceiling; k++)
                    {
                        LabelPlacement.Caption(side, bottom, inset, w, h, c.W, out float centreX, out float centreY);
                        float edge = LabelPlacement.CaptionInset + inset;
                        float left = side == EdgeSide.Left ? edge : centreX - w * 0.5f;
                        float right = side == EdgeSide.Left ? centreX + w * 0.5f : c.W - edge;
                        var caption = new UiRect(left, centreY - h * 0.5f, right - left, h);
                        string at = $"{side} caption {k} at {c}" + (touch ? " (touch)" : "");

                        Assert.IsTrue(caption.Inside(canvas), at + " leaves the screen");
                        foreach (UiNode node in hud.Nodes)
                        {
                            if (node.Parent != null || node.Id == HudLayout.Vignette) continue;
                            Assert.IsFalse(caption.Overlaps(rects[node.Id]), at + " covers " + node.Id);
                        }
                        // On the touch controls they keep clear of the buttons and the stick's ring too
                        if (touch)
                            foreach (string id in new[] { TouchLayout.Jump, TouchLayout.Grab, TouchLayout.Throw, TouchLayout.View, TouchLayout.Pause, TouchLayout.StickHome })
                                Assert.IsFalse(caption.Overlaps(padRects[id]), at + " on touch covers " + id);
                        bottom += h + LabelPlacement.CaptionGap;
                    }
                }
            }
        }

        #endregion

        #region Touch controls

        [Test]
        public void Touch_KeepsItsContract()
        {
            CollectionAssert.AreEqual(
                new[] { TouchLayout.Jump, TouchLayout.Grab, TouchLayout.Throw, TouchLayout.View, TouchLayout.Pause },
                TouchLayout.Buttons, "TouchButton order");
            Assert.AreEqual(120f, TouchLayout.StickRadius);
            Assert.AreEqual(300f, TouchLayout.StickBaseSize);
            Assert.AreEqual(130f, TouchLayout.StickKnobSize);

            foreach (UiFormat format in new[] { UiFormat.Wide, UiFormat.Tall })
            {
                UiScreen touch = TouchLayout.Build(format);
                string at = " in " + format;
                Assert.AreEqual(UiKind.Group, touch.Find(TouchLayout.StickZone).Kind, at);

                UiNode home = touch.Find(TouchLayout.StickHome);
                Assert.AreEqual(ToySprites.TouchRing, home.Sprite, at);
                Assert.IsFalse(home.Hidden, "the ring shows where the stick is" + at);

                // The overlay puts the base and the knob at the finger by their bottom-left corner
                foreach (string id in new[] { TouchLayout.StickBase, TouchLayout.StickKnob })
                {
                    UiNode node = touch.Find(id);
                    Assert.IsNull(node.Parent, id + at);
                    Assert.IsTrue(node.Hidden, id + at);
                    Assert.AreEqual(0f, node.AnchorMinX, id + at);
                    Assert.AreEqual(0f, node.AnchorMinY, id + at);
                    Assert.AreEqual(0f, node.AnchorMaxX, id + at);
                    Assert.AreEqual(0f, node.AnchorMaxY, id + at);
                    Assert.AreEqual(0f, node.PivotX, id + at);
                    Assert.AreEqual(0f, node.PivotY, id + at);
                }
                Assert.AreEqual(TouchLayout.StickBaseSize, touch.Find(TouchLayout.StickBase).W, at);
                Assert.AreEqual(TouchLayout.StickKnobSize, touch.Find(TouchLayout.StickKnob).W, at);

                string[] labels =
                {
                    TouchLayout.JumpLabel, TouchLayout.GrabLabel, TouchLayout.ThrowLabel, TouchLayout.ViewLabel, TouchLayout.PauseLabel
                };
                for (int i = 0; i < TouchLayout.Buttons.Length; i++)
                {
                    UiNode button = touch.Find(TouchLayout.Buttons[i]);
                    Assert.AreEqual(UiKind.Image, button.Kind, button.Id + at);
                    Assert.AreEqual(ToySprites.TouchDisc, button.Sprite, button.Id + at);
                    Assert.IsNull(button.Parent, button.Id + at);
                    Assert.AreEqual(button.Id, touch.Find(labels[i]).Parent, labels[i] + at);
                    Assert.AreEqual(UiKind.Text, touch.Find(labels[i]).Kind, labels[i] + at);
                }
            }
        }

        [Test]
        public void Touch_ControlsStayOnTheCanvasWithAMargin()
        {
            foreach (Case c in AllCases())
            {
                Dictionary<string, UiRect> rects = Solve(TouchLayout.Build(c.Format), c);
                var inner = new UiRect(TouchMargin, TouchMargin, c.W - 2f * TouchMargin, c.H - 2f * TouchMargin);
                foreach (string id in TouchLayout.Buttons)
                {
                    Assert.IsTrue(rects[id].Inside(inner), $"{id} at {c}");
                }
                Assert.IsTrue(rects[TouchLayout.StickHome].Inside(inner), $"the stick's ring at {c}");
            }
        }

        [Test]
        public void Touch_ButtonsAreBigEnoughForAThumb()
        {
            var units = new Dictionary<string, float>
            {
                { TouchLayout.Jump, JumpButtonUnits }, { TouchLayout.Grab, ActionButtonUnits }, { TouchLayout.Throw, ActionButtonUnits },
                { TouchLayout.View, SmallButtonUnits }, { TouchLayout.Pause, SmallButtonUnits }
            };
            var pixels = new Dictionary<string, float>
            {
                { TouchLayout.Jump, JumpButtonPx }, { TouchLayout.Grab, ActionButtonPx }, { TouchLayout.Throw, ActionButtonPx },
                { TouchLayout.View, SmallButtonPx }, { TouchLayout.Pause, SmallButtonPx }
            };

            foreach (Case c in AllCases())
            {
                Dictionary<string, UiRect> rects = Solve(TouchLayout.Build(c.Format), c);
                foreach (string id in TouchLayout.Buttons)
                {
                    float across = System.Math.Min(rects[id].W, rects[id].H);
                    Assert.GreaterOrEqual(across, units[id], $"{id} at {c}");

                    // On the screen itself: CSS px on a phone
                    if (c.Scale > 0f) Assert.GreaterOrEqual(across * c.Scale, pixels[id], $"{id} in px at {c}");
                }
            }
        }

        [Test]
        public void Touch_ButtonsStayClearOfEachOtherTheHudAndTheSightline()
        {
            foreach (Case c in AllCases())
            {
                foreach (bool phone in Versions) AssertButtonsClear(c, Hud(c, phone), phone);
            }
        }

        private static void AssertButtonsClear(Case c, UiScreen hud, bool phone)
        {
            Dictionary<string, UiRect> hudRects = Solve(hud, c);
            Dictionary<string, UiRect> rects = Solve(TouchLayout.Build(c.Format), c);
            UiRect sightline = Sightline(c);
            string[] buttons = TouchLayout.Buttons;

            for (int i = 0; i < buttons.Length; i++)
            {
                UiRect button = rects[buttons[i]];
                for (int j = i + 1; j < buttons.Length; j++)
                {
                    Assert.IsFalse(button.Overlaps(rects[buttons[j]]), $"{buttons[i]} overlaps {buttons[j]} at {c}");
                }
                Assert.IsFalse(button.Overlaps(rects[TouchLayout.StickZone]), $"{buttons[i]} is in the stick's zone at {c}");
                Assert.IsFalse(button.Overlaps(sightline), $"{buttons[i]} covers the sightline at {c}");

                // Not on the HUD: neither its panels nor anything that pops up (the danger tint
                // round the edges aside)
                foreach (UiNode node in hud.Nodes)
                {
                    if (node.Parent != null || node.Id == HudLayout.Vignette) continue;
                    Assert.IsFalse(button.Overlaps(hudRects[node.Id]), $"{buttons[i]} covers {Named(hud, phone)}/{node.Id} at {c}");
                }
            }
        }

        [Test]
        public void Touch_StickZoneHoldsTheStickClearOfTheHud()
        {
            foreach (Case c in AllCases())
            {
                foreach (bool phone in Versions) AssertStickClear(c, Hud(c, phone), phone);
            }
        }

        private static void AssertStickClear(Case c, UiScreen hud, bool phone)
        {
            Dictionary<string, UiRect> hudRects = Solve(hud, c);
            Dictionary<string, UiRect> rects = Solve(TouchLayout.Build(c.Format), c);
            UiRect zone = rects[TouchLayout.StickZone];
            UiRect home = rects[TouchLayout.StickHome];

            // A base fits anywhere in it, from the bottom-left corner up, off the sightline
            Assert.GreaterOrEqual(zone.W, TouchLayout.StickBaseSize, c.Name);
            Assert.GreaterOrEqual(zone.H, TouchLayout.StickBaseSize, c.Name);
            Assert.AreEqual(0f, zone.X, 0.01f, c.Name);
            Assert.AreEqual(0f, zone.Y, 0.01f, c.Name);
            Assert.IsFalse(zone.Overlaps(Sightline(c)), c.Name);
            Assert.IsTrue(home.Inside(zone), $"the ring is in the zone at {c}");

            foreach (UiNode node in hud.Nodes)
            {
                if (node.Parent != null || node.Id == HudLayout.Vignette) continue;

                // The zone keeps clear of what is always on screen; the ring, drawn even with no
                // thumb on it, keeps clear of all of it upright. (In landscape on a canvas under
                // about 964 tall the left hazard warning, while it shows, comes down over the
                // ring's top; the ring is faint and the warning drawn over it.)
                if (AlwaysShown(hud, node)) Assert.IsFalse(zone.Overlaps(hudRects[node.Id]), $"zone vs {Named(hud, phone)}/{node.Id} at {c}");
                if (c.Format == UiFormat.Tall || AlwaysShown(hud, node))
                {
                    Assert.IsFalse(home.Overlaps(hudRects[node.Id]), $"ring vs {Named(hud, phone)}/{node.Id} at {c}");
                }
            }
        }

        [Test]
        public void Touch_PutsTheControlsUnderTheThumbs()
        {
            foreach (Case c in AllCases())
            {
                foreach (bool phone in Versions) AssertUnderTheThumbs(c, Hud(c, phone), phone);
            }
        }

        private static void AssertUnderTheThumbs(Case c, UiScreen hud, bool phone)
        {
            Dictionary<string, UiRect> hudRects = Solve(hud, c);
            Dictionary<string, UiRect> rects = Solve(TouchLayout.Build(c.Format), c);

            // JUMP low in the right-hand corner, the stick's zone on the left and low
            UiRect jump = rects[TouchLayout.Jump];
            Assert.GreaterOrEqual(jump.X + jump.W * 0.5f, 0.7f * c.W, $"JUMP across at {c}");
            Assert.LessOrEqual(jump.Y + jump.H * 0.5f, 0.4f * c.H, $"JUMP up at {c}");
            UiRect zone = rects[TouchLayout.StickZone];
            Assert.Less(zone.X + zone.W * 0.5f, 0.5f * c.W, $"zone across at {c}");
            Assert.Less(zone.Y + zone.H * 0.5f, 0.5f * c.H, $"zone up at {c}");

            // VIEW and PAUSE at the top right, under the score panel
            UiRect score = hudRects["scorePanel"];
            foreach (string id in new[] { TouchLayout.View, TouchLayout.Pause })
            {
                UiRect button = rects[id];
                Assert.LessOrEqual(button.Top, score.Y, $"{id} under the {Named(hud, phone)} score at {c}");
                Assert.GreaterOrEqual(button.X, score.X, $"{id} at {c}");
                Assert.LessOrEqual(button.Right, score.Right, $"{id} at {c}");
                Assert.GreaterOrEqual(button.Y, c.H * 0.5f + HudLayout.SightlineAbove, $"{id} at {c}");
            }
        }

        #endregion

        // A menu row's label sits this far in from the row's left edge (UiFactory's button padding)
        private const float RowLabelPadding = 24f;

        /// <summary>Bold capitals of Unity's built-in font run about 0.62 of the font size wide.</summary>
        private static float BoldWidth(string text, int fontSize)
        {
            return text.Length * fontSize * 0.62f;
        }

        /// <summary>The longest value a choice row shows for these items, with its arrows.</summary>
        private static string WidestChoice(CosmeticDefinition[] items)
        {
            string widest = string.Empty;
            foreach (CosmeticDefinition item in items)
            {
                string label = SettingsText.Choice(item.Name, true);
                if (label.Length > widest.Length) widest = label;
            }
            return widest;
        }
    }
}
