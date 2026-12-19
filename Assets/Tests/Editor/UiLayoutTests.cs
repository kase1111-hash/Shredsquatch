using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The HUD and menu layouts are plain data solved the way Unity's RectTransform and
    /// CanvasScaler solve them, so they can be checked for clipping and overlap without a scene.
    /// </summary>
    [TestFixture]
    public class UiLayoutTests
    {
        // Screen sizes in pixels: 16:9, the WebGL default, 16:10, 4:3 and ultrawide
        private static readonly float[][] ScreenSizes =
        {
            new[] { 1920f, 1080f },
            new[] { 1280f, 720f },
            new[] { 1680f, 1050f },
            new[] { 1024f, 768f },
            new[] { 2560f, 1080f }
        };

        private static UiScreen[] AllScreens()
        {
            return new[]
            {
                HudLayout.Build(),
                MenuLayout.BuildTitle(),
                MenuLayout.BuildPause(),
                MenuLayout.BuildGameOver(),
                MenuLayout.BuildSettings()
            };
        }

        private static Dictionary<string, UiRect> Solve(UiScreen screen, float[] size, out UiRect canvas)
        {
            UiLayoutSolver.CanvasSize(size[0], size[1], out float width, out float height, out _);
            canvas = new UiRect(0f, 0f, width, height);
            return UiLayoutSolver.Solve(screen, width, height);
        }

        [Test]
        public void CanvasSize_MatchesCanvasScaler()
        {
            UiLayoutSolver.CanvasSize(1920f, 1080f, out float w, out float h, out float scale);
            Assert.AreEqual(1920f, w, 0.01f);
            Assert.AreEqual(1080f, h, 0.01f);
            Assert.AreEqual(1f, scale, 0.0001f);

            // Same aspect, smaller screen: the canvas keeps its reference size
            UiLayoutSolver.CanvasSize(1280f, 720f, out w, out h, out scale);
            Assert.AreEqual(1920f, w, 0.01f);
            Assert.AreEqual(1080f, h, 0.01f);
            Assert.AreEqual(2f / 3f, scale, 0.0001f);

            // 4:3 with match 0.5: scale is the geometric mean of the width and height ratios
            UiLayoutSolver.CanvasSize(1024f, 768f, out w, out h, out scale);
            float expected = (float)System.Math.Sqrt((1024.0 / 1920.0) * (768.0 / 1080.0));
            Assert.AreEqual(expected, scale, 0.0001f);
            Assert.AreEqual(1024f / expected, w, 0.01f);
            Assert.AreEqual(768f / expected, h, 0.01f);
        }

        [Test]
        public void Place_FollowsRectTransformRules()
        {
            var parent = new UiRect(100f, 50f, 800f, 600f);
            var screen = new UiScreen("t");

            // Corner anchors measure insets inward from that corner
            UiRect topLeft = UiLayoutSolver.Place(screen.Group("a", null, UiPlace.TopLeft(24f, 20f, 340f, 112f)), parent);
            Assert.AreEqual(124f, topLeft.X, 0.001f);
            Assert.AreEqual(50f + 600f - 20f - 112f, topLeft.Y, 0.001f);
            Assert.AreEqual(340f, topLeft.W, 0.001f);
            Assert.AreEqual(112f, topLeft.H, 0.001f);

            UiRect bottomRight = UiLayoutSolver.Place(screen.Group("b", null, UiPlace.BottomRight(10f, 30f, 200f, 100f)), parent);
            Assert.AreEqual(100f + 800f - 10f - 200f, bottomRight.X, 0.001f);
            Assert.AreEqual(80f, bottomRight.Y, 0.001f);

            UiRect centre = UiLayoutSolver.Place(screen.Group("c", null, UiPlace.Center(40f, -20f, 100f, 60f)), parent);
            Assert.AreEqual(100f + 400f + 40f - 50f, centre.X, 0.001f);
            Assert.AreEqual(50f + 300f - 20f - 30f, centre.Y, 0.001f);

            // Stretch insets come off each edge
            UiRect stretch = UiLayoutSolver.Place(screen.Group("d", null, UiPlace.Stretch(10f, 20f, 30f, 40f)), parent);
            Assert.AreEqual(110f, stretch.X, 0.001f);
            Assert.AreEqual(70f, stretch.Y, 0.001f);
            Assert.AreEqual(760f, stretch.W, 0.001f);
            Assert.AreEqual(540f, stretch.H, 0.001f);

            UiRect span = UiLayoutSolver.Place(screen.Group("e", null, UiPlace.Span(0.25f, 0f, 0.75f, 1f)), parent);
            Assert.AreEqual(300f, span.X, 0.001f);
            Assert.AreEqual(400f, span.W, 0.001f);
            Assert.AreEqual(600f, span.H, 0.001f);

            UiRect topStretch = UiLayoutSolver.Place(screen.Group("f", null, UiPlace.TopStretch(16f, 8f, 30f)), parent);
            Assert.AreEqual(116f, topStretch.X, 0.001f);
            Assert.AreEqual(768f, topStretch.W, 0.001f);
            Assert.AreEqual(50f + 600f - 8f - 30f, topStretch.Y, 0.001f);

            UiRect bottomStretch = UiLayoutSolver.Place(screen.Group("g", null, UiPlace.BottomStretch(16f, 8f, 30f)), parent);
            Assert.AreEqual(58f, bottomStretch.Y, 0.001f);
            Assert.AreEqual(30f, bottomStretch.H, 0.001f);
        }

        [Test]
        public void EveryScreen_SolvesWithUniqueIdsAndDeclaredParents()
        {
            foreach (UiScreen screen in AllScreens())
            {
                foreach (float[] size in ScreenSizes)
                {
                    // Solve throws on a duplicate id or a parent declared after its child
                    Dictionary<string, UiRect> rects = Solve(screen, size, out _);
                    Assert.AreEqual(screen.Nodes.Count, rects.Count, screen.Name);
                }
            }
        }

        [Test]
        public void EveryScreen_StaysOnTheCanvas()
        {
            foreach (UiScreen screen in AllScreens())
            {
                foreach (float[] size in ScreenSizes)
                {
                    Dictionary<string, UiRect> rects = Solve(screen, size, out UiRect canvas);
                    foreach (UiNode node in screen.Nodes)
                    {
                        UiRect rect = rects[node.Id];
                        Assert.Greater(rect.W, 0f, $"{screen.Name}/{node.Id} width at {size[0]}x{size[1]}");
                        Assert.Greater(rect.H, 0f, $"{screen.Name}/{node.Id} height at {size[0]}x{size[1]}");

                        // The balance marker is taller than its track on purpose
                        if (node.Id == HudLayout.BalanceMarker) continue;

                        Assert.IsTrue(rect.Inside(canvas, 0.5f),
                            $"{screen.Name}/{node.Id} leaves the canvas at {size[0]}x{size[1]}: x {rect.X}..{rect.Right}, y {rect.Y}..{rect.Top}");
                    }
                }
            }
        }

        [Test]
        public void Children_StayInsideTheirParents()
        {
            foreach (UiScreen screen in AllScreens())
            {
                Dictionary<string, UiRect> rects = Solve(screen, ScreenSizes[0], out _);
                foreach (UiNode node in screen.Nodes)
                {
                    if (node.Parent == null || node.Id == HudLayout.BalanceMarker) continue;

                    // Groups are only layout boxes; what they hold may be laid out relative to them
                    UiNode parent = screen.Find(node.Parent);
                    if (parent.Kind == UiKind.Group) continue;

                    Assert.IsTrue(rects[node.Id].Inside(rects[node.Parent], 0.5f),
                        $"{screen.Name}/{node.Id} sticks out of {node.Parent}");
                }
            }
        }

        [Test]
        public void Hud_TopLevelElementsNeverOverlap()
        {
            UiScreen hud = HudLayout.Build();
            var topLevel = new List<UiNode>();
            foreach (UiNode node in hud.Nodes)
            {
                // The vignette covers the whole screen by design
                if (node.Parent == null && node.Id != HudLayout.Vignette) topLevel.Add(node);
            }

            // Everything at once is the worst case: every popup, meter, toast and warning showing.
            // 4:3 is checked for clipping above but is too narrow to promise this.
            for (int s = 0; s < ScreenSizes.Length; s++)
            {
                float[] size = ScreenSizes[s];
                if (size[0] / size[1] < 1.5f) continue;

                Dictionary<string, UiRect> rects = Solve(hud, size, out _);
                for (int i = 0; i < topLevel.Count; i++)
                {
                    for (int j = i + 1; j < topLevel.Count; j++)
                    {
                        Assert.IsFalse(rects[topLevel[i].Id].Overlaps(rects[topLevel[j].Id]),
                            $"{topLevel[i].Id} overlaps {topLevel[j].Id} at {size[0]}x{size[1]}");
                    }
                }
            }
        }

        [Test]
        public void Hud_KeepsTheSightlineClear()
        {
            UiScreen hud = HudLayout.Build();
            Dictionary<string, UiRect> rects = Solve(hud, ScreenSizes[0], out UiRect canvas);

            // The middle of the screen is where the slope ahead is; nothing may sit on it
            var sightline = new UiRect(canvas.W * 0.5f - 300f, canvas.H * 0.5f - 150f, 600f, 240f);
            foreach (UiNode node in hud.Nodes)
            {
                if (node.Id == HudLayout.Vignette) continue;
                Assert.IsFalse(rects[node.Id].Overlaps(sightline), $"{node.Id} covers the sightline");
            }
        }

        [Test]
        public void Hud_DeclaresEveryIdItsControllerUses()
        {
            UiScreen hud = HudLayout.Build();
            string[] ids =
            {
                HudLayout.Vignette, HudLayout.Distance, HudLayout.Best, HudLayout.ModeLabel, HudLayout.Score,
                HudLayout.ScoreLabel, HudLayout.Coins, HudLayout.Speed, HudLayout.SpeedBar, HudLayout.ChasePanel, HudLayout.ChaseDistance,
                HudLayout.ChaseBar, HudLayout.Announce, HudLayout.AnnounceSub, HudLayout.TrickName,
                HudLayout.TrickPoints, HudLayout.Combo, HudLayout.Balance, HudLayout.BalanceMarker, HudLayout.Charge,
                HudLayout.ChargeBar, HudLayout.Toast, HudLayout.ToastTitle, HudLayout.ToastText, HudLayout.Prompt,
                HudLayout.PromptText, HudLayout.HazardLeft, HudLayout.HazardLeftMark, HudLayout.HazardLeftLabel,
                HudLayout.HazardRight, HudLayout.HazardRightMark, HudLayout.HazardRightLabel
            };

            foreach (string id in ids)
            {
                Assert.IsNotNull(hud.Find(id), id);
            }

            // The score caption is rewritten with the multiplier in force
            Assert.AreEqual(HudLayout.ScoreCaption, hud.Find(HudLayout.ScoreLabel).Text);

            Assert.AreEqual(HudLayout.PowerupRows.Length, HudLayout.PowerupLabels.Length);
            Assert.AreEqual(HudLayout.PowerupRows.Length, HudLayout.PowerupColors.Length);
            Assert.AreEqual(HudLayout.PowerupRows.Length, HudLayout.PowerupTimeIds.Length);
            Assert.AreEqual(HudLayout.PowerupRows.Length, HudLayout.PowerupBarIds.Length);
            for (int i = 0; i < HudLayout.PowerupRows.Length; i++)
            {
                string row = HudLayout.PowerupRows[i];
                Assert.IsNotNull(hud.Find(row), row);
                Assert.AreEqual(UiKind.Text, hud.Find(row + "Label").Kind, row);

                // The timer and the bar the controller updates each frame belong to that row
                UiNode time = hud.Find(HudLayout.PowerupTimeIds[i]);
                UiNode bar = hud.Find(HudLayout.PowerupBarIds[i]);
                Assert.IsNotNull(time, HudLayout.PowerupTimeIds[i]);
                Assert.IsNotNull(bar, HudLayout.PowerupBarIds[i]);
                Assert.AreEqual(UiKind.Text, time.Kind, row);
                Assert.AreEqual(UiKind.Bar, bar.Kind, row);
                Assert.AreEqual(row, time.Parent, row);
                Assert.AreEqual(row, bar.Parent, row);
            }
        }

        [Test]
        public void Menus_ListOnlyButtonsThatExistAndDoNotOverlap()
        {
            AssertMenuItems(MenuLayout.BuildTitle(), MenuLayout.TitleItems);
            AssertMenuItems(MenuLayout.BuildPause(), MenuLayout.PauseItems);
            AssertMenuItems(MenuLayout.BuildGameOver(), MenuLayout.OverItems);
            AssertMenuItems(MenuLayout.BuildSettings(), MenuLayout.SettingsItems);
        }

        private static void AssertMenuItems(UiScreen screen, string[] items)
        {
            Assert.Greater(items.Length, 0, screen.Name);

            foreach (float[] size in ScreenSizes)
            {
                Dictionary<string, UiRect> rects = Solve(screen, size, out _);
                for (int i = 0; i < items.Length; i++)
                {
                    UiNode node = screen.Find(items[i]);
                    Assert.IsNotNull(node, $"{screen.Name}/{items[i]}");
                    Assert.AreEqual(UiKind.Button, node.Kind, $"{screen.Name}/{items[i]}");

                    for (int j = i + 1; j < items.Length; j++)
                    {
                        Assert.IsFalse(rects[items[i]].Overlaps(rects[items[j]]),
                            $"{screen.Name}: {items[i]} overlaps {items[j]} at {size[0]}x{size[1]}");
                    }
                }
            }
        }

        [Test]
        public void Menus_KeepTheirTextsClearOfTheButtons()
        {
            AssertTextsClearOfItems(MenuLayout.BuildTitle(), MenuLayout.TitleItems);
            AssertTextsClearOfItems(MenuLayout.BuildPause(), MenuLayout.PauseItems);
            AssertTextsClearOfItems(MenuLayout.BuildGameOver(), MenuLayout.OverItems);
            AssertTextsClearOfItems(MenuLayout.BuildSettings(), MenuLayout.SettingsItems);
        }

        /// <summary>
        /// Titles, hints and footers placed on the screen itself must not sit on a menu row at any
        /// screen shape. The rows are centred and the texts hang off the edges, so a short canvas
        /// (ultrawide) is where they would meet.
        /// </summary>
        private static void AssertTextsClearOfItems(UiScreen screen, string[] items)
        {
            foreach (float[] size in ScreenSizes)
            {
                Dictionary<string, UiRect> rects = Solve(screen, size, out _);
                foreach (UiNode node in screen.Nodes)
                {
                    if (node.Kind != UiKind.Text || node.Parent != null) continue;

                    foreach (string item in items)
                    {
                        Assert.IsFalse(rects[node.Id].Overlaps(rects[item]),
                            $"{screen.Name}: {node.Id} sits on {item} at {size[0]}x{size[1]}");
                    }
                }
            }
        }

        [Test]
        public void Settings_HintSitsBetweenTheRowsAndTheFooter()
        {
            UiScreen settings = MenuLayout.BuildSettings();
            foreach (float[] size in ScreenSizes)
            {
                Dictionary<string, UiRect> rects = Solve(settings, size, out _);
                UiRect hint = rects[MenuLayout.SetHint];

                // Below the last row, above the key hints, and tall enough for its one line
                Assert.LessOrEqual(hint.Top, rects[MenuLayout.SetBack].Y, $"hint vs BACK at {size[0]}x{size[1]}");
                Assert.GreaterOrEqual(hint.Y, rects["setNavHint"].Top, $"hint vs footer at {size[0]}x{size[1]}");
                Assert.GreaterOrEqual(hint.H, settings.Find(MenuLayout.SetHint).FontSize * 1.15f);

                // The title stays above the first row
                Assert.GreaterOrEqual(rects["setTitle"].Y, rects[MenuLayout.SetMaster].Top, $"title vs rows at {size[0]}x{size[1]}");
            }
        }

        [Test]
        public void Menus_DeclareTheTextsTheirControllerFills()
        {
            UiScreen title = MenuLayout.BuildTitle();
            foreach (string id in new[]
            {
                MenuLayout.TitleModeHint, MenuLayout.TitleNextUnlock, MenuLayout.TitleRecordValues,
                MenuLayout.TitleBoardRuns, MenuLayout.TitleBoardModes, MenuLayout.TitleVersion
            })
            {
                Assert.AreEqual(UiKind.Text, title.Find(id).Kind, id);
            }

            Assert.AreEqual(UiKind.Text, MenuLayout.BuildPause().Find(MenuLayout.PauseStats).Kind);

            UiScreen over = MenuLayout.BuildGameOver();
            foreach (string id in new[]
            {
                MenuLayout.OverTitle, MenuLayout.OverSubtitle, MenuLayout.OverLabels, MenuLayout.OverValues,
                MenuLayout.OverBadge, MenuLayout.OverNews
            })
            {
                Assert.AreEqual(UiKind.Text, over.Find(id).Kind, id);
            }

            // The results labels and values are two columns of the same lines: GameFlowUI writes
            // nine values (distance, trick score, tricks, combo, speed, coins, time, bonus, total)
            int labelLines = over.Find(MenuLayout.OverLabels).Text.Split('\n').Length;
            Assert.AreEqual(9, labelLines);

            // ...and nine lines of that size have to fit the panel they are in (a line of Unity's
            // built-in font is 1.15 x its size)
            UiNode labels = over.Find(MenuLayout.OverLabels);
            UiRect labelBox = UiLayoutSolver.Solve(over, 1920f, 1080f)[MenuLayout.OverLabels];
            Assert.LessOrEqual(labelLines * labels.FontSize * 1.15f, labelBox.H, "results rows overflow their panel");
            Assert.AreEqual(labels.FontSize, over.Find(MenuLayout.OverValues).FontSize);

            UiScreen settings = MenuLayout.BuildSettings();
            foreach (string id in new[] { MenuLayout.SetMaster, MenuLayout.SetMusic, MenuLayout.SetSfx, MenuLayout.SetLook })
            {
                Assert.AreEqual(UiKind.Text, settings.Find(id + MenuLayout.ValueSuffix).Kind, id);
                Assert.AreEqual(UiKind.Bar, settings.Find(id + MenuLayout.BarSuffix).Kind, id);
            }
            Assert.AreEqual(UiKind.Text, settings.Find(MenuLayout.SetHaptics + MenuLayout.ValueSuffix).Kind);

            // The skin and trail rows show a name, which needs more room than a number, and the
            // line under the rows says what is unlocked
            Dictionary<string, UiRect> settingRects = UiLayoutSolver.Solve(settings, 1920f, 1080f);
            foreach (string id in new[] { MenuLayout.SetSkin, MenuLayout.SetTrail })
            {
                string valueId = id + MenuLayout.ValueSuffix;
                Assert.AreEqual(UiKind.Text, settings.Find(valueId).Kind, id);
                Assert.AreEqual(id, settings.Find(valueId).Parent, id);
                Assert.IsNull(settings.Find(id + MenuLayout.BarSuffix), id + " is a choice, not a level");

                // "<  CLASSIC YETI  >" at this size: about 0.62 of the font size per character
                float widest = "<  CLASSIC YETI  >".Length * settings.Find(valueId).FontSize * 0.62f;
                Assert.GreaterOrEqual(settingRects[valueId].W, widest, id);
            }
            Assert.AreEqual(UiKind.Text, settings.Find(MenuLayout.SetHint).Kind);
            Assert.AreEqual(string.Empty, settings.Find(MenuLayout.SetHint).Text);
        }
    }
}
