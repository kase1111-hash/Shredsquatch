using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The HUD and menu layouts are plain data solved the way Unity's RectTransform solves them,
    /// on the canvas size UiCanvasFit scales the game's canvases to, so they can be checked for
    /// clipping and overlap without a scene. These are the landscape layouts at desktop sizes
    /// (and, in the settings and results checks, their versions for a phone held sideways);
    /// PhoneLayoutTests covers phones, tablets and the upright layouts.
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
                MenuLayout.BuildSettings(),
                MenuLayout.BuildDisplay(),
                MenuLayout.BuildReceipt(),
                MenuLayout.BuildCredits(),
                MenuLayout.BuildGear(),
                MenuLayout.BuildHat(),
                MenuLayout.BuildClothes(),
                MenuLayout.BuildHair(),
                MenuLayout.BuildGoggle(),
                MenuLayout.BuildGlove(),
                MenuLayout.BuildBoots(),
                MenuLayout.BuildTint(),
                MenuLayout.BuildPicture(),
                MenuLayout.BuildCurling(),
                MenuLayout.BuildRide(),
                MenuLayout.BuildShop(),
                MenuLayout.BuildTitle(UiFormat.Wide, false, true),
                MenuLayout.BuildFilm(),
                MenuLayout.BuildMiniGame(),
                MenuLayout.BuildCatch(),
                MenuLayout.BuildGlossary(),
                MenuLayout.BuildCard(),
                MenuLayout.BuildSledCamp(UiFormat.Wide, false)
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
        public void CanvasSize_LeavesDesktopScreensAsTheyWere()
        {
            // The floors are for phones: every desktop shape gets the canvas it always had, the
            // reference area matched half to the width and half to the height
            foreach (float[] size in ScreenSizes)
            {
                UiLayoutSolver.CanvasSize(size[0], size[1], out float w, out float h, out float scale);
                float matched = (float)System.Math.Sqrt((size[0] / 1920.0) * (size[1] / 1080.0));
                string at = $" at {size[0]}x{size[1]}";

                Assert.AreEqual(matched, scale, 0.00001f, "scale" + at);
                Assert.AreEqual(size[0] / matched, w, 0.01f, "width" + at);
                Assert.AreEqual(size[1] / matched, h, 0.01f, "height" + at);
                Assert.AreEqual(1920f * 1080f, w * h, 2f, "area" + at);
                Assert.AreEqual(UiFormat.Wide, UiFormats.ForScreen(size[0], size[1]), at);
            }

            // ...the ultrawide one only just above the landscape floor
            UiLayoutSolver.CanvasSize(2560f, 1080f, out _, out float ultrawideHeight, out _);
            Assert.Greater(ultrawideHeight, UiLayoutSolver.WideMinHeight);
            Assert.Less(ultrawideHeight, UiLayoutSolver.WideMinHeight + 1f);
        }

        [Test]
        public void CanvasSize_KeepsAWideScreensCanvasTallEnough()
        {
            // 844x340 is wider than 2.37:1: matching would give a canvas about 914 tall, so the
            // scale drops until it is 935, and the canvas widens instead
            UiLayoutSolver.CanvasSize(844f, 340f, out float w, out float h, out float scale);
            Assert.AreEqual(UiLayoutSolver.WideMinHeight, h, 0.01f);
            Assert.AreEqual(340f / UiLayoutSolver.WideMinHeight, scale, 0.00001f);
            Assert.AreEqual(844f / scale, w, 0.01f);
            Assert.Less(scale, (float)System.Math.Sqrt((844.0 / 1920.0) * (340.0 / 1080.0)));

            // A landscape phone short of that ratio is matched as usual
            UiLayoutSolver.CanvasSize(844f, 390f, out w, out h, out scale);
            Assert.AreEqual((float)System.Math.Sqrt((844.0 / 1920.0) * (390.0 / 1080.0)), scale, 0.00001f);
            Assert.Greater(h, UiLayoutSolver.WideMinHeight);

            // Exactly 5:4 is still landscape, and needs no floor
            Assert.AreEqual(UiFormat.Wide, UiFormats.For(1250f, 1000f));
            UiLayoutSolver.CanvasSize(1250f, 1000f, out w, out h, out _);
            Assert.AreEqual(1920f * 1080f, w * h, 2f);
        }

        [Test]
        public void CanvasSize_KeepsAnUprightScreensCanvasWideEnough()
        {
            // An upright phone is matched as usual while its canvas is at least 900 wide...
            UiLayoutSolver.CanvasSize(390f, 844f, out float w, out float h, out float scale);
            Assert.AreEqual((float)System.Math.Sqrt((390.0 / 1920.0) * (844.0 / 1080.0)), scale, 0.00001f);
            Assert.Greater(w, UiLayoutSolver.TallMinWidth);
            Assert.AreEqual(UiFormat.Tall, UiFormats.For(w, h));

            // ...and one narrower than about 1:2.56 gets a 900-wide canvas, taller instead
            UiLayoutSolver.CanvasSize(300f, 900f, out w, out h, out scale);
            Assert.AreEqual(UiLayoutSolver.TallMinWidth, w, 0.01f);
            Assert.AreEqual(300f / UiLayoutSolver.TallMinWidth, scale, 0.00001f);
            Assert.AreEqual(2700f, h, 0.01f);

            // A square screen is upright: the menus' single column suits it better
            UiLayoutSolver.CanvasSize(1000f, 1000f, out w, out h, out _);
            Assert.AreEqual(UiFormat.Tall, UiFormats.For(w, h));
            Assert.AreEqual(1440f, w, 0.01f);
        }

        [Test]
        public void CanvasSize_GivesTheReferenceCanvasToAScreenWithNoSize()
        {
            // A minimised window, or a page still laying out, must not make an infinite canvas
            foreach (float[] size in new[] { new[] { 0f, 0f }, new[] { 800f, 0f }, new[] { -5f, 600f }, new[] { float.NaN, 600f } })
            {
                UiLayoutSolver.CanvasSize(size[0], size[1], out float w, out float h, out float scale);
                Assert.AreEqual(UiLayoutSolver.ReferenceWidth, w, $"{size[0]}x{size[1]}");
                Assert.AreEqual(UiLayoutSolver.ReferenceHeight, h, $"{size[0]}x{size[1]}");
                Assert.AreEqual(1f, scale, $"{size[0]}x{size[1]}");
            }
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
                    if (node.Parent == null || node.Id == HudLayout.BalanceMarker || node.Id == MenuLayout.CurlNeedle || node.Id == MenuLayout.MiniNeedle) continue;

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

            // The middle of the screen is where the slope ahead is; nothing may sit on it but the
            // crosshair, which is there to be aimed with
            var sightline = new UiRect(canvas.W * 0.5f - 300f, canvas.H * 0.5f - 150f, 600f, 240f);
            foreach (UiNode node in hud.Nodes)
            {
                if (node.Id == HudLayout.Vignette) continue;
                if (node.Id == HudLayout.Crosshair || node.Parent == HudLayout.Crosshair) continue;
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
                HudLayout.ScoreLabel, HudLayout.Coins, HudLayout.Speed, HudLayout.SpeedBar, HudLayout.ChasePanel, HudLayout.ChaseLabel,
                HudLayout.ChaseDistance, HudLayout.ChaseBar, HudLayout.BearPanel, HudLayout.BearLabel, HudLayout.BearDistance,
                HudLayout.BearBar, HudLayout.Announce, HudLayout.AnnounceSub, HudLayout.TrickName,
                HudLayout.TrickPoints, HudLayout.Combo, HudLayout.Balance, HudLayout.BalanceMarker, HudLayout.BalancePushLeft,
                HudLayout.BalancePushRight, HudLayout.BalanceTeeter, HudLayout.BalanceLabel, HudLayout.JumpCue,
                HudLayout.JumpCueText, HudLayout.Toast, HudLayout.ToastTitle, HudLayout.ToastText, HudLayout.ToastSub,
                HudLayout.ToastMedal, HudLayout.ToastGlint, HudLayout.CoinIcon, HudLayout.LastIcon, HudLayout.LastLabel, HudLayout.LastTrick,
                HudLayout.RideNote, HudLayout.ChaseRun, HudLayout.ChaseHead, HudLayout.ChaseRider, HudLayout.ChaseTickWarn,
                HudLayout.ChaseTickDanger, HudLayout.Prompt,
                HudLayout.PromptText, HudLayout.HazardLeft, HudLayout.HazardLeftMark, HudLayout.HazardLeftLabel,
                HudLayout.HazardRight, HudLayout.HazardRightMark, HudLayout.HazardRightLabel, HudLayout.Crosshair,
                HudLayout.CrosshairArc, HudLayout.CrosshairRing, HudLayout.CrosshairDot, HudLayout.CrosshairHit,
                HudLayout.GoldSkis, HudLayout.GhostCueLeft, HudLayout.GhostCueLeftArrow, HudLayout.GhostCueRight,
                HudLayout.GhostCueRightArrow
            };

            foreach (string id in ids)
            {
                Assert.IsNotNull(hud.Find(id), id);
            }

            foreach (string id in new[] { HudLayout.GhostCueLeft, HudLayout.GhostCueRight })
            {
                Assert.IsTrue(hud.Find(id).Hidden, id + " is for one mode alone");
                Assert.AreEqual(ToySprites.Arrow, hud.Find(id + "Arrow").Sprite, id);
            }

            // The score caption is rewritten with the multiplier in force, the chase caption when
            // the Sasquatch is dazed, the bear's when it stumbles or gets away
            Assert.AreEqual(HudLayout.ScoreCaption, hud.Find(HudLayout.ScoreLabel).Text);
            Assert.AreEqual(HudLayout.ChaseName, hud.Find(HudLayout.ChaseLabel).Text);
            Assert.AreEqual(HudLayout.BearName, hud.Find(HudLayout.BearLabel).Text);

            // The gold skis' tag waits hidden in the speed panel until the run has them
            UiNode goldSkis = hud.Find(HudLayout.GoldSkis);
            Assert.AreEqual(UiKind.Text, goldSkis.Kind);
            Assert.AreEqual(HudLayout.GoldSkisCaption, goldSkis.Text);
            Assert.AreEqual("speedPanel", goldSkis.Parent);
            Assert.IsTrue(goldSkis.Hidden, "the tag waits for the gold skis");
            Assert.IsTrue(goldSkis.Bold);
            Assert.AreEqual(UiColors.Gold, goldSkis.Color);

            // The bear meter is the chase meter's pattern: a caption, a distance and a bar in a
            // panel that waits hidden until a chase starts
            Assert.IsTrue(hud.Find(HudLayout.BearPanel).Hidden, "the bear meter waits for a chase");
            Assert.AreEqual(UiKind.Text, hud.Find(HudLayout.BearLabel).Kind);
            Assert.AreEqual(UiKind.Text, hud.Find(HudLayout.BearDistance).Kind);
            Assert.AreEqual(UiKind.Bar, hud.Find(HudLayout.BearBar).Kind);
            foreach (string id in new[] { HudLayout.BearLabel, HudLayout.BearDistance, HudLayout.BearBar })
            {
                Assert.AreEqual(HudLayout.BearPanel, hud.Find(id).Parent, id);
            }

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
        public void Hud_BearMeterSitsBetweenTheChaseMeterAndTheAnnouncements()
        {
            UiScreen hud = HudLayout.Build();
            foreach (float[] size in ScreenSizes)
            {
                Dictionary<string, UiRect> rects = Solve(hud, size, out UiRect canvas);
                UiRect bear = rects[HudLayout.BearPanel];
                string at = $" at {size[0]}x{size[1]}";

                // Under the Sasquatch's meter (the predator behind on top, the prey ahead under
                // it), above the announcement, centred like both
                Assert.LessOrEqual(bear.Top, rects[HudLayout.ChasePanel].Y, "bear meter vs chase meter" + at);
                Assert.GreaterOrEqual(bear.Y, rects[HudLayout.Announce].Top, "bear meter vs announcement" + at);
                Assert.AreEqual(canvas.W * 0.5f, bear.X + bear.W * 0.5f, 0.01f, "centred" + at);
                Assert.AreEqual(rects[HudLayout.ChasePanel].W, bear.W, 0.01f, "as wide as the chase meter" + at);

                // Caption, bar and distance side by side, none on another
                UiRect label = rects[HudLayout.BearLabel];
                UiRect bar = rects[HudLayout.BearBar];
                UiRect distance = rects[HudLayout.BearDistance];
                Assert.LessOrEqual(label.Right, bar.X, "caption vs bar" + at);
                Assert.LessOrEqual(bar.Right, distance.X, "bar vs distance" + at);
            }

            // Every caption fits its box, and so does the widest distance it shows
            UiNode caption = hud.Find(HudLayout.BearLabel);
            UiNode metres = hud.Find(HudLayout.BearDistance);
            UiRect captionBox = UiLayoutSolver.Solve(hud, 1920f, 1080f)[HudLayout.BearLabel];
            UiRect metresBox = UiLayoutSolver.Solve(hud, 1920f, 1080f)[HudLayout.BearDistance];
            foreach (string text in new[] { HudLayout.BearName, HudLayout.BearStumbled, HudLayout.BearGotAway,
                SlalomMeter.Missed(10, 10), SlalomMeter.Gate(10, 10) })
            {
                Assert.LessOrEqual(BoldWidth(text, caption.FontSize), captionBox.W, text);
            }
            Assert.LessOrEqual(BoldWidth(BearMeter.MaxMetres + " m", metres.FontSize), metresBox.W);
            Assert.LessOrEqual(BoldWidth(SlalomMeter.Time(SlalomMeter.MaxTenths), metres.FontSize), metresBox.W);
            Assert.LessOrEqual(caption.FontSize * 1.15f, captionBox.H);
            Assert.LessOrEqual(metres.FontSize * 1.15f, metresBox.H);
        }

        [Test]
        public void Menus_ListOnlyButtonsThatExistAndDoNotOverlap()
        {
            AssertMenuItems(MenuLayout.BuildTitle(), MenuLayout.TitleItems);
            AssertMenuItems(MenuLayout.BuildTitle(UiFormat.Wide, false, true), MenuLayout.TitleItemsCutOff);
            AssertMenuItems(MenuLayout.BuildPause(), MenuLayout.PauseItems);
            AssertMenuItems(MenuLayout.BuildGameOver(), MenuLayout.OverItems);
            AssertMenuItems(MenuLayout.BuildSettings(), MenuLayout.SettingsItems);
            AssertMenuItems(MenuLayout.BuildDisplay(), MenuLayout.DisplayItems);
            AssertMenuItems(MenuLayout.BuildReceipt(), MenuLayout.ReceiptItems);
            AssertMenuItems(MenuLayout.BuildCredits(), MenuLayout.CreditsItems);
            AssertMenuItems(MenuLayout.BuildGear(), MenuLayout.GearItems);
            AssertMenuItems(MenuLayout.BuildHat(), MenuLayout.HatItems);
            AssertMenuItems(MenuLayout.BuildClothes(), MenuLayout.ClothesItems);
            AssertMenuItems(MenuLayout.BuildHair(), MenuLayout.HairItems);
            AssertMenuItems(MenuLayout.BuildGoggle(), MenuLayout.GoggleItems);
            AssertMenuItems(MenuLayout.BuildGlove(), MenuLayout.GloveItems);
            AssertMenuItems(MenuLayout.BuildBoots(), MenuLayout.BootsItems);
            AssertMenuItems(MenuLayout.BuildTint(), MenuLayout.TintItems);
            AssertMenuItems(MenuLayout.BuildPicture(), MenuLayout.PictureItems);
            // The curling's take turns: the buttons of one layer at a time
            AssertMenuItems(MenuLayout.BuildCurling(), MenuLayout.CurlCardItems);
            AssertMenuItems(MenuLayout.BuildCurling(), MenuLayout.CurlGameItems);
            AssertMenuItems(MenuLayout.BuildCurling(), MenuLayout.CurlAskItems);
            AssertMenuItems(MenuLayout.BuildCurling(), MenuLayout.CurlEndItems);
            // ...and the mini games' too
            AssertMenuItems(MenuLayout.BuildMiniGame(), MenuLayout.MiniCardItems);
            AssertMenuItems(MenuLayout.BuildMiniGame(), MenuLayout.MiniTabItems);
            AssertMenuItems(MenuLayout.BuildMiniGame(), MenuLayout.MiniGameItems);
            AssertMenuItems(MenuLayout.BuildMiniGame(), MenuLayout.MiniAskItems);
            AssertMenuItems(MenuLayout.BuildMiniGame(), MenuLayout.MiniEndItems);
            AssertMenuItems(MenuLayout.BuildRide(), MenuLayout.RideItems);
            AssertMenuItems(MenuLayout.BuildShop(), MenuLayout.ShopItems);
            AssertMenuItems(MenuLayout.BuildFilm(), MenuLayout.FilmItems);
            AssertMenuItems(MenuLayout.BuildGlossary(), MenuLayout.GlossaryItems);
            AssertMenuItems(MenuLayout.BuildCard(), MenuLayout.CardItems);
            AssertMenuItems(MenuLayout.BuildSledCamp(UiFormat.Wide, false), MenuLayout.CampItems);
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
            AssertTextsClearOfItems(MenuLayout.BuildTitle(UiFormat.Wide, false, true), MenuLayout.TitleItemsCutOff);
            AssertTextsClearOfItems(MenuLayout.BuildPause(), MenuLayout.PauseItems);
            AssertTextsClearOfItems(MenuLayout.BuildGameOver(), MenuLayout.OverItems);
            AssertTextsClearOfItems(MenuLayout.BuildSettings(), MenuLayout.SettingsItems);
            AssertTextsClearOfItems(MenuLayout.BuildDisplay(), MenuLayout.DisplayItems);
            AssertTextsClearOfItems(MenuLayout.BuildReceipt(), MenuLayout.ReceiptItems);
            AssertTextsClearOfItems(MenuLayout.BuildCredits(), MenuLayout.CreditsItems);
            AssertTextsClearOfItems(MenuLayout.BuildGear(), MenuLayout.GearItems);
            AssertTextsClearOfItems(MenuLayout.BuildHat(), MenuLayout.HatItems);
            AssertTextsClearOfItems(MenuLayout.BuildClothes(), MenuLayout.ClothesItems);
            AssertTextsClearOfItems(MenuLayout.BuildHair(), MenuLayout.HairItems);
            AssertTextsClearOfItems(MenuLayout.BuildGoggle(), MenuLayout.GoggleItems);
            AssertTextsClearOfItems(MenuLayout.BuildGlove(), MenuLayout.GloveItems);
            AssertTextsClearOfItems(MenuLayout.BuildBoots(), MenuLayout.BootsItems);
            AssertTextsClearOfItems(MenuLayout.BuildTint(), MenuLayout.TintItems);
            AssertTextsClearOfItems(MenuLayout.BuildPicture(), MenuLayout.PictureItems);
            AssertTextsClearOfItems(MenuLayout.BuildRide(), MenuLayout.RideItems);
            AssertTextsClearOfItems(MenuLayout.BuildShop(), MenuLayout.ShopItems);
            AssertTextsClearOfItems(MenuLayout.BuildFilm(), MenuLayout.FilmItems);
            AssertTextsClearOfItems(MenuLayout.BuildGlossary(), MenuLayout.GlossaryItems);
            AssertTextsClearOfItems(MenuLayout.BuildCard(), MenuLayout.CardItems);
            AssertTextsClearOfItems(MenuLayout.BuildSledCamp(UiFormat.Wide, false), MenuLayout.CampItems);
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
            foreach (bool phone in Versions)
            {
                UiScreen settings = Settings(phone);
                string version = phone ? " (phone)" : "";
                foreach (float[] size in ScreenSizes)
                {
                    Dictionary<string, UiRect> rects = Solve(settings, size, out _);
                    UiRect hint = rects[MenuLayout.SetHint];
                    string at = $" at {size[0]}x{size[1]}{version}";

                    // Below the last row (sideways on a phone the rows are two columns, with
                    // CONTROLLER RUMBLE at the foot of the left one), above the key hints, and tall
                    // enough for its one line
                    Assert.LessOrEqual(hint.Top, rects[MenuLayout.SetBack].Y, "hint vs BACK" + at);
                    Assert.LessOrEqual(hint.Top, rects[MenuLayout.SetHaptics].Y, "hint vs RUMBLE" + at);
                    Assert.GreaterOrEqual(hint.Y, rects["setNavHint"].Top, "hint vs footer" + at);
                    Assert.GreaterOrEqual(hint.H, settings.Find(MenuLayout.SetHint).FontSize * 1.15f);

                    // The title stays above the first row
                    Assert.GreaterOrEqual(rects["setTitle"].Y, rects[MenuLayout.SetMaster].Top, "title vs rows" + at);
                    Assert.GreaterOrEqual(rects["setTitle"].Y, rects[MenuLayout.SetRider].Top, "title vs rows" + at);
                }
            }
        }

        // The landscape pages come in two versions: the desktop's, and a phone's held sideways
        // (UiFormats.IsPhone). The settings checks here cover both; PhoneLayoutTests checks the
        // phone versions' every other way
        private static readonly bool[] Versions = { false, true };

        /// <summary>The landscape settings page, or its phone version, whose rows make two columns beside the rider.</summary>
        private static UiScreen Settings(bool phone)
        {
            return phone ? MenuLayout.BuildSettings(UiFormat.Wide, true) : MenuLayout.BuildSettings();
        }

        [Test]
        public void Menus_DeclareTheTextsTheirControllerFills()
        {
            UiScreen title = MenuLayout.BuildTitle();
            foreach (string id in new[]
            {
                MenuLayout.TitleModeHint, MenuLayout.TitleNextUnlock, MenuLayout.TitleRecordValues,
                MenuLayout.TitleBoardTitle, MenuLayout.TitleBoardRuns, MenuLayout.TitleBoardModes, MenuLayout.TitleVersion
            })
            {
                Assert.AreEqual(UiKind.Text, title.Find(id).Kind, id);
            }

            // The one value a button starts with is the difficulty's a new player has
            Assert.AreEqual(DifficultyText.Row(Difficulty.Normal), title.Find(MenuLayout.TitleDifficulty).Text);

            Assert.AreEqual(UiKind.Text, MenuLayout.BuildPause().Find(MenuLayout.PauseStats).Kind);

            UiScreen over = MenuLayout.BuildGameOver();
            foreach (string id in new[]
            {
                MenuLayout.OverTitle, MenuLayout.OverSubtitle, MenuLayout.OverLabels, MenuLayout.OverValues,
                MenuLayout.OverBadge, MenuLayout.OverStatsTitle, MenuLayout.OverNews
            })
            {
                Assert.AreEqual(UiKind.Text, over.Find(id).Kind, id);
            }

            // A catch is seen under the same headline in the same place, and nothing else is over the picture
            foreach (UiFormat format in new[] { UiFormat.Wide, UiFormat.Tall })
            {
                foreach (bool phone in Versions)
                {
                    UiScreen caught = MenuLayout.BuildCatch(format, phone);
                    Assert.AreEqual(1, caught.Nodes.Count);
                    UiNode headline = caught.Find(MenuLayout.CatchTitle), shown = MenuLayout.BuildGameOver(format, phone).Find(MenuLayout.OverTitle);
                    Assert.AreEqual(UiKind.Text, headline.Kind);
                    Assert.AreEqual(shown.FontSize, headline.FontSize);
                    float width = format == UiFormat.Wide ? 1920f : 900f, height = format == UiFormat.Wide ? 1080f : 1600f;
                    UiRect there = UiLayoutSolver.Solve(MenuLayout.BuildGameOver(format, phone), width, height)[MenuLayout.OverTitle];
                    UiRect here = UiLayoutSolver.Solve(caught, width, height)[MenuLayout.CatchTitle];
                    Assert.AreEqual(there.X, here.X, 0.01f);
                    Assert.AreEqual(there.Y, here.Y, 0.01f);
                    Assert.AreEqual(there.W, here.W, 0.01f);
                    Assert.AreEqual(there.H, here.H, 0.01f);
                }
            }

            // The results labels and values are two columns of the same lines: GameFlowUI writes
            // eleven values (distance, trick score, tricks, grinds, combo, targets, speed, coins, time,
            // bonus, total), or ten for a run that hit no targets
            int labelLines = over.Find(MenuLayout.OverLabels).Text.Split('\n').Length;
            Assert.AreEqual(11, labelLines);
            Assert.AreEqual(MenuLayout.OverRows.Length, labelLines);
            Assert.AreEqual("Targets hit", MenuLayout.OverRows[MenuLayout.OverTargetsRow]);

            // ...and eleven lines of that size have to fit the panel they are in (a line of Unity's
            // built-in font is 1.15 x its size), on a phone held sideways too
            foreach (bool phone in Versions)
            {
                UiScreen results = phone ? MenuLayout.BuildGameOver(UiFormat.Wide, true) : over;
                UiNode labels = results.Find(MenuLayout.OverLabels);
                UiRect labelBox = UiLayoutSolver.Solve(results, 1920f, 1080f)[MenuLayout.OverLabels];
                Assert.LessOrEqual(labelLines * labels.FontSize * 1.15f, labelBox.H, "results rows overflow their panel" + (phone ? " (phone)" : ""));
                Assert.AreEqual(labels.FontSize, results.Find(MenuLayout.OverValues).FontSize);
            }

            UiScreen settings = MenuLayout.BuildSettings();
            foreach (string id in new[] { MenuLayout.SetMaster, MenuLayout.SetMusic, MenuLayout.SetSfx, MenuLayout.SetLook })
            {
                Assert.AreEqual(UiKind.Text, settings.Find(id + MenuLayout.ValueSuffix).Kind, id);
                Assert.AreEqual(UiKind.Bar, settings.Find(id + MenuLayout.BarSuffix).Kind, id);
            }
            Assert.AreEqual(UiKind.Text, settings.Find(MenuLayout.SetHaptics + MenuLayout.ValueSuffix).Kind);

            // The rider, colour, skin and trail rows show a name, which needs more room than a
            // number, and the line under the rows says what is unlocked
            var choices = new Dictionary<string, CosmeticDefinition[]>
            {
                { MenuLayout.SetRider, Cosmetics.RiderSkins },
                { MenuLayout.SetColour, Cosmetics.ToyColors },
                { MenuLayout.SetSkin, Cosmetics.Skins },
                { MenuLayout.SetTrail, Cosmetics.Trails }
            };
            foreach (bool phone in Versions)
            {
                UiScreen page = Settings(phone);
                string version = phone ? " (phone)" : "";
                Dictionary<string, UiRect> settingRects = UiLayoutSolver.Solve(page, 1920f, 1080f);
                foreach (KeyValuePair<string, CosmeticDefinition[]> choice in choices)
                {
                    string id = choice.Key;
                    string valueId = id + MenuLayout.ValueSuffix;
                    Assert.AreEqual(UiKind.Text, page.Find(valueId).Kind, id);
                    Assert.AreEqual(id, page.Find(valueId).Parent, id);
                    Assert.IsNull(page.Find(id + MenuLayout.BarSuffix), id + " is a choice, not a level");

                    // The longest name between its arrows ("<  TOY SOLDIER  >"), and the row's label
                    // to the left of it, at about 0.62 of the font size per bold capital
                    UiNode value = page.Find(valueId);
                    float widest = BoldWidth(WidestChoice(choice.Value), value.FontSize);
                    Assert.GreaterOrEqual(settingRects[valueId].W, widest, id + version);

                    UiNode row = page.Find(id);
                    float labelRight = settingRects[id].X + RowLabelPadding + BoldWidth(row.Text, row.FontSize);
                    Assert.Less(labelRight + 16f, settingRects[valueId].Right - widest, id + ": its label runs into its value" + version);
                }

                // An outfit that is not made of toy plastic shows which one is, in the colour's place
                Assert.GreaterOrEqual(settingRects[MenuLayout.SetColour + MenuLayout.ValueSuffix].W,
                    BoldWidth(ColourOnlyValue(), page.Find(MenuLayout.SetColour + MenuLayout.ValueSuffix).FontSize), "colour only" + version);
            }
            Assert.AreEqual(UiKind.Text, settings.Find(MenuLayout.SetHint).Kind);
            Assert.AreEqual(string.Empty, settings.Find(MenuLayout.SetHint).Text);
        }

        [Test]
        public void Hud_CrosshairIsSmallCentredAndHoldsItsParts()
        {
            UiScreen hud = HudLayout.Build();
            Assert.IsTrue(hud.Find(HudLayout.Crosshair).Hidden, "drawn only while the thrower asks for it");
            Assert.LessOrEqual(HudLayout.CrosshairSize, 38f, "small: the slope ahead shows round it");

            var parts = new Dictionary<string, string>
            {
                { HudLayout.CrosshairArc, ToySprites.CrossArc },
                { HudLayout.CrosshairRing, ToySprites.CrossRing },
                { HudLayout.CrosshairDot, ToySprites.CrossDot },
                { HudLayout.CrosshairHit, ToySprites.CrossHit }
            };
            foreach (KeyValuePair<string, string> part in parts)
            {
                UiNode node = hud.Find(part.Key);
                Assert.AreEqual(HudLayout.Crosshair, node.Parent, part.Key);
                Assert.AreEqual(UiKind.Image, node.Kind, part.Key);
                Assert.AreEqual(part.Value, node.Sprite, part.Key);
            }

            // The reload arc and the hit marker come and go; the ring and its dot are the crosshair
            Assert.IsTrue(hud.Find(HudLayout.CrosshairArc).Hidden);
            Assert.IsTrue(hud.Find(HudLayout.CrosshairHit).Hidden);
            Assert.IsFalse(hud.Find(HudLayout.CrosshairRing).Hidden);
            Assert.IsFalse(hud.Find(HudLayout.CrosshairDot).Hidden);

            foreach (float[] size in ScreenSizes)
            {
                Dictionary<string, UiRect> rects = Solve(hud, size, out UiRect canvas);
                UiRect box = rects[HudLayout.Crosshair];
                string at = $" at {size[0]}x{size[1]}";

                // Where the throws go: the middle of the view
                Assert.AreEqual(canvas.W * 0.5f, box.X + box.W * 0.5f, 0.01f, "centred across" + at);
                Assert.AreEqual(canvas.H * 0.5f, box.Y + box.H * 0.5f, 0.01f, "centred up and down" + at);
                foreach (string part in parts.Keys)
                {
                    Assert.IsTrue(rects[part].Inside(box), part + at);
                }

                // ...with nothing else of the HUD on it, even on the short ultrawide canvas
                foreach (UiNode node in hud.Nodes)
                {
                    if (node.Parent != null || node.Id == HudLayout.Crosshair || node.Id == HudLayout.Vignette) continue;
                    Assert.IsFalse(rects[node.Id].Overlaps(box), node.Id + " covers the crosshair" + at);
                }
            }
        }

        [Test]
        public void Settings_RiderPreviewSitsBesideTheRows()
        {
            foreach (bool phone in Versions)
            {
                UiScreen settings = Settings(phone);
                string version = phone ? " (phone)" : "";
                foreach (float[] size in ScreenSizes)
                {
                    Dictionary<string, UiRect> rects = Solve(settings, size, out _);
                    UiRect panel = rects[MenuLayout.SetPreviewPanel];
                    string at = $" at {size[0]}x{size[1]}{version}";

                    Assert.IsFalse(panel.Overlaps(rects["setMenu"]), "preview vs rows" + at);
                    Assert.IsFalse(panel.Overlaps(rects[MenuLayout.SetTitle]), "preview vs title" + at);
                    Assert.IsFalse(panel.Overlaps(rects[MenuLayout.SetHint]), "preview vs hint" + at);
                    Assert.IsFalse(panel.Overlaps(rects[MenuLayout.SetNavHint]), "preview vs footer" + at);

                    // The picture over its caption: the outfit's name, then what it throws
                    UiRect picture = rects[MenuLayout.SetPreview];
                    Assert.IsTrue(picture.Inside(panel), "picture in its panel" + at);
                    Assert.IsFalse(picture.Overlaps(rects[MenuLayout.SetPreviewName]), "picture vs name" + at);
                    Assert.IsFalse(rects[MenuLayout.SetPreviewName].Overlaps(rects[MenuLayout.SetPreviewNote]), "name vs note" + at);
                }

                // The rider picture is 3:4; the box keeps close to that, so fitting it wastes little room
                Dictionary<string, UiRect> reference = UiLayoutSolver.Solve(settings, 1920f, 1080f);
                UiRect box = reference[MenuLayout.SetPreview];
                Assert.AreEqual(0.75f, box.W / box.H, 0.05f, "picture" + version);

                // The caption fits the longest outfit name and the longest line about what it throws
                UiNode name = settings.Find(MenuLayout.SetPreviewName);
                UiNode note = settings.Find(MenuLayout.SetPreviewNote);
                foreach (RiderSkinDefinition rider in Cosmetics.RiderSkins)
                {
                    Assert.LessOrEqual(BoldWidth(rider.Name.ToUpperInvariant(), name.FontSize), reference[MenuLayout.SetPreviewName].W, rider.Name + version);
                    foreach (ToyColorDefinition toy in Cosmetics.ToyColors)
                    {
                        string line = SettingsText.Throws(rider, toy);
                        Assert.LessOrEqual(BoldWidth(line, note.FontSize), reference[MenuLayout.SetPreviewNote].W, line + version);
                    }
                }
            }
        }

        [Test]
        public void Settings_ColourChipFitsBetweenTheLabelAndTheName()
        {
            foreach (bool phone in Versions)
            {
                UiScreen settings = Settings(phone);
                string version = phone ? " (phone)" : "";
                UiNode chip = settings.Find(MenuLayout.SetColourChip);
                Assert.AreEqual(MenuLayout.SetColour, chip.Parent);
                Assert.AreEqual(UiKind.Image, chip.Kind);
                Assert.AreEqual(MenuLayout.ChipSize, chip.W);
                Assert.AreEqual(MenuLayout.ChipSize, chip.H);
                Assert.AreEqual(MenuLayout.SetColourChip, settings.Find(MenuLayout.SetColourFace).Parent);
                Assert.AreEqual(MenuLayout.SetColourChip, settings.Find(MenuLayout.SetColourShine).Parent);

                // GameFlowUI puts the chip just left of the colour's name; with the longest name it
                // must still clear the row's own label
                UiNode row = settings.Find(MenuLayout.SetColour);
                UiNode value = settings.Find(MenuLayout.SetColour + MenuLayout.ValueSuffix);
                UiRect rowRect = UiLayoutSolver.Solve(settings, 1920f, 1080f)[MenuLayout.SetColour];
                float chipLeft = rowRect.Right - MenuLayout.ValueInset - BoldWidth(WidestChoice(Cosmetics.ToyColors), value.FontSize)
                    - MenuLayout.ChipGap - MenuLayout.ChipSize;
                float labelRight = rowRect.X + RowLabelPadding + BoldWidth(row.Text, row.FontSize);
                Assert.Less(labelRight + 16f, chipLeft, "the chip runs into the COLOUR label" + version);
                Assert.LessOrEqual(MenuLayout.ChipSize, rowRect.H, version);
            }
        }

        [Test]
        public void Title_FooterLinesStackWithoutOverlapping()
        {
            UiScreen title = MenuLayout.BuildTitle();
            string[] footer = { MenuLayout.TitleControls, MenuLayout.TitleToyControls, MenuLayout.TitleNavHint, MenuLayout.TitleVersion };
            string[] above = { MenuLayout.TitleModeHint, "titleRecordsPanel", "titleBoardPanel" };

            foreach (UiScreen version in new[] { title, MenuLayout.BuildTitle(UiFormat.Wide, false, true) })
            foreach (float[] size in ScreenSizes)
            {
                Dictionary<string, UiRect> rects = Solve(version, size, out _);
                string at = $" at {size[0]}x{size[1]}";
                for (int i = 0; i < footer.Length; i++)
                {
                    for (int j = i + 1; j < footer.Length; j++)
                    {
                        Assert.IsFalse(rects[footer[i]].Overlaps(rects[footer[j]]), footer[i] + " vs " + footer[j] + at);
                    }
                    foreach (string id in above)
                    {
                        Assert.IsFalse(rects[footer[i]].Overlaps(rects[id]), footer[i] + " vs " + id + at);
                    }
                }
            }

            // Every key the throwing toys use is named
            string toys = title.Find(MenuLayout.TitleToyControls).Text;
            foreach (string key in new[] { "F/LMB throw", "RMB aim", "C crosshair", "V view" })
            {
                StringAssert.Contains(key, toys);
            }
        }

        [Test]
        public void WorldLabels_DeclareTheirPoolsAndNestTheirParts()
        {
            UiScreen labels = WorldLabelLayout.Build();

            // Solve throws on a duplicate id or a parent declared after its child
            Dictionary<string, UiRect> rects = UiLayoutSolver.Solve(labels, 1920f, 1080f);
            Assert.AreEqual(labels.Nodes.Count, rects.Count);

            Assert.LessOrEqual(WorldLabelLayout.PopupCount, 8, "points popups at once");
            Assert.LessOrEqual(WorldLabelLayout.BubbleCount, 3, "speech bubbles at once");
            foreach (string[] ids in new[] { WorldLabelLayout.PopupIds, WorldLabelLayout.PopupWordIds, WorldLabelLayout.PopupNumberIds })
            {
                Assert.AreEqual(WorldLabelLayout.PopupCount, ids.Length);
            }
            foreach (string[] ids in new[]
            {
                WorldLabelLayout.BubbleIds, WorldLabelLayout.BubbleShadowIds, WorldLabelLayout.BubbleTailEdgeIds,
                WorldLabelLayout.BubbleEdgeIds, WorldLabelLayout.BubbleFillIds, WorldLabelLayout.BubbleTailIds,
                WorldLabelLayout.BubbleArrowIds, WorldLabelLayout.BubbleTextIds
            })
            {
                Assert.AreEqual(WorldLabelLayout.BubbleCount, ids.Length);
            }

            for (int i = 0; i < WorldLabelLayout.PopupCount; i++)
            {
                UiNode root = labels.Find(WorldLabelLayout.PopupIds[i]);
                Assert.IsTrue(root.Hidden, "a popup waits hidden until something is hit");
                Assert.IsNull(root.Parent);
                foreach (string part in new[] { WorldLabelLayout.PopupWordIds[i], WorldLabelLayout.PopupNumberIds[i] })
                {
                    Assert.AreEqual(root.Id, labels.Find(part).Parent, part);
                    Assert.AreEqual(UiKind.Text, labels.Find(part).Kind, part);
                    Assert.IsTrue(rects[part].Inside(rects[root.Id]), part);
                }
            }

            for (int i = 0; i < WorldLabelLayout.BubbleCount; i++)
            {
                UiNode root = labels.Find(WorldLabelLayout.BubbleIds[i]);
                Assert.IsTrue(root.Hidden, "a bubble waits hidden until someone shouts");

                // The words inside the fill, the fill inside the tinted edge
                UiRect edge = rects[WorldLabelLayout.BubbleEdgeIds[i]];
                UiRect fill = rects[WorldLabelLayout.BubbleFillIds[i]];
                UiRect text = rects[WorldLabelLayout.BubbleTextIds[i]];
                Assert.IsTrue(fill.Inside(edge), "fill in edge");
                Assert.IsTrue(text.Inside(fill), "text in fill");
                Assert.IsTrue(labels.Find(WorldLabelLayout.BubbleArrowIds[i]).Hidden, "the arrow is for edge captions only");

                // Drawn back to front: shadow, the tail's edge, the box's edge, the fill, the fill's
                // tail over the box's bottom edge, the arrow, then the words
                string[] order =
                {
                    WorldLabelLayout.BubbleShadowIds[i], WorldLabelLayout.BubbleTailEdgeIds[i], WorldLabelLayout.BubbleEdgeIds[i],
                    WorldLabelLayout.BubbleFillIds[i], WorldLabelLayout.BubbleTailIds[i], WorldLabelLayout.BubbleArrowIds[i],
                    WorldLabelLayout.BubbleTextIds[i]
                };
                for (int k = 0; k < order.Length; k++)
                {
                    Assert.AreEqual(root.Id, labels.Find(order[k]).Parent, order[k]);
                    if (k > 0) Assert.Less(labels.Nodes.IndexOf(labels.Find(order[k - 1])), labels.Nodes.IndexOf(labels.Find(order[k])), order[k]);
                }
            }
        }

        [Test]
        public void WorldLabels_TextFitsItsBoxes()
        {
            // The popup's word over its points, each line in its own band
            Assert.LessOrEqual(WorldLabelLayout.PopupNumberFont * 1.15f, WorldLabelLayout.PopupNumberHeight);
            Assert.LessOrEqual(WorldLabelLayout.PopupWordFont * 1.15f, WorldLabelLayout.PopupHeight - WorldLabelLayout.PopupNumberHeight);
            Assert.LessOrEqual(BoldWidth("LIGHTS OUT! x" + WorldLabelLayout.PopupCount, WorldLabelLayout.PopupWordFont), WorldLabelLayout.PopupWidth);
            Assert.LessOrEqual(BoldWidth("+99,999", WorldLabelLayout.PopupNumberFont), WorldLabelLayout.PopupWidth);

            // The shortest bubble still has room for both rounded corners, of the edge and of the
            // fill inside it (whose corners are drawn tighter by the edge's width)
            WorldLabelLayout.BubbleSize(0f, 0f, out float width, out float height);
            Assert.GreaterOrEqual(height, 2f * ToySprites.BubbleBorder);
            Assert.GreaterOrEqual(width, 2f * ToySprites.BubbleBorder);
            float fillBorder = ToySprites.BubbleBorder * (ToySprites.BubbleRadius - WorldLabelLayout.BubbleEdge) / ToySprites.BubbleRadius;
            Assert.GreaterOrEqual(height - 2f * WorldLabelLayout.BubbleEdge, 2f * fillBorder);

            // ...and its tail leaves from the straight part of the bottom edge
            Assert.LessOrEqual(width * 0.5f - LabelPlacement.TailInset, width * 0.5f - ToySprites.BubbleRadius);
            Assert.Greater(WorldLabelLayout.TailEdgeWidth, WorldLabelLayout.TailWidth);
            Assert.Less(WorldLabelLayout.TailMinLength, WorldLabelLayout.TailMaxLength);

            // A long shout wraps to two lines in the widest box, which keeps its padding round them
            float line = WorldLabelLayout.BubbleFont * 1.15f;
            WorldLabelLayout.BubbleSize(WorldLabelLayout.BubbleMaxTextWidth, 2f * line, out width, out height);
            Assert.AreEqual(WorldLabelLayout.BubbleMaxTextWidth + 2f * WorldLabelLayout.BubblePadX, width, 1f);
            Assert.GreaterOrEqual(height - 2f * WorldLabelLayout.BubblePadY, 2f * line);
        }

        [Test]
        public void WorldLabels_EdgeCaptionsStayClearOfTheHud()
        {
            // The biggest caption: a two-line shout in the widest box, at the captions' size
            UiScreen hud = HudLayout.Build();
            float line = WorldLabelLayout.BubbleFont * 1.15f;
            WorldLabelLayout.BubbleSize(WorldLabelLayout.BubbleMaxTextWidth, 2f * line, out float boxWidth, out float boxHeight);
            float w = boxWidth * WorldLabelLayout.CaptionScale;
            float h = boxHeight * WorldLabelLayout.CaptionScale;

            foreach (float[] size in ScreenSizes)
            {
                Dictionary<string, UiRect> rects = Solve(hud, size, out UiRect canvas);
                foreach (EdgeSide side in new[] { EdgeSide.Left, EdgeSide.Right })
                {
                    // A full stack of them up one edge, each with its arrow out to the edge
                    float bottom = LabelPlacement.CaptionBottom;
                    for (int k = 0; k < WorldLabelLayout.BubbleCount; k++)
                    {
                        LabelPlacement.Caption(side, bottom, w, h, canvas.W, out float centreX, out float centreY);
                        float left = side == EdgeSide.Left ? LabelPlacement.CaptionInset : centreX - w * 0.5f;
                        float right = side == EdgeSide.Left ? centreX + w * 0.5f : canvas.W - LabelPlacement.CaptionInset;
                        var caption = new UiRect(left, centreY - h * 0.5f, right - left, h);
                        string at = $"{side} caption {k} at {size[0]}x{size[1]}";

                        Assert.IsTrue(caption.Inside(canvas), at + " leaves the screen");
                        foreach (UiNode node in hud.Nodes)
                        {
                            if (node.Parent != null || node.Id == HudLayout.Vignette) continue;
                            Assert.IsFalse(caption.Overlaps(rects[node.Id]), at + " covers " + node.Id);
                        }
                        bottom += h + LabelPlacement.CaptionGap;
                    }
                }
            }
        }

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

        private static string ColourOnlyValue()
        {
            return SettingsText.ColourOnly();
        }
    }
}
