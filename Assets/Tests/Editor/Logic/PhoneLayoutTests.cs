using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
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
            new[] { 915f, 412f }, new[] { 844f, 340f }, new[] { 932f, 358f }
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
                MenuLayout.BuildGameOver(format), MenuLayout.BuildSettings(format)
            };
        }

        private static string[] MenuItems(UiScreen menu)
        {
            switch (menu.Name)
            {
                case "Title": return MenuLayout.TitleItems;
                case "Pause": return MenuLayout.PauseItems;
                case "GameOver": return MenuLayout.OverItems;
                default: return MenuLayout.SettingsItems;
            }
        }

        private static Dictionary<string, UiRect> Solve(UiScreen screen, Case c)
        {
            return UiLayoutSolver.Solve(screen, c.W, c.H);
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
            var pairs = new List<UiScreen[]>
            {
                new[] { HudLayout.Build(UiFormat.Wide), HudLayout.Build(UiFormat.Tall) },
                new[] { TouchLayout.Build(UiFormat.Wide), TouchLayout.Build(UiFormat.Tall) }
            };
            UiScreen[] wideMenus = Menus(UiFormat.Wide);
            UiScreen[] tallMenus = Menus(UiFormat.Tall);
            for (int i = 0; i < wideMenus.Length; i++) pairs.Add(new[] { wideMenus[i], tallMenus[i] });

            foreach (UiScreen[] pair in pairs)
            {
                UiScreen wide = pair[0];
                UiScreen tall = pair[1];
                Assert.AreEqual(wide.Name, tall.Name);
                Assert.AreEqual(wide.Nodes.Count, tall.Nodes.Count, wide.Name);
                for (int i = 0; i < wide.Nodes.Count; i++)
                {
                    UiNode a = wide.Nodes[i];
                    UiNode b = tall.Nodes[i];
                    string at = $"{wide.Name}/{a.Id}";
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

            // ...and the parameterless builders are the landscape ones the desktop always had
            Assert.AreEqual(Placement(HudLayout.Build()), Placement(HudLayout.Build(UiFormat.Wide)));
            Assert.AreEqual(Placement(MenuLayout.BuildTitle()), Placement(wideMenus[0]));
            Assert.AreEqual(Placement(MenuLayout.BuildPause()), Placement(wideMenus[1]));
            Assert.AreEqual(Placement(MenuLayout.BuildGameOver()), Placement(wideMenus[2]));
            Assert.AreEqual(Placement(MenuLayout.BuildSettings()), Placement(wideMenus[3]));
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
                var screens = new List<UiScreen> { HudLayout.Build(c.Format), TouchLayout.Build(c.Format) };
                screens.AddRange(Menus(c.Format));
                foreach (UiScreen screen in screens)
                {
                    Dictionary<string, UiRect> rects = Solve(screen, c);
                    var canvas = new UiRect(0f, 0f, c.W, c.H);
                    foreach (UiNode node in screen.Nodes)
                    {
                        UiRect rect = rects[node.Id];
                        string at = $"{screen.Name}/{node.Id} at {c}";
                        Assert.Greater(rect.W, 0f, at);
                        Assert.Greater(rect.H, 0f, at);

                        // The balance marker is taller than its track on purpose
                        if (node.Id == HudLayout.BalanceMarker) continue;
                        Assert.IsTrue(rect.Inside(canvas, 0.5f), $"{at} leaves the canvas: x {rect.X:0}..{rect.Right:0}, y {rect.Y:0}..{rect.Top:0}");

                        // Groups are only layout boxes; what they hold may be laid out relative to them
                        if (node.Parent == null || screen.Find(node.Parent).Kind == UiKind.Group) continue;
                        Assert.IsTrue(rect.Inside(rects[node.Parent], 0.5f), $"{at} sticks out of {node.Parent}");
                    }
                }
            }
        }

        #endregion

        #region The HUD upright

        [Test]
        public void Hud_TopLevelElementsNeverOverlap()
        {
            // Everything at once: every popup, meter, toast and warning showing, and the crosshair.
            // Landscape is promised from 16:10 out, as on the desktop (UiLayoutTests); narrower,
            // the toast's corner reaches the announcement's second line. Landscape phones are all
            // wider than 16:10.
            foreach (Case c in AllCases())
            {
                if (c.Format == UiFormat.Wide && c.W / c.H < 1.59f) continue;

                UiScreen hud = HudLayout.Build(c.Format);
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
                            $"{topLevel[i].Id} overlaps {topLevel[j].Id} at {c}");
                    }
                }
            }
        }

        [Test]
        public void Hud_KeepsTheSightlineClear_Upright()
        {
            UiScreen hud = HudLayout.Build(UiFormat.Tall);
            foreach (Case c in Upright())
            {
                Dictionary<string, UiRect> rects = Solve(hud, c);
                UiRect sightline = Sightline(c);
                foreach (UiNode node in hud.Nodes)
                {
                    if (node.Id == HudLayout.Vignette) continue;
                    if (node.Id == HudLayout.Crosshair || node.Parent == HudLayout.Crosshair) continue;
                    Assert.IsFalse(rects[node.Id].Overlaps(sightline), $"{node.Id} covers the sightline at {c}");
                }
            }
        }

        [Test]
        public void Hud_LeavesTheBottomToTheThumbs_Upright()
        {
            // What is always on screen stays out of the lower 45 %, where the stick and the buttons are
            UiScreen hud = HudLayout.Build(UiFormat.Tall);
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
                    Assert.GreaterOrEqual(rects[id].Y, 0.45f * c.H, $"{id} at {c}");
                }
            }
        }

        [Test]
        public void Hud_PromptHoldsTwoLinesOfTheTutorial()
        {
            // The tutorial's lines are written for two lines of 28 px in 840 across
            foreach (UiFormat format in new[] { UiFormat.Wide, UiFormat.Tall })
            {
                UiScreen hud = HudLayout.Build(format);
                Dictionary<string, UiRect> rects = UiLayoutSolver.Solve(hud, UiLayoutSolver.TallMinWidth, 2000f);
                UiNode text = hud.Find(HudLayout.PromptText);
                Assert.GreaterOrEqual(rects[HudLayout.Prompt].W, 880f, format.ToString());
                Assert.GreaterOrEqual(rects[HudLayout.PromptText].W, 840f, format.ToString());
                Assert.GreaterOrEqual(text.FontSize, 28, format.ToString());
                Assert.GreaterOrEqual(rects[HudLayout.PromptText].H, 2f * LineHeight * text.FontSize, format.ToString());
            }
        }

        [Test]
        public void Hud_MetersFitTheirWords_Upright()
        {
            UiScreen hud = HudLayout.Build(UiFormat.Tall);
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
            foreach (string caption in new[] { HudLayout.BearName, HudLayout.BearStumbled, HudLayout.BearGotAway })
            {
                Assert.LessOrEqual(BoldWidth(caption, hud.Find(HudLayout.BearLabel).FontSize), r[HudLayout.BearLabel].W, caption);
            }
            foreach (string caption in new[] { HudLayout.ChaseName, HudLayout.ChaseDazed })
            {
                Assert.LessOrEqual(BoldWidth(caption, hud.Find(HudLayout.ChaseLabel).FontSize), r[HudLayout.ChaseLabel].W, caption);
            }
            Assert.LessOrEqual(BoldWidth(BearMeter.MaxMetres + " m", hud.Find(HudLayout.BearDistance).FontSize), r[HudLayout.BearDistance].W);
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
                foreach (UiScreen menu in Menus(c.Format))
                {
                    string[] items = MenuItems(menu);
                    Dictionary<string, UiRect> rects = Solve(menu, c);
                    for (int i = 0; i < items.Length; i++)
                    {
                        Assert.AreEqual(UiKind.Button, menu.Find(items[i]).Kind, $"{menu.Name}/{items[i]}");
                        for (int j = i + 1; j < items.Length; j++)
                        {
                            Assert.IsFalse(rects[items[i]].Overlaps(rects[items[j]]), $"{menu.Name}: {items[i]} overlaps {items[j]} at {c}");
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
                foreach (UiScreen menu in Menus(c.Format))
                {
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
                            Assert.IsFalse(rects[parts[i].Id].Overlaps(rects[parts[j].Id]),
                                $"{menu.Name}: {parts[i].Id} overlaps {parts[j].Id} at {c}");
                        }

                        if (parts[i].Kind != UiKind.Text) continue;
                        foreach (string item in MenuItems(menu))
                        {
                            Assert.IsFalse(rects[parts[i].Id].Overlaps(rects[item]), $"{menu.Name}: {parts[i].Id} sits on {item} at {c}");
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
                { "Settings", new[] { MenuLayout.SetNavHint, MenuLayout.SetHint } }
            };

            foreach (Case c in Upright())
            {
                foreach (UiScreen menu in Menus(UiFormat.Tall))
                {
                    Dictionary<string, UiRect> rects = Solve(menu, c);
                    foreach (string id in wrapping[menu.Name])
                    {
                        UiNode node = menu.Find(id);
                        Assert.IsTrue(node.Wrap, $"{menu.Name}/{id} wraps");
                        Assert.GreaterOrEqual(rects[id].H, 2f * LineHeight * node.FontSize, $"{menu.Name}/{id} holds two lines at {c}");

                        // What it says now fits those two lines (a mixed-case line of the built-in
                        // font runs about half its size per character)
                        if (!string.IsNullOrEmpty(node.Text))
                        {
                            Assert.LessOrEqual(node.Text.Length * node.FontSize * 0.5f, 2f * rects[id].W, $"{menu.Name}/{id} at {c}");
                        }
                    }
                }
            }

            // Landscape keeps every line on one line, as it always was
            foreach (UiScreen menu in Menus(UiFormat.Wide))
            {
                foreach (UiNode node in menu.Nodes) Assert.IsFalse(node.Wrap, $"{menu.Name}/{node.Id}");
            }
            foreach (UiNode node in HudLayout.Build(UiFormat.Wide).Nodes) Assert.IsFalse(node.Wrap, node.Id);
        }

        [Test]
        public void Menus_StackIntoOneColumn_Upright()
        {
            UiScreen[] wide = Menus(UiFormat.Wide);
            UiScreen[] tall = Menus(UiFormat.Tall);
            Assert.Less(tall[0].Find("titleLogo").FontSize, wide[0].Find("titleLogo").FontSize, "a smaller logo");

            foreach (Case c in Upright())
            {
                // Title: the records and the top runs side by side under the menu and its mode line
                Dictionary<string, UiRect> title = Solve(tall[0], c);
                foreach (string panel in new[] { "titleRecordsPanel", "titleBoardPanel" })
                {
                    Assert.LessOrEqual(title[panel].Top, title[MenuLayout.TitleModeHint].Y, $"{panel} at {c}");
                    Assert.LessOrEqual(title[MenuLayout.TitleModeHint].Top, title["titleMenu"].Y, $"mode line at {c}");
                }
                Assert.LessOrEqual(title["titleRecordsPanel"].Right, title["titleBoardPanel"].X, c.Name);

                // Pause: the title over the run so far over the menu
                Dictionary<string, UiRect> pause = Solve(tall[1], c);
                Assert.GreaterOrEqual(pause["pauseTitle"].Y, pause[MenuLayout.PauseStats].Top, c.Name);
                Assert.GreaterOrEqual(pause[MenuLayout.PauseStats].Y, pause["pauseMenu"].Top, c.Name);

                // Results: the run's numbers over what it earned, the buttons under both
                Dictionary<string, UiRect> over = Solve(tall[2], c);
                Assert.GreaterOrEqual(over[MenuLayout.OverStatsPanel].Y, over[MenuLayout.OverNewsPanel].Top, c.Name);
                Assert.GreaterOrEqual(over[MenuLayout.OverSubtitle].Y, over[MenuLayout.OverStatsPanel].Top, c.Name);
                foreach (string button in MenuLayout.OverItems)
                {
                    Assert.LessOrEqual(over[button].Top, over[MenuLayout.OverNewsPanel].Y, $"{button} at {c}");
                }

                // Settings: the rider over rows that take the narrow canvas's width, the hint under them
                Dictionary<string, UiRect> settings = Solve(tall[3], c);
                Assert.GreaterOrEqual(settings[MenuLayout.SetPreviewPanel].Y, settings["setMenu"].Top, c.Name);
                Assert.GreaterOrEqual(settings[MenuLayout.SetTitle].Y, settings[MenuLayout.SetPreviewPanel].Top, c.Name);
                Assert.GreaterOrEqual(settings["setMenu"].W, UiLayoutSolver.TallMinWidth - 2f * 24f, c.Name);
                Assert.LessOrEqual(settings[MenuLayout.SetHint].Top, settings[MenuLayout.SetBack].Y, c.Name);
                Assert.GreaterOrEqual(settings[MenuLayout.SetHint].Y, settings[MenuLayout.SetNavHint].Top, c.Name);
            }
        }

        [Test]
        public void Settings_RiderAndChoicesFit_Upright()
        {
            UiScreen settings = MenuLayout.BuildSettings(UiFormat.Tall);
            foreach (Case c in Upright())
            {
                Dictionary<string, UiRect> rects = Solve(settings, c);
                UiRect picture = rects[MenuLayout.SetPreview];
                Assert.IsTrue(picture.Inside(rects[MenuLayout.SetPreviewPanel]), c.Name);
                Assert.IsFalse(picture.Overlaps(rects[MenuLayout.SetPreviewName]), c.Name);
                Assert.IsFalse(picture.Overlaps(rects[MenuLayout.SetPreviewNote]), c.Name);
                Assert.IsFalse(rects[MenuLayout.SetPreviewName].Overlaps(rects[MenuLayout.SetPreviewNote]), c.Name);
            }

            // The rider picture is 3:4, and so is its box
            Dictionary<string, UiRect> r = UiLayoutSolver.Solve(settings, UiLayoutSolver.TallMinWidth, 2000f);
            Assert.AreEqual(0.75f, r[MenuLayout.SetPreview].W / r[MenuLayout.SetPreview].H, 0.05f);

            // The caption holds the longest outfit name and the longest line about what it throws
            UiNode name = settings.Find(MenuLayout.SetPreviewName);
            UiNode note = settings.Find(MenuLayout.SetPreviewNote);
            foreach (RiderSkinDefinition rider in Cosmetics.RiderSkins)
            {
                Assert.LessOrEqual(BoldWidth(rider.Name.ToUpperInvariant(), name.FontSize), r[MenuLayout.SetPreviewName].W, rider.Name);
                foreach (ToyColorDefinition toy in Cosmetics.ToyColors)
                {
                    string line = SettingsText.Throws(rider, toy);
                    Assert.LessOrEqual(BoldWidth(line, note.FontSize), r[MenuLayout.SetPreviewNote].W, line);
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
                Assert.GreaterOrEqual(r[value.Id].W, widest, choice.Key);

                float labelRight = r[choice.Key].X + RowLabelPadding + BoldWidth(row.Text, row.FontSize);
                float valueLeft = r[value.Id].Right - widest;
                if (choice.Key == MenuLayout.SetColour) valueLeft -= MenuLayout.ChipGap + MenuLayout.ChipSize;
                Assert.Less(labelRight + 16f, valueLeft, choice.Key + ": its label runs into its value");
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

                UiNode charge = touch.Find(TouchLayout.JumpCharge);
                Assert.AreEqual(TouchLayout.Jump, charge.Parent, at);
                Assert.IsTrue(charge.Hidden, at);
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
                UiScreen hud = HudLayout.Build(c.Format);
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
                        Assert.IsFalse(button.Overlaps(hudRects[node.Id]), $"{buttons[i]} covers {node.Id} at {c}");
                    }
                }
            }
        }

        [Test]
        public void Touch_StickZoneHoldsTheStickClearOfTheHud()
        {
            foreach (Case c in AllCases())
            {
                UiScreen hud = HudLayout.Build(c.Format);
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
                    if (AlwaysShown(hud, node)) Assert.IsFalse(zone.Overlaps(hudRects[node.Id]), $"zone vs {node.Id} at {c}");
                    if (c.Format == UiFormat.Tall || AlwaysShown(hud, node))
                    {
                        Assert.IsFalse(home.Overlaps(hudRects[node.Id]), $"ring vs {node.Id} at {c}");
                    }
                }
            }
        }

        [Test]
        public void Touch_PutsTheControlsUnderTheThumbs()
        {
            foreach (Case c in AllCases())
            {
                UiScreen hud = HudLayout.Build(c.Format);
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
                    Assert.LessOrEqual(button.Top, score.Y, $"{id} under the score at {c}");
                    Assert.GreaterOrEqual(button.X, score.X, $"{id} at {c}");
                    Assert.LessOrEqual(button.Right, score.Right, $"{id} at {c}");
                    Assert.GreaterOrEqual(button.Y, c.H * 0.5f + HudLayout.SightlineAbove, $"{id} at {c}");
                }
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
